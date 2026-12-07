using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

// Téléphone façon Saints Row : Tab l'ouvre ou le ferme, il glisse depuis le bas à droite. Le temps continue.
public class TelephoneMenu : MonoBehaviour
{
    public static TelephoneMenu instance;

    public bool telephoneOuvert;

    [Header("Éléments d'interface")]
    [SerializeField] private RectTransform panneauTelephone;
    [SerializeField] private TMP_Text texteTitreApplication;
    [SerializeField] private TMP_Text texteContenu;

    [Header("Applications")]
    [SerializeField] private Button boutonCarte;
    [SerializeField] private Button boutonMissions;
    [SerializeField] private Button boutonArmes;
    [SerializeField] private Button boutonBugs;
    [SerializeField] private Button boutonParametres;
    [SerializeField] private Button boutonFermer;

    [Header("Glissement")]
    [SerializeField] private float distanceCachee = 1000f;
    [SerializeField] private float vitesseGlissement = 3200f;

    private GameObject carteTelephone;
    private bool carteCherchee;
    private MenuPrincipal menuPrincipal;
    private float positionVerticale;

    private void Awake()
    {
        instance = this;
        positionVerticale = -distanceCachee;

        if (boutonCarte != null) { boutonCarte.onClick.AddListener(applicationCarte); }
        if (boutonMissions != null) { boutonMissions.onClick.AddListener(applicationMissions); }
        if (boutonArmes != null) { boutonArmes.onClick.AddListener(applicationArmes); }
        if (boutonBugs != null) { boutonBugs.onClick.AddListener(applicationBugs); }
        if (boutonParametres != null) { boutonParametres.onClick.AddListener(applicationParametres); }
        if (boutonFermer != null) { boutonFermer.onClick.AddListener(fermer); }

        placerTelephone();
        if (panneauTelephone != null)
        {
            panneauTelephone.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        glisser();

        if (GestionnaireJeu.instance == null || GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu)
        {
            return;
        }
        GameObject joueur = GameObject.FindGameObjectWithTag("Player");
        Sante santeJoueur = null;
        if (joueur != null) { santeJoueur = joueur.GetComponent<Sante>(); }
        if (santeJoueur != null && santeJoueur.estMort)
        {
            if (telephoneOuvert) { fermer(); }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Tab) && !parametresOuverts())
        {
            if (telephoneOuvert)
            {
                fermer();
            }
            else if (!GestionnaireJeu.instance.interfaceOuverte)
            {
                ouvrir();
            }
        }
    }

    public void ouvrir()
    {
        if (panneauTelephone == null || telephoneOuvert)
        {
            return;
        }

        telephoneOuvert = true;
        panneauTelephone.gameObject.SetActive(true);
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.ouvrirInterface();
        }

