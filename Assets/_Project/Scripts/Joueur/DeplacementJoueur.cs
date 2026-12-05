using UnityEngine;

// Déplacement du joueur : marche, course, saut, rotation douce, relatif à la caméra.
// À mettre sur JoueurPrincipal (Rigidbody + CapsuleCollider).
public class DeplacementJoueur : MonoBehaviour
{
    [Header("Vitesses (en mètres par seconde)")]
    [SerializeField] [Range(1f, 10f)] private float vitesseMarche = 4f;
    [SerializeField] [Range(2f, 20f)] private float vitesseCourse = 8f;
    [SerializeField] [Range(1f, 4f)] private float multiplicateurSuperVitesse = 2f;
    [Tooltip("Plus c'est grand, plus le joueur atteint vite sa vitesse")]
    [SerializeField] [Range(5f, 100f)] private float acceleration = 50f;

    [Header("Rotation")]
    [Tooltip("Plus c'est grand, plus le personnage se tourne vite")]
    [SerializeField] [Range(1f, 30f)] private float vitesseRotation = 12f;

    [Header("Saut")]
    [Tooltip("Hauteur du saut en mètres")]
    [SerializeField] [Range(0.5f, 10f)] private float hauteurSaut = 6f;
    [Tooltip("Le super-saut multiplie la hauteur du saut")]
    [SerializeField] [Range(1f, 5f)] private float multiplicateurSuperSaut = 3f;
    [Tooltip("Gravité plus forte pendant la chute pour un saut plus nerveux")]
    [SerializeField] [Range(1f, 4f)] private float multiplicateurGraviteChute = 2f;
    [Tooltip("Distance sous les pieds pour détecter le sol")]
    [SerializeField] [Range(0.05f, 1f)] private float distanceTestSol = 0.25f;

    // Pouvoirs gagnés en purifiant les clochers
    public bool peutBouger = true;
    private bool superSautDebloque = false;
    private bool superVitesseDebloquee = false;

    private Rigidbody rigidBody;
    private Collider collisionneurJoueur;
    private Animator animateur;
    private Sante santeJoueur;

    private Vector3 directionSouhaitee;
    private float vitesseSouhaitee;
    private bool sautDemande;
    private bool estAuSol;
    private float tempsAvantProchainSaut;

    private void Start()
    {
        rigidBody = GetComponent<Rigidbody>();
        collisionneurJoueur = GetComponent<Collider>();
        animateur = GetComponentInChildren<Animator>();
        santeJoueur = GetComponent<Sante>();

        if (rigidBody != null)
        {
            // On empêche le personnage de tomber sur le côté
            rigidBody.freezeRotation = true;
            // L'interpolation rend le mouvement fluide à l'écran
            rigidBody.interpolation = RigidbodyInterpolation.Interpolate;
            // Évite de traverser le sol pendant les grosses chutes
            rigidBody.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }

        // Matériau sans friction : le joueur ne reste pas collé aux murs quand il saute
        if (collisionneurJoueur != null)
        {
            PhysicsMaterial materielSansFriction = new PhysicsMaterial("SansFriction");
            materielSansFriction.dynamicFriction = 0f;
            materielSansFriction.staticFriction = 0f;
            materielSansFriction.frictionCombine = PhysicsMaterialCombine.Minimum;
            collisionneurJoueur.material = materielSansFriction;
        }
    }

    private void Update()
    {
        // On ignore le clavier et la souris quand on n'est pas en train de jouer (menu, pause, fin)
        if (GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu)
        {
            return;
        }
        if (rigidBody == null)
        {
            return;
        }

        // Rien ne bouge si le jeu est en pause
        if (Time.timeScale == 0f)
        {
            return;
        }

        estAuSol = testerSol();
        tempsAvantProchainSaut = tempsAvantProchainSaut - Time.deltaTime;

        bool estVivant = (santeJoueur == null) || !santeJoueur.estMort;

        if (peutBouger && estVivant)
        {
            lireDeplacement();

            // On garde la demande de saut jusqu'au prochain FixedUpdate
            if (Input.GetKeyDown(KeyCode.Space))
            {
                sautDemande = true;
            }
        }
        else
        {
            directionSouhaitee = Vector3.zero;
            vitesseSouhaitee = 0f;
            sautDemande = false;
        }

        mettreAJourAnimateur();
    }

    private void FixedUpdate()
    {
        if (rigidBody == null)
        {
            return;
        }

        deplacerJoueur();
        tournerJoueur();
        sauter();
        renforcerGravite();
    }

