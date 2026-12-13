using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Losange orange avec la distance au-dessus de la cible de la mission ; flèche au bord de l'écran si elle est hors champ.
public class IndicateurObjectif : MonoBehaviour
{
    [Header("Interface")]
    public GameObject racineIndicateur;
    public RectTransform losange;
    public RectTransform fleche;
    public TMP_Text texteDistance;

    [Header("Réglages")]
    [SerializeField][Range(0.0f, 6.0f)] private float hauteurAuDessusCible = 2.5f;
    [SerializeField][Range(20.0f, 200.0f)] private float margeBord = 90.0f;
    [SerializeField][Range(0.0f, 120.0f)] private float decalageTexte = 48.0f;

    private Camera cameraPrincipale;
    private Transform joueur;
    private RectTransform rectangleRacine;
    private int derniereDistance = -1;

    void Start()
    {
        if (racineIndicateur != null) { rectangleRacine = racineIndicateur.GetComponent<RectTransform>(); }
        if (texteDistance != null && texteDistance.fontSize < 26.0f) { texteDistance.fontSize = 26.0f; }
    }

    void LateUpdate()
    {
        if (racineIndicateur == null || rectangleRacine == null) { return; }

        Transform cible = null;
        bool enJeu = GestionnaireJeu.instance == null || GestionnaireJeu.instance.etatActuel == EtatJeu.Jeu;
        if (enJeu && GestionnaireMissions.instance != null) { cible = GestionnaireMissions.instance.cibleActuelle(); }

        if (cible == null) { afficher(false); return; }

        if (cameraPrincipale == null) { cameraPrincipale = Camera.main; }
        if (joueur == null)
        {
            GameObject objetJoueur = GameObject.FindGameObjectWithTag("Player");
            if (objetJoueur != null) { joueur = objetJoueur.transform; }
        }
        if (cameraPrincipale == null || joueur == null) { afficher(false); return; }

        afficher(true);
        mettreAJourDistance(cible);
        placerIndicateur(cible);
    }

    private void afficher(bool visible)
    {
        if (racineIndicateur.activeSelf != visible) { racineIndicateur.SetActive(visible); }
    }

    private void mettreAJourDistance(Transform cible)
    {
        if (texteDistance == null) { return; }

        int distance = Mathf.RoundToInt(Vector3.Distance(joueur.position, cible.position));
        if (distance == derniereDistance) { return; }
        derniereDistance = distance;
        texteDistance.text = distance + " m";
    }

    private void placerIndicateur(Transform cible)
    {
        Vector3 pointEcran = cameraPrincipale.WorldToScreenPoint(cible.position + Vector3.up * hauteurAuDessusCible);

        Rect rectangle = rectangleRacine.rect;
        float facteurX = rectangle.width / Screen.width;
        float facteurY = rectangle.height / Screen.height;
        Vector2 decalage = new Vector2((pointEcran.x - Screen.width * 0.5f) * facteurX, (pointEcran.y - Screen.height * 0.5f) * facteurY);
        float demiLargeur = rectangle.width * 0.5f - margeBord;
        float demiHauteur = rectangle.height * 0.5f - margeBord;

        bool devant = pointEcran.z > 0.0f;
        bool dansEcran = devant && Mathf.Abs(decalage.x) <= demiLargeur && Mathf.Abs(decalage.y) <= demiHauteur;

        if (dansEcran)
        {
            if (fleche != null && fleche.gameObject.activeSelf) { fleche.gameObject.SetActive(false); }
            if (losange != null)
            {
                if (!losange.gameObject.activeSelf) { losange.gameObject.SetActive(true); }
                losange.anchoredPosition = decalage;
            }
            if (texteDistance != null) { texteDistance.rectTransform.anchoredPosition = decalage + new Vector2(0.0f, decalageTexte); }
            return;
        }

        if (!devant) { decalage = -decalage; }
        if (decalage.sqrMagnitude < 1.0f) { decalage = new Vector2(0.0f, -1.0f); }

        float echelle = Mathf.Min(demiLargeur / Mathf.Max(Mathf.Abs(decalage.x), 0.001f), demiHauteur / Mathf.Max(Mathf.Abs(decalage.y), 0.001f));
        Vector2 positionBord = decalage * echelle;

        if (losange != null && losange.gameObject.activeSelf) { losange.gameObject.SetActive(false); }
        if (fleche != null)
        {
            if (!fleche.gameObject.activeSelf) { fleche.gameObject.SetActive(true); }
            fleche.anchoredPosition = positionBord;
            fleche.localEulerAngles = new Vector3(0.0f, 0.0f, Mathf.Atan2(decalage.y, decalage.x) * Mathf.Rad2Deg - 90.0f);
        }
        if (texteDistance != null)
        {
            Vector2 versCentre = -positionBord.normalized * decalageTexte * 1.4f;
            texteDistance.rectTransform.anchoredPosition = positionBord + versCentre;
        }
    }
}