        afficherTexte("TÉLÉPHONE", "Choisis une application.");
        selectionner(boutonCarte);
    }

    public void fermer()
    {
        if (!telephoneOuvert)
        {
            return;
        }

        telephoneOuvert = false;
        masquerCarte();
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.fermerInterface();
        }
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    // Appelée par le menu quand le panneau des paramètres se ferme
    public void parametresFermes()
    {
        selectionner(boutonParametres);
    }

    private void glisser()
    {
        if (panneauTelephone == null || !panneauTelephone.gameObject.activeSelf)
        {
            return;
        }

        float cible = telephoneOuvert ? 0f : -distanceCachee;
        positionVerticale = Mathf.MoveTowards(positionVerticale, cible, vitesseGlissement * Time.unscaledDeltaTime);
        placerTelephone();

        if (!telephoneOuvert && Mathf.Approximately(positionVerticale, -distanceCachee))
        {
            panneauTelephone.gameObject.SetActive(false);
        }
    }

    private void placerTelephone()
    {
        if (panneauTelephone != null)
        {
            panneauTelephone.anchoredPosition = new Vector2(0f, positionVerticale);
        }
    }

    private void applicationCarte()
    {
        masquerCarte();
        trouverCarte();
        if (carteTelephone != null)
        {
            carteTelephone.SetActive(true);
            afficherTexte("CARTE", "La carte de Montréal est ouverte.");
        }
        else
        {
            afficherTexte("CARTE", "La carte n'est pas disponible.");
        }
    }

    private void applicationMissions()
    {
        masquerCarte();
        string texte = "";
        if (GestionnaireMissions.instance != null && GestionnaireMissions.instance.missions != null)
        {
            DonneesMission[] missions = GestionnaireMissions.instance.missions;
            for (int index = 0; index < missions.Length; index++)
            {
                string etat = "<color=#FF7A1A>À FAIRE</color>";
                if (missions[index].estTerminee)
                {
                    etat = "<color=#7FD4FF>TERMINÉE</color>";
                }
                else if (GestionnaireMissions.instance.missionActuelle == index + 1)
                {
                    etat = "<color=#FFFFFF>EN COURS</color>";
                }
                texte += missions[index].nom + "\n   " + etat + "\n";
            }
        }
        else
        {
            texte = "Aucune mission.";
        }
        afficherTexte("MISSIONS", texte);
    }

    private void applicationArmes()
    {
        masquerCarte();
        string texte = "";
        if (SystemeArmes.instance != null)
        {
            for (int index = 1; index <= 8; index++)
            {
                TypeArme type = (TypeArme)index;
                if (!SystemeArmes.instance.possedeArme(type))
                {
                    continue;
                }
                texte += index + " - " + SystemeArmes.instance.nomArme(type);
                if (SystemeArmes.instance.armeEquipee == type)
                {
                    texte += "  <color=#FF7A1A>(équipée)</color>";
                }
                texte += "\n";
            }
        }
        if (texte == "")
        {
            texte = "Aucune arme.";
        }
        afficherTexte("ARMES", texte);
    }

    private void applicationBugs()
    {
        masquerCarte();
        string texte = "Bugs trouvés : " + ZoneBugDecor.nombreBugsTrouves + " / " + ZoneBugDecor.nombreBugsTotal;
        texte += "\n\nLe jeu est plein de bugs cachés. Cherche bien.";
        afficherTexte("BUGS", texte);
    }

    private void applicationParametres()
    {
        masquerCarte();
        if (menuPrincipal == null)
        {
            menuPrincipal = FindFirstObjectByType<MenuPrincipal>(FindObjectsInactive.Include);
        }
        if (menuPrincipal != null)
        {
            menuPrincipal.ouvrirParametresDepuisTelephone();
        }
        afficherTexte("PARAMÈTRES", "");
    }

    private void afficherTexte(string titre, string contenu)
    {
        if (texteTitreApplication != null)
        {
            texteTitreApplication.text = titre;
        }
        if (texteContenu != null)
        {
            texteContenu.text = contenu;
        }
    }

    private void masquerCarte()
    {
        if (carteTelephone != null)
        {
            carteTelephone.SetActive(false);
        }
    }

    // L'objet « CarteTelephone » est construit par ConstructeurCarte : on le cherche par son nom
    private void trouverCarte()
    {
        if (carteCherchee && carteTelephone != null)
        {
            return;
        }
        carteCherchee = true;

        Canvas canvas = GetComponentInParent<Canvas>();
        Transform racine = canvas != null ? canvas.transform : transform.root;
        Transform[] tousLesObjets = racine.GetComponentsInChildren<Transform>(true);
        foreach (Transform objet in tousLesObjets)
        {
            if (objet.name == "CarteTelephone")
            {
                carteTelephone = objet.gameObject;
                return;
            }
        }
    }

    private bool parametresOuverts()
    {
        if (menuPrincipal == null)
        {
            menuPrincipal = FindFirstObjectByType<MenuPrincipal>(FindObjectsInactive.Include);
        }
        return menuPrincipal != null && menuPrincipal.sousPanneauOuvert();
    }

    private void selectionner(Button bouton)
    {
        if (bouton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(bouton.gameObject);
        }
    }
}
