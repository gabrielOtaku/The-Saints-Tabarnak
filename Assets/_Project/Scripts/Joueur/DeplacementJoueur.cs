using UnityEngine;

// Déplacement du joueur : marche, course, saut (chargé avec le super-saut), murs, rotation douce, relatif à la caméra.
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
    [SerializeField] [Range(1f, 4f)] private float multiplicateurGraviteChute = 1.8f;
    [SerializeField] [Range(10f, 80f)] private float vitesseChuteMaximale = 40f;
    [Tooltip("Temps pendant lequel on peut encore sauter après avoir quitté le sol")]
    [SerializeField] [Range(0f, 0.3f)] private float delaiGraceSol = 0.12f;
    [Tooltip("Temps pendant lequel un appui sur Espace est gardé en mémoire")]
    [SerializeField] [Range(0f, 0.3f)] private float delaiTamponSaut = 0.15f;

    [Header("Super-saut chargé")]
    [Tooltip("Temps de maintien d'Espace avant que la charge commence (un tap reste un saut normal)")]
    [SerializeField] [Range(0.05f, 0.4f)] private float delaiAvantCharge = 0.15f;
    [SerializeField] [Range(0.5f, 3f)] private float tempsChargeComplete = 1.2f;
    [SerializeField] [Range(1f, 6f)] private float hauteurSautChargeMinimale = 3f;
    [SerializeField] [Range(6f, 25f)] private float hauteurSautChargeMaximale = 14f;
    [Tooltip("Multiplicateur de vitesse de course pendant la charge")]
    [SerializeField] [Range(0.2f, 1f)] private float facteurRalentiCharge = 0.6f;
    [SerializeField] [Range(0f, 1f)] private float facteurRalentiAttaque = 0.12f;

    [Header("Murs")]
    [SerializeField] [Range(0.1f, 1f)] private float distanceTestMur = 0.4f;
    [SerializeField] [Range(0, 6)] private int nombreSautsMuraux = 3;
    [SerializeField] [Range(0.5f, 6f)] private float hauteurSautMural = 3f;
    [SerializeField] [Range(0f, 6f)] private float vitesseReculMural = 2.5f;
    [SerializeField] [Range(2f, 15f)] private float vitesseCourseMurale = 8f;
    [SerializeField] [Range(0.3f, 4f)] private float dureeCourseMuraleMaximale = 1.5f;
    [SerializeField] [Range(0.5f, 3f)] private float hauteurSautSommet = 1.2f;
    [SerializeField] [Range(0f, 8f)] private float vitesseSautSommet = 4f;

    [Header("Détection du sol")]
    [SerializeField] [Range(0.05f, 0.5f)] private float distanceTestSol = 0.15f;
    [SerializeField] [Range(20f, 80f)] private float penteMaximale = 55f;

    [Header("Animation")]
    [SerializeField] [Range(1f, 4f)] private float multiplicateurAnimationMaximum = 2.5f;

    private float tempsFinAttaque;
    public bool peutBouger = true;
    public bool superSautDebloque = false;
    public bool superVitesseDebloquee = false;
    public bool estAuSol;
    public bool estEnTrainDeCharger;
    [Range(0f, 1f)] public float chargeSuperSaut;
    public bool estSurUnMur;

    private Rigidbody rigidBody;
    private Collider collisionneurJoueur;
    private Animator animateur;
    private Sante santeJoueur;
    private HaloPouvoir halo;

    private Vector3 directionSouhaitee;
    private float vitesseSouhaitee;
    private float tempsTamponSaut;
    private float tempsDepuisSol;
    private float tempsBlocageSol;
    private bool toucheLeSol;
    private RaycastHit[] impactsSol = new RaycastHit[8];
    private RaycastHit[] impactsMur = new RaycastHit[8];

    private bool shiftEnfonce;
    private bool espaceEnfonce;
    private float tempsMaintienEspace;
    private bool sautChargeDemande;
    private float hauteurSautDemandee;

    private bool murDetecte;
    private Vector3 normaleMur = Vector3.back;
    private int sautsMurauxRestants;
    private float tempsTamponMur;
    private bool enCourseMurale;
    private float tempsCourseMurale;
    private bool courseMuraleEpuisee;

    private bool haloActif;
    private Color couleurHalo;
    private Color couleurHaloSaut = new Color(0.2f, 0.45f, 1f, 1f);
    private Color couleurHaloCourse = new Color(0.2f, 1f, 1f, 1f);

    private void Start()
    {
        rigidBody = GetComponent<Rigidbody>();
        collisionneurJoueur = GetComponent<Collider>();
        santeJoueur = GetComponent<Sante>();
        sautsMurauxRestants = nombreSautsMuraux;

        halo = GetComponent<HaloPouvoir>();
        if (halo == null)
        {
            halo = gameObject.AddComponent<HaloPouvoir>();
        }

        rafraichirAnimateur();

        if (rigidBody != null)
        {
            rigidBody.freezeRotation = true;
            rigidBody.interpolation = RigidbodyInterpolation.Interpolate;
            rigidBody.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }

        if (collisionneurJoueur != null)
        {
            PhysicsMaterial materielSansFriction = new PhysicsMaterial("SansFriction");
            materielSansFriction.dynamicFriction = 0f;
            materielSansFriction.staticFriction = 0f;
            materielSansFriction.frictionCombine = PhysicsMaterialCombine.Minimum;
            collisionneurJoueur.material = materielSansFriction;
        }
    }

    // Appelée quand on change de modèle (homme ou femme) ; force une première évaluation de la pose
    public void rafraichirAnimateur()
    {
        animateur = GetComponentInChildren<Animator>();
        if (animateur != null)
        {
            animateur.applyRootMotion = false;
            choisirModeAnimateur();
            if (animateur.isActiveAndEnabled && animateur.runtimeAnimatorController != null)
            {
                animateur.Update(0f);
            }
        }
    }

    // Dans le menu (timeScale = 0), l'Animator tourne en temps réel pour ne pas rester en bind pose
    private void choisirModeAnimateur()
    {
        if (animateur == null)
        {
            return;
        }

        AnimatorUpdateMode modeVoulu = AnimatorUpdateMode.Normal;
        if (GestionnaireJeu.instance != null)
        {
            EtatJeu etat = GestionnaireJeu.instance.etatActuel;
            if (etat == EtatJeu.Menu || etat == EtatJeu.Fin)
            {
                modeVoulu = AnimatorUpdateMode.UnscaledTime;
            }
        }

        if (animateur.updateMode != modeVoulu)
        {
            animateur.updateMode = modeVoulu;
        }
    }

    private void OnDisable()
    {
        if (enCourseMurale)
        {
            enCourseMurale = false;
            if (rigidBody != null)
            {
                rigidBody.useGravity = true;
            }
        }
    }

    private void Update()
    {
        choisirModeAnimateur();

        if (rigidBody == null)
        {
            return;
        }
        if (Time.timeScale == 0f)
        {
            annulerCharge();
            return;
        }

        bool estVivant = (santeJoueur == null) || !santeJoueur.estMort;

        if (peutBouger && estVivant && !lesEntreesSontBloquees())
        {
            lireDeplacement();
            lireSaut();
        }
        else
        {
            directionSouhaitee = Vector3.zero;
            vitesseSouhaitee = 0f;
            tempsTamponSaut = 0f;
            shiftEnfonce = false;
            annulerCharge();
        }

        mettreAJourHalo();
        mettreAJourAnimateur();
    }

    private void FixedUpdate()
    {
        if (rigidBody == null)
        {
            return;
        }

        mettreAJourSol();
        detecterMur();
        gererCourseMurale();

        if (enCourseMurale)
        {
            monterSurLeMur();
            estSurUnMur = true;
            return;
        }

        deplacerJoueur();
        tournerJoueur();
        sauterContreLeMur();
        sauter();
        renforcerGravite();
        estSurUnMur = murDetecte && !estAuSol;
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

        shiftEnfonce = Input.GetKey(KeyCode.LeftShift);
        float vitesseDeBase = vitesseMarche;
        if (shiftEnfonce)
        {
            vitesseDeBase = vitesseCourse;
            if (superVitesseDebloquee)
            {
                vitesseDeBase = vitesseSuperVitesse;
            }
        }
        vitesseSouhaitee = vitesseDeBase * directionSouhaitee.magnitude;
        if (estEnTrainDeCharger)
        {
            vitesseSouhaitee = vitesseSouhaitee * facteurRalentiCharge;
        }
        if (estEnTrainDAttaquer())
        {
            vitesseSouhaitee = vitesseSouhaitee * facteurRalentiAttaque;
        }
    }

    // Pendant un coup, le joueur reste presque sur place et ne tourne pas : l'animation ne glisse plus
    public void ralentirPourAttaquer(float duree)
    {
        tempsFinAttaque = Time.time + duree;
    }

    public bool estEnTrainDAttaquer()
    {
        return Time.time < tempsFinAttaque;
    }

    // Avant le super-saut : un appui = saut normal. Après : maintenir Espace au sol charge, relâcher saute.
    private void lireSaut()
    {
        if (!superSautDebloque)
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                tempsTamponSaut = delaiTamponSaut;
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (estAuSol)
            {
                espaceEnfonce = true;
                tempsMaintienEspace = 0f;
            }
            else
            {
                tempsTamponMur = delaiTamponSaut;
                tempsTamponSaut = delaiTamponSaut;
            }
        }

        if (!espaceEnfonce)
        {
            return;
        }

        if (!estAuSol)
        {
            annulerCharge();
        }
        else if (Input.GetKey(KeyCode.Space))
        {
            tempsMaintienEspace = tempsMaintienEspace + Time.deltaTime;
            estEnTrainDeCharger = tempsMaintienEspace > delaiAvantCharge;
            chargeSuperSaut = Mathf.Clamp01((tempsMaintienEspace - delaiAvantCharge) / tempsChargeComplete);
        }
        else
        {
            hauteurSautDemandee = hauteurSaut;
            if (chargeSuperSaut > 0f)
            {
                hauteurSautDemandee = Mathf.Lerp(hauteurSautChargeMinimale, hauteurSautChargeMaximale, chargeSuperSaut);
            }
            sautChargeDemande = true;
            annulerCharge();
        }
    }

    private void annulerCharge()
    {
        espaceEnfonce = false;
        estEnTrainDeCharger = false;
        chargeSuperSaut = 0f;
        tempsMaintienEspace = 0f;
    }

    // Le délai de grâce laisse sauter une fraction de seconde après avoir quitté le sol
    private void mettreAJourSol()
    {
        tempsBlocageSol = tempsBlocageSol - Time.fixedDeltaTime;
        tempsTamponSaut = tempsTamponSaut - Time.fixedDeltaTime;
        tempsTamponMur = tempsTamponMur - Time.fixedDeltaTime;

        toucheLeSol = tempsBlocageSol <= 0f && detecterSol();
        if (toucheLeSol)
        {
            tempsDepuisSol = 0f;
            sautsMurauxRestants = nombreSautsMuraux;
            courseMuraleEpuisee = false;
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
        if (directionSouhaitee.sqrMagnitude < 0.01f || estEnTrainDAttaquer())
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
        if (!estAuSol)
        {
            sautChargeDemande = false;
            return;
        }
        if (tempsTamponSaut <= 0f && !sautChargeDemande)
        {
            return;
        }

        float hauteurVoulue = hauteurSaut;
        if (sautChargeDemande)
        {
            hauteurVoulue = hauteurSautDemandee;
        }
        tempsTamponSaut = 0f;
        sautChargeDemande = false;

        float gravite = Mathf.Abs(Physics.gravity.y);
        float vitesseDeSaut = Mathf.Sqrt(2f * gravite * hauteurVoulue);

        Vector3 vitesseActuelle = rigidBody.linearVelocity;
        rigidBody.linearVelocity = new Vector3(vitesseActuelle.x, vitesseDeSaut, vitesseActuelle.z);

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

    // Cherche un mur devant (direction voulue d'abord, puis direction du modèle)
    private void detecterMur()
    {
        murDetecte = false;
        if (collisionneurJoueur == null)
        {
            return;
        }

        if (directionSouhaitee.sqrMagnitude > 0.01f && chercherMur(directionSouhaitee.normalized))
        {
            murDetecte = true;
            return;
        }

        Vector3 avantModele = transform.forward;
        avantModele.y = 0f;
        if (avantModele.sqrMagnitude > 0.01f && chercherMur(avantModele.normalized))
        {
            murDetecte = true;
        }
    }

    // Un mur : collider non trigger, normale presque horizontale, ni ennemi ni objet physique mobile
    private bool chercherMur(Vector3 direction)
    {
        Bounds limites = collisionneurJoueur.bounds;
        float rayon = Mathf.Min(limites.extents.x, limites.extents.z);
        int nombreImpacts = Physics.RaycastNonAlloc(limites.center, direction, impactsMur, rayon + distanceTestMur, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        float distanceMinimale = float.MaxValue;
        bool trouve = false;
        for (int index = 0; index < nombreImpacts; index++)
        {
            RaycastHit impact = impactsMur[index];
            if (impact.collider.isTrigger || impact.collider.transform.IsChildOf(transform))
            {
                continue;
            }
            if (Mathf.Abs(impact.normal.y) > 0.3f)
            {
                continue;
            }
            if (impact.rigidbody != null && !impact.rigidbody.isKinematic)
            {
                continue;
            }
            if (impact.collider.GetComponentInParent<Sante>() != null)
            {
                continue;
            }
            if (impact.distance < distanceMinimale)
            {
                distanceMinimale = impact.distance;
                normaleMur = new Vector3(impact.normal.x, 0f, impact.normal.z).normalized;
                trouve = true;
            }
        }
        return trouve;
    }

    // Saut mural : vers le haut et légèrement en arrière, limité à nombreSautsMuraux avant de retoucher le sol
    private void sauterContreLeMur()
    {
        if (!superSautDebloque || tempsTamponMur <= 0f || estAuSol || !murDetecte || sautsMurauxRestants <= 0)
        {
            return;
        }

        tempsTamponMur = 0f;
        tempsTamponSaut = 0f;
        sautsMurauxRestants = sautsMurauxRestants - 1;

        float gravite = Mathf.Abs(Physics.gravity.y);
        float vitesseMontee = Mathf.Sqrt(2f * gravite * hauteurSautMural);
        Vector3 recul = normaleMur * vitesseReculMural;
        rigidBody.linearVelocity = new Vector3(recul.x, vitesseMontee, recul.z);

        tempsBlocageSol = 0.1f;
        if (animateur != null)
        {
            animateur.SetTrigger("Saut");
            animateur.SetBool("AuSol", false);
        }
    }

    // Super-course (Shift) face à un mur : course verticale limitée dans le temps
    private void gererCourseMurale()
    {
        bool intentionDeGrimper = superVitesseDebloquee && shiftEnfonce && directionSouhaitee.sqrMagnitude > 0.01f;
        bool faceAuMur = intentionDeGrimper && murDetecte && Vector3.Dot(directionSouhaitee.normalized, -normaleMur) > 0.5f;

        if (!enCourseMurale)
        {
            if (faceAuMur && !courseMuraleEpuisee)
            {
                enCourseMurale = true;
                tempsCourseMurale = 0f;
                rigidBody.useGravity = false;
            }
            return;
        }

        tempsCourseMurale = tempsCourseMurale + Time.fixedDeltaTime;
        if (!intentionDeGrimper)
        {
            terminerCourseMurale(false);
        }
        else if (!faceAuMur)
        {
            terminerCourseMurale(!murDetecte);
        }
        else if (tempsCourseMurale >= dureeCourseMuraleMaximale)
        {
            terminerCourseMurale(false);
        }
    }

    private void monterSurLeMur()
    {
        rigidBody.linearVelocity = Vector3.up * vitesseCourseMurale - normaleMur * 1f;

        Quaternion rotationVoulue = Quaternion.LookRotation(-normaleMur, Vector3.up);
        rigidBody.MoveRotation(Quaternion.Slerp(rigidBody.rotation, rotationVoulue, 0.3f));
    }

    // En haut du mur : petit saut automatique par-dessus ; sinon on retombe
    private void terminerCourseMurale(bool sommetAtteint)
    {
        enCourseMurale = false;
        courseMuraleEpuisee = true;
        rigidBody.useGravity = true;
        tempsBlocageSol = 0.15f;

        if (sommetAtteint)
        {
            float gravite = Mathf.Abs(Physics.gravity.y);
            float vitesseMontee = Mathf.Sqrt(2f * gravite * hauteurSautSommet);
            Vector3 avant = -normaleMur * vitesseSautSommet;
            rigidBody.linearVelocity = new Vector3(avant.x, vitesseMontee, avant.z);
        }
        else
        {
            Vector3 vitesseActuelle = rigidBody.linearVelocity;
            rigidBody.linearVelocity = new Vector3(vitesseActuelle.x, Mathf.Min(vitesseActuelle.y, 1f), vitesseActuelle.z);
        }
    }

    // Halo bleu pendant la charge, cyan en super-course et en course murale
    private void mettreAJourHalo()
    {
        if (halo == null)
        {
            return;
        }

        Vector3 vitesseActuelle = rigidBody.linearVelocity;
        float vitesseHorizontale = new Vector3(vitesseActuelle.x, 0f, vitesseActuelle.z).magnitude;
        bool superCourseActive = superVitesseDebloquee && shiftEnfonce && vitesseHorizontale > vitesseCourse + 1f;

        if (estEnTrainDeCharger)
        {
            activerHalo(couleurHaloSaut);
            halo.regler(0.35f + 0.65f * chargeSuperSaut, true);
        }
        else if (enCourseMurale)
        {
            activerHalo(couleurHaloCourse);
            halo.regler(1f, true);
        }
        else if (superCourseActive)
        {
            activerHalo(couleurHaloCourse);
            halo.regler(0.7f, true);
        }
        else if (haloActif)
        {
            halo.desactiver();
            haloActif = false;
        }
    }

    private void activerHalo(Color couleur)
    {
        if (!haloActif || couleur != couleurHalo)
        {
            halo.activer(couleur);
            haloActif = true;
            couleurHalo = couleur;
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
        animateur.SetBool("AuSol", estAuSol && !enCourseMurale);
    }

    // Appelée par la mission 1
    public void debloquerSuperSaut()
    {
        bool premiereFois = !superSautDebloque;
        superSautDebloque = true;
        if (premiereFois && AnnoncePouvoir.instance != null)
        {
            AnnoncePouvoir.instance.afficher("SUPER-SAUT DÉBLOQUÉ", "Maintiens ESPACE pour charger, saute contre un mur pour grimper");
        }
    }

    // Appelée par la mission 1
    public void debloquerSuperVitesse()
    {
        bool premiereFois = !superVitesseDebloquee;
        superVitesseDebloquee = true;
        if (premiereFois && AnnoncePouvoir.instance != null)
        {
            AnnoncePouvoir.instance.afficher("SUPER-COURSE DÉBLOQUÉE", "SHIFT : course éclair, cours vers un mur pour l'escalader");
        }
    }
}
