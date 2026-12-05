using UnityEngine;
using UnityEngine.AI;

// Les 5 types d'ennemis du jeu (du plus faible au plus fort)
public enum TypeEnnemi { ConeTueur, DeneigeurZombie, InspecteurSAAQ, ColBleu, GrandCone }

// Les états dans lesquels un ennemi peut se trouver
public enum EtatEnnemi { Patrouille, Poursuite, Attaque, Mort }

public class IntelligenceEnnemi : MonoBehaviour
{
    [Header("Type d'ennemi")]
    public TypeEnnemi typeEnnemi;
    public bool estActif = true;
    public EtatEnnemi etatEnnemi = EtatEnnemi.Patrouille;

    [Header("Patrouille")]
    // Si la liste est vide, l'ennemi se promène au hasard autour de son point de départ
    public Transform[] pointsDePatrouille;
    [SerializeField][Range(2.0f, 20.0f)] private float rayonErrance = 8.0f;
    [SerializeField][Range(0.0f, 6.0f)] private float tempsAttentePatrouille = 2.0f;

    [Header("Attaque à distance (Inspecteur SAAQ et Grand Cône)")]
    public GameObject prefabProjectile;
    [SerializeField] private Transform pointDeTir;

    [Header("Renforts (Col bleu)")]
    // Si c'est vide, le script cherche le générateur le plus proche
    [SerializeField] private GenerateurEnnemis generateurRenforts;

    // ----- Réglages calculés selon le type (voir appliquerReglagesDuType) -----
    private float vieMaximumType;
    private float vitesseBase;
    private float degats;
    private float porteeAttaque;
    private float porteeTir;
    private float distanceDeDetection;
    private float angleDeVue;
    private float delaiEntreAttaques;
    private float delaiEntreTirs;
    private float distanceIdeale;

    // ----- Références -----
    private NavMeshAgent agent;
    private Sante sante;
    private Animator animateur;
    private Transform joueur;
    private Sante santeJoueur;

    // ----- Variables de fonctionnement -----
    private Vector3 positionDepart;
    private int indexPointDePatrouille;
    private float minuteurAttentePatrouille;
    private float minuteurChemin;
    private float minuteurAttaque;
    private float minuteurTir;
    private float minuteurImpact;
    private bool impactEnAttente;
    private bool tirEnCours;
    private float accelerationNormale;
    private bool avertissementProjectileFait;

    // Charge (Déneigeur zombie et Grand Cône en phase 3)
    private bool chargeEnCours;
    private float minuteurCharge;
    private float minuteurRechargeCharge;
    private float multiplicateurCharge = 1.0f;

    // Col bleu et Grand Cône
    private bool renfortsAppeles;
    private int phaseActuelle = 1;
    private bool introBossDite;
    private bool repliqueMortJoueurDite;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        sante = GetComponent<Sante>();
        animateur = GetComponentInChildren<Animator>();
        positionDepart = transform.position;

        if (agent != null) { accelerationNormale = agent.acceleration; }
        else { Debug.LogWarning("IntelligenceEnnemi : il manque un NavMeshAgent sur " + gameObject.name); }
        if (sante == null) { Debug.LogWarning("IntelligenceEnnemi : il manque le script Sante sur " + gameObject.name); }

