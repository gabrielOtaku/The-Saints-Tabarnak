using UnityEngine;
using UnityEngine.UI;

// Réticule au centre de l'écran : il s'écarte avec la dispersion de l'arme et montre un X quand on touche un ennemi
public class Reticule : MonoBehaviour
{
    public static Reticule instance;

    public RectTransform barreHaut;
    public RectTransform barreBas;
    public RectTransform barreGauche;
    public RectTransform barreDroite;
    public Image pointCentral;
    public RectTransform marqueurTouche;
    public Image[] imagesDuMarqueur;
    [Range(2f, 40f)] public float ecartDeBase = 9f;
    [Range(0.05f, 0.6f)] public float dureeMarqueur = 0.18f;

    private CombatJoueur combatJoueur;
    private CanvasGroup groupe;
    private float ecartActuel;
    private float tempsFinMarqueur;
    private float dureeMarqueurActuel;

    private void Awake()
    {
        instance = this;
        groupe = GetComponent<CanvasGroup>();
    }

    private void Start()
    {
        GameObject joueur = GameObject.FindGameObjectWithTag("Player");
        if (joueur != null)
        {
            combatJoueur = joueur.GetComponent<CombatJoueur>();
        }
        marqueurTouche.gameObject.SetActive(false);
        ecartActuel = ecartDeBase;
    }

    private void Update()
    {
        bool visible = GestionnaireJeu.instance == null || (GestionnaireJeu.instance.etatActuel == EtatJeu.Jeu && !GestionnaireJeu.instance.interfaceOuverte);
        if (visible)
        {
            groupe.alpha = 1f;
        }
        else
        {
            groupe.alpha = 0f;
            return;
        }

        bool armeAFeu = combatJoueur != null && combatJoueur.armeAFeuEquipee();
        barreHaut.gameObject.SetActive(armeAFeu);
        barreBas.gameObject.SetActive(armeAFeu);
        barreGauche.gameObject.SetActive(armeAFeu);
        barreDroite.gameObject.SetActive(armeAFeu);

        float ouverture = 0f;
        if (combatJoueur != null)
        {
            ouverture = combatJoueur.ouvertureReticuleEnDegres();
        }
        float champDeVision = 60f;
        if (Camera.main != null)
        {
            champDeVision = Camera.main.fieldOfView;
        }
        float ecartVoulu = ecartDeBase + ouverture * (1080f / champDeVision);
        ecartActuel = Mathf.Lerp(ecartActuel, ecartVoulu, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        barreHaut.anchoredPosition = new Vector2(0f, ecartActuel);
        barreBas.anchoredPosition = new Vector2(0f, -ecartActuel);
        barreGauche.anchoredPosition = new Vector2(-ecartActuel, 0f);
        barreDroite.anchoredPosition = new Vector2(ecartActuel, 0f);

        if (marqueurTouche.gameObject.activeSelf)
        {
            float restant = tempsFinMarqueur - Time.unscaledTime;
            if (restant <= 0f)
            {
                marqueurTouche.gameObject.SetActive(false);
            }
            else
            {
                marqueurTouche.localScale = Vector3.one * (1f + 0.5f * restant / dureeMarqueurActuel);
            }
        }
    }

    public void signalerTouche(bool elimination)
    {
        dureeMarqueurActuel = dureeMarqueur;
        Color couleur = Color.white;
        if (elimination)
        {
            dureeMarqueurActuel = dureeMarqueur * 2f;
            couleur = new Color(1f, 0.2f, 0.25f);
        }
        tempsFinMarqueur = Time.unscaledTime + dureeMarqueurActuel;
        foreach (Image image in imagesDuMarqueur)
        {
            image.color = couleur;
        }
        marqueurTouche.gameObject.SetActive(true);
    }
}
