using UnityEngine;
using UnityEngine.AI;

// Gère la vie d'un personnage (joueur ou ennemi).
public class Sante : MonoBehaviour
{
    [Header("Vie")]
    [SerializeField] private float pointsDeVieMaximum = 100f; //Points de vie personnage

    [Header("Joueur")]
    [Tooltip("Après un coup reçu, le joueur est invulnérable ce temps (en secondes)")]
    [SerializeField] [Range(0f, 1f)] private float dureeInvulnerabiliteJoueur = 0.3f;

    public float pointsDeVieActuels;
    public bool estMort;

    private Animator animateur;
    private float tempsFinInvulnerabilite;

    private void Awake()
    {
        pointsDeVieActuels = pointsDeVieMaximum;
        estMort = false;
        rafraichirAnimateur();
    }

    // Appelée quand on change de modèle (homme ou femme)
    public void rafraichirAnimateur()
    {
        animateur = GetComponentInChildren<Animator>();
    }

    public void definirVieMaximum(float nouvelleVieMaximum)
    {
        pointsDeVieMaximum = nouvelleVieMaximum;
        pointsDeVieActuels = nouvelleVieMaximum;
    }

    public void recevoirDegats(float quantiteDegats)
    {
        if (estMort)
        {
            return;
        }

        bool estJoueur = gameObject.CompareTag("Player");
        if (estJoueur && Time.time < tempsFinInvulnerabilite)
        {
            return;
        }

        pointsDeVieActuels = pointsDeVieActuels - quantiteDegats;
        if (pointsDeVieActuels < 0f)
        {
            pointsDeVieActuels = 0f;
        }

        if (estJoueur)
        {
            tempsFinInvulnerabilite = Time.time + dureeInvulnerabiliteJoueur;
            if (SonsDeCombat.instance != null)
            {
                SonsDeCombat.instance.jouerJoueurTouche();
            }
        }

        if (pointsDeVieActuels > 0f)
        {
            if (animateur != null)
            {
                if (animateurAParametre("Touche")) { animateur.SetTrigger("Touche"); }
            }
        }
        else
        {
            mourir();
        }
    }

    public void soigner(float quantiteSoin)
    {
        if (estMort)
        {
            return;
        }

        pointsDeVieActuels = pointsDeVieActuels + quantiteSoin;
        if (pointsDeVieActuels > pointsDeVieMaximum)
        {
            pointsDeVieActuels = pointsDeVieMaximum;
        }
    }

    public void augmenterVieMaximum(float quantite)
    {
        pointsDeVieMaximum = pointsDeVieMaximum + quantite;
        soigner(pointsDeVieMaximum);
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
            if (animateurAParametre("TypeMort")) { animateur.SetInteger("TypeMort", Random.Range(0, 3)); }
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
        DeplacementJoueur deplacementJoueur = GetComponent<DeplacementJoueur>();
        if (deplacementJoueur != null)
        {
            deplacementJoueur.peutBouger = false;
        }

        Invoke("declencherDefaite", 3.5f);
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
        IntelligenceEnnemi intelligenceEnnemi = GetComponent<IntelligenceEnnemi>();
        if (intelligenceEnnemi != null && Portefeuille.instance != null)
        {
            Portefeuille.instance.ajouterArgent(intelligenceEnnemi.recompense);
        }

        if (GestionnaireMissions.instance != null)
        {
            GestionnaireMissions.instance.ennemiElimine(gameObject);
        }

        if (intelligenceEnnemi != null)
        {
            intelligenceEnnemi.direRepliqueDeMort();
            intelligenceEnnemi.enabled = false;
        }

        NavMeshAgent agentNavigation = GetComponent<NavMeshAgent>();
        if (agentNavigation != null)
        {
            if (agentNavigation.isOnNavMesh)
            {
                agentNavigation.isStopped = true;
            }
            agentNavigation.enabled = false;
        }

        Collider[] collisionneurs = GetComponentsInChildren<Collider>();
        foreach (Collider collisionneur in collisionneurs)
        {
            collisionneur.enabled = false;
        }

        Destroy(gameObject, 5f);
    }

    private bool animateurAParametre(string nomParametre)
    {
        foreach (AnimatorControllerParameter parametre in animateur.parameters)
        {
            if (parametre.name == nomParametre)
            {
                return true;
            }
        }
        return false;
    }
}
