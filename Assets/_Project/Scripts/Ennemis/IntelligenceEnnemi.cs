using UnityEngine;
using UnityEngine.AI;

public enum TypeEnnemi { ConeTueur, DeneigeurZombie, InspecteurSAAQ, ColBleu, GrandCone, EliteGrandCone }

public enum EtatEnnemi { Patrouille, Poursuite, Attaque, Mort }

public class IntelligenceEnnemi : MonoBehaviour
{
    private enum ActionEnCours { Aucune, PreparationCoup, PreparationTir, PreparationCharge, Charge, Etourdissement }

    [Header("Type d'ennemi")]
    public TypeEnnemi typeEnnemi;
    public bool estActif = true;
    public bool estEnnemiDeRue = false;
    public EtatEnnemi etatEnnemi = EtatEnnemi.Patrouille;
    public int recompense;

    [Header("Patrouille")]
    public Transform[] pointsDePatrouille;
    [SerializeField][Range(2.0f, 20.0f)] private float rayonErrance = 8.0f;
    [SerializeField][Range(0.0f, 6.0f)] private float tempsAttentePatrouille = 2.0f;

    [Header("Attaque à distance (Inspecteur SAAQ et Grand Cône)")]
    public GameObject prefabProjectile;
    [SerializeField] private Transform pointDeTir;

    [Header("Renforts (Col bleu)")]
    [SerializeField] private GenerateurEnnemis generateurRenforts;

    [Header("Orbite autour du joueur (ennemis sans jeton d'attaque)")]
    [SerializeField][Range(2.0f, 8.0f)] private float distanceOrbiteMinimum = 4.0f;
    [SerializeField][Range(4.0f, 12.0f)] private float distanceOrbiteMaximum = 7.0f;

    private float vieMaximumType;
    private float vitesseBase;
    private float degats;
    private float degatsTir;
    private float dispersionTir;
    private float porteeAttaque;
    private float porteeTir;
    private float distanceDeDetection;
    private float angleDeVue;
    private float delaiEntreAttaques;
    private float delaiEntreTirs;
    private float distanceIdeale;
    private float dureeEtourdissement;
    private float dureePreparationMinimum = 0.4f;
    private float dureePreparationMaximum = 0.6f;
    private float facteurDegatsCharge = 1.3f;
    private float pauseApresChargeReussie;
    private float delaiAvantPremiereAttaque;

    private NavMeshAgent agentNavigation;
    private Sante sante;
    private Animator animateur;
    private bool animateurAParametreTypeArme;
    private bool animateurAParametreLancer;
    private Transform joueur;
    private Sante santeJoueur;

    private Vector3 positionDepart;
    private int indexPointDePatrouille;
    private float minuteurAttentePatrouille;
    private float minuteurChemin;
    private float minuteurAttaque;
    private float minuteurTir;
    private float minuteurRechargeCharge;
    private float minuteurResistanceEtourdissement;
    private float accelerationNormale;
    private bool avertissementProjectileFait;
    private bool poursuiteForcee;

    private ActionEnCours actionEnCours = ActionEnCours.Aucune;
    private float minuteurAction;
    private float dureeAction;
    private float multiplicateurCharge = 1.0f;
    private bool chargeAToucheLeJoueur;
    private Vector3 directionRecul;

    private bool possedeJeton;
    private float minuteurJeton;
    private float sensOrbite = 1.0f;
    private float minuteurSensOrbite;

    private float vieMemorisee;
    private Vector3 dernierePositionJoueur;
    private Vector3 vitesseJoueurEstimee;

    private bool regardeLeJoueur;
    private bool rotationFigee;
    private bool enOrbite;

    private bool renfortsAppeles;
    private bool premiereDetectionFaite;
    private int phaseActuelle = 1;
    private bool introBossDite;
    private bool repliqueMortJoueurDite;

    private void Awake()
    {
        agentNavigation = GetComponent<NavMeshAgent>();
        sante = GetComponent<Sante>();
        animateur = GetComponentInChildren<Animator>();
        positionDepart = transform.position;

        if (agentNavigation != null) { accelerationNormale = agentNavigation.acceleration; }
        else { Debug.LogWarning("IntelligenceEnnemi : il manque un NavMeshAgent sur " + gameObject.name); }
        if (sante == null) { Debug.LogWarning("IntelligenceEnnemi : il manque le script Sante sur " + gameObject.name); }

        trouverParametresDeLAnimateur();
        sensOrbite = (Random.value < 0.5f) ? 1.0f : -1.0f;
        minuteurSensOrbite = Random.Range(3.0f, 6.0f);

        appliquerReglagesDuType();

        if (typeEnnemi != TypeEnnemi.GrandCone && GetComponent<RepliqueEnnemi>() == null)
        {
            gameObject.AddComponent<RepliqueEnnemi>();
        }
    }

