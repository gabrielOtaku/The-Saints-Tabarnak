using UnityEngine;
using UnityEngine.SceneManagement;

// Les quatre états possibles du jeu
public enum EtatJeu { Menu, Jeu, Pause, Fin }

// Chef d'orchestre du jeu : états, pause, victoire, défaite, retour au menu
public class GestionnaireJeu : MonoBehaviour
{
    public static GestionnaireJeu instance;

    public EtatJeu etatActuel;
    public bool partieCommencee;
    public bool interfaceOuverte;

    [Header("Références (trouvées toutes seules si elles sont vides)")]
    [SerializeField] private MenuPrincipal menuPrincipal;
    [SerializeField] private EcranFin ecranFin;
    [SerializeField] private GestionnaireMusique gestionnaireMusique;

    [Header("Messages de fin")]
    [SerializeField] private string messageVictoire = "Les clochers sont purifiés et le Grand Cône est vaincu. Tabarnak, t'es un vrai saint !";
    [SerializeField] private string messageDefaite = "T'es mort. Même les cônes orange ont pitié de toi...";

    [Header("Tests")]
    [SerializeField] private bool demarrerSansMenuPourTester = false;

    // Survit au rechargement de la scène : force le menu après une fin de partie
    private static bool retourVersMenuDemande = false;

    private void Awake()
    {
        instance = this;

        etatActuel = EtatJeu.Menu;
        partieCommencee = false;
        Time.timeScale = 0f;

        if (menuPrincipal == null)
        {
            menuPrincipal = FindFirstObjectByType<MenuPrincipal>(FindObjectsInactive.Include);
        }
        if (ecranFin == null)
        {
            ecranFin = FindFirstObjectByType<EcranFin>(FindObjectsInactive.Include);
        }
        if (gestionnaireMusique == null)
        {
            gestionnaireMusique = FindFirstObjectByType<GestionnaireMusique>(FindObjectsInactive.Include);
        }
    }

    private void Start()
    {
        if (demarrerSansMenuPourTester && !retourVersMenuDemande)
        {
            demarrerOuReprendre();
        }
        else
        {
            changerEtat(EtatJeu.Menu);
        }
        retourVersMenuDemande = false;
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
        {
            return;
        }

        if (etatActuel == EtatJeu.Jeu)
        {
            // Échap ferme d'abord les paramètres du téléphone, puis l'interface ouverte, sinon pause
            if (menuPrincipal != null && menuPrincipal.sousPanneauOuvert())
            {
                menuPrincipal.boutonRetour();
            }
            else if (interfaceOuverte)
            {
                fermerLesInterfaces();
            }
            else
            {
                mettreEnPause();
            }
        }
        else if (etatActuel == EtatJeu.Pause)
        {
            if (menuPrincipal != null && menuPrincipal.sousPanneauOuvert())
            {
                menuPrincipal.boutonRetour();
            }
            else
            {
                demarrerOuReprendre();
            }
        }
        else if (etatActuel == EtatJeu.Menu)
        {
            if (menuPrincipal != null && menuPrincipal.sousPanneauOuvert())
            {
                menuPrincipal.boutonRetour();
            }
        }
        else if (etatActuel == EtatJeu.Fin)
        {
            retourAuMenu();
        }
    }

    // Les scripts qui lisent le clavier ignorent l'entrée tant qu'une interface est ouverte
    public void ouvrirInterface()
    {
        interfaceOuverte = true;
        if (etatActuel == EtatJeu.Jeu)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public void fermerInterface()
    {
        interfaceOuverte = false;
        if (etatActuel == EtatJeu.Jeu)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void fermerLesInterfaces()
    {
        if (MagasinArmes.instance != null && MagasinArmes.instance.magasinOuvert)
        {
            MagasinArmes.instance.fermer();
        }
        if (TelephoneMenu.instance != null && TelephoneMenu.instance.telephoneOuvert)
        {
            TelephoneMenu.instance.fermer();
        }
        fermerInterface();
    }

    public void demarrerOuReprendre()
    {
        partieCommencee = true;
        changerEtat(EtatJeu.Jeu);
    }

    public void mettreEnPause()
    {
        if (etatActuel != EtatJeu.Jeu)
        {
            return;
        }
        changerEtat(EtatJeu.Pause);
    }

    public void defaite()
    {
        if (etatActuel == EtatJeu.Fin || etatActuel == EtatJeu.Menu)
        {
            return;
        }
        changerEtat(EtatJeu.Fin);
        if (ecranFin != null)
        {
            ecranFin.afficher(false, messageDefaite);
        }
        if (gestionnaireMusique != null)
        {
            gestionnaireMusique.jouerAmbiance(AmbianceMusicale.Defaite);
        }
    }

    public void victoire()
    {
        if (etatActuel == EtatJeu.Fin || etatActuel == EtatJeu.Menu)
        {
            return;
        }
        changerEtat(EtatJeu.Fin);
        if (ecranFin != null)
        {
            ecranFin.afficher(true, messageVictoire);
        }
        if (gestionnaireMusique != null)
        {
            gestionnaireMusique.jouerAmbiance(AmbianceMusicale.Victoire);
        }
    }

    // On recharge la scène : tout revient comme au début
    public void retourAuMenu()
    {
        retourVersMenuDemande = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void quitterLeJeu()
    {
#if UNITY_EDITOR
        // Application.Quit ne fait rien dans l'éditeur
        UnityEditor.EditorApplication.isPlaying = false;
#endif
        Application.Quit();
    }

    // Change l'état et règle le temps, le curseur et les écrans
    private void changerEtat(EtatJeu nouvelEtat)
    {
        etatActuel = nouvelEtat;
        interfaceOuverte = false;
        if (nouvelEtat != EtatJeu.Jeu && TelephoneMenu.instance != null)
        {
            TelephoneMenu.instance.fermer();
        }

        if (nouvelEtat == EtatJeu.Jeu)
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (menuPrincipal != null)
            {
                menuPrincipal.cacherMenu();
            }
            if (ecranFin != null)
            {
                ecranFin.cacher();
            }
            if (gestionnaireMusique != null)
            {
                gestionnaireMusique.musiqueDeJeu();
            }
        }
        else
        {
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (nouvelEtat == EtatJeu.Menu)
        {
            if (menuPrincipal != null)
            {
                menuPrincipal.afficherMenu(partieCommencee);
            }
            if (ecranFin != null)
            {
                ecranFin.cacher();
            }
            if (gestionnaireMusique != null)
            {
                gestionnaireMusique.jouerAmbiance(AmbianceMusicale.Menu);
            }
        }
        else if (nouvelEtat == EtatJeu.Pause)
        {
            if (menuPrincipal != null)
            {
                menuPrincipal.afficherMenu(true);
            }
        }
        else if (nouvelEtat == EtatJeu.Fin)
        {
            if (menuPrincipal != null)
            {
                menuPrincipal.cacherMenu();
            }
        }
    }
}
