using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Combat du joueur : poing, pied, armes de mêlée et armes à feu. À mettre sur JoueurPrincipal.
public class CombatJoueur : MonoBehaviour
{
    [Header("Mains nues")]
    [SerializeField] private float degatsPoing = 15f;
    [SerializeField] private float degatsPied = 25f;
    [Tooltip("Distance devant le joueur où les coups touchent")]
    [SerializeField] [Range(0.5f, 3f)] private float distanceCoup = 1.2f;
    [SerializeField] [Range(0.5f, 3f)] private float rayonCoup = 1.2f;
    [SerializeField] [Range(0.1f, 2f)] private float delaiEntreCoupsDePoing = 0.42f;
    [SerializeField] [Range(0.1f, 2f)] private float delaiApresCoupDePied = 0.6f;
    [Tooltip("Temps avant que le coup touche, pour suivre l'animation")]
    [SerializeField] [Range(0f, 0.5f)] private float delaiAvantImpact = 0.2f;
    [SerializeField] [Range(0f, 0.8f)] private float delaiAvantImpactPied = 0.32f;

    [Header("Armes de mêlée")]
    [SerializeField] [Range(0.1f, 2f)] private float delaiEntreCoupsDeBatte = 0.55f;
    [SerializeField] [Range(0f, 0.5f)] private float delaiAvantImpactBatte = 0.3f;
    [SerializeField] [Range(0.1f, 2f)] private float delaiEntreCoupsDeBaton = 0.6f;
    [SerializeField] [Range(0f, 0.5f)] private float delaiAvantImpactBaton = 0.32f;
    [SerializeField] [Range(0.1f, 2f)] private float delaiEntreCoupsDePelle = 0.85f;
    [SerializeField] [Range(0f, 0.8f)] private float delaiAvantImpactPelle = 0.38f;
    [Tooltip("Distance dont la pelle repousse l'ennemi touché")]
    [SerializeField] [Range(0f, 3f)] private float reculPelle = 1.2f;

    [Header("Armes à feu")]
    [SerializeField] [Range(0.05f, 1f)] private float delaiEntreTirsPistolet = 0.25f;
    [SerializeField] [Range(0.3f, 2f)] private float delaiEntreTirsFusil = 0.9f;
    [SerializeField] [Range(0.05f, 0.5f)] private float delaiEntreTirsMitraillette = 0.09f;
    [SerializeField] [Range(0.3f, 3f)] private float delaiEntreCones = 0.9f;
    [SerializeField] [Range(0.5f, 4f)] private float dureeRechargePistolet = 1.5f;
    [SerializeField] [Range(0.5f, 4f)] private float dureeRechargeFusil = 2.2f;
    [SerializeField] [Range(0.5f, 4f)] private float dureeRechargeMitraillette = 2f;
    [SerializeField] [Range(0.5f, 4f)] private float dureeRechargeCones = 2.5f;
    [SerializeField] [Range(0.5f, 4f)] private float dureeRechargeSlush = 2f;

    [Header("Mitraillette")]
    [Tooltip("Dispersion de départ, en degrés")]
    [SerializeField] [Range(0f, 3f)] private float dispersionMinimale = 0.4f;
    [SerializeField] [Range(1f, 12f)] private float dispersionMaximale = 6f;
    [Tooltip("Degrés ajoutés à chaque balle")]
    [SerializeField] [Range(0.05f, 2f)] private float dispersionParBalle = 0.35f;
    [Tooltip("Degrés regagnés par seconde quand on ne tire plus")]
    [SerializeField] [Range(1f, 30f)] private float retourDispersionParSeconde = 12f;

    [Header("Lance-cônes")]
    [SerializeField] [Range(5f, 40f)] private float vitesseDuCone = 20f;
    [Tooltip("Vitesse vers le haut ajoutée au départ pour faire la cloche")]
    [SerializeField] [Range(0f, 10f)] private float lanceVerticale = 3.5f;

    [Header("Canon à slush")]
    [SerializeField] [Range(0.05f, 0.5f)] private float delaiTickSlush = 0.1f;
    [SerializeField] [Range(0.1f, 1f)] private float facteurRalentissementSlush = 0.4f;
    [SerializeField] [Range(0.5f, 5f)] private float dureeRalentissementSlush = 2f;

