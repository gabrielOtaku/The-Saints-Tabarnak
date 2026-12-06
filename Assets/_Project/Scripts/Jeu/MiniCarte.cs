using TMPro;
using UnityEngine;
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

    private static Vector2 minimumMonde = new Vector2(-1220.0f, -700.0f);
    private static Vector2 maximumMonde = new Vector2(1090.0f, 790.0f);

    private RectTransform[] iconesCreees;
    private Transform joueur;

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

    // Position en pixels dans le cadre ; hors du cadre de la mini-carte, l'icône reste collée au bord
    private Vector2 positionDansCadre(Vector3 positionMonde)
    {
        Vector2 tailleCadre = conteneurIcones != null ? conteneurIcones.rect.size : new Vector2(300.0f, 300.0f);

        if (carteComplete)
        {
            Vector2 surCarte = positionSurCarte(positionMonde);
            return new Vector2((surCarte.x - 0.5f) * tailleCadre.x, (surCarte.y - 0.5f) * tailleCadre.y);
        }

        float pixelsParMetre = tailleCadre.x / metresVisibles;
        Vector2 decalage = new Vector2(positionMonde.x - joueur.position.x, positionMonde.z - joueur.position.z) * pixelsParMetre;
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
}