    // Lit les touches et calcule la direction relative à la caméra
    private void lireDeplacement()
    {
        float axeHorizontal = Input.GetAxis("Horizontal");
        float axeVertical = Input.GetAxis("Vertical");

        // Direction avant et droite de la caméra, mises à plat pour ne pas pencher vers le sol
        Vector3 avantCamera = transform.forward;
        Vector3 droiteCamera = transform.right;
        if (Camera.main != null)
        {
            avantCamera = Camera.main.transform.forward;
            droiteCamera = Camera.main.transform.right;
        }
        avantCamera.y = 0f;
        droiteCamera.y = 0f;
        avantCamera.Normalize();
        droiteCamera.Normalize();

        directionSouhaitee = avantCamera * axeVertical + droiteCamera * axeHorizontal;
        // On limite à 1 pour ne pas aller plus vite en diagonale
        if (directionSouhaitee.magnitude > 1f)
        {
            directionSouhaitee.Normalize();
        }

        // Shift gauche = courir
        float vitesseDeBase = vitesseMarche;
        if (Input.GetKey(KeyCode.LeftShift))
        {
            vitesseDeBase = vitesseCourse;
        }
        if (superVitesseDebloquee)
        {
            vitesseDeBase = vitesseDeBase * multiplicateurSuperVitesse;
        }

        // Un petit mouvement de joystick donne une vitesse plus lente
        vitesseSouhaitee = vitesseDeBase * directionSouhaitee.magnitude;
    }

    // Change la vitesse horizontale en douceur sans toucher à la vitesse verticale
    private void deplacerJoueur()
    {
        Vector3 vitesseActuelle = rigidBody.linearVelocity;
        Vector3 vitesseHorizontale = new Vector3(vitesseActuelle.x, 0f, vitesseActuelle.z);
        Vector3 vitesseCible = directionSouhaitee.normalized * vitesseSouhaitee;

        vitesseHorizontale = Vector3.MoveTowards(vitesseHorizontale, vitesseCible, acceleration * Time.fixedDeltaTime);

        rigidBody.linearVelocity = new Vector3(vitesseHorizontale.x, vitesseActuelle.y, vitesseHorizontale.z);
    }

    // Tourne doucement le personnage vers sa direction de déplacement
    private void tournerJoueur()
    {
        if (directionSouhaitee.sqrMagnitude < 0.01f)
        {
            return;
        }

        Quaternion rotationVoulue = Quaternion.LookRotation(directionSouhaitee, Vector3.up);
        Quaternion nouvelleRotation = Quaternion.Slerp(rigidBody.rotation, rotationVoulue, vitesseRotation * Time.fixedDeltaTime);
        rigidBody.MoveRotation(nouvelleRotation);
    }

    private void sauter()
    {
        if (!sautDemande)
        {
            return;
        }
        sautDemande = false;

        // On saute seulement au sol, et pas deux fois de suite trop vite
        if (!estAuSol || tempsAvantProchainSaut > 0f)
        {
            return;
        }

        float hauteurVoulue = hauteurSaut;
        if (superSautDebloque)
        {
            hauteurVoulue = hauteurVoulue * multiplicateurSuperSaut;
        }

        // Formule de physique : vitesse = racine(2 x gravité x hauteur)
        float gravite = Mathf.Abs(Physics.gravity.y);
        float vitesseDeSaut = Mathf.Sqrt(2f * gravite * hauteurVoulue);

        // On remet la vitesse verticale à zéro pour que chaque saut ait la même hauteur
        Vector3 vitesseActuelle = rigidBody.linearVelocity;
        rigidBody.linearVelocity = new Vector3(vitesseActuelle.x, 0f, vitesseActuelle.z);
        rigidBody.AddForce(Vector3.up * vitesseDeSaut, ForceMode.VelocityChange);

        estAuSol = false;
        tempsAvantProchainSaut = 0.2f;

        if (animateur != null)
        {
            animateur.SetTrigger("Saut");
        }
    }

    // Quand on tombe, on ajoute de la gravité pour que le saut soit plus nerveux
    private void renforcerGravite()
    {
        if (rigidBody.linearVelocity.y < 0f && !estAuSol)
        {
            Vector3 forceSupplementaire = Physics.gravity * (multiplicateurGraviteChute - 1f);
            rigidBody.AddForce(forceSupplementaire, ForceMode.Acceleration);
        }
    }

    // Lance un rayon vers le bas pour savoir si on touche le sol
    private bool testerSol()
    {
        Vector3 origineRayon = transform.position + Vector3.up * 0.1f;
        float longueurRayon = 0.1f + distanceTestSol;

        if (collisionneurJoueur != null)
        {
            // On part du centre du collider : le rayon doit descendre jusqu'aux pieds
            origineRayon = collisionneurJoueur.bounds.center;
            longueurRayon = collisionneurJoueur.bounds.extents.y + distanceTestSol;
        }

        return Physics.Raycast(origineRayon, Vector3.down, longueurRayon, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    // Envoie la vraie vitesse horizontale (en m/s) à l'Animator
    private void mettreAJourAnimateur()
    {
        if (animateur == null)
        {
            return;
        }

        Vector3 vitesseActuelle = rigidBody.linearVelocity;
        float vitesseHorizontaleReelle = new Vector3(vitesseActuelle.x, 0f, vitesseActuelle.z).magnitude;
        // Le petit délai (0.1) adoucit le passage entre les animations
        animateur.SetFloat("Vitesse", vitesseHorizontaleReelle, 0.1f, Time.deltaTime);
    }

    // Appelée par un clocher purifié
    public void debloquerSuperSaut()
    {
        superSautDebloque = true;
    }

    // Appelée par un clocher purifié
    public void debloquerSuperVitesse()
    {
        superVitesseDebloquee = true;
    }
}
