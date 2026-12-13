using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

// Menu principal (aussi utilisé pour la pause) : Démarrer, Paramètres, À propos, Quitter, choix du personnage
public class MenuPrincipal : MonoBehaviour
{
    [Header("Panneaux")]
    public GameObject panneauMenu;
    public GameObject panneauParametres;
    public GameObject panneauAPropos;
    public GameObject panneauPersonnage;

    [Header("Textes")]
    public TMP_Text texteBoutonDemarrer;
    [SerializeField] private TMP_Text texteAPropos;
    [SerializeField] private TMP_Text texteAProposControles;
    [SerializeField] private TMP_Text texteInfobulle;

    [Header("Boutons (cherchés par leur nom si vides)")]
    [SerializeField] private Button boutonPourDemarrer;
    [SerializeField] private Button boutonPourParametres;
    [SerializeField] private Button boutonPourAPropos;
    [SerializeField] private Button boutonPourQuitter;
    [SerializeField] private Button boutonPourRetourParametres;
    [SerializeField] private Button boutonPourRetourAPropos;
    [SerializeField] private Button boutonPourRetourPersonnage;
    [SerializeField] private Button boutonPourHomme;
    [SerializeField] private Button boutonPourFemme;

    [Header("À propos")]
    [SerializeField] private string nomDuDeveloppeur = "Gabriel Hervé (Bibi)";

    private GameObject derniereSelection;
    private bool partieEnCours;

    private void Awake()
    {
        if (boutonPourDemarrer == null) { boutonPourDemarrer = trouverBouton("BoutonDemarrer"); }
        if (boutonPourParametres == null) { boutonPourParametres = trouverBouton("BoutonParametres"); }
        if (boutonPourAPropos == null) { boutonPourAPropos = trouverBouton("BoutonAPropos"); }
        if (boutonPourQuitter == null) { boutonPourQuitter = trouverBouton("BoutonQuitter"); }
        if (boutonPourRetourParametres == null) { boutonPourRetourParametres = trouverBouton("BoutonRetourParametres"); }
        if (boutonPourRetourAPropos == null) { boutonPourRetourAPropos = trouverBouton("BoutonRetourAPropos"); }
        if (boutonPourRetourPersonnage == null) { boutonPourRetourPersonnage = trouverBouton("BoutonRetourPersonnage"); }
        if (boutonPourHomme == null) { boutonPourHomme = trouverBouton("BoutonHomme"); }
        if (boutonPourFemme == null) { boutonPourFemme = trouverBouton("BoutonFemme"); }

        if (boutonPourDemarrer != null) { boutonPourDemarrer.onClick.AddListener(boutonDemarrer); }
        if (boutonPourParametres != null) { boutonPourParametres.onClick.AddListener(boutonParametres); }
        if (boutonPourAPropos != null) { boutonPourAPropos.onClick.AddListener(boutonAPropos); }
        if (boutonPourQuitter != null) { boutonPourQuitter.onClick.AddListener(boutonQuitter); }
        if (boutonPourRetourParametres != null) { boutonPourRetourParametres.onClick.AddListener(boutonRetour); }
        if (boutonPourRetourAPropos != null) { boutonPourRetourAPropos.onClick.AddListener(boutonRetour); }
        if (boutonPourRetourPersonnage != null) { boutonPourRetourPersonnage.onClick.AddListener(boutonRetour); }
        if (boutonPourHomme != null) { boutonPourHomme.onClick.AddListener(boutonHomme); }
        if (boutonPourFemme != null) { boutonPourFemme.onClick.AddListener(boutonFemme); }

        if (texteBoutonDemarrer == null && boutonPourDemarrer != null)
        {
            texteBoutonDemarrer = boutonPourDemarrer.GetComponentInChildren<TMP_Text>(true);
        }

        if (texteAPropos == null) { texteAPropos = trouverTexte("TexteAPropos"); }
        if (texteAProposControles == null) { texteAProposControles = trouverTexte("TexteAProposControles"); }
        if (texteInfobulle == null) { texteInfobulle = trouverTexte("TexteInfobulle"); }

        remplirTexteAPropos();
    }

