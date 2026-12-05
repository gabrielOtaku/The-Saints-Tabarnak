using UnityEngine;
using UnityEngine.AI;

// Gère la vie d'un personnage (joueur ou ennemi).
public class Sante : MonoBehaviour
{
    [Header("Vie")]
    [SerializeField] private float pointsDeVieMaximum = 100f;

    // Vie actuelle (les autres scripts peuvent la lire, ex : le HUD)
    public float pointsDeVieActuels;
    public bool estMort;

    private Animator animateur;

    private void Awake()
    {
        // On remplit la vie dans Awake pour que les autres scripts la trouvent déjà pleine dans Start
        pointsDeVieActuels = pointsDeVieMaximum;
        estMort = false;
        animateur = GetComponentInChildren<Animator>();
    }

    // Permet à IntelligenceEnnemi de changer la vie selon le type d'ennemi (optionnel)
    public void definirVieMaximum(float nouvelleVieMaximum)
    {
        pointsDeVieMaximum = nouvelleVieMaximum;
        pointsDeVieActuels = nouvelleVieMaximum;
    }

    public void recevoirDegats(float quantiteDegats)
    {
        // Un personnage déjà mort ne peut plus être blessé
        if (estMort)
        {
            return;
        }

        pointsDeVieActuels = pointsDeVieActuels - quantiteDegats;
        if (pointsDeVieActuels < 0f)
        {
            pointsDeVieActuels = 0f;
        }

        // Si le personnage survit, on joue l'animation de coup reçu
        if (pointsDeVieActuels > 0f)
        {
            if (animateur != null)
            {
                animateur.SetTrigger("Touche");
            }
        }
        else
        {
            mourir();
        }
    }

    public void soigner(float quantiteSoin)
    {
        // On ne soigne pas un mort
        if (estMort)
        {
            return;
        }

        pointsDeVieActuels = pointsDeVieActuels + quantiteSoin;
        // On empêche de dépasser la vie maximum
        if (pointsDeVieActuels > pointsDeVieMaximum)
        {
            pointsDeVieActuels = pointsDeVieMaximum;
        }
    }

    // Retourne un nombre entre 0 et 1 pour remplir la barre de vie
    public float pourcentageDeVie()
    {
        if (pointsDeVieMaximum <= 0f)
        {
            return 0f;
        }
        return pointsDeVieActuels / pointsDeVieMaximum;
    }

    private void mourir()
    {
        estMort = true;

        if (animateur != null)
        {
            animateur.SetBool("Mort", true);
        }

        if (gameObject.CompareTag("Player"))
        {
            mourirJoueur();
        }
        else
        {
            mourirEnnemi();
        }
    }

    private void mourirJoueur()
    {
        // Le joueur ne doit plus bouger pendant l'animation de mort
        DeplacementJoueur deplacementJoueur = GetComponent<DeplacementJoueur>();
        if (deplacementJoueur != null)
        {
            deplacementJoueur.peutBouger = false;
        }

        // On attend 2 secondes pour laisser voir l'animation avant l'écran de défaite
        Invoke("declencherDefaite", 2f);
    }

    private void declencherDefaite()
    {
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.defaite();
        }
    }

    private void mourirEnnemi()
    {
        // On prévient le gestionnaire de missions pour compter l'ennemi vaincu
        if (GestionnaireMissions.instance != null)
        {
            GestionnaireMissions.instance.ennemiElimine(gameObject);
        }

        // On arrête l'intelligence de l'ennemi
        IntelligenceEnnemi intelligenceEnnemi = GetComponent<IntelligenceEnnemi>();
        if (intelligenceEnnemi != null)
        {
            intelligenceEnnemi.enabled = false;
        }

        // On arrête le déplacement automatique
        NavMeshAgent agentNavigation = GetComponent<NavMeshAgent>();
        if (agentNavigation != null)
        {
            if (agentNavigation.isOnNavMesh)
            {
                agentNavigation.isStopped = true;
            }
            agentNavigation.enabled = false;
        }

        // On désactive les colliders pour que les balles passent à travers le cadavre
        Collider[] collisionneurs = GetComponentsInChildren<Collider>();
        foreach (Collider collisionneur in collisionneurs)
        {
            collisionneur.enabled = false;
        }

        // Le corps disparaît après 5 secondes
        Destroy(gameObject, 5f);
    }
}