    private void Start()
    {
        if (sante != null)
        {
            sante.definirVieMaximum(vieMaximumType);
            vieMemorisee = sante.pointsDeVieActuels;
        }

        if (agentNavigation != null && agentNavigation.enabled && !agentNavigation.isOnNavMesh)
        {
            NavMeshHit impactNavMesh;
            if (NavMesh.SamplePosition(transform.position, out impactNavMesh, 5.0f, NavMesh.AllAreas))
            {
                agentNavigation.Warp(impactNavMesh.position);
            }
            else
            {
                Debug.LogWarning("IntelligenceEnnemi : " + gameObject.name + " n'est pas sur un NavMesh.");
            }
        }

        minuteurAttaque = Random.Range(0.0f, 1.0f);
        minuteurTir = Random.Range(0.8f, Mathf.Max(1.0f, delaiEntreTirs));
        minuteurRechargeCharge = 2.0f;
    }

    private void OnDisable()
    {
        rendreLeJeton();
    }

    // On n'envoie un paramètre à l'Animator que s'il existe, pour éviter les avertissements
    private void trouverParametresDeLAnimateur()
    {
        if (animateur != null && animateur.runtimeAnimatorController == null) { animateur = null; }
        if (animateur == null) { return; }

        foreach (AnimatorControllerParameter parametre in animateur.parameters)
        {
            if (parametre.name == "TypeArme") { animateurAParametreTypeArme = true; }
            if (parametre.name == "Lancer") { animateurAParametreLancer = true; }
        }
    }

    private void appliquerReglagesDuType()
    {
        dureePreparationMinimum = 0.4f;
        dureePreparationMaximum = 0.6f;
        degatsTir = 0.0f;
        porteeTir = 0.0f;
        dispersionTir = 0.0f;
        facteurDegatsCharge = 1.3f;
        pauseApresChargeReussie = 0.0f;
        delaiAvantPremiereAttaque = 0.0f;

        switch (typeEnnemi)
        {
            case TypeEnnemi.ConeTueur:
                vieMaximumType = 30.0f;
                vitesseBase = 2.8f;
                degats = 4.0f;
                porteeAttaque = 1.8f;
                distanceDeDetection = 12.0f;
                angleDeVue = 120.0f;
                delaiEntreAttaques = 2.8f;
                dureeEtourdissement = 0.4f;
                recompense = 10;
                break;

            case TypeEnnemi.DeneigeurZombie:
                vieMaximumType = 70.0f;
                vitesseBase = 3.2f;
                degats = 12.0f;
                porteeAttaque = 2.2f;
                distanceDeDetection = 15.0f;
                angleDeVue = 120.0f;
                delaiEntreAttaques = 2.4f;
                dureeEtourdissement = 0.4f;
                recompense = 20;
                break;

            case TypeEnnemi.InspecteurSAAQ:
                vieMaximumType = 50.0f;
                vitesseBase = 3.0f;
                degats = 0.0f;
                degatsTir = 5.0f;
                dispersionTir = 5.0f;
                porteeAttaque = 2.0f;
                porteeTir = 18.0f;
                distanceDeDetection = 20.0f;
                angleDeVue = 140.0f;
                delaiEntreAttaques = 3.6f;
                delaiEntreTirs = 3.6f;
                distanceIdeale = 10.0f;
                dureeEtourdissement = 0.4f;
                recompense = 25;
                break;

            case TypeEnnemi.ColBleu:
                vieMaximumType = 200.0f;
                vitesseBase = 1.9f;
                degats = 25.0f;
                porteeAttaque = 2.5f;
                distanceDeDetection = 14.0f;
                angleDeVue = 110.0f;
                delaiEntreAttaques = 3.0f;
                dureeEtourdissement = 0.25f;
                dureePreparationMinimum = 0.55f;
                dureePreparationMaximum = 0.6f;
                recompense = 50;
                break;

            case TypeEnnemi.EliteGrandCone:
                vieMaximumType = 450.0f;
                vitesseBase = 2.4f;
                degats = 22.0f;
                porteeAttaque = 2.6f;
                distanceDeDetection = 18.0f;
                angleDeVue = 130.0f;
                delaiEntreAttaques = 2.8f;
                dureeEtourdissement = 0.2f;
                dureePreparationMinimum = 0.7f;
                dureePreparationMaximum = 0.7f;
                facteurDegatsCharge = 1.0f;
                pauseApresChargeReussie = 1.5f;
                delaiAvantPremiereAttaque = 5.0f;
                recompense = 150;
                break;

            case TypeEnnemi.GrandCone:
                vieMaximumType = 2400.0f;
                porteeAttaque = 3.5f;
                distanceDeDetection = 60.0f;
                angleDeVue = 360.0f;
                dureeEtourdissement = 0.0f;
                dureePreparationMinimum = 0.5f;
                dureePreparationMaximum = 0.6f;
                recompense = 500;
                appliquerReglagesDePhase();
                break;
        }

        if (agentNavigation != null)
        {
            agentNavigation.updateRotation = false;
            if (typeEnnemi != TypeEnnemi.InspecteurSAAQ) { agentNavigation.stoppingDistance = porteeAttaque * 0.6f; }
        }
    }

