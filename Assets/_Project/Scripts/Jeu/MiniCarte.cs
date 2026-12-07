using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

// Mini-carte en haut à droite (image dessinée centrée sur le joueur) et carte entière du téléphone.
public class MiniCarte : MonoBehaviour
{
    public static MiniCarte instance;

    [Header("Interface")]
    public RawImage imageCarte;
    public RectTransform conteneurIcones;
    public RectTransform fleche;
    public GameObject contenu;
    public RectTransform conteneurTrace;

    [Header("Mode")]
    public bool carteComplete;
    public bool cadreRond = true;

    [Header("Limites du monde (x, z)")]
    public Vector2 coinMondeMinimum = new Vector2(-1220.0f, -700.0f);
    public Vector2 coinMondeMaximum = new Vector2(1090.0f, 790.0f);

    [Header("Points d'intérêt (même ordre dans les quatre tableaux)")]
    public Transform[] pointsInteret;
    public Sprite[] iconesPointsInteret;
    public Color[] couleursPointsInteret;
    public string[] symbolesPointsInteret;
    [SerializeField][Range(24.0f, 64.0f)] private float tailleIcone = 40.0f;

    [Header("Zoom (maintenir M + molette)")]
    [Range(100.0f, 500.0f)] public float metresVisiblesMinimum = 150.0f;
    [Range(500.0f, 1500.0f)] public float metresVisiblesMaximum = 900.0f;
    [SerializeField][Range(100.0f, 1500.0f)] private float metresVisibles = 350.0f;

    [Header("Tracé GPS")]
    [SerializeField][Range(2.0f, 12.0f)] private float epaisseurTrace = 6.0f;
    [SerializeField] private Color couleurTrace = new Color(1.0f, 0.478f, 0.102f, 1.0f);
    [SerializeField][Range(0.1f, 2.0f)] private float delaiRecalculTrace = 0.5f;

    private static Vector2 minimumMonde = new Vector2(-1220.0f, -700.0f);
    private static Vector2 maximumMonde = new Vector2(1090.0f, 790.0f);

    private RectTransform[] iconesCreees;
    private Transform joueur;

    private const int segmentsMaximum = 400;
    private List<Image> segmentsTrace = new List<Image>();
    private int segmentsUtilises;
    private NavMeshPath cheminNavigation;
    private Vector3[] coinsChemin;
    private bool traceEnLigneDroite;
    private float prochainCalculTrace;
    private Transform cibleTrace;

    // Position du monde sur la carte, entre 0 et 1 dans les deux sens
    public static Vector2 positionSurCarte(Vector3 positionMonde)
    {
        float largeur = maximumMonde.x - minimumMonde.x;
        float hauteur = maximumMonde.y - minimumMonde.y;
        if (largeur < 0.01f || hauteur < 0.01f) { return new Vector2(0.5f, 0.5f); }

        return new Vector2((positionMonde.x - minimumMonde.x) / largeur, (positionMonde.z - minimumMonde.y) / hauteur);
    }

    void Awake()
    {
        cheminNavigation = new NavMeshPath();
        minimumMonde = coinMondeMinimum;
        maximumMonde = coinMondeMaximum;
        if (!carteComplete) { instance = this; }
    }

    void OnEnable()
    {
        if (carteComplete) { transform.SetAsLastSibling(); }
    }

    void Start()
    {
        if (carteComplete && imageCarte != null) { imageCarte.uvRect = new Rect(0.0f, 0.0f, 1.0f, 1.0f); }
        creerIcones();
        chercherJoueur();
    }

    void Update()
    {
        if (joueur == null)
        {
            chercherJoueur();
            if (joueur == null) { return; }
        }

        if (!carteComplete)
        {
            if (!mettreAJourVisibilite()) { return; }
            gererZoom();
            centrerCarteSurJoueur();
        }

        mettreAJourFleche();
        mettreAJourIcones();
        mettreAJourTrace();
    }

    private void chercherJoueur()
    {
        GameObject objetJoueur = GameObject.FindGameObjectWithTag("Player");
        if (objetJoueur != null) { joueur = objetJoueur.transform; }
    }

