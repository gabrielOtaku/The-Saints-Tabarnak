using UnityEngine;

// Déplacement du joueur : marche, course, saut, rotation douce, relatif à la caméra.
// À mettre sur JoueurPrincipal (Rigidbody + CapsuleCollider).
public class DeplacementJoueur : MonoBehaviour
{
    [Header("Vitesses (mètres par seconde)")]
    [SerializeField] [Range(0.5f, 4f)] private float vitesseMarche = 1.8f;
    [SerializeField] [Range(2f, 10f)] private float vitesseCourse = 5.5f;
    [SerializeField] [Range(6f, 25f)] private float vitesseSuperVitesse = 13f;

    [Header("Accélération (mètres par seconde carrée)")]
    [SerializeField] [Range(5f, 80f)] private float accelerationSol = 20f;
    [SerializeField] [Range(5f, 80f)] private float decelerationSol = 28f;
    [SerializeField] [Range(0.5f, 40f)] private float accelerationAir = 6f;
    [SerializeField] [Range(0.5f, 40f)] private float decelerationAir = 2f;

    [Header("Rotation")]
    [SerializeField] [Range(1f, 30f)] private float vitesseRotation = 10f;
    [SerializeField] [Range(0.1f, 1f)] private float facteurRotationAir = 0.5f;

    [Header("Saut")]
    [SerializeField] [Range(0.5f, 3f)] private float hauteurSaut = 1.2f;
    [SerializeField] [Range(2f, 15f)] private float hauteurSuperSaut = 7f;
    [SerializeField] [Range(1f, 4f)] private float multiplicateurGraviteChute = 1.8f;
    [SerializeField] [Range(10f, 80f)] private float vitesseChuteMaximale = 40f;
    [Tooltip("Temps pendant lequel on peut encore sauter après avoir quitté le sol")]
    [SerializeField] [Range(0f, 0.3f)] private float delaiGraceSol = 0.12f;
    [Tooltip("Temps pendant lequel un appui sur Espace est gardé en mémoire")]
    [SerializeField] [Range(0f, 0.3f)] private float delaiTamponSaut = 0.15f;

    [Header("Détection du sol")]
    [SerializeField] [Range(0.05f, 0.5f)] private float distanceTestSol = 0.15f;
    [SerializeField] [Range(20f, 80f)] private float penteMaximale = 55f;

    [Header("Animation")]
    [SerializeField] [Range(1f, 4f)] private float multiplicateurAnimationMaximum = 2.5f;

    public bool peutBouger = true;
    public bool superSautDebloque = false;
    public bool superVitesseDebloquee = false;
    public bool estAuSol;

    private Rigidbody rigidBody;
    private Collider collisionneurJoueur;
    private Animator animateur;
    private Sante santeJoueur;

    private Vector3 directionSouhaitee;
    private float vitesseSouhaitee;
    private float tempsTamponSaut;
    private float tempsDepuisSol;
    private float tempsBlocageSol;
    private bool toucheLeSol;
    private RaycastHit[] impactsSol = new RaycastHit[8];

    private void Start()
    {
        rigidBody = GetComponent<Rigidbody>();
        collisionneurJoueur = GetComponent<Collider>();
        santeJoueur = GetComponent<Sante>();
        rafraichirAnimateur();

        if (rigidBody != null)
        {
            rigidBody.freezeRotation = true;
            rigidBody.interpolation = RigidbodyInterpolation.Interpolate;
            rigidBody.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }

        // Matériau sans friction : le joueur ne reste pas collé aux murs
        if (collisionneurJoueur != null)
        {
            PhysicsMaterial materielSansFriction = new PhysicsMaterial("SansFriction");
            materielSansFriction.dynamicFriction = 0f;
            materielSansFriction.staticFriction = 0f;
            materielSansFriction.frictionCombine = PhysicsMaterialCombine.Minimum;
            collisionneurJoueur.material = materielSansFriction;
        }
    }

    // Appelée quand on change de modèle (homme ou femme)
    public void rafraichirAnimateur()
    {
        animateur = GetComponentInChildren<Animator>();
        if (animateur != null)
        {
            animateur.applyRootMotion = false;
        }
    }