    [Header("Effets (optionnels)")]
    public ParticleSystem effetDeTir;

    private Animator animateur;
    private Sante santeJoueur;
    private DeplacementJoueur deplacementJoueur;
    private Vector3 dernierPointVise;
    private Vector3 derniereNormale;
    private bool dernierRayonATouche;
    private SystemeArmes systemeArmes;
    private bool enRecharge = false;
    private TypeArme armeEnRecharge;
    private float tempsProchainTir;
    private float tempsProchainCoup;
    private Coroutine coroutineRecharge;
    private float dispersionActuelle;
    private float tempsDernierTir;
    private float tempsProchainTickSlush;
    private float tempsProchainDeclencheurSlush;
    private ParticleSystem jetDeSlush;
    private bool jetDeSlushActif;

    private void Start()
    {
        santeJoueur = GetComponent<Sante>();
        deplacementJoueur = GetComponent<DeplacementJoueur>();
        dispersionActuelle = dispersionMinimale;
        rafraichirAnimateur();
    }

    // Appelé quand on change de modèle (homme/femme) : replace aussi les armes dans la main droite
    public void rafraichirAnimateur()
    {
        animateur = GetComponentInChildren<Animator>();
        if (systemeArmes == null)
        {
            systemeArmes = GetComponent<SystemeArmes>();
        }
        placerModelesArmesDansLaMain();
        if (systemeArmes != null)
        {
            systemeArmes.synchroniserAnimateur();
        }
    }

    private void placerModelesArmesDansLaMain()
    {
        if (animateur == null || systemeArmes == null || systemeArmes.modelesArmes == null || !animateur.isHuman)
        {
            return;
        }
        Transform mainDroite = animateur.GetBoneTransform(HumanBodyBones.RightHand);
        if (mainDroite == null)
        {
            return;
        }
        foreach (GameObject modele in systemeArmes.modelesArmes)
        {
            if (modele != null && modele.transform.parent != mainDroite)
            {
                modele.transform.SetParent(mainDroite, false);
            }
        }
    }

    private bool entreeBloquee()
    {
        if (GestionnaireJeu.instance != null && (GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu || GestionnaireJeu.instance.interfaceOuverte))
        {
            return true;
        }
        if (Time.timeScale == 0f)
        {
            return true;
        }
        if (santeJoueur != null && santeJoueur.estMort)
        {
            return true;
        }
        return false;
    }

    private void Update()
    {
        if (entreeBloquee())
        {
            arreterJetDeSlush();
            return;
        }

        TypeArme arme = TypeArme.MainsNues;
        if (systemeArmes != null)
        {
            arme = systemeArmes.armeEquipee;
        }

        if (enRecharge && arme != armeEnRecharge)
        {
            annulerRecharge();
        }
        if (arme != TypeArme.CanonASlush)
        {
            arreterJetDeSlush();
        }
        recupererDispersion();

        if (Input.GetKeyDown(KeyCode.F))
        {
            donnerCoupDePied();
        }

        if (arme == TypeArme.MainsNues)
        {
            if (Input.GetButtonDown("Fire1"))
            {
                donnerCoupDePoing();
            }
        }
        else if (systemeArmes.armeEstDeMelee(arme))
        {
            if (Input.GetButtonDown("Fire1"))
            {
                donnerCoupDeMelee(arme);
            }
        }
        else
        {
            gererArmeAFeu(arme);
        }
    }

    private void donnerCoupDePoing()
    {
        if (Time.time < tempsProchainCoup)
        {
            return;
        }
        tempsProchainCoup = Time.time + delaiEntreCoupsDePoing;

        orienterVersLaCamera();
        commencerAttaque("Frappe", delaiEntreCoupsDePoing, false);
        StartCoroutine(frapperApresDelai(delaiAvantImpact, distanceCoup, rayonCoup, degatsPoing, 0f));
    }

    private void donnerCoupDePied()
    {
        if (Time.time < tempsProchainCoup)
        {
            return;
        }
        tempsProchainCoup = Time.time + delaiApresCoupDePied;

        orienterVersLaCamera();
        commencerAttaque("Pied", delaiApresCoupDePied, false);
        StartCoroutine(frapperApresDelai(delaiAvantImpactPied, distanceCoup, rayonCoup, degatsPied, 0f));
    }