    // La mini-carte n'est visible qu'en jeu
    private bool mettreAJourVisibilite()
    {
        bool visible = GestionnaireJeu.instance == null || GestionnaireJeu.instance.etatActuel == EtatJeu.Jeu;
        if (contenu != null && contenu.activeSelf != visible) { contenu.SetActive(visible); }
        return visible;
    }

    private void gererZoom()
    {
        if (!Input.GetKey(KeyCode.M)) { return; }
        if (GestionnaireJeu.instance != null && GestionnaireJeu.instance.interfaceOuverte) { return; }

        float molette = Input.GetAxis("Mouse ScrollWheel");
        if (molette == 0.0f) { return; }
        metresVisibles = Mathf.Clamp(metresVisibles * (1.0f - molette * 3.0f), metresVisiblesMinimum, metresVisiblesMaximum);
    }

    private void centrerCarteSurJoueur()
    {
        if (imageCarte == null) { return; }

        float largeurMonde = maximumMonde.x - minimumMonde.x;
        float hauteurMonde = maximumMonde.y - minimumMonde.y;
        if (largeurMonde < 0.01f || hauteurMonde < 0.01f) { return; }

        float largeurVisibleSurCarte = metresVisibles / largeurMonde;
        float hauteurVisibleSurCarte = metresVisibles / hauteurMonde;
        Vector2 centreSurCarte = positionSurCarte(joueur.position);
        imageCarte.uvRect = new Rect(centreSurCarte.x - largeurVisibleSurCarte * 0.5f, centreSurCarte.y - hauteurVisibleSurCarte * 0.5f, largeurVisibleSurCarte, hauteurVisibleSurCarte);
    }

    // La flèche tourne selon l'orientation du joueur (le nord est en haut de la carte)
    private void mettreAJourFleche()
    {
        if (fleche == null) { return; }

        fleche.localEulerAngles = new Vector3(0.0f, 0.0f, -joueur.eulerAngles.y);
        if (carteComplete) { fleche.anchoredPosition = positionDansCadre(joueur.position); }
        else { fleche.anchoredPosition = Vector2.zero; }
    }

    private void creerIcones()
    {
        if (conteneurIcones == null || pointsInteret == null) { return; }

        iconesCreees = new RectTransform[pointsInteret.Length];
        for (int index = 0; index < pointsInteret.Length; index++)
        {
            GameObject objetIcone = new GameObject("Icone_" + index, typeof(RectTransform), typeof(Image));
            objetIcone.transform.SetParent(conteneurIcones, false);
            RectTransform rectangle = objetIcone.GetComponent<RectTransform>();
            rectangle.sizeDelta = new Vector2(tailleIcone, tailleIcone);

            Image image = objetIcone.GetComponent<Image>();
            image.raycastTarget = false;
            if (iconesPointsInteret != null && index < iconesPointsInteret.Length) { image.sprite = iconesPointsInteret[index]; }
            if (couleursPointsInteret != null && index < couleursPointsInteret.Length) { image.color = couleursPointsInteret[index]; }

            Outline contour = objetIcone.AddComponent<Outline>();
            contour.effectColor = Color.black;
            contour.effectDistance = new Vector2(2.0f, -2.0f);

            if (symbolesPointsInteret != null && index < symbolesPointsInteret.Length && !string.IsNullOrEmpty(symbolesPointsInteret[index]))
            {
                creerSymbole(rectangle, symbolesPointsInteret[index]);
            }
            iconesCreees[index] = rectangle;
        }
    }

    private void creerSymbole(RectTransform parent, string symbole)
    {
        GameObject objetTexte = new GameObject("Symbole", typeof(RectTransform), typeof(TextMeshProUGUI));
        objetTexte.transform.SetParent(parent, false);
        RectTransform rectangle = objetTexte.GetComponent<RectTransform>();
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;

        TextMeshProUGUI texte = objetTexte.GetComponent<TextMeshProUGUI>();
        texte.text = symbole;
        texte.fontSize = 28.0f;
        texte.fontStyle = FontStyles.Bold;
        texte.alignment = TextAlignmentOptions.Center;
        texte.color = Color.black;
        texte.raycastTarget = false;
    }