    private void Update()
    {
        if (rigidBody == null || Time.timeScale == 0f)
        {
            return;
        }

        bool estVivant = (santeJoueur == null) || !santeJoueur.estMort;

        if (peutBouger && estVivant && !lesEntreesSontBloquees())
        {
            lireDeplacement();
            if (Input.GetKeyDown(KeyCode.Space))
            {
                tempsTamponSaut = delaiTamponSaut;
            }
        }
        else
        {
            directionSouhaitee = Vector3.zero;
            vitesseSouhaitee = 0f;
            tempsTamponSaut = 0f;
        }

        mettreAJourAnimateur();
    }

    private void FixedUpdate()
    {
        if (rigidBody == null)
        {
            return;
        }

        mettreAJourSol();
        deplacerJoueur();
        tournerJoueur();
        sauter();
        renforcerGravite();
    }

    private bool lesEntreesSontBloquees()
    {
        if (GestionnaireJeu.instance == null)
        {
            return false;
        }
        return GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu || GestionnaireJeu.instance.interfaceOuverte;
    }

    // Lit les touches et calcule la direction relative à la caméra
    private void lireDeplacement()
    {
        float axeHorizontal = Input.GetAxisRaw("Horizontal");
        float axeVertical = Input.GetAxisRaw("Vertical");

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
        if (directionSouhaitee.magnitude > 1f)
        {
            directionSouhaitee.Normalize();
        }

        float vitesseDeBase = vitesseMarche;
        if (Input.GetKey(KeyCode.LeftShift))
        {
            vitesseDeBase = vitesseCourse;
            if (superVitesseDebloquee)
            {
                vitesseDeBase = vitesseSuperVitesse;
            }
        }
        vitesseSouhaitee = vitesseDeBase * directionSouhaitee.magnitude;
    }

    // Le délai de grâce laisse sauter une fraction de seconde après avoir quitté le sol
    private void mettreAJourSol()
    {
        tempsBlocageSol = tempsBlocageSol - Time.fixedDeltaTime;
        tempsTamponSaut = tempsTamponSaut - Time.fixedDeltaTime;

        toucheLeSol = tempsBlocageSol <= 0f && detecterSol();
        if (toucheLeSol)
        {
            tempsDepuisSol = 0f;
        }
        else
        {
            tempsDepuisSol = tempsDepuisSol + Time.fixedDeltaTime;
        }
        estAuSol = tempsDepuisSol <= delaiGraceSol;
    }