        appliquerReglagesDuType();
    }

    private void Start()
    {
        // On règle la vie selon le type (Sante a déjà fini son Awake)
        if (sante != null) { sante.definirVieMaximum(vieMaximumType); }

        // Si l'ennemi n'est pas exactement sur le NavMesh, on le replace sur le point le plus proche
        if (agent != null && agent.enabled && !agent.isOnNavMesh)
        {
            NavMeshHit impactNavMesh;
            if (NavMesh.SamplePosition(transform.position, out impactNavMesh, 5.0f, NavMesh.AllAreas))
            {
                agent.Warp(impactNavMesh.position);
            }
            else
            {
                Debug.LogWarning("IntelligenceEnnemi : " + gameObject.name + " n'est pas sur un NavMesh.");
            }
        }
    }

    // Donne la vitesse, la vie, les dégâts, etc. selon le type d'ennemi
    private void appliquerReglagesDuType()
    {
        switch (typeEnnemi)
        {
            case TypeEnnemi.ConeTueur:
                // Lent, corps à corps
                vieMaximumType = 30.0f;
                vitesseBase = 2.5f;
                degats = 8.0f;
                porteeAttaque = 1.8f;
                porteeTir = 0.0f;
                distanceDeDetection = 12.0f;
                angleDeVue = 120.0f;
                delaiEntreAttaques = 1.5f;
                break;

            case TypeEnnemi.DeneigeurZombie:
                // Charge avec sa pelle
                vieMaximumType = 60.0f;
                vitesseBase = 3.5f;
                degats = 15.0f;
                porteeAttaque = 2.2f;
                porteeTir = 0.0f;
                distanceDeDetection = 15.0f;
                angleDeVue = 120.0f;
                delaiEntreAttaques = 1.8f;
                break;

            case TypeEnnemi.InspecteurSAAQ:
                // Reste à distance et lance des contraventions
                vieMaximumType = 50.0f;
                vitesseBase = 3.0f;
                degats = 10.0f;
                porteeAttaque = 2.0f;
                porteeTir = 16.0f;
                distanceDeDetection = 20.0f;
                angleDeVue = 140.0f;
                delaiEntreAttaques = 2.0f;
                delaiEntreTirs = 2.0f;
                distanceIdeale = 10.0f;
                break;

            case TypeEnnemi.ColBleu:
                // Gros tank lent
                vieMaximumType = 200.0f;
                vitesseBase = 1.8f;
                degats = 25.0f;
                porteeAttaque = 2.5f;
                porteeTir = 0.0f;
                distanceDeDetection = 14.0f;
                angleDeVue = 110.0f;
                delaiEntreAttaques = 2.5f;
                break;

            case TypeEnnemi.GrandCone:
                // Boss : il voit tout autour de lui et ses réglages changent avec la phase
                vieMaximumType = 1000.0f;
                vitesseBase = 3.0f;
                degats = 30.0f;
                porteeAttaque = 3.5f;
                distanceDeDetection = 60.0f;
                angleDeVue = 360.0f;
                delaiEntreAttaques = 2.0f;
                appliquerReglagesDePhase();
                break;
        }

        // L'Inspecteur tourne lui-même vers le joueur, car il recule en le regardant
        if (agent != null)
        {
            agent.updateRotation = (typeEnnemi != TypeEnnemi.InspecteurSAAQ);
        }
    }

    // Réglages du boss qui dépendent de sa phase
    private void appliquerReglagesDePhase()
    {
        switch (phaseActuelle)
        {
            case 1:
                porteeTir = 0.0f;
                break;
            case 2:
                // Phase 2 : il lance des projectiles
                porteeTir = 25.0f;
                delaiEntreTirs = 3.0f;
                break;
            case 3:
                // Phase 3 : il tire plus souvent
                porteeTir = 25.0f;
                delaiEntreTirs = 2.0f;
                break;
        }
    }

    private void Update()
    {
        if (agent == null) { return; }

        // Si l'ennemi est mort, on arrête tout
        if (sante != null && sante.estMort)
        {
            gererMort();
            return;
        }

        if (!estActif)
        {
            arreterAgent();
            return;
        }

        // Si le jeu n'est pas en cours (menu, pause, fin), l'ennemi gèle sur place
        if (jeuEstEnPause())
        {
            if (agent.enabled && agent.isOnNavMesh) { agent.isStopped = true; }
            return;
        }
        if (agent.enabled && agent.isOnNavMesh) { agent.isStopped = false; }

        trouverJoueur();
        mettreAJourMinuteurs();
        verifierPhaseDuBoss();
        verifierRenforts();
        gererImpactDeLAttaque();

        // Distance et ligne de vue vers le joueur
        float distanceJoueur = Mathf.Infinity;
        bool ligneLibre = false;
        bool joueurVivant = false;
        if (joueur != null)
        {
            distanceJoueur = Vector3.Distance(transform.position, joueur.position);
            joueurVivant = (santeJoueur == null || !santeJoueur.estMort);
            ligneLibre = aUneLigneDeVue(distanceJoueur);
        }

        // Le boss se moque du joueur quand celui-ci meurt
        gererMortDuJoueurPourLeBoss(joueurVivant);

        float distanceDePerte = distanceDeDetection * 1.5f;

        switch (etatEnnemi)
        {
            case EtatEnnemi.Patrouille:
                patrouiller();
                if (joueurVivant && detecterJoueur(distanceJoueur, ligneLibre))
                {
                    passerEnPoursuite();
                }
                break;

            case EtatEnnemi.Poursuite:
                // Le joueur est mort ou trop loin : on retourne patrouiller
                if (!joueurVivant || distanceJoueur > distanceDePerte)
                {
                    retournerPatrouiller();
                }
                else
                {
                    poursuivre(distanceJoueur, ligneLibre);
                }
                break;

            case EtatEnnemi.Attaque:
                if (!joueurVivant)
                {
                    retournerPatrouiller();
                }
                else
                {
                    attaquer(distanceJoueur);
                }
                break;
        }

        mettreAJourVitesse();
        mettreAJourAnimateur();
    }

    // ------------------------------------------------------------
    // Préparation
    // ------------------------------------------------------------

    private void trouverJoueur()
    {
        if (joueur != null) { return; }
        GameObject objetJoueur = GameObject.FindGameObjectWithTag("Player");
        if (objetJoueur != null)
        {
            joueur = objetJoueur.transform;
            santeJoueur = objetJoueur.GetComponent<Sante>();
        }
    }

    private void mettreAJourMinuteurs()
    {
        minuteurAttaque -= Time.deltaTime;
        minuteurTir -= Time.deltaTime;
        minuteurChemin -= Time.deltaTime;
        minuteurRechargeCharge -= Time.deltaTime;

        // La charge se termine quand son temps est écoulé
        if (chargeEnCours)
        {
            minuteurCharge -= Time.deltaTime;
            if (minuteurCharge <= 0.0f) { terminerCharge(); }
        }
    }

    private bool jeuEstEnPause()
    {
        return GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu;
    }

    private float pourcentageDeVie()
    {
        if (sante == null || vieMaximumType <= 0.0f) { return 1.0f; }
        return Mathf.Clamp01(sante.pointsDeVieActuels / vieMaximumType);
    }

    private float degatsActuels()
    {
        // Le boss fait 1.5 fois plus de dégâts en phase 3
        if (typeEnnemi == TypeEnnemi.GrandCone && phaseActuelle == 3) { return degats * 1.5f; }
        return degats;
    }

    // ------------------------------------------------------------
    // Détection
    // ------------------------------------------------------------

    // Raycast : est-ce qu'un mur bloque la vue entre l'ennemi et le joueur ?
    private bool aUneLigneDeVue(float distanceJoueur)
    {
        if (distanceJoueur > distanceDeDetection * 1.5f) { return false; }

        Vector3 origine = transform.position + Vector3.up * 1.5f;
        Vector3 cible = joueur.position + Vector3.up * 1.2f;
        Vector3 direction = cible - origine;

        RaycastHit impactRayon;
        if (Physics.Raycast(origine, direction.normalized, out impactRayon, direction.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            // On voit le joueur seulement si le premier objet touché est le joueur
            bool estLeJoueur = impactRayon.collider.CompareTag("Player") || impactRayon.transform == joueur || impactRayon.transform.IsChildOf(joueur);
            return estLeJoueur;
        }
        return true;
    }

    // Détection complète : distance + angle de vue + ligne de vue
    private bool detecterJoueur(float distanceJoueur, bool ligneLibre)
    {
        if (distanceJoueur > distanceDeDetection) { return false; }
        if (!ligneLibre) { return false; }

        // Très près, l'ennemi sent le joueur même dans son dos
        if (distanceJoueur < 2.5f) { return true; }

        Vector3 versJoueur = joueur.position - transform.position;
        versJoueur.y = 0.0f;
        float angle = Vector3.Angle(transform.forward, versJoueur);
        return angle <= angleDeVue / 2.0f;
    }

    private void passerEnPoursuite()
    {
        etatEnnemi = EtatEnnemi.Poursuite;

        // Première réplique du boss quand il voit le joueur
        if (typeEnnemi == TypeEnnemi.GrandCone && !introBossDite)
        {
            introBossDite = true;
            direReplique("Bienvenue sur mon chantier éternel! Ici, on commence des affaires. On les finit jamais! Hé hé hé!");
        }
    }

    private void retournerPatrouiller()
    {
        etatEnnemi = EtatEnnemi.Patrouille;
        minuteurAttentePatrouille = 0.0f;
        impactEnAttente = false;
        arreterAgent();
    }

    // ------------------------------------------------------------
    // Patrouille
    // ------------------------------------------------------------

    private void patrouiller()
    {
        if (!agent.enabled || !agent.isOnNavMesh) { return; }
        if (agent.pathPending) { return; }

        // Est-ce qu'on est arrivé à destination ?
        bool estArrive = !agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.3f;
        if (!estArrive) { return; }

        // On attend un peu avant de repartir
        minuteurAttentePatrouille -= Time.deltaTime;
        if (minuteurAttentePatrouille > 0.0f) { return; }
        minuteurAttentePatrouille = tempsAttentePatrouille;

        choisirProchaineDestination();
    }

    private void choisirProchaineDestination()
    {
        if (pointsDePatrouille != null && pointsDePatrouille.Length > 0)
        {
            // On va au prochain point de la liste, puis on recommence au début
            Transform point = pointsDePatrouille[indexPointDePatrouille];
            indexPointDePatrouille = (indexPointDePatrouille + 1) % pointsDePatrouille.Length;
            if (point != null) { definirDestination(point.position, true); }
        }
        else
        {
            // Pas de points : on marche vers un endroit au hasard près du départ
            Vector3 positionAleatoire = positionDepart + Random.insideUnitSphere * rayonErrance;
            NavMeshHit impactNavMesh;
            if (NavMesh.SamplePosition(positionAleatoire, out impactNavMesh, 3.0f, NavMesh.AllAreas))
            {
                definirDestination(impactNavMesh.position, true);
            }
        }
    }

    // ------------------------------------------------------------
    // Poursuite
    // ------------------------------------------------------------

    private void poursuivre(float distanceJoueur, bool ligneLibre)
    {
        // L'Inspecteur a son propre comportement : il garde ses distances
        if (typeEnnemi == TypeEnnemi.InspecteurSAAQ)
        {
            comportementADistance(distanceJoueur, ligneLibre);
            return;
        }

        verifierCharge(distanceJoueur, ligneLibre);

        // Assez près : on attaque au corps à corps
        if (distanceJoueur <= porteeAttaque)
        {
            etatEnnemi = EtatEnnemi.Attaque;
            return;
        }

        // Le boss (phase 2 et 3) tire quand le joueur est loin
        if (peutTirer(distanceJoueur, ligneLibre))
        {
            lancerAttaque(true);
            etatEnnemi = EtatEnnemi.Attaque;
            return;
        }

        definirDestination(joueur.position, false);
    }

    private bool peutTirer(float distanceJoueur, bool ligneLibre)
    {
        if (porteeTir <= 0.0f) { return false; }
        if (minuteurTir > 0.0f || impactEnAttente || chargeEnCours) { return false; }
        if (!ligneLibre) { return false; }
        return distanceJoueur <= porteeTir && distanceJoueur > porteeAttaque * 1.5f;
    }

    // Inspecteur SAAQ : reste à environ 10 m et lance des contraventions
    private void comportementADistance(float distanceJoueur, bool ligneLibre)
    {
        // Il regarde le joueur s'il le voit, sinon il regarde où il marche
        if (ligneLibre)
        {
            tournerVersPosition(joueur.position);
        }
        else if (agent.velocity.sqrMagnitude > 0.1f)
        {
            tournerVersPosition(transform.position + agent.velocity);
        }

        if (distanceJoueur < distanceIdeale - 3.0f)
        {
            reculerDuJoueur();
        }
        else if (distanceJoueur > distanceIdeale + 2.0f || !ligneLibre)
        {
            definirDestination(joueur.position, false);
        }
        else
        {
            arreterAgent();
        }

        // Une contravention toutes les 2 secondes
        if (ligneLibre && distanceJoueur <= porteeTir && minuteurTir <= 0.0f && !impactEnAttente)
        {
            lancerAttaque(true);
        }
    }

    private void reculerDuJoueur()
    {
        Vector3 directionOpposee = transform.position - joueur.position;
        directionOpposee.y = 0.0f;
        Vector3 destinationRecul = transform.position + directionOpposee.normalized * 4.0f;

        NavMeshHit impactNavMesh;
        if (NavMesh.SamplePosition(destinationRecul, out impactNavMesh, 3.0f, NavMesh.AllAreas))
        {
            definirDestination(impactNavMesh.position, false);
        }
        else
        {
            // Pas de place pour reculer : on reste là et on tire
            arreterAgent();
        }
    }

    // ------------------------------------------------------------
    // Charge (Déneigeur zombie et Grand Cône en phase 3)
    // ------------------------------------------------------------

    private void verifierCharge(float distanceJoueur, bool ligneLibre)
    {
        if (chargeEnCours || minuteurRechargeCharge > 0.0f || !ligneLibre) { return; }

        if (typeEnnemi == TypeEnnemi.DeneigeurZombie && distanceJoueur < 12.0f)
        {
            // Vitesse x2.5 pendant 1.5 s, puis il doit attendre 4 s avant de recharger
            demarrerCharge(2.5f, 1.5f, 4.0f);
        }
        else if (typeEnnemi == TypeEnnemi.GrandCone && phaseActuelle == 3 && distanceJoueur < 30.0f && distanceJoueur > porteeAttaque)
        {
            demarrerCharge(2.2f, 1.5f, 5.0f);
            if (Random.value < 0.4f) { direReplique("Zone de 30! Moi, je roule à 300!"); }
        }
    }

    private void demarrerCharge(float multiplicateur, float duree, float tempsRecharge)
    {
        chargeEnCours = true;
        multiplicateurCharge = multiplicateur;
        minuteurCharge = duree;
        minuteurRechargeCharge = tempsRecharge;
        // Une forte accélération pour que la charge soit vraiment rapide
        agent.acceleration = accelerationNormale * 4.0f;
    }

    private void terminerCharge()
    {
        chargeEnCours = false;
        multiplicateurCharge = 1.0f;
        if (agent != null) { agent.acceleration = accelerationNormale; }
    }

    // ------------------------------------------------------------
    // Attaque
    // ------------------------------------------------------------

    private void attaquer(float distanceJoueur)
    {
        // On s'arrête et on regarde le joueur pendant l'attaque
        arreterAgent();
        tournerVersPosition(joueur.position);

        // On attend la fin du coup ou du tir en cours
        if (impactEnAttente) { return; }

        // Le joueur s'est éloigné : on le poursuit de nouveau
        if (distanceJoueur > porteeAttaque * 1.3f)
        {
            etatEnnemi = EtatEnnemi.Poursuite;
            return;
        }

        if (minuteurAttaque <= 0.0f)
        {
            lancerAttaque(false);
        }
    }

    // Démarre l'animation et prépare le moment où le coup (ou le tir) touche
    private void lancerAttaque(bool attaqueADistance)
    {
        tirEnCours = attaqueADistance;
        impactEnAttente = true;
        minuteurImpact = 0.4f;

        if (attaqueADistance)
        {
            minuteurTir = delaiEntreTirs;
            if (animateur != null) { animateur.SetTrigger("Tir"); }
        }
        else
        {
            minuteurAttaque = delaiEntreAttaques;
            if (animateur != null) { animateur.SetTrigger("Frappe"); }
        }
    }

    // Quand le petit délai est fini, le coup part vraiment
    private void gererImpactDeLAttaque()
    {
        if (!impactEnAttente) { return; }

        minuteurImpact -= Time.deltaTime;
        if (minuteurImpact > 0.0f) { return; }

        impactEnAttente = false;
        if (tirEnCours) { lancerProjectile(); }
        else { frapperLeJoueur(); }
    }

    private void frapperLeJoueur()
    {
        if (joueur == null || santeJoueur == null) { return; }

        // On refait la mesure : le joueur a peut-être reculé pendant l'animation
        float distanceJoueur = Vector3.Distance(transform.position, joueur.position);
        if (distanceJoueur <= porteeAttaque + 1.0f)
        {
            santeJoueur.recevoirDegats(degatsActuels());
        }
    }

    private void lancerProjectile()
    {
        if (joueur == null) { return; }

        if (prefabProjectile == null)
        {
            if (!avertissementProjectileFait)
            {
                avertissementProjectileFait = true;
                Debug.LogWarning("IntelligenceEnnemi : il manque le prefabProjectile sur " + gameObject.name);
            }
            return;
        }

        // Le projectile part de la main (ou du point de tir) vers la poitrine du joueur
        Vector3 positionTir = transform.position + Vector3.up * 1.2f + transform.forward * 0.8f;
        if (pointDeTir != null) { positionTir = pointDeTir.position; }

        Vector3 cibleVisee = joueur.position + Vector3.up * 1.2f;
        Vector3 directionTir = (cibleVisee - positionTir).normalized;

        GameObject objetProjectile = Instantiate(prefabProjectile, positionTir, Quaternion.LookRotation(directionTir));
        Projectile projectile = objetProjectile.GetComponent<Projectile>();
        if (projectile != null)
        {
            projectile.degats = degatsActuels();
        }
    }

    // ------------------------------------------------------------
    // Col bleu et Grand Cône
    // ------------------------------------------------------------

    // Le Col bleu appelle 2 renforts, une seule fois, sous 50 % de vie
    private void verifierRenforts()
    {
        if (typeEnnemi != TypeEnnemi.ColBleu || renfortsAppeles) { return; }
        if (pourcentageDeVie() >= 0.5f) { return; }

        renfortsAppeles = true;
        GenerateurEnnemis generateur = trouverGenerateurLePlusProche();
        if (generateur != null)
        {
            generateur.faireApparaitreRenforts(transform.position, 2);
        }
        else
        {
            Debug.LogWarning("IntelligenceEnnemi : aucun GenerateurEnnemis trouvé pour les renforts.");
        }
    }

    private GenerateurEnnemis trouverGenerateurLePlusProche()
    {
        // Si on a mis un générateur dans l'Inspector, on l'utilise
        if (generateurRenforts != null) { return generateurRenforts; }

        GenerateurEnnemis[] tousLesGenerateurs = FindObjectsByType<GenerateurEnnemis>(FindObjectsSortMode.None);
        GenerateurEnnemis generateurLePlusProche = null;
        float distanceLaPlusPetite = Mathf.Infinity;

        foreach (GenerateurEnnemis generateur in tousLesGenerateurs)
        {
            float distanceGenerateur = Vector3.Distance(transform.position, generateur.transform.position);
            if (distanceGenerateur < distanceLaPlusPetite)
            {
                distanceLaPlusPetite = distanceGenerateur;
                generateurLePlusProche = generateur;
            }
        }
        return generateurLePlusProche;
    }

    // Le boss change de phase selon sa vie : > 66 %, entre 33 et 66 %, < 33 %
    private void verifierPhaseDuBoss()
    {
        if (typeEnnemi != TypeEnnemi.GrandCone) { return; }

        float pourcentage = pourcentageDeVie();
        int nouvellePhase = 1;
        if (pourcentage <= 0.66f) { nouvellePhase = 2; }
        if (pourcentage < 0.33f) { nouvellePhase = 3; }

        // On ne revient jamais en arrière
        if (nouvellePhase <= phaseActuelle) { return; }

        phaseActuelle = nouvellePhase;
        appliquerReglagesDePhase();

        if (phaseActuelle == 2)
        {
            direReplique("Vous vouliez de la fraîcheur? Je vous en ai donné! Pis gratis!");
        }
        else if (phaseActuelle == 3)
        {
            direReplique("PERSONNE finit les travaux! PERSONNE!");
        }
    }

    private float multiplicateurDePhase()
    {
        if (typeEnnemi != TypeEnnemi.GrandCone) { return 1.0f; }
        if (phaseActuelle == 2) { return 1.35f; }
        if (phaseActuelle == 3) { return 1.6f; }
        return 1.0f;
    }

    // Le boss se moque du joueur une seule fois quand celui-ci meurt
    private void gererMortDuJoueurPourLeBoss(bool joueurVivant)
    {
        if (typeEnnemi != TypeEnnemi.GrandCone || joueur == null) { return; }

        if (joueurVivant)
        {
            repliqueMortJoueurDite = false;
            return;
        }
        if (repliqueMortJoueurDite) { return; }
        repliqueMortJoueurDite = true;

        string[] repliquesMort = new string[4];
        repliquesMort[0] = "Mets ton nom sur la liste d'attente!";
        repliquesMort[1] = "Prochain rendez-vous disponible : 2041!";
        repliquesMort[2] = "Même mes cônes sont plus utiles que toi!";
        repliquesMort[3] = "Reviens quand t'auras ton permis de héros!";
        direReplique(repliquesMort[Random.Range(0, repliquesMort.Length)]);
    }

    private void direReplique(string texte)
    {
        if (BoiteDialogue.instance != null)
        {
            BoiteDialogue.instance.afficherReplique("GRAND CÔNE", texte);
        }
    }

    // ------------------------------------------------------------
    // Déplacement, animation et mort
    // ------------------------------------------------------------

    // Appelle SetDestination seulement si l'agent est bien sur le NavMesh (et pas trop souvent)
    private void definirDestination(Vector3 position, bool forcer)
    {
        if (!agent.enabled || !agent.isOnNavMesh) { return; }
        if (!forcer && minuteurChemin > 0.0f) { return; }

        minuteurChemin = 0.2f;
        agent.SetDestination(position);
    }

    private void arreterAgent()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
        }
    }

    // Tourne doucement vers une position (sans pencher vers le haut ou le bas)
    private void tournerVersPosition(Vector3 position)
    {
        Vector3 direction = position - transform.position;
        direction.y = 0.0f;
        if (direction.sqrMagnitude < 0.001f) { return; }

        Quaternion rotationVoulue = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotationVoulue, 8.0f * Time.deltaTime);
    }

    // Vitesse de l'agent : lente en patrouille, plus rapide en poursuite, très rapide en charge
    private void mettreAJourVitesse()
    {
        float vitesseVoulue = vitesseBase;
        if (etatEnnemi == EtatEnnemi.Patrouille)
        {
            vitesseVoulue = vitesseBase * 0.6f;
        }
        else
        {
            vitesseVoulue = vitesseBase * multiplicateurDePhase() * multiplicateurCharge;
        }
        agent.speed = vitesseVoulue;
    }

    private void mettreAJourAnimateur()
    {
        if (animateur != null)
        {
            animateur.SetFloat("Vitesse", agent.velocity.magnitude);
        }
    }

    private void gererMort()
    {
        if (etatEnnemi == EtatEnnemi.Mort) { return; }

        etatEnnemi = EtatEnnemi.Mort;
        impactEnAttente = false;
        terminerCharge();
        if (agent.enabled && agent.isOnNavMesh) { agent.isStopped = true; }
        if (animateur != null) { animateur.SetFloat("Vitesse", 0.0f); }
    }

    // ------------------------------------------------------------
    // Aide pour tester dans l'éditeur (sélectionner l'ennemi dans la scène)
    // ------------------------------------------------------------

    private void OnDrawGizmosSelected()
    {
        // Hors du mode Play, on calcule les réglages pour que les cercles aient la bonne taille
        if (!Application.isPlaying) { appliquerReglagesDuType(); }

        // Jaune : portée de détection
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, distanceDeDetection);

        // Rouge : portée d'attaque au corps à corps
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, porteeAttaque);

        // Cyan : portée de tir (si l'ennemi peut tirer)
        if (porteeTir > 0.0f)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, porteeTir);
        }

        // Lignes vertes : les deux bords du champ de vision
        Gizmos.color = Color.green;
        Vector3 bordGauche = Quaternion.Euler(0.0f, -angleDeVue / 2.0f, 0.0f) * transform.forward;
        Vector3 bordDroit = Quaternion.Euler(0.0f, angleDeVue / 2.0f, 0.0f) * transform.forward;
        Vector3 hauteurYeux = transform.position + Vector3.up * 1.5f;
        Gizmos.DrawLine(hauteurYeux, hauteurYeux + bordGauche * distanceDeDetection);
        Gizmos.DrawLine(hauteurYeux, hauteurYeux + bordDroit * distanceDeDetection);
    }
}