    private void mettreAJourIcones()
    {
        if (iconesCreees == null) { return; }

        for (int index = 0; index < iconesCreees.Length; index++)
        {
            if (iconesCreees[index] == null) { continue; }

            Transform point = pointsInteret[index];
            bool actif = point != null && point.gameObject.activeInHierarchy;
            if (iconesCreees[index].gameObject.activeSelf != actif) { iconesCreees[index].gameObject.SetActive(actif); }
            if (!actif) { continue; }

            iconesCreees[index].anchoredPosition = positionDansCadre(point.position);
        }
    }

    // Position en pixels dans le cadre, sans limite (sert au tracé GPS)
    private Vector2 positionBrute(Vector3 positionMonde)
    {
        Vector2 tailleCadre = conteneurIcones != null ? conteneurIcones.rect.size : new Vector2(300.0f, 300.0f);

        if (carteComplete)
        {
            Vector2 surCarte = positionSurCarte(positionMonde);
            return new Vector2((surCarte.x - 0.5f) * tailleCadre.x, (surCarte.y - 0.5f) * tailleCadre.y);
        }

        float pixelsParMetre = tailleCadre.x / metresVisibles;
        return new Vector2(positionMonde.x - joueur.position.x, positionMonde.z - joueur.position.z) * pixelsParMetre;
    }

    // Hors du cadre de la mini-carte, l'icône reste collée au bord
    private Vector2 positionDansCadre(Vector3 positionMonde)
    {
        Vector2 decalage = positionBrute(positionMonde);
        if (carteComplete) { return decalage; }

        Vector2 tailleCadre = conteneurIcones != null ? conteneurIcones.rect.size : new Vector2(300.0f, 300.0f);
        float demiTaille = tailleCadre.x * 0.5f - tailleIcone * 0.5f;

        if (cadreRond)
        {
            if (decalage.magnitude > demiTaille) { decalage = decalage.normalized * demiTaille; }
        }
        else
        {
            decalage.x = Mathf.Clamp(decalage.x, -demiTaille, demiTaille);
            decalage.y = Mathf.Clamp(decalage.y, -demiTaille, demiTaille);
        }
        return decalage;
    }

    // Tracé GPS : chemin du NavMesh recalculé toutes les 0.5 s, dessiné avec des segments d'image réutilisés
    private void mettreAJourTrace()
    {
        RectTransform parentTrace = conteneurTrace != null ? conteneurTrace : conteneurIcones;
        if (parentTrace == null) { return; }

        Transform cible = null;
        if (GestionnaireMissions.instance != null) { cible = GestionnaireMissions.instance.cibleActuelle(); }
        if (cible == null)
        {
            cibleTrace = null;
            coinsChemin = null;
            cacherSegmentsInutilises(0);
            return;
        }

        if (cible != cibleTrace || Time.time >= prochainCalculTrace)
        {
            cibleTrace = cible;
            prochainCalculTrace = Time.time + delaiRecalculTrace;
            calculerChemin(cible);
        }

        segmentsUtilises = 0;
        if (traceEnLigneDroite || coinsChemin == null)
        {
            dessinerPointille(joueur.position, cible.position);
        }
        else
        {
            Vector3 precedent = joueur.position;
            for (int index = 1; index < coinsChemin.Length; index++)
            {
                placerSegment(positionBrute(precedent), positionBrute(coinsChemin[index]));
                precedent = coinsChemin[index];
            }
        }
        cacherSegmentsInutilises(segmentsUtilises);
    }

    private void calculerChemin(Transform cible)
    {
        traceEnLigneDroite = true;
        coinsChemin = null;

        NavMeshHit depart;
        NavMeshHit arrivee;
        if (!NavMesh.SamplePosition(joueur.position, out depart, 10.0f, NavMesh.AllAreas)) { return; }
        if (!NavMesh.SamplePosition(cible.position, out arrivee, 10.0f, NavMesh.AllAreas)) { return; }
        if (!NavMesh.CalculatePath(depart.position, arrivee.position, NavMesh.AllAreas, cheminNavigation)) { return; }
        if (cheminNavigation.status != NavMeshPathStatus.PathComplete) { return; }

        coinsChemin = cheminNavigation.corners;
        traceEnLigneDroite = coinsChemin.Length < 2;
    }