    // Une arme de mêlée touche large : la sphère couvre toute la portée de l'arme
    private void donnerCoupDeMelee(TypeArme arme)
    {
        if (Time.time < tempsProchainCoup)
        {
            return;
        }

        float delaiEntreCoups = delaiEntreCoupsDeBaton;
        float delaiImpact = delaiAvantImpactBaton;
        float recul = 0f;
        if (arme == TypeArme.BatteSaumon)
        {
            delaiEntreCoups = delaiEntreCoupsDeBatte;
            delaiImpact = delaiAvantImpactBatte;
        }
        else if (arme == TypeArme.PelleANeige)
        {
            delaiEntreCoups = delaiEntreCoupsDePelle;
            delaiImpact = delaiAvantImpactPelle;
            recul = reculPelle;
        }
        tempsProchainCoup = Time.time + delaiEntreCoups;

        float portee = systemeArmes.porteeArme(arme);
        float degats = systemeArmes.degatsArme(arme);

        orienterVersLaCamera();
        commencerAttaque("Frappe", delaiEntreCoups, arme != TypeArme.BatteSaumon);
        StartCoroutine(frapperApresDelai(delaiImpact, portee * 0.4f, portee * 0.6f, degats, recul));
    }

    // On attend un peu pour que le coup touche au bon moment dans l'animation
    private IEnumerator frapperApresDelai(float delai, float distanceCentre, float rayon, float degats, float recul)
    {
        yield return new WaitForSeconds(delai);
        frapperDevantLeJoueur(distanceCentre, rayon, degats, recul);
    }

