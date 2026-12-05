using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Combat du joueur : poing, pied et pistolet. À mettre sur JoueurPrincipal.
public class CombatJoueur : MonoBehaviour
{
    [Header("Combat au corps à corps")]
    [SerializeField] private float degatsPoing = 15f;
    [SerializeField] private float degatsPied = 25f;
    [Tooltip("Distance devant le joueur où les coups touchent")]
    [SerializeField] [Range(0.5f, 3f)] private float distanceCoup = 1.2f;
    [SerializeField] [Range(0.5f, 3f)] private float rayonCoup = 1.2f;
    [Tooltip("Temps d'attente entre deux coups de poing")]
    [SerializeField] [Range(0.1f, 2f)] private float delaiEntreCoupsDePoing = 0.4f;
    [Tooltip("Temps d'attente après un coup de pied")]
    [SerializeField] [Range(0.1f, 2f)] private float delaiApresCoupDePied = 0.7f;
    [Tooltip("Temps avant que le coup touche, pour suivre l'animation")]
    [SerializeField] [Range(0f, 0.5f)] private float delaiAvantImpact = 0.2f;

    [Header("Pistolet")]
    public GameObject modelePistolet;
    [SerializeField] private float degatsBalle = 20f;
    public int munitionsMaximum = 12;
    public int munitionsActuelles = 12;
    [SerializeField] [Range(0.05f, 1f)] private float delaiEntreTirs = 0.25f;
    [SerializeField] [Range(0.5f, 3f)] private float dureeRecharge = 1.5f;
    [SerializeField] [Range(10f, 200f)] private float porteeTir = 60f;

    [Header("Effets (optionnels)")]
    public ParticleSystem effetDeTir;
    public AudioSource sonDuTir;

    private Animator animateur;
    private Sante santeJoueur;
    private bool armeEquipee = false;
    private bool enRecharge = false;
    private float tempsProchainTir;
    private float tempsProchainCoup;
    private Coroutine coroutineRecharge;

    private void Start()
    {
        animateur = GetComponentInChildren<Animator>();
        santeJoueur = GetComponent<Sante>();

        // On commence les mains nues
        munitionsActuelles = munitionsMaximum;
        changerArme(false);
    }

    private void Update()
    {
        // On ignore le clavier et la souris quand on n'est pas en train de jouer (menu, pause, fin)
        if (GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu)
        {
            return;
        }
        // Pas de combat en pause ni quand le joueur est mort
        if (Time.timeScale == 0f)
        {
            return;
        }
        if (santeJoueur != null && santeJoueur.estMort)
        {
            return;
        }

        gererChoixArme();

        if (Input.GetKeyDown(KeyCode.F))
        {
            donnerCoupDePied();
        }

        if (armeEquipee)
        {
            gererPistolet();
        }
        else if (Input.GetButtonDown("Fire1"))
        {
            donnerCoupDePoing();
        }
    }