    // Lance une sphère sous les pieds, plus fiable qu'un simple rayon sur les bords et les pentes
    private bool detecterSol()
    {
        Vector3 positionPieds = transform.position;
        float rayon = 0.25f;
        if (collisionneurJoueur != null)
        {
            Bounds limites = collisionneurJoueur.bounds;
            positionPieds = new Vector3(limites.center.x, limites.min.y, limites.center.z);
            rayon = Mathf.Min(limites.extents.x, limites.extents.z) * 0.9f;
        }

        Vector3 origine = positionPieds + Vector3.up * (rayon + 0.05f);
        float distance = 0.05f + distanceTestSol;
        int nombreImpacts = Physics.SphereCastNonAlloc(origine, rayon, Vector3.down, impactsSol, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float normaleMinimale = Mathf.Cos(penteMaximale * Mathf.Deg2Rad);

        for (int index = 0; index < nombreImpacts; index++)
        {
            RaycastHit impact = impactsSol[index];
            if (impact.collider.transform.IsChildOf(transform))
            {
                continue;
            }
            if (impact.normal.y >= normaleMinimale)
            {
                return true;
            }
        }
        return false;
    }

    // Change la vitesse horizontale progressivement, moins vite en l'air
    private void deplacerJoueur()
    {
        Vector3 vitesseActuelle = rigidBody.linearVelocity;
        Vector3 vitesseHorizontale = new Vector3(vitesseActuelle.x, 0f, vitesseActuelle.z);
        Vector3 vitesseCible = directionSouhaitee.normalized * vitesseSouhaitee;

        bool veutAccelerer = vitesseCible.sqrMagnitude > vitesseHorizontale.sqrMagnitude;
        float tauxChangement;
        if (estAuSol)
        {
            tauxChangement = veutAccelerer ? accelerationSol : decelerationSol;
        }
        else
        {
            tauxChangement = veutAccelerer ? accelerationAir : decelerationAir;
        }

        vitesseHorizontale = Vector3.MoveTowards(vitesseHorizontale, vitesseCible, tauxChangement * Time.fixedDeltaTime);
        rigidBody.linearVelocity = new Vector3(vitesseHorizontale.x, vitesseActuelle.y, vitesseHorizontale.z);
    }

    private void tournerJoueur()
    {
        if (directionSouhaitee.sqrMagnitude < 0.01f)
        {
            return;
        }

        float vitesseRotationActuelle = vitesseRotation;
        if (!estAuSol)
        {
            vitesseRotationActuelle = vitesseRotationActuelle * facteurRotationAir;
        }

        Quaternion rotationVoulue = Quaternion.LookRotation(directionSouhaitee, Vector3.up);
        float facteur = 1f - Mathf.Exp(-vitesseRotationActuelle * Time.fixedDeltaTime);
        rigidBody.MoveRotation(Quaternion.Slerp(rigidBody.rotation, rotationVoulue, facteur));
    }

    private void sauter()
    {
        if (tempsTamponSaut <= 0f || !estAuSol)
        {
            return;
        }
        tempsTamponSaut = 0f;

        float hauteurVoulue = hauteurSaut;
        if (superSautDebloque)
        {
            hauteurVoulue = hauteurSuperSaut;
        }

        // Vitesse de départ = racine(2 x gravité x hauteur)
        float gravite = Mathf.Abs(Physics.gravity.y);
        float vitesseDeSaut = Mathf.Sqrt(2f * gravite * hauteurVoulue);

        Vector3 vitesseActuelle = rigidBody.linearVelocity;
        rigidBody.linearVelocity = new Vector3(vitesseActuelle.x, vitesseDeSaut, vitesseActuelle.z);

        // Le test du sol est coupé un court instant pour ne pas détecter le sol qu'on quitte
        estAuSol = false;
        toucheLeSol = false;
        tempsDepuisSol = delaiGraceSol + 1f;
        tempsBlocageSol = 0.15f;

        if (animateur != null)
        {
            animateur.SetTrigger("Saut");
            animateur.SetBool("AuSol", false);
        }
    }

    // Gravité renforcée en chute pour un saut plus nerveux
    private void renforcerGravite()
    {
        Vector3 vitesseActuelle = rigidBody.linearVelocity;
        if (vitesseActuelle.y < 0f && !toucheLeSol)
        {
            rigidBody.AddForce(Physics.gravity * (multiplicateurGraviteChute - 1f), ForceMode.Acceleration);
            if (rigidBody.linearVelocity.y < -vitesseChuteMaximale)
            {
                Vector3 vitesseLimitee = rigidBody.linearVelocity;
                rigidBody.linearVelocity = new Vector3(vitesseLimitee.x, -vitesseChuteMaximale, vitesseLimitee.z);
            }
        }
    }

    // Envoie la vraie vitesse à l'Animator ; la super-vitesse accélère l'animation de course
    private void mettreAJourAnimateur()
    {
        if (animateur == null)
        {
            return;
        }

        Vector3 vitesseActuelle = rigidBody.linearVelocity;
        float vitesseHorizontaleReelle = new Vector3(vitesseActuelle.x, 0f, vitesseActuelle.z).magnitude;

        float multiplicateurAnimation = 1f;
        if (vitesseHorizontaleReelle > vitesseCourse)
        {
            multiplicateurAnimation = Mathf.Min(vitesseHorizontaleReelle / vitesseCourse, multiplicateurAnimationMaximum);
        }

        animateur.SetFloat("Vitesse", vitesseHorizontaleReelle, 0.08f, Time.deltaTime);
        animateur.SetFloat("MultiplicateurAnimation", multiplicateurAnimation, 0.1f, Time.deltaTime);
        animateur.SetFloat("VitesseVerticale", vitesseActuelle.y);
        animateur.SetBool("AuSol", estAuSol);
    }

    // Appelée par la mission 1
    public void debloquerSuperSaut()
    {
        superSautDebloque = true;
    }

    // Appelée par la mission 1
    public void debloquerSuperVitesse()
    {
        superVitesseDebloquee = true;
    }
}