    // Phase 1 : corps à corps. Phase 2 : tirs. Phase 3 : tirs en éventail et charge.
    private void appliquerReglagesDePhase()
    {
        switch (phaseActuelle)
        {
            case 1:
                vitesseBase = 3.0f;
                degats = 14.0f;
                delaiEntreAttaques = 2.4f;
                porteeTir = 0.0f;
                break;
            case 2:
                vitesseBase = 3.5f;
                degats = 16.0f;
                delaiEntreAttaques = 2.2f;
                porteeTir = 22.0f;
                degatsTir = 10.0f;
                dispersionTir = 4.0f;
                delaiEntreTirs = 3.5f;
                break;
            case 3:
                vitesseBase = 4.0f;
                degats = 20.0f;
                delaiEntreAttaques = 2.0f;
                porteeTir = 22.0f;
                degatsTir = 8.0f;
                dispersionTir = 4.0f;
                delaiEntreTirs = 3.2f;
                break;
        }
    }

    private void Update()
    {
        if (agentNavigation == null) { return; }

        if (sante != null && sante.estMort)
        {
            gererMort();
            return;
        }

        if (!estActif)
        {
            annulerAction();
            rendreLeJeton();
            arreterAgent();
            return;
        }

        if (jeuEstEnPause())
        {
            if (agentNavigation.enabled && agentNavigation.isOnNavMesh) { agentNavigation.isStopped = true; }
            return;
        }
        if (agentNavigation.enabled && agentNavigation.isOnNavMesh) { agentNavigation.isStopped = false; }

        trouverJoueur();
        mettreAJourMinuteurs();
        suivreVitesseDuJoueur();
        verifierPhaseDuBoss();
        verifierRenforts();

        regardeLeJoueur = false;
        rotationFigee = false;
        enOrbite = false;

        float distanceJoueur = Mathf.Infinity;
        bool ligneLibre = false;
        bool joueurVivant = false;
        if (joueur != null)
        {
            distanceJoueur = Vector3.Distance(transform.position, joueur.position);
            joueurVivant = (santeJoueur == null || !santeJoueur.estMort);
            ligneLibre = aUneLigneDeVue(distanceJoueur);
        }

        detecterCoupRecu(joueurVivant);
        gererMortDuJoueurPourLeBoss(joueurVivant);

        if (actionEnCours != ActionEnCours.Aucune)
        {
            gererAction(distanceJoueur, joueurVivant);
        }
        else
        {
            gererEtat(distanceJoueur, ligneLibre, joueurVivant);
        }

        mettreAJourRotation();
        mettreAJourVitesse();
        mettreAJourAnimateur();
    }

