using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Combat du joueur : poing, pied, bâton, pistolet et fusil. À mettre sur JoueurPrincipal.
public class CombatJoueur : MonoBehaviour
{
    [Header("Mains nues")]
    [SerializeField] private float degatsPoing = 15f;
    [SerializeField] private float degatsPied = 25f;
    [Tooltip("Distance devant le joueur où les coups touchent")]
    [SerializeField] [Range(0.5f, 3f)] private float distanceCoup = 1.2f;
    [SerializeField] [Range(0.5f, 3f)] private float rayonCoup = 1.2f;
    [SerializeField] [Range(0.1f, 2f)] private float delaiEntreCoupsDePoing = 0.4f;
    [SerializeField] [Range(0.1f, 2f)] private float delaiApresCoupDePied = 0.7f;
    [Tooltip("Temps avant que le coup touche, pour suivre l'animation")]
    [SerializeField] [Range(0f, 0.5f)] private float delaiAvantImpact = 0.2f;

    [Header("Bâton de hockey")]
    [SerializeField] [Range(0.1f, 2f)] private float delaiEntreCoupsDeBaton = 0.65f;
    [SerializeField] [Range(0f, 0.5f)] private float delaiAvantImpactBaton = 0.25f;

    [Header("Armes à feu")]
    [SerializeField] [Range(0.05f, 1f)] private float delaiEntreTirsPistolet = 0.25f;
    [SerializeField] [Range(0.3f, 2f)] private float delaiEntreTirsFusil = 0.9f;
    [SerializeField] [Range(0.5f, 4f)] private float dureeRechargePistolet = 1.5f;
    [SerializeField] [Range(0.5f, 4f)] private float dureeRechargeFusil = 2.2f;

    [Header("Effets (optionnels)")]
    public ParticleSystem effetDeTir;
    public AudioSource sonDuTir;
    public AudioSource sonDeRecharge;
    public AudioSource sonDuCoup;

    private Animator animateur;
    private Sante santeJoueur;
    private SystemeArmes systemeArmes;
    private bool enRecharge = false;
    private TypeArme armeEnRecharge;
    private float tempsProchainTir;
    private float tempsProchainCoup;
    private Coroutine coroutineRecharge;