    private void frapperDevantLeJoueur(float distanceCentre, float rayon, float degats, float recul)
    {
        Vector3 centreFrappe = transform.position + Vector3.up * 1f + transform.forward * distanceCentre;
        Collider[] collisionneursTouches = Physics.OverlapSphere(centreFrappe, rayon);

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
            signalerTouche(santeTouchee, collisionneur.ClosestPoint(centreFrappe));

            if (recul > 0f)
            {
                Vector3 direction = santeTouchee.transform.position - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.001f)
                {
                    StartCoroutine(repousserEnnemi(santeTouchee.transform, direction.normalized, recul));
                }
            }
        }
    }

    // Petit glissement en arrière de l'ennemi, par l'agent de navigation s'il en a un
    private IEnumerator repousserEnnemi(Transform ennemi, Vector3 direction, float distance)
    {
        NavMeshAgent agentEnnemi = ennemi.GetComponent<NavMeshAgent>();
        float duree = 0.15f;
        float tempsEcoule = 0f;
        while (tempsEcoule < duree && ennemi != null)
        {
            float pas = distance * Time.deltaTime / duree;
            if (agentEnnemi != null && agentEnnemi.enabled && agentEnnemi.isOnNavMesh)
            {
                agentEnnemi.Move(direction * pas);
            }
            else
            {
                ennemi.position = ennemi.position + direction * pas;
            }
            tempsEcoule = tempsEcoule + Time.deltaTime;
            yield return null;
        }
    }

    private void gererArmeAFeu(TypeArme arme)
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            recharger();
        }

        if (arme == TypeArme.CanonASlush)
        {
            gererCanonASlush();
            return;
        }

        bool veutTirer = false;
        if (arme == TypeArme.Pistolet || arme == TypeArme.Mitraillette)
        {
            veutTirer = Input.GetButton("Fire1");
        }
        else
        {
            veutTirer = Input.GetButtonDown("Fire1");
        }

        if (veutTirer)
        {
            tirer(arme);
        }
    }

    private void tirer(TypeArme arme)
    {
        if (systemeArmes == null || enRecharge || Time.time < tempsProchainTir)
        {
            return;
        }

        if (systemeArmes.munitionsActuelles() <= 0)
        {
            if (!systemeArmes.peutRecharger())
            {
                tempsProchainTir = Time.time + 0.35f;
                if (SonsDeCombat.instance != null) { SonsDeCombat.instance.jouerChargeurVide(); }
            }
            recharger();
            return;
        }

        float delaiEntreTirs = delaiEntreTirsPistolet;
        if (arme == TypeArme.FusilAPompe)
        {
            delaiEntreTirs = delaiEntreTirsFusil;
        }
        else if (arme == TypeArme.Mitraillette)
        {
            delaiEntreTirs = delaiEntreTirsMitraillette;
        }
        else if (arme == TypeArme.LanceCones)
        {
            delaiEntreTirs = delaiEntreCones;
        }
        tempsProchainTir = Time.time + delaiEntreTirs;
        systemeArmes.utiliserMunition();

        orienterVersLaCamera();
        envoyerTrigger("Tir");
        if (effetDeTir != null)
        {
            effetDeTir.Play();
        }
        if (SonsDeCombat.instance != null)
        {
            SonsDeCombat.instance.jouerTir(arme);
        }

        if (arme == TypeArme.Pistolet)
        {
            tirerAuPistolet();
        }
        else if (arme == TypeArme.FusilAPompe)
        {
            tirerAuFusil();
        }
        else if (arme == TypeArme.Mitraillette)
        {
            tirerALaMitraillette();
        }
        else if (arme == TypeArme.LanceCones)
        {
            lancerUnCone();
        }

        if (systemeArmes.munitionsActuelles() <= 0)
        {
            recharger();
        }
    }

    private void tirerAuPistolet()
    {
        Camera cameraPrincipale = Camera.main;
        if (cameraPrincipale == null)
        {
            return;
        }
        Ray rayon = cameraPrincipale.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Sante santeTouchee = trouverEnnemiTouche(rayon, systemeArmes.porteeArme(TypeArme.Pistolet));
        montrerLaBalle(santeTouchee);
        if (santeTouchee != null)
        {
            santeTouchee.recevoirDegats(systemeArmes.degatsArme(TypeArme.Pistolet));
            signalerTouche(santeTouchee, dernierPointVise);
        }
    }

    // La dispersion grandit à chaque balle, puis revient quand on arrête de tirer
    private void tirerALaMitraillette()
    {
        Camera cameraPrincipale = Camera.main;
        if (cameraPrincipale == null)
        {
            return;
        }
        Ray rayonCentral = cameraPrincipale.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Ray rayonDisperse = rayonAvecDispersion(rayonCentral, cameraPrincipale, dispersionActuelle);
        Sante santeTouchee = trouverEnnemiTouche(rayonDisperse, systemeArmes.porteeArme(TypeArme.Mitraillette));
        montrerLaBalle(santeTouchee);
        if (santeTouchee != null)
        {
            santeTouchee.recevoirDegats(systemeArmes.degatsArme(TypeArme.Mitraillette));
            signalerTouche(santeTouchee, dernierPointVise);
        }

        dispersionActuelle = Mathf.Min(dispersionActuelle + dispersionParBalle, dispersionMaximale);
        tempsDernierTir = Time.time;
    }

    private void recupererDispersion()
    {
        if (Time.time > tempsDernierTir + 0.15f && dispersionActuelle > dispersionMinimale)
        {
            dispersionActuelle = Mathf.Max(dispersionMinimale, dispersionActuelle - retourDispersionParSeconde * Time.deltaTime);
        }
    }

    private Ray rayonAvecDispersion(Ray rayonCentral, Camera cameraPrincipale, float angleEnDegres)
    {
        float ouverture = Mathf.Tan(angleEnDegres * Mathf.Deg2Rad);
        Vector2 decalage = Random.insideUnitCircle * ouverture;
        Vector3 direction = rayonCentral.direction + cameraPrincipale.transform.right * decalage.x + cameraPrincipale.transform.up * decalage.y;
        return new Ray(rayonCentral.origin, direction.normalized);
    }

    // Plusieurs rayons dispersés dans un cône. Les plombs d'un même ennemi s'additionnent en un seul coup.
    private void tirerAuFusil()
    {
        Camera cameraPrincipale = Camera.main;
        if (cameraPrincipale == null)
        {
            return;
        }
        Ray rayonCentral = cameraPrincipale.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        float portee = systemeArmes.porteeArme(TypeArme.FusilAPompe);
        float degatsParPlomb = systemeArmes.degatsArme(TypeArme.FusilAPompe);

        List<Sante> ennemisTouches = new List<Sante>();
        List<float> degatsTotaux = new List<float>();

        for (int plomb = 0; plomb < systemeArmes.nombreDePlombsDuFusil(); plomb++)
        {
            Ray rayonPlomb = rayonAvecDispersion(rayonCentral, cameraPrincipale, systemeArmes.angleDuConeDuFusil());

            Sante santeTouchee = trouverEnnemiTouche(rayonPlomb, portee);
            montrerLaBalle(santeTouchee);
            if (santeTouchee == null)
            {
                continue;
            }

            int positionDansLaListe = ennemisTouches.IndexOf(santeTouchee);
            if (positionDansLaListe < 0)
            {
                ennemisTouches.Add(santeTouchee);
                degatsTotaux.Add(degatsParPlomb);
            }
            else
            {
                degatsTotaux[positionDansLaListe] = degatsTotaux[positionDansLaListe] + degatsParPlomb;
            }
        }

        for (int index = 0; index < ennemisTouches.Count; index++)
        {
            ennemisTouches[index].recevoirDegats(degatsTotaux[index]);
            signalerTouche(ennemisTouches[index], ennemisTouches[index].transform.position + Vector3.up);
        }
    }

    // Le cône part vers le point visé avec un peu de lancer vers le haut : il retombe en cloche
    private void lancerUnCone()
    {
        Camera cameraPrincipale = Camera.main;
        if (cameraPrincipale == null)
        {
            return;
        }

        GameObject cone = null;
        if (systemeArmes.prefabCone != null)
        {
            cone = Instantiate(systemeArmes.prefabCone);
        }
        else
        {
            cone = ProjectileCone.creerCone(null);
        }
        ProjectileCone projectile = cone.GetComponent<ProjectileCone>();
        if (projectile == null)
        {
            projectile = cone.AddComponent<ProjectileCone>();
        }
        if (cone.GetComponent<Rigidbody>() == null)
        {
            cone.AddComponent<Rigidbody>();
        }

        Vector3 directionPlat = cameraPrincipale.transform.forward;
        directionPlat.y = 0f;
        Vector3 depart = transform.position + Vector3.up * 1.4f + directionPlat.normalized * 0.8f;
        cone.transform.position = depart;

        foreach (Collider collisionneurCone in cone.GetComponentsInChildren<Collider>())
        {
            foreach (Collider collisionneurJoueur in GetComponentsInChildren<Collider>())
            {
                Physics.IgnoreCollision(collisionneurCone, collisionneurJoueur);
            }
        }

        Ray rayonCentral = cameraPrincipale.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 pointVise = trouverPointVise(rayonCentral, 60f);
        Vector3 direction = (pointVise - depart).normalized;
        Vector3 vitesseDepart = direction * vitesseDuCone + Vector3.up * lanceVerticale;
        projectile.lancer(vitesseDepart, systemeArmes.degatsArme(TypeArme.LanceCones), systemeArmes.rayonExplosionDuCone());
    }

    // Point touché par le rayon de la caméra (le joueur est ignoré), sinon un point lointain
    private Vector3 trouverPointVise(Ray rayon, float portee)
    {
        RaycastHit[] touches = Physics.RaycastAll(rayon, portee + Vector3.Distance(rayon.origin, transform.position), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float distanceMinimale = float.MaxValue;
        Vector3 pointVise = rayon.origin + rayon.direction * portee;
        foreach (RaycastHit touche in touches)
        {
            if (touche.collider.transform.IsChildOf(transform))
            {
                continue;
            }
            if (touche.distance < distanceMinimale)
            {
                distanceMinimale = touche.distance;
                pointVise = touche.point;
            }
        }
        return pointVise;
    }

    // Jet continu : un tick toutes les 0.1 s tant qu'on maintient le clic et qu'il reste du slush
    private void gererCanonASlush()
    {
        bool maintientLeClic = Input.GetButton("Fire1");
        if (!maintientLeClic || enRecharge || Camera.main == null)
        {
            arreterJetDeSlush();
            return;
        }
        if (systemeArmes.munitionsActuelles() <= 0)
        {
            arreterJetDeSlush();
            recharger();
            return;
        }

        orienterVersLaCamera();
        placerJetDeSlush();

        if (Time.time >= tempsProchainDeclencheurSlush)
        {
            tempsProchainDeclencheurSlush = Time.time + 0.5f;
            envoyerTrigger("Tir");
        }
        if (Time.time >= tempsProchainTickSlush)
        {
            tempsProchainTickSlush = Time.time + delaiTickSlush;
            systemeArmes.utiliserMunition();
            appliquerSlushDevant();
        }
    }

    private void placerJetDeSlush()
    {
        if (jetDeSlush == null)
        {
            jetDeSlush = EffetsArmes.creerJetDeSlush(transform, systemeArmes.porteeArme(TypeArme.CanonASlush), systemeArmes.angleDuJetDeSlush());
        }
        Transform cameraTransform = Camera.main.transform;
        jetDeSlush.transform.position = transform.position + Vector3.up * 1.3f + cameraTransform.forward * 0.6f;
        jetDeSlush.transform.rotation = Quaternion.LookRotation(cameraTransform.forward, Vector3.up);
        if (!jetDeSlushActif)
        {
            jetDeSlush.Play();
            jetDeSlushActif = true;
            if (SonsDeCombat.instance != null) { SonsDeCombat.instance.demarrerJetDeSlush(); }
        }
    }

    private void arreterJetDeSlush()
    {
        if (jetDeSlushActif && jetDeSlush != null)
        {
            jetDeSlush.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        if (jetDeSlushActif && SonsDeCombat.instance != null) { SonsDeCombat.instance.arreterJetDeSlush(); }
        jetDeSlushActif = false;
    }

    // Tous les ennemis dans le cône devant la caméra : dégâts du tick et ralentissement
    private void appliquerSlushDevant()
    {
        Vector3 origine = transform.position + Vector3.up * 1.3f;
        Vector3 direction = Camera.main.transform.forward;
        float portee = systemeArmes.porteeArme(TypeArme.CanonASlush);
        float angleMaximum = systemeArmes.angleDuJetDeSlush();
        float degats = systemeArmes.degatsArme(TypeArme.CanonASlush);

        Collider[] collisionneursProches = Physics.OverlapSphere(origine, portee);
        List<Sante> ennemisDejaTraites = new List<Sante>();

        foreach (Collider collisionneur in collisionneursProches)
        {
            Sante santeTouchee = collisionneur.GetComponentInParent<Sante>();
            if (santeTouchee == null || santeTouchee.estMort || !santeTouchee.gameObject.CompareTag("Ennemi"))
            {
                continue;
            }
            if (ennemisDejaTraites.Contains(santeTouchee))
            {
                continue;
            }
            ennemisDejaTraites.Add(santeTouchee);

            Vector3 poitrineEnnemi = santeTouchee.transform.position + Vector3.up * 1f;
            if (Vector3.Angle(direction, poitrineEnnemi - origine) > angleMaximum)
            {
                continue;
            }
            if (murEntre(origine, poitrineEnnemi, santeTouchee.transform))
            {
                continue;
            }

            santeTouchee.recevoirDegats(degats);
            signalerTouche(santeTouchee, poitrineEnnemi);
            RalentissementSlush.appliquer(santeTouchee.gameObject, facteurRalentissementSlush, dureeRalentissementSlush);
        }
    }

    private bool murEntre(Vector3 origine, Vector3 cible, Transform ennemi)
    {
        RaycastHit touche;
        if (Physics.Linecast(origine, cible, out touche, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (touche.collider.transform.IsChildOf(ennemi) || touche.collider.transform.IsChildOf(transform))
            {
                return false;
            }
            return true;
        }
        return false;
    }

    // Renvoie l'ennemi vivant touché en premier par le rayon, ou null si un mur (ou rien) vient avant
    private Sante trouverEnnemiTouche(Ray rayon, float portee)
    {
        float longueurRayon = portee + Vector3.Distance(rayon.origin, transform.position);

        RaycastHit[] touches = Physics.RaycastAll(rayon, longueurRayon, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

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

        dernierRayonATouche = aTouche;
        if (!aTouche)
        {
            dernierPointVise = rayon.origin + rayon.direction * longueurRayon;
            derniereNormale = Vector3.zero;
            return null;
        }
        dernierPointVise = plusProcheTouche.point;
        derniereNormale = plusProcheTouche.normal;

        Sante santeTouchee = plusProcheTouche.collider.GetComponentInParent<Sante>();
        if (santeTouchee != null && santeTouchee.gameObject.CompareTag("Ennemi") && !santeTouchee.estMort)
        {
            return santeTouchee;
        }
        return null;
    }

    private void recharger()
    {
        if (systemeArmes == null || enRecharge || !systemeArmes.peutRecharger())
        {
            return;
        }
        coroutineRecharge = StartCoroutine(attendreRecharge());
    }

    private IEnumerator attendreRecharge()
    {
        enRecharge = true;
        armeEnRecharge = systemeArmes.armeEquipee;
        if (SonsDeCombat.instance != null)
        {
            SonsDeCombat.instance.jouerRecharge();
        }

        float duree = dureeRechargePistolet;
        if (armeEnRecharge == TypeArme.FusilAPompe)
        {
            duree = dureeRechargeFusil;
        }
        else if (armeEnRecharge == TypeArme.Mitraillette)
        {
            duree = dureeRechargeMitraillette;
        }
        else if (armeEnRecharge == TypeArme.LanceCones)
        {
            duree = dureeRechargeCones;
        }
        else if (armeEnRecharge == TypeArme.CanonASlush)
        {
            duree = dureeRechargeSlush;
        }
        yield return new WaitForSeconds(duree);

        systemeArmes.remplirChargeur();
        enRecharge = false;
    }

    private void annulerRecharge()
    {
        if (coroutineRecharge != null)
        {
            StopCoroutine(coroutineRecharge);
        }
        enRecharge = false;
    }

    private void envoyerTrigger(string nomTrigger)
    {
        if (animateur != null)
        {
            animateur.SetTrigger(nomTrigger);
        }
    }

    // Un coup bloque la course le temps de l'animation et oublie les clics en trop (sinon le coup rejoue plus tard)
    private void commencerAttaque(string nomTrigger, float duree, bool armeLourde)
    {
        if (animateur != null)
        {
            animateur.ResetTrigger("Frappe");
            animateur.ResetTrigger("Pied");
            animateur.SetTrigger(nomTrigger);
            StopCoroutine("oublierLeCoup");
            StartCoroutine("oublierLeCoup", nomTrigger);
        }
        if (deplacementJoueur != null)
        {
            deplacementJoueur.ralentirPourAttaquer(duree * 1.35f);
        }
        if (SonsDeCombat.instance != null)
        {
            SonsDeCombat.instance.jouerCoupDansLeVide(armeLourde);
        }
    }

    private IEnumerator oublierLeCoup(string nomTrigger)
    {
        yield return new WaitForSeconds(0.15f);
        if (animateur != null)
        {
            animateur.ResetTrigger(nomTrigger);
        }
    }

    private void montrerLaBalle(Sante santeTouchee)
    {
        if (EffetsDeCombat.instance != null)
        {
            EffetsDeCombat.instance.tirerTraceur(pointDeDepartDesBalles(), dernierPointVise, dernierRayonATouche, derniereNormale, santeTouchee != null);
        }
    }

    private void signalerTouche(Sante santeTouchee, Vector3 point)
    {
        if (EffetsDeCombat.instance != null)
        {
            EffetsDeCombat.instance.signalerTouche(santeTouchee, point);
        }
    }

    private Vector3 pointDeDepartDesBalles()
    {
        if (animateur != null && animateur.isHuman)
        {
            Transform mainDroite = animateur.GetBoneTransform(HumanBodyBones.RightHand);
            if (mainDroite != null)
            {
                return mainDroite.position + transform.forward * 0.35f;
            }
        }
        return transform.position + Vector3.up * 1.4f + transform.forward * 0.6f;
    }

    public bool armeAFeuEquipee()
    {
        if (systemeArmes == null)
        {
            return false;
        }
        TypeArme arme = systemeArmes.armeEquipee;
        return arme == TypeArme.Pistolet || arme == TypeArme.FusilAPompe || arme == TypeArme.Mitraillette || arme == TypeArme.LanceCones || arme == TypeArme.CanonASlush;
    }

    public float ouvertureReticuleEnDegres()
    {
        if (systemeArmes == null)
        {
            return 0f;
        }
        TypeArme arme = systemeArmes.armeEquipee;
        if (arme == TypeArme.Mitraillette)
        {
            return dispersionActuelle;
        }
        if (arme == TypeArme.FusilAPompe)
        {
            return systemeArmes.angleDuConeDuFusil();
        }
        if (arme == TypeArme.CanonASlush)
        {
            return systemeArmes.angleDuJetDeSlush() * 0.5f;
        }
        return 0f;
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