    private void gererEtat(float distanceJoueur, bool ligneLibre, bool joueurVivant)
    {
        float distanceDePerte = distanceDeDetection * 1.5f;

        if (etatEnnemi == EtatEnnemi.Attaque) { etatEnnemi = EtatEnnemi.Poursuite; }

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
                if (!joueurVivant || (distanceJoueur > distanceDePerte && !poursuiteForcee))
                {
                    retournerPatrouiller();
                }
                else
                {
                    if (distanceJoueur <= distanceDeDetection) { poursuiteForcee = false; }
                    poursuivre(distanceJoueur, ligneLibre);
                }
                break;
        }
    }

    // Prévient l'ennemi : il poursuit le joueur même s'il ne le voit pas encore
    public void alerter()
    {
        poursuiteForcee = true;
        signalerPremiereDetection();
        if (etatEnnemi == EtatEnnemi.Patrouille) { etatEnnemi = EtatEnnemi.Poursuite; }
    }

    private void trouverJoueur()
    {
        if (joueur != null) { return; }
        GameObject objetJoueur = GameObject.FindGameObjectWithTag("Player");
        if (objetJoueur != null)
        {
            joueur = objetJoueur.transform;
            santeJoueur = objetJoueur.GetComponent<Sante>();
            dernierePositionJoueur = joueur.position;
        }
    }

    private void mettreAJourMinuteurs()
    {
        minuteurAttaque -= Time.deltaTime;
        minuteurTir -= Time.deltaTime;
        minuteurChemin -= Time.deltaTime;
        minuteurRechargeCharge -= Time.deltaTime;
        minuteurResistanceEtourdissement -= Time.deltaTime;
        minuteurSensOrbite -= Time.deltaTime;
    }

    // Sert à viser un peu devant le joueur quand il court
    private void suivreVitesseDuJoueur()
    {
        if (joueur == null || Time.deltaTime <= 0.0f) { return; }

        Vector3 vitesseInstantanee = (joueur.position - dernierePositionJoueur) / Time.deltaTime;
        vitesseInstantanee.y = 0.0f;
        vitesseInstantanee = Vector3.ClampMagnitude(vitesseInstantanee, 8.0f);
        vitesseJoueurEstimee = Vector3.Lerp(vitesseJoueurEstimee, vitesseInstantanee, 10.0f * Time.deltaTime);
        dernierePositionJoueur = joueur.position;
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

    private float delaiAvecDifficulte(float delai)
    {
        return delai / Mathf.Max(0.1f, GestionnaireAttaques.multiplicateurDifficulte);
    }

    private void infligerDegatsAuJoueur(float quantite)
    {
        if (santeJoueur == null) { return; }
        santeJoueur.recevoirDegats(quantite * GestionnaireAttaques.multiplicateurDifficulte);
    }

    private bool aUneLigneDeVue(float distanceJoueur)
    {
        if (distanceJoueur > distanceDeDetection * 1.5f) { return false; }

        Vector3 origine = transform.position + Vector3.up * 1.5f;
        Vector3 cible = joueur.position + Vector3.up * 1.2f;
        Vector3 direction = cible - origine;

        RaycastHit impactRayon;
        if (Physics.Raycast(origine, direction.normalized, out impactRayon, direction.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            bool estLeJoueur = impactRayon.collider.CompareTag("Player") || impactRayon.transform == joueur || impactRayon.transform.IsChildOf(joueur);
            return estLeJoueur;
        }
        return true;
    }

    private bool detecterJoueur(float distanceJoueur, bool ligneLibre)
    {
        if (distanceJoueur > distanceDeDetection) { return false; }
        if (!ligneLibre) { return false; }

        if (distanceJoueur < 2.5f) { return true; }

        Vector3 versJoueur = joueur.position - transform.position;
        versJoueur.y = 0.0f;
        float angle = Vector3.Angle(transform.forward, versJoueur);
        return angle <= angleDeVue / 2.0f;
    }

    // L'élite prend son temps avant son premier coup : le joueur voit venir le mini-boss
    private void signalerPremiereDetection()
    {
        if (premiereDetectionFaite) { return; }
        premiereDetectionFaite = true;
        if (delaiAvantPremiereAttaque > 0.0f) { minuteurAttaque = Mathf.Max(minuteurAttaque, delaiAvantPremiereAttaque); }
    }

    private void passerEnPoursuite()
    {
        etatEnnemi = EtatEnnemi.Poursuite;
        signalerPremiereDetection();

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
        poursuiteForcee = false;
        annulerAction();
        rendreLeJeton();
        arreterAgent();
    }

    private void patrouiller()
    {
        if (!agentNavigation.enabled || !agentNavigation.isOnNavMesh) { return; }
        if (agentNavigation.pathPending) { return; }

        bool estArrive = !agentNavigation.hasPath || agentNavigation.remainingDistance <= agentNavigation.stoppingDistance + 0.3f;
        if (!estArrive) { return; }

        minuteurAttentePatrouille -= Time.deltaTime;
        if (minuteurAttentePatrouille > 0.0f) { return; }
        minuteurAttentePatrouille = tempsAttentePatrouille;

        choisirProchaineDestination();
    }

    private void choisirProchaineDestination()
    {
        if (pointsDePatrouille != null && pointsDePatrouille.Length > 0)
        {
            Transform point = pointsDePatrouille[indexPointDePatrouille];
            indexPointDePatrouille = (indexPointDePatrouille + 1) % pointsDePatrouille.Length;
            if (point != null) { definirDestination(point.position, true); }
        }
        else
        {
            Vector3 positionAleatoire = positionDepart + Random.insideUnitSphere * rayonErrance;
            NavMeshHit impactNavMesh;
            if (NavMesh.SamplePosition(positionAleatoire, out impactNavMesh, 3.0f, NavMesh.AllAreas))
            {
                definirDestination(impactNavMesh.position, true);
            }
        }
    }

    private void poursuivre(float distanceJoueur, bool ligneLibre)
    {
        if (typeEnnemi == TypeEnnemi.InspecteurSAAQ)
        {
            comportementADistance(distanceJoueur, ligneLibre);
            return;
        }
        poursuivreAuCorpsACorps(distanceJoueur, ligneLibre);
    }

    // Les ennemis de mêlée doivent avoir un jeton pour attaquer ; les autres tournent autour du joueur
    private void poursuivreAuCorpsACorps(float distanceJoueur, bool ligneLibre)
    {
        bool estBoss = (typeEnnemi == TypeEnnemi.GrandCone);

        if (estBoss && peutTirer(distanceJoueur, ligneLibre))
        {
            commencerPreparation(ActionEnCours.PreparationTir, "Tir");
            return;
        }

        if (essayerDeCharger(distanceJoueur, ligneLibre)) { return; }

        if (!estBoss && !possedeJeton)
        {
            if (distanceJoueur > distanceOrbiteMaximum + 0.5f)
            {
                definirDestination(joueur.position, false);
                return;
            }

            if (minuteurAttaque <= 1.2f && GestionnaireAttaques.demanderJeton(gameObject))
            {
                possedeJeton = true;
                minuteurJeton = 0.0f;
            }
            else
            {
                orbiter(distanceJoueur, distanceOrbiteMinimum, distanceOrbiteMaximum);
                return;
            }
        }

        if (distanceJoueur <= porteeAttaque)
        {
            arreterAgent();
            regardeLeJoueur = true;
            if (minuteurAttaque <= 0.0f) { commencerPreparation(ActionEnCours.PreparationCoup, "Frappe"); }
            return;
        }

        definirDestination(joueur.position, false);

        minuteurJeton += Time.deltaTime;
        if (possedeJeton && minuteurJeton > 6.0f)
        {
            rendreLeJeton();
            minuteurAttaque = 2.0f;
        }
    }

    private bool peutTirer(float distanceJoueur, bool ligneLibre)
    {
        if (porteeTir <= 0.0f || degatsTir <= 0.0f) { return false; }
        if (minuteurTir > 0.0f || !ligneLibre) { return false; }
        return distanceJoueur <= porteeTir && distanceJoueur > porteeAttaque * 1.5f;
    }

    // L'Inspecteur garde ses distances, se déplace de côté et lance des contraventions
    private void comportementADistance(float distanceJoueur, bool ligneLibre)
    {
        if (!ligneLibre)
        {
            definirDestination(joueur.position, false);
            return;
        }

        regardeLeJoueur = true;

        if (peutTirer(distanceJoueur, ligneLibre))
        {
            string declencheur = animateurAParametreLancer ? "Lancer" : "Tir";
            commencerPreparation(ActionEnCours.PreparationTir, declencheur);
            return;
        }

        if (distanceJoueur > distanceIdeale + 3.0f)
        {
            definirDestination(joueur.position, false);
        }
        else
        {
            orbiter(distanceJoueur, distanceIdeale - 2.0f, distanceIdeale + 2.0f);
        }
    }

    // Se déplace de côté autour du joueur en restant entre deux distances
    private void orbiter(float distanceJoueur, float distanceMinimum, float distanceMaximum)
    {
        enOrbite = true;
        regardeLeJoueur = true;

        if (minuteurSensOrbite <= 0.0f)
        {
            sensOrbite = -sensOrbite;
            minuteurSensOrbite = Random.Range(3.0f, 6.0f);
        }
        if (minuteurChemin > 0.0f) { return; }

        Vector3 versEnnemi = transform.position - joueur.position;
        versEnnemi.y = 0.0f;
        if (versEnnemi.sqrMagnitude < 0.01f) { versEnnemi = -transform.forward; }
        Vector3 direction = versEnnemi.normalized;

        Vector3 tangente = Vector3.Cross(Vector3.up, direction) * sensOrbite;
        float distanceVoulue = Mathf.Clamp(distanceJoueur, distanceMinimum, distanceMaximum);
        Vector3 cible = joueur.position + direction * distanceVoulue + tangente * 3.0f;

        NavMeshHit impactNavMesh;
        if (NavMesh.SamplePosition(cible, out impactNavMesh, 2.5f, NavMesh.AllAreas))
        {
            definirDestination(impactNavMesh.position, false);
        }
        else
        {
            sensOrbite = -sensOrbite;
            arreterAgent();
        }
    }

    // Charge en ligne droite du Déneigeur zombie et du Grand Cône (phase 3), annoncée par une préparation
    private bool essayerDeCharger(float distanceJoueur, bool ligneLibre)
    {
        if (minuteurRechargeCharge > 0.0f || !ligneLibre) { return false; }

        bool chargeDuZombie = ((typeEnnemi == TypeEnnemi.DeneigeurZombie || typeEnnemi == TypeEnnemi.EliteGrandCone) && distanceJoueur > 5.0f && distanceJoueur < 12.0f);
        bool chargeDuBoss = (typeEnnemi == TypeEnnemi.GrandCone && phaseActuelle == 3 && distanceJoueur > 6.0f && distanceJoueur < 25.0f);
        if (!chargeDuZombie && !chargeDuBoss) { return false; }

        if (typeEnnemi != TypeEnnemi.GrandCone && !possedeJeton)
        {
            if (!GestionnaireAttaques.demanderJeton(gameObject)) { return false; }
            possedeJeton = true;
            minuteurJeton = 0.0f;
        }

        commencerPreparation(ActionEnCours.PreparationCharge, "Frappe");
        dureeAction = 0.7f;
        minuteurAction = 0.7f;

        if (chargeDuBoss && Random.value < 0.4f) { direReplique("Zone de 30! Moi, je roule à 300!"); }
        return true;
    }

    private void demarrerCharge()
    {
        if (joueur == null || !agentNavigation.enabled || !agentNavigation.isOnNavMesh)
        {
            actionEnCours = ActionEnCours.Aucune;
            return;
        }

        float vitesseDeCharge = 6.4f;
        float dureeDeCharge = 1.3f;
        if (typeEnnemi == TypeEnnemi.GrandCone)
        {
            vitesseDeCharge = 7.2f;
            dureeDeCharge = 1.5f;
        }

        Vector3 direction = joueur.position - transform.position;
        direction.y = 0.0f;
        float distanceJoueur = direction.magnitude;
        direction = direction.normalized;
        float longueurCharge = Mathf.Min(vitesseDeCharge * dureeDeCharge, distanceJoueur + 4.0f);

        NavMeshHit impactNavMesh;
        if (!NavMesh.SamplePosition(transform.position + direction * longueurCharge, out impactNavMesh, 3.0f, NavMesh.AllAreas))
        {
            actionEnCours = ActionEnCours.Aucune;
            minuteurRechargeCharge = 2.0f;
            return;
        }

        actionEnCours = ActionEnCours.Charge;
        minuteurAction = dureeDeCharge;
        chargeAToucheLeJoueur = false;
        multiplicateurCharge = vitesseDeCharge / Mathf.Max(0.1f, vitesseBase);
        agentNavigation.acceleration = accelerationNormale * 4.0f;
        agentNavigation.SetDestination(impactNavMesh.position);
        etatEnnemi = EtatEnnemi.Poursuite;
    }

    private void gererCharge(float distanceJoueur)
    {
        if (!chargeAToucheLeJoueur && joueur != null && distanceJoueur <= porteeAttaque + 0.3f)
        {
            Vector3 versJoueur = joueur.position - transform.position;
            versJoueur.y = 0.0f;
            if (Vector3.Angle(transform.forward, versJoueur) <= 80.0f)
            {
                chargeAToucheLeJoueur = true;
                infligerDegatsAuJoueur(degats * facteurDegatsCharge);
                terminerCharge(true);
                return;
            }
        }

        bool arriveAuBout = agentNavigation.enabled && agentNavigation.isOnNavMesh && !agentNavigation.pathPending && agentNavigation.remainingDistance <= 0.5f;
        if (minuteurAction <= 0.0f || arriveAuBout) { terminerCharge(false); }
    }

    private void terminerCharge(bool aTouche)
    {
        actionEnCours = ActionEnCours.Aucune;
        multiplicateurCharge = 1.0f;
        if (agentNavigation != null) { agentNavigation.acceleration = accelerationNormale; }
        minuteurRechargeCharge = (typeEnnemi == TypeEnnemi.GrandCone) ? 7.0f : 6.0f;
        arreterAgent();

        if (aTouche)
        {
            minuteurAttaque = delaiAvecDifficulte(delaiEntreAttaques) + pauseApresChargeReussie;
            rendreLeJeton();
        }
        else
        {
            minuteurAttaque = Mathf.Max(minuteurAttaque, 0.8f);
        }
    }

    // L'ennemi s'arrête, se tourne vers le joueur, joue l'animation, puis l'impact a lieu à la fin
    private void commencerPreparation(ActionEnCours action, string declencheur)
    {
        actionEnCours = action;
        dureeAction = Random.Range(dureePreparationMinimum, dureePreparationMaximum);
        minuteurAction = dureeAction;
        etatEnnemi = EtatEnnemi.Attaque;

        arreterAgent();
        if (agentNavigation.enabled && agentNavigation.isOnNavMesh) { agentNavigation.velocity = Vector3.zero; }
        if (animateur != null) { animateur.SetTrigger(declencheur); }
    }

    private void gererAction(float distanceJoueur, bool joueurVivant)
    {
        if (joueur == null || !joueurVivant)
        {
            retournerPatrouiller();
            return;
        }

        minuteurAction -= Time.deltaTime;

        switch (actionEnCours)
        {
            case ActionEnCours.PreparationCoup:
            case ActionEnCours.PreparationTir:
            case ActionEnCours.PreparationCharge:
                arreterAgent();
                regardeLeJoueur = true;
                rotationFigee = (minuteurAction < dureeAction * 0.35f);
                if (minuteurAction <= 0.0f) { terminerPreparation(); }
                break;

            case ActionEnCours.Charge:
                gererCharge(distanceJoueur);
                break;

            case ActionEnCours.Etourdissement:
                gererEtourdissement();
                break;
        }
    }

    private void terminerPreparation()
    {
        ActionEnCours actionTerminee = actionEnCours;

        if (actionTerminee == ActionEnCours.PreparationCharge)
        {
            demarrerCharge();
            return;
        }

        actionEnCours = ActionEnCours.Aucune;
        etatEnnemi = EtatEnnemi.Poursuite;

        if (actionTerminee == ActionEnCours.PreparationCoup)
        {
            frapperLeJoueur();
            minuteurAttaque = delaiAvecDifficulte(delaiEntreAttaques);
            rendreLeJeton();
        }
        else
        {
            lancerProjectiles();
            minuteurTir = delaiAvecDifficulte(delaiEntreTirs);
        }
    }

    // Le coup touche seulement si le joueur est encore à portée et devant l'ennemi
    private void frapperLeJoueur()
    {
        if (joueur == null) { return; }

        Vector3 versJoueur = joueur.position - transform.position;
        versJoueur.y = 0.0f;
        bool estAPortee = versJoueur.magnitude <= porteeAttaque + 0.4f;
        bool estDevant = Vector3.Angle(transform.forward, versJoueur) <= 65.0f;

        if (estAPortee && estDevant)
        {
            infligerDegatsAuJoueur(degats);
        }
    }

    // Tir avec un peu de prédiction et de la dispersion ; le Grand Cône en phase 3 tire en éventail
    private void lancerProjectiles()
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

        Vector3 positionTir = transform.position + Vector3.up * 1.2f + transform.forward * 0.8f;
        if (pointDeTir != null) { positionTir = pointDeTir.position; }

        float vitesseProjectile = 20.0f;
        Projectile modeleProjectile = prefabProjectile.GetComponent<Projectile>();
        if (modeleProjectile != null) { vitesseProjectile = Mathf.Max(1.0f, modeleProjectile.vitesse); }

        Vector3 cibleVisee = joueur.position + Vector3.up * 1.2f;
        float tempsDeVol = Vector3.Distance(positionTir, cibleVisee) / vitesseProjectile;
        Vector3 decalagePrediction = Vector3.ClampMagnitude(vitesseJoueurEstimee * tempsDeVol * 0.5f, 3.0f);
        Vector3 directionTir = (cibleVisee + decalagePrediction - positionTir).normalized;

        int nombreProjectiles = 1;
        if (typeEnnemi == TypeEnnemi.GrandCone && phaseActuelle == 3) { nombreProjectiles = 3; }

        for (int index = 0; index < nombreProjectiles; index++)
        {
            float decalageEventail = (index - (nombreProjectiles - 1) / 2.0f) * 14.0f;
            float erreurHorizontale = Random.Range(-dispersionTir, dispersionTir);
            float erreurVerticale = Random.Range(-dispersionTir, dispersionTir) * 0.4f;

            Quaternion rotationTir = Quaternion.LookRotation(directionTir) * Quaternion.Euler(erreurVerticale, erreurHorizontale + decalageEventail, 0.0f);
            GameObject objetProjectile = Instantiate(prefabProjectile, positionTir, rotationTir);
            Projectile projectile = objetProjectile.GetComponent<Projectile>();
            if (projectile != null) { projectile.degats = degatsTir; }
        }
    }

    // Une baisse de vie = un coup reçu : recul et étourdissement courts
    private void detecterCoupRecu(bool joueurVivant)
    {
        if (sante == null) { return; }

        float vieActuelle = sante.pointsDeVieActuels;
        bool aEteTouche = vieActuelle < vieMemorisee - 0.01f;
        vieMemorisee = vieActuelle;
        if (!aEteTouche || sante.estMort) { return; }

        if (etatEnnemi == EtatEnnemi.Patrouille && joueurVivant)
        {
            alerter();
        }

        if (dureeEtourdissement <= 0.0f || minuteurResistanceEtourdissement > 0.0f) { return; }
        if (actionEnCours == ActionEnCours.Etourdissement) { return; }

        annulerAction();
        rendreLeJeton();
        minuteurAttaque = Mathf.Max(minuteurAttaque, 0.6f);

        directionRecul = -transform.forward;
        if (joueur != null)
        {
            directionRecul = transform.position - joueur.position;
            directionRecul.y = 0.0f;
            if (directionRecul.sqrMagnitude > 0.001f) { directionRecul = directionRecul.normalized; }
        }

        actionEnCours = ActionEnCours.Etourdissement;
        dureeAction = dureeEtourdissement;
        minuteurAction = dureeEtourdissement;
        if (etatEnnemi == EtatEnnemi.Patrouille) { etatEnnemi = EtatEnnemi.Poursuite; }
    }

    private void gererEtourdissement()
    {
        arreterAgent();
        rotationFigee = true;

        float progression = Mathf.Clamp01(minuteurAction / Mathf.Max(0.01f, dureeAction));
        if (agentNavigation.enabled && agentNavigation.isOnNavMesh)
        {
            agentNavigation.Move(directionRecul * 3.5f * progression * Time.deltaTime);
        }

        if (minuteurAction <= 0.0f)
        {
            actionEnCours = ActionEnCours.Aucune;
            minuteurResistanceEtourdissement = 1.0f;
        }
    }

    // Arrête l'action en cours (préparation, charge ou étourdissement)
    private void annulerAction()
    {
        actionEnCours = ActionEnCours.Aucune;
        multiplicateurCharge = 1.0f;
        if (agentNavigation != null) { agentNavigation.acceleration = accelerationNormale; }
        if (etatEnnemi == EtatEnnemi.Attaque) { etatEnnemi = EtatEnnemi.Poursuite; }
    }

    private void rendreLeJeton()
    {
        possedeJeton = false;
        GestionnaireAttaques.rendreJeton(gameObject);
    }

    // Le Col bleu et l'élite appellent 2 renforts, une seule fois, sous 50 % de vie
    private void verifierRenforts()
    {
        if ((typeEnnemi != TypeEnnemi.ColBleu && typeEnnemi != TypeEnnemi.EliteGrandCone) || renfortsAppeles) { return; }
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

        if (nouvellePhase <= phaseActuelle) { return; }

        phaseActuelle = nouvellePhase;
        appliquerReglagesDePhase();
        minuteurTir = 1.5f;
        minuteurAttaque = Mathf.Max(minuteurAttaque, 1.0f);

        if (phaseActuelle == 2)
        {
            direReplique("Vous vouliez de la fraîcheur? Je vous en ai donné! Pis gratis!");
        }
        else if (phaseActuelle == 3)
        {
            direReplique("PERSONNE finit les travaux! PERSONNE!");
        }
    }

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

    // Appelle SetDestination seulement si l'agentNavigation est bien sur le NavMesh (et pas trop souvent)
    private void definirDestination(Vector3 position, bool forcer)
    {
        if (!agentNavigation.enabled || !agentNavigation.isOnNavMesh) { return; }
        if (!forcer && minuteurChemin > 0.0f) { return; }

        minuteurChemin = 0.2f;
        agentNavigation.SetDestination(position);
    }

    private void arreterAgent()
    {
        if (agentNavigation != null && agentNavigation.enabled && agentNavigation.isOnNavMesh)
        {
            agentNavigation.ResetPath();
        }
    }

    private void tournerVersPosition(Vector3 position)
    {
        Vector3 direction = position - transform.position;
        direction.y = 0.0f;
        if (direction.sqrMagnitude < 0.001f) { return; }

        Quaternion rotationVoulue = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotationVoulue, 8.0f * Time.deltaTime);
    }

    private void mettreAJourRotation()
    {
        if (rotationFigee) { return; }

        if (regardeLeJoueur && joueur != null)
        {
            tournerVersPosition(joueur.position);
        }
        else if (agentNavigation.enabled && agentNavigation.velocity.sqrMagnitude > 0.05f)
        {
            tournerVersPosition(transform.position + agentNavigation.velocity);
        }
    }

    private void mettreAJourVitesse()
    {
        float vitesseVoulue = vitesseBase;
        if (etatEnnemi == EtatEnnemi.Patrouille) { vitesseVoulue = vitesseBase * 0.6f; }
        else if (enOrbite) { vitesseVoulue = vitesseBase * 0.8f; }
        else { vitesseVoulue = vitesseBase * multiplicateurCharge; }
        agentNavigation.speed = vitesseVoulue;
    }

    private void mettreAJourAnimateur()
    {
        if (animateur == null) { return; }

        float vitesseActuelle = agentNavigation.enabled ? agentNavigation.velocity.magnitude : 0.0f;
        animateur.SetFloat("Vitesse", vitesseActuelle);
        if (animateurAParametreTypeArme) { animateur.SetInteger("TypeArme", 0); }
    }

    private void gererMort()
    {
        if (etatEnnemi == EtatEnnemi.Mort) { return; }

        annulerAction();
        etatEnnemi = EtatEnnemi.Mort;
        rendreLeJeton();
        if (agentNavigation.enabled && agentNavigation.isOnNavMesh) { agentNavigation.isStopped = true; }
        if (animateur != null) { animateur.SetFloat("Vitesse", 0.0f); }
    }

    public void direRepliqueDeMort()
    {
        if (typeEnnemi == TypeEnnemi.GrandCone) { direReplique("Hé hé hé… hé… hé… …prends un numéro."); }
    }

    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) { appliquerReglagesDuType(); }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, distanceDeDetection);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, porteeAttaque);

        if (porteeTir > 0.0f)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, porteeTir);
        }

        Gizmos.color = Color.green;
        Vector3 bordGauche = Quaternion.Euler(0.0f, -angleDeVue / 2.0f, 0.0f) * transform.forward;
        Vector3 bordDroit = Quaternion.Euler(0.0f, angleDeVue / 2.0f, 0.0f) * transform.forward;
        Vector3 hauteurYeux = transform.position + Vector3.up * 1.5f;
        Gizmos.DrawLine(hauteurYeux, hauteurYeux + bordGauche * distanceDeDetection);
        Gizmos.DrawLine(hauteurYeux, hauteurYeux + bordDroit * distanceDeDetection);
    }
}