    private void Update()
    {
        if (EventSystem.current == null)
        {
            return;
        }

        GameObject selection = EventSystem.current.currentSelectedGameObject;
        if ((selection == null || !selection.activeInHierarchy) && toucheDeNavigationAppuyee())
        {
            selectionnerParDefaut();
            selection = EventSystem.current.currentSelectedGameObject;
        }

        if (selection != derniereSelection)
        {
            derniereSelection = selection;
            mettreAJourInfobulle(selection);
        }
    }

    // Affiche le menu principal (« Démarrer » au début, « Reprendre » après)
    public void afficherMenu(bool partieCommencee)
    {
        partieEnCours = partieCommencee;
        activerPanneau(panneauMenu, true);
        activerPanneau(panneauParametres, false);
        activerPanneau(panneauAPropos, false);
        activerPanneau(panneauPersonnage, false);

        if (texteBoutonDemarrer != null)
        {
            texteBoutonDemarrer.text = partieCommencee ? "Reprendre" : "Démarrer";
        }

        selectionner(boutonPourDemarrer);
    }

    public void cacherMenu()
    {
        activerPanneau(panneauMenu, false);
        activerPanneau(panneauParametres, false);
        activerPanneau(panneauAPropos, false);
        activerPanneau(panneauPersonnage, false);
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    // Vrai si un panneau secondaire (paramètres, à propos, personnage) est ouvert
    public bool sousPanneauOuvert()
    {
        return panneauActif(panneauParametres) || panneauActif(panneauAPropos) || panneauActif(panneauPersonnage);
    }

    // Au premier Démarrer, on choisit d'abord le personnage ; pour Reprendre, on repart directement
    public void boutonDemarrer()
    {
        if (GestionnaireJeu.instance == null)
        {
            return;
        }

        bool premierDemarrage = !GestionnaireJeu.instance.partieCommencee;
        if (premierDemarrage && panneauPersonnage != null && trouverSelectionPersonnage() != null)
        {
            activerPanneau(panneauMenu, false);
            activerPanneau(panneauPersonnage, true);
            selectionner(boutonPourHomme);
            return;
        }
        GestionnaireJeu.instance.demarrerOuReprendre();
    }

    public void boutonHomme()
    {
        choisirPersonnage(false);
    }

    public void boutonFemme()
    {
        choisirPersonnage(true);
    }

    public void boutonParametres()
    {
        activerPanneau(panneauMenu, false);
        activerPanneau(panneauAPropos, false);
        activerPanneau(panneauParametres, true);
        selectionnerParDefaut();
    }

    // Appelée par le téléphone : les paramètres s'affichent par-dessus le jeu
    public void ouvrirParametresDepuisTelephone()
    {
        activerPanneau(panneauParametres, true);
        selectionnerParDefaut();
    }

    public void boutonAPropos()
    {
        activerPanneau(panneauMenu, false);
        activerPanneau(panneauParametres, false);
        activerPanneau(panneauAPropos, true);
        selectionner(boutonPourRetourAPropos);
    }

    // Sert à tous les boutons « Retour »
    public void boutonRetour()
    {
        activerPanneau(panneauParametres, false);
        activerPanneau(panneauAPropos, false);
        activerPanneau(panneauPersonnage, false);

        bool ouvertDepuisLeJeu = GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel == EtatJeu.Jeu;
        if (ouvertDepuisLeJeu)
        {
            if (TelephoneMenu.instance != null)
            {
                TelephoneMenu.instance.parametresFermes();
            }
            return;
        }

        activerPanneau(panneauMenu, true);
        selectionner(boutonPourDemarrer);
    }

    public void boutonQuitter()
    {
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.quitterLeJeu();
        }
    }

