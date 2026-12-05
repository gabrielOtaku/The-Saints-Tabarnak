using UnityEngine;
using UnityEngine.SceneManagement;

// Les quatre états possibles du jeu
public enum EtatJeu { Menu, Jeu, Pause, Fin }

// Chef d'orchestre du jeu : états, pause, victoire, défaite, retour au menu
public class GestionnaireJeu : MonoBehaviour
{
    // Accès simple depuis les autres scripts
    public static GestionnaireJeu instance;

    public EtatJeu etatActuel;
    public bool partieCommencee;

    [Header("Références (trouvées toutes seules si elles sont vides)")]
    [SerializeField] private MenuPrincipal menuPrincipal;
    [SerializeField] private EcranFin ecranFin;
    [SerializeField] private GestionnaireMusique gestionnaireMusique;

    [Header("Messages de fin")]
    [SerializeField] private string messageVictoire = "Les clochers sont purifiés et le Grand Cône est vaincu. Tabarnak, t'es un vrai saint !";
    [SerializeField] private string messageDefaite = "T'es mort. Même les cônes orange ont pitié de toi...";

    [Header("Tests")]
    [SerializeField] private bool demarrerSansMenuPourTester = false;

    // Variable static : elle survit au rechargement de la scène.
    // Elle sert à forcer le menu après une fin de partie, même si le mode test est coché.
    private static bool retourVersMenuDemande = false;

    private void Awake()
    {
        instance = this;

        // On commence toujours à l'arrêt (le jeu n'a pas encore commencé)
        etatActuel = EtatJeu.Menu;
        partieCommencee = false;
        Time.timeScale = 0f;

        // On cherche les autres scripts si on ne les a pas glissés dans l'Inspector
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
        // Mode test : on saute le menu, sauf si on revient d'une fin de partie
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
        // La touche Échap fait des choses différentes selon l'état
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (etatActuel == EtatJeu.Jeu)
            {
                mettreEnPause();
            }
            else if (etatActuel == EtatJeu.Pause)
            {
                demarrerOuReprendre();
            }
            else if (etatActuel == EtatJeu.Fin)
            {
                retourAuMenu();
            }
        }
    }

    // Bouton « Démarrer » ou « Reprendre »
    public void demarrerOuReprendre()
    {
        partieCommencee = true;
        changerEtat(EtatJeu.Jeu);
    }

    public void mettreEnPause()
    {
        // On ne peut pas mettre en pause si on n'est pas en train de jouer
        if (etatActuel != EtatJeu.Jeu)
        {
            return;
        }
        changerEtat(EtatJeu.Pause);
    }

    public void defaite()
    {
        // On évite d'afficher deux fois la fin, et on ignore le menu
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

    // On recharge la scène : tout revient comme au début et on retombe sur le menu
    public void retourAuMenu()
    {
        retourVersMenuDemande = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void quitterLeJeu()
    {
#if UNITY_EDITOR
        // Dans l'éditeur Unity, Application.Quit ne fait rien : on arrête le mode Play
        UnityEditor.EditorApplication.isPlaying = false;
#endif
        Application.Quit();
    }

    // Change l'état et règle le temps, le curseur et les écrans en même temps
    private void changerEtat(EtatJeu nouvelEtat)
    {
        etatActuel = nouvelEtat;

        if (nouvelEtat == EtatJeu.Jeu)
        {
            // En jeu : le temps passe et le curseur est caché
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
            // Menu, pause ou fin : le temps est arrêté et on veut la souris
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
            // La pause ouvre le menu principal avec le bouton « Reprendre »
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