    private void dessinerPointille(Vector3 departMonde, Vector3 arriveeMonde)
    {
        Vector2 debut = positionBrute(departMonde);
        Vector2 delta = positionBrute(arriveeMonde) - debut;
        float longueur = delta.magnitude;
        if (longueur < 0.01f) { return; }

        Vector2 direction = delta / longueur;
        float longueurTiret = epaisseurTrace * 2.5f;
        float longueurEspace = epaisseurTrace * 1.8f;
        for (float position = 0.0f; position < longueur; position += longueurTiret + longueurEspace)
        {
            float finTiret = Mathf.Min(position + longueurTiret, longueur);
            placerSegment(debut + direction * position, debut + direction * finTiret);
        }
    }

    private void placerSegment(Vector2 debut, Vector2 fin)
    {
        if (segmentsUtilises >= segmentsMaximum) { return; }
        if (!carteComplete && !segmentEstVisible(debut, fin)) { return; }

        Image segment = obtenirSegment(segmentsUtilises);
        if (segment == null) { return; }
        segmentsUtilises++;

        Vector2 delta = fin - debut;
        RectTransform rectangle = segment.rectTransform;
        rectangle.anchoredPosition = (debut + fin) * 0.5f;
        rectangle.sizeDelta = new Vector2(delta.magnitude + epaisseurTrace * 0.5f, epaisseurTrace);
        rectangle.localEulerAngles = new Vector3(0.0f, 0.0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        segment.color = couleurTrace;
    }

    // Visible si le segment passe assez près du centre de la mini-carte (le masque coupe le reste)
    private bool segmentEstVisible(Vector2 debut, Vector2 fin)
    {
        Vector2 tailleCadre = conteneurIcones != null ? conteneurIcones.rect.size : new Vector2(300.0f, 300.0f);
        float rayonVisible = tailleCadre.x * 0.5f * (cadreRond ? 1.0f : 1.42f) + epaisseurTrace;

        Vector2 delta = fin - debut;
        float longueurCarree = delta.sqrMagnitude;
        if (longueurCarree < 0.0001f) { return debut.magnitude <= rayonVisible; }

        float avancement = Mathf.Clamp01(Vector2.Dot(-debut, delta) / longueurCarree);
        return (debut + delta * avancement).magnitude <= rayonVisible;
    }

    private Image obtenirSegment(int indexSegment)
    {
        if (indexSegment < segmentsTrace.Count)
        {
            Image existant = segmentsTrace[indexSegment];
            if (existant != null && !existant.gameObject.activeSelf) { existant.gameObject.SetActive(true); }
            return existant;
        }

        RectTransform parentTrace = conteneurTrace != null ? conteneurTrace : conteneurIcones;
        GameObject objetSegment = new GameObject("Segment_" + segmentsTrace.Count, typeof(RectTransform), typeof(Image));
        objetSegment.transform.SetParent(parentTrace, false);

        RectTransform rectangle = objetSegment.GetComponent<RectTransform>();
        rectangle.anchorMin = new Vector2(0.5f, 0.5f);
        rectangle.anchorMax = new Vector2(0.5f, 0.5f);
        rectangle.pivot = new Vector2(0.5f, 0.5f);

        Image image = objetSegment.GetComponent<Image>();
        image.raycastTarget = false;
        segmentsTrace.Add(image);
        return image;
    }

    private void cacherSegmentsInutilises(int premierInutilise)
    {
        for (int index = premierInutilise; index < segmentsTrace.Count; index++)
        {
            if (segmentsTrace[index] != null && segmentsTrace[index].gameObject.activeSelf) { segmentsTrace[index].gameObject.SetActive(false); }
        }
    }
}