    private void choisirPersonnage(bool femme)
    {
        SelectionPersonnage selection = trouverSelectionPersonnage();
        if (selection != null)
        {
            selection.choisir(femme);
        }
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.demarrerOuReprendre();
        }
        if (selection != null)
        {
            selection.annoncerCreation();
        }
    }

    private SelectionPersonnage trouverSelectionPersonnage()
    {
        GameObject joueur = GameObject.FindGameObjectWithTag("Player");
        if (joueur != null)
        {
            SelectionPersonnage selection = joueur.GetComponent<SelectionPersonnage>();
            if (selection != null)
            {
                return selection;
            }
        }
        return FindFirstObjectByType<SelectionPersonnage>();
    }

    private void activerPanneau(GameObject panneau, bool actif)
    {
        if (panneau != null)
        {
            panneau.SetActive(actif);
        }
    }

    private bool panneauActif(GameObject panneau)
    {
        return panneau != null && panneau.activeSelf;
    }

    private void selectionner(Button bouton)
    {
        if (bouton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(bouton.gameObject);
        }
    }

    // Choisit le premier élément du panneau actuellement visible
    private void selectionnerParDefaut()
    {
        if (panneauActif(panneauPersonnage)) { selectionner(boutonPourHomme); return; }
        if (panneauActif(panneauAPropos)) { selectionner(boutonPourRetourAPropos); return; }
        if (panneauActif(panneauParametres))
        {
            Selectable premier = panneauParametres.GetComponentInChildren<Selectable>(false);
            if (premier != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(premier.gameObject);
            }
            return;
        }
        if (panneauActif(panneauMenu)) { selectionner(boutonPourDemarrer); }
    }

    private bool toucheDeNavigationAppuyee()
    {
        return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow)
            || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow)
            || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.S);
    }

    // La description du bouton sélectionné s'affiche en bas de l'écran
    private void mettreAJourInfobulle(GameObject selection)
    {
        if (texteInfobulle == null)
        {
            return;
        }

        string description = "";
        if (selection != null)
        {
            if (selection.name == "BoutonDemarrer")
            {
                description = partieEnCours ? "Retourne dans la partie en cours." : "Lance une nouvelle partie dans le Montréal gelé de 2037.";
            }
            else if (selection.name == "BoutonParametres") { description = "Inversion de l'axe Y et volumes sonores."; }
            else if (selection.name == "BoutonAPropos") { description = "Le développeur, les contrôles et les règles du jeu."; }
            else if (selection.name == "BoutonQuitter") { description = "Ferme le jeu. Les cônes vont t'attendre."; }
            else if (selection.name == "BoutonHomme") { description = "Joue le président."; }
            else if (selection.name == "BoutonFemme") { description = "Joue la présidente."; }
        }
        texteInfobulle.text = description;
    }

    private Button trouverBouton(string nomDuBouton)
    {
        Button[] tousLesBoutons = GetComponentsInChildren<Button>(true);
        foreach (Button boutonTrouve in tousLesBoutons)
        {
            if (boutonTrouve.name == nomDuBouton)
            {
                return boutonTrouve;
            }
        }
        return null;
    }

    private TMP_Text trouverTexte(string nomDuTexte)
    {
        TMP_Text[] tousLesTextes = GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text texteTrouve in tousLesTextes)
        {
            if (texteTrouve.name == nomDuTexte)
            {
                return texteTrouve;
            }
        }
        return null;
    }

    // Nom du développeur et règles à gauche, contrôles à droite
    private void remplirTexteAPropos()
    {
        if (texteAPropos != null)
        {
            string texte = "<b>THE SAINTS OF TABARNAK</b>\n";
            texte += "Développeur : " + nomDuDeveloppeur + "\n\n";
            texte += "<b>RÈGLES</b>\n";
            texte += "Purifie les clochers en vainquant les ennemis.\n";
            texte += "Gagne de l'argent et achète des armes chez Ti-Guy.\n";
            texte += "Bats le Grand Cône.\n";
            texte += "Ne meurs pas !";
            texteAPropos.text = texte;
        }

        if (texteAProposControles != null)
        {
            string controles = "<b>CONTRÔLES</b>\n";
            controles += "ZQSD / WASD : bouger\n";
            controles += "Shift : courir (super-course : courir sur les murs)\n";
            controles += "Espace : sauter (maintenir pour charger le super-saut, contre un mur : saut mural)\n";
            controles += "Souris : caméra\n";
            controles += "Clic gauche : frapper / tirer\n";
            controles += "Q (maintenir) : roue des armes\n";
            controles += "1 à 8 ou molette : choisir une arme\n";
            controles += "M + molette : zoom de la carte\n";
            controles += "R : recharger\n";
            controles += "F : coup de pied\n";
            controles += "E : interagir / purifier\n";
            controles += "Tab : téléphone\n";
            controles += "Échap : pause";
            texteAProposControles.text = controles;
        }
    }
}