    private void Start()
    {
        santeJoueur = GetComponent<Sante>();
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

    private void Update()
    {
        if (GestionnaireJeu.instance != null && (GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu || GestionnaireJeu.instance.interfaceOuverte))
        {
            return;
        }
        if (Time.timeScale == 0f)
        {
            return;
        }
        if (santeJoueur != null && santeJoueur.estMort)
        {
            return;
        }

        TypeArme arme = TypeArme.MainsNues;
        if (systemeArmes != null)
        {
            arme = systemeArmes.armeEquipee;
        }

        // Changer d'arme pendant une recharge l'annule
        if (enRecharge && arme != armeEnRecharge)
        {
            annulerRecharge();
        }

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
        else if (arme == TypeArme.BatonHockey)
        {
            if (Input.GetButtonDown("Fire1"))
            {
                donnerCoupDeBaton();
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
        envoyerTrigger("Frappe");
        jouerSon(sonDuCoup);
        StartCoroutine(frapperApresDelai(delaiAvantImpact, distanceCoup, rayonCoup, degatsPoing));
    }

    private void donnerCoupDePied()
    {
        if (Time.time < tempsProchainCoup)
        {
            return;
        }
        tempsProchainCoup = Time.time + delaiApresCoupDePied;

        orienterVersLaCamera();
        envoyerTrigger("Pied");
        jouerSon(sonDuCoup);
        StartCoroutine(frapperApresDelai(delaiAvantImpact, distanceCoup, rayonCoup, degatsPied));
    }

    // Le bâton touche large : la sphère couvre toute la portée de l'arme
    private void donnerCoupDeBaton()
    {
        if (Time.time < tempsProchainCoup)
        {
            return;
        }
        tempsProchainCoup = Time.time + delaiEntreCoupsDeBaton;

        float portee = systemeArmes.porteeArme(TypeArme.BatonHockey);
        float degats = systemeArmes.degatsArme(TypeArme.BatonHockey);

        orienterVersLaCamera();
        envoyerTrigger("Frappe");
        jouerSon(sonDuCoup);
        StartCoroutine(frapperApresDelai(delaiAvantImpactBaton, portee * 0.4f, portee * 0.6f, degats));
    }

    // On attend un peu pour que le coup touche au bon moment dans l'animation
    private IEnumerator frapperApresDelai(float delai, float distanceCentre, float rayon, float degats)
    {
        yield return new WaitForSeconds(delai);
        frapperDevantLeJoueur(distanceCentre, rayon, degats);
    }

    private void frapperDevantLeJoueur(float distanceCentre, float rayon, float degats)
    {
        Vector3 centreFrappe = transform.position + Vector3.up * 1f + transform.forward * distanceCentre;
        Collider[] collisionneursTouches = Physics.OverlapSphere(centreFrappe, rayon);

        // Un ennemi a parfois plusieurs colliders : on ne le frappe qu'une fois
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

    private void gererArmeAFeu(TypeArme arme)
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            recharger();
        }

        // Le pistolet tire en continu, le fusil coup par coup
        bool veutTirer = false;
        if (arme == TypeArme.Pistolet)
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
            recharger();
            return;
        }

        if (arme == TypeArme.Pistolet)
        {
            tempsProchainTir = Time.time + delaiEntreTirsPistolet;
        }
        else
        {
            tempsProchainTir = Time.time + delaiEntreTirsFusil;
        }
        systemeArmes.utiliserMunition();

        orienterVersLaCamera();
        envoyerTrigger("Tir");
        if (effetDeTir != null)
        {
            effetDeTir.Play();
        }
        jouerSon(sonDuTir);

        if (arme == TypeArme.Pistolet)
        {
            tirerAuPistolet();
        }
        else
        {
            tirerAuFusil();
        }

        // Chargeur vide : recharge automatique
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
        if (santeTouchee != null)
        {
            santeTouchee.recevoirDegats(systemeArmes.degatsArme(TypeArme.Pistolet));
        }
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
        float ouvertureDuCone = Mathf.Tan(systemeArmes.angleDuConeDuFusil() * Mathf.Deg2Rad);

        List<Sante> ennemisTouches = new List<Sante>();
        List<float> degatsTotaux = new List<float>();

        for (int plomb = 0; plomb < systemeArmes.nombreDePlombsDuFusil(); plomb++)
        {
            Vector2 decalage = Random.insideUnitCircle * ouvertureDuCone;
            Vector3 direction = rayonCentral.direction + cameraPrincipale.transform.right * decalage.x + cameraPrincipale.transform.up * decalage.y;
            Ray rayonPlomb = new Ray(rayonCentral.origin, direction.normalized);

            Sante santeTouchee = trouverEnnemiTouche(rayonPlomb, portee);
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
        }
    }

    // Renvoie l'ennemi vivant touché en premier par le rayon, ou null si un mur (ou rien) vient avant
    private Sante trouverEnnemiTouche(Ray rayon, float portee)
    {
        // La caméra est derrière le joueur : on rallonge le rayon de cette distance
        float longueurRayon = portee + Vector3.Distance(rayon.origin, transform.position);
        Debug.DrawRay(rayon.origin, rayon.direction * longueurRayon, Color.red, 1f);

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

        if (!aTouche)
        {
            return null;
        }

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
        jouerSon(sonDeRecharge);

        float duree = dureeRechargePistolet;
        if (armeEnRecharge == TypeArme.FusilAPompe)
        {
            duree = dureeRechargeFusil;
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

    private void jouerSon(AudioSource source)
    {
        if (source != null)
        {
            source.Play();
        }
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