    // Touche 1 = mains nues, touche 2 = pistolet
    private void gererChoixArme()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) && armeEquipee)
        {
            changerArme(false);
        }
        if (Input.GetKeyDown(KeyCode.Alpha2) && !armeEquipee)
        {
            changerArme(true);
        }
    }

    private void changerArme(bool pistoletEquipe)
    {
        armeEquipee = pistoletEquipe;

        // Si on change d'arme pendant la recharge, la recharge est annulée
        if (enRecharge)
        {
            if (coroutineRecharge != null)
            {
                StopCoroutine(coroutineRecharge);
            }
            enRecharge = false;
        }

        if (modelePistolet != null)
        {
            modelePistolet.SetActive(pistoletEquipe);
        }
        if (animateur != null)
        {
            animateur.SetBool("Arme", pistoletEquipe);
        }
    }

    // ---------- Corps à corps ----------

    private void donnerCoupDePoing()
    {
        if (Time.time < tempsProchainCoup)
        {
            return;
        }
        tempsProchainCoup = Time.time + delaiEntreCoupsDePoing;

        orienterVersLaCamera();
        if (animateur != null)
        {
            animateur.SetTrigger("Frappe");
        }
        StartCoroutine(frapperApresDelai(degatsPoing));
    }

    private void donnerCoupDePied()
    {
        if (Time.time < tempsProchainCoup)
        {
            return;
        }
        tempsProchainCoup = Time.time + delaiApresCoupDePied;

        orienterVersLaCamera();
        if (animateur != null)
        {
            animateur.SetTrigger("Pied");
        }
        StartCoroutine(frapperApresDelai(degatsPied));
    }

    // On attend un peu pour que le coup touche au bon moment dans l'animation
    private IEnumerator frapperApresDelai(float degats)
    {
        yield return new WaitForSeconds(delaiAvantImpact);
        frapperDevantLeJoueur(degats);
    }

    private void frapperDevantLeJoueur(float degats)
    {
        // Zone de frappe : une sphère devant le joueur, à hauteur de poitrine
        Vector3 centreFrappe = transform.position + Vector3.up * 1f + transform.forward * distanceCoup;
        Collider[] collisionneursTouches = Physics.OverlapSphere(centreFrappe, rayonCoup);

        // Un ennemi a parfois plusieurs colliders : on garde une liste pour ne le frapper qu'une fois
        List<Sante> ennemisDejaTouches = new List<Sante>();

        foreach (Collider collisionneur in collisionneursTouches)
        {
            Sante santeTouchee = collisionneur.GetComponentInParent<Sante>();
            if (santeTouchee == null || santeTouchee.estMort)
            {
                continue;
            }
            if (!santeTouchee.gameObject.CompareTag("Ennemi"))
            {
                continue;
            }
            if (ennemisDejaTouches.Contains(santeTouchee))
            {
                continue;
            }

            ennemisDejaTouches.Add(santeTouchee);
            santeTouchee.recevoirDegats(degats);
        }
    }

    // ---------- Pistolet ----------

    private void gererPistolet()
    {
        // Touche R = recharger
        if (Input.GetKeyDown(KeyCode.R))
        {
            recharger();
        }

        // Clic gauche maintenu = tir en continu selon la cadence
        if (Input.GetButton("Fire1"))
        {
            tirer();
        }
    }

    private void tirer()
    {
        if (enRecharge || Time.time < tempsProchainTir)
        {
            return;
        }

        // Plus de balles : on recharge automatiquement
        if (munitionsActuelles <= 0)
        {
            recharger();
            return;
        }

        tempsProchainTir = Time.time + delaiEntreTirs;
        munitionsActuelles = munitionsActuelles - 1;

        orienterVersLaCamera();
        if (animateur != null)
        {
            animateur.SetTrigger("Tir");
        }
        if (effetDeTir != null)
        {
            effetDeTir.Play();
        }
        if (sonDuTir != null)
        {
            sonDuTir.Play();
        }

        lancerRayonDeTir();

        // Chargeur vide après ce tir : recharge automatique
        if (munitionsActuelles <= 0)
        {
            recharger();
        }
    }

    // Le rayon part du centre de l'écran (la mire) pour tirer là où la caméra regarde
    private void lancerRayonDeTir()
    {
        Camera cameraPrincipale = Camera.main;
        if (cameraPrincipale == null)
        {
            return;
        }

        Ray rayon = cameraPrincipale.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        // La caméra est derrière le joueur : on rallonge le rayon de cette distance
        float distanceCameraJoueur = Vector3.Distance(cameraPrincipale.transform.position, transform.position);
        float longueurRayon = porteeTir + distanceCameraJoueur;

        Debug.DrawRay(rayon.origin, rayon.direction * longueurRayon, Color.red, 1f);

        RaycastHit[] touches = Physics.RaycastAll(rayon, longueurRayon, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        // On cherche l'objet le plus proche qui n'est pas le joueur lui-même
        bool aTouche = false;
        RaycastHit plusProcheTouche = new RaycastHit();
        float distanceMinimale = float.MaxValue;

        foreach (RaycastHit touche in touches)
        {
            if (touche.collider.transform.IsChildOf(transform))
            {
                continue;
            }
            if (touche.distance < distanceMinimale)
            {
                distanceMinimale = touche.distance;
                plusProcheTouche = touche;
                aTouche = true;
            }
        }

        if (!aTouche)
        {
            return;
        }

        Sante santeTouchee = plusProcheTouche.collider.GetComponentInParent<Sante>();
        if (santeTouchee != null && santeTouchee.gameObject.CompareTag("Ennemi") && !santeTouchee.estMort)
        {
            santeTouchee.recevoirDegats(degatsBalle);
        }
    }

    private void recharger()
    {
        // Inutile de recharger si on recharge déjà ou si le chargeur est plein
        if (enRecharge || munitionsActuelles >= munitionsMaximum)
        {
            return;
        }
        coroutineRecharge = StartCoroutine(attendreRecharge());
    }

    private IEnumerator attendreRecharge()
    {
        enRecharge = true;
        yield return new WaitForSeconds(dureeRecharge);
        munitionsActuelles = munitionsMaximum;
        enRecharge = false;
    }

    // Le joueur se tourne dans la direction de la caméra pour frapper ou tirer là où on vise
    private void orienterVersLaCamera()
    {
        if (Camera.main == null)
        {
            return;
        }

        Vector3 directionCamera = Camera.main.transform.forward;
        directionCamera.y = 0f;
        if (directionCamera.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(directionCamera.normalized, Vector3.up);
        }
    }
}
