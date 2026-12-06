using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DonneesMission
{
    public string nom;
    public string personnageBriefing;
    [TextArea(2, 5)] public string repliqueDebut;
    [TextArea(2, 5)] public string repliqueEnCours;
    [TextArea(2, 5)] public string repliqueFin;
    public string objectif;
    public int nombreEnnemisAVaincre;
    public Transform marqueur;
    public Clocher clocherAssocie;
    public GenerateurEnnemis generateur;
    public bool estTerminee;
}

public enum EtapeTutoriel { Saut, ApresSaut, Magasin, SuperSaut, SuperCourse, Fin }

// Gère les 6 missions (numérotées de 1 à 6). missionActuelle vaut -1 quand aucune mission n'est en cours.
public class GestionnaireMissions : MonoBehaviour
{
    public static GestionnaireMissions instance;

    [Header("Missions (6)")]
    public DonneesMission[] missions;

    [Header("Réglages")]
    [SerializeField][Range(0.0f, 10.0f)] private float delaiAvantMission1 = 2.0f;
    [SerializeField][Range(0.0f, 10.0f)] private float delaiAvantVictoire = 4.0f;

    [Header("Récompenses et difficulté (index 0 = mission 1)")]
    [SerializeField] private int[] recompensesEnArgent = new int[] { 0, 200, 250, 300, 400, 0 };
    [SerializeField] private float[] difficulteParMission = new float[] { 0.8f, 0.8f, 0.9f, 1.0f, 1.1f, 1.2f };

    [Header("Tutoriel")]
    [SerializeField][Range(2.0f, 10.0f)] private float hauteurSuperSaut = 4.0f;
    [SerializeField][Range(2.0f, 15.0f)] private float distanceArriveeMarqueur = 6.0f;

    public int missionActuelle = -1;

    private int ennemisVaincus;
    private bool repliqueEnCoursAffichee;
    private bool mission1Lancee;
    private float tempsDepuisDebutJeu;
    private List<GameObject> ennemisDejaComptes = new List<GameObject>();

    private EtapeTutoriel etapeTutoriel;
    private float minuterieTutoriel;
    private string objectifTutoriel = "Saute (Espace)";
    private float hauteurDecollage;
    private bool mesureDuSautEnCours;
    private float tempsDepuisDecollage;

    private AffichageJoueur affichageJoueur;
    private GameObject joueur;
    private Rigidbody rigidBodyJoueur;

    private string repliqueSautRate = "C'était un saut, ça? J'ai vu des nids-de-poule plus ambitieux.";
    private string repliqueSuperSaut = "Félicitations. Tu sautes plus haut que les loyers à Montréal. Pis c'est pas peu dire.";
    private string repliqueSuperVitesse = "Pis maintenant tu cours plus vite qu'un col bleu qui entend « heures supplémentaires »… dans l'autre sens.";
    private string repliquePurificationGinette = "Merci Seigneur! Pis merci à toi aussi, j'imagine.";
    private string repliquePurificationMaitre = "Nouveau pouvoir débloqué. Essaie-le pas sur les touristes. … Bon, juste un peu.";
    private string repliqueVictoireJoueur = "Bonne Saint-Jean, gang!";

    // On teste aussi la version avec le suffixe « .001 » (voir chercherObjetParNom)
    private string[] nomsMarqueurs = new string[]
    {
        "MissionMarker_M1_Tutoriel",
        "MissionMarker_M2_Fraude_SAAQ",
        "MissionMarker_M3_Depanneur",
        "MissionMarker_M4_Chantier_MTQ",
        "MissionMarker_M5_Demenagement",
        "MissionMarker_M6_Dernier_Clocher"
    };

    void Reset()
    {
        remplirMissionsParDefaut();
    }

    void Awake()
    {
        instance = this;

        if (missions == null || missions.Length == 0)
        {
            remplirMissionsParDefaut();
        }

        foreach (DonneesMission mission in missions)
        {
            mission.estTerminee = false;
        }
    }

    void Start()
    {
        trouverReferencesDeLaScene();
        desactiverTousLesGenerateurs();
    }

    void Update()
    {
        if (!leJeuEstEnCours()) { return; }

        ZoneBugDecor.verifierChuteGlobale();

        if (!mission1Lancee)
        {
            tempsDepuisDebutJeu += Time.deltaTime;
            if (tempsDepuisDebutJeu >= delaiAvantMission1)
            {
                commencerMission(1);
            }
        }

        if (missionActuelle == 1)
        {
            mettreAJourTutoriel();
        }
    }

    public void remplirMissionsParDefaut()
    {
        missions = new DonneesMission[6];

        missions[0] = creerMission("Tutoriel", "MAÎTRE DU JEU",
            "Règle numéro un de la matrice : tout est possible. Règle numéro deux : rien marche comme prévu. Règle numéro trois : lis jamais les règles. Saute.",
            "",
            "Les clochers, là-bas. Chacun cache un pouvoir. Le Grand Cône les a contaminés. Va me nettoyer ça. Pis essuie tes pieds en rentrant.",
            "Tutoriel : saute (Espace)", 0);

        missions[1] = creerMission("Fraude à la SAAQ", "TI-GUY",
            "Président! C'est Ti-Guy, en direct de mon sous-sol, entre la sécheuse pis ma collection de cartes de hockey! La SAAQ imprime des faux permis pour le Grand Cône. Va fermer la photocopieuse… à coups de poing.",
            "Petit conseil : les inspecteurs ont peur d'une seule chose. Un citoyen qui a tous ses papiers. Fait que t'es dans marde.",
            "Mesdames et messieurs, le président vient de régler la SAAQ en dix minutes. Un miracle. Le Vatican est sur l'autre ligne.",
            "Vaincre les inspecteurs de la SAAQ", 5);

        missions[2] = creerMission("Prise du dépanneur", "STEVE",
            "Mon dépanneur, c'est sacré, mon gars. Y'ont volé ma caisse de 24, mes gratteux pis mon chien en plastique. Le chien, je m'en fous. Le 24, c'est ma famille.",
            "Brise rien! … Bon, brise juste les affaires des autres.",
            "T'es mon héros. Prends un sac de chips. Pas celles-là. Celles-là sont à moi. Pis celles-là sont expirées depuis 2029. Prends celles-là.",
            "Reprendre le dépanneur de Steve", 6);

        missions[3] = creerMission("Chantier éternel du MTQ", "GINETTE",
            "Ça fait deux ans que le chantier est là. Pas un ouvrier a bougé. Y'en a un qui est rendu une statue, pis honnêtement, y travaille plus qu'avant. Va débloquer le clocher en arrière des cônes.",
            "Fais attention à mon divan! Je l'ai mis dans le chantier pour le garder au frais.",
            "Mon doux, t'as fini un chantier au Québec? Appelle les journaux! Appelle ta mère!",
            "Débloquer le chantier du MTQ", 6);

        missions[4] = creerMission("Déménagement du 1er juillet", "GINETTE",
            "Mon divan vaut plus cher que ton char, fais attention! Les cols bleus bloquent l'escalier en colimaçon. Trois étages. Pas d'ascenseur. Bienvenue au Plateau.",
            "Tourne-le! Non, de l'autre bord! PIVOT! PIVOT!",
            "Le divan passe pas dans la porte? Pas grave, on va le laisser sur le balcon. Comme tout le monde.",
            "Dégager l'escalier des cols bleus", 8);

        missions[5] = creerMission("Le dernier clocher", "MAÎTRE DU JEU",
            "C'est le moment, Président. Le Grand Cône t'attend en haut. Je te dirais bonne chance, mais j'ai vu comment tu joues.",
            "",
            "",
            "Vaincre le Grand Cône", 1);
    }

    private DonneesMission creerMission(string nom, string personnage, string repliqueDebut, string repliqueEnCours, string repliqueFin, string objectif, int nombreEnnemis)
    {
        DonneesMission nouvelleMission = new DonneesMission();
        nouvelleMission.nom = nom;
        nouvelleMission.personnageBriefing = personnage;
        nouvelleMission.repliqueDebut = repliqueDebut;
        nouvelleMission.repliqueEnCours = repliqueEnCours;
        nouvelleMission.repliqueFin = repliqueFin;
        nouvelleMission.objectif = objectif;
        nouvelleMission.nombreEnnemisAVaincre = nombreEnnemis;
        nouvelleMission.estTerminee = false;
        return nouvelleMission;
    }

    // GameObject.Find ne trouve que les objets actifs de la scène
    private void trouverReferencesDeLaScene()
    {
        for (int index = 0; index < missions.Length && index < nomsMarqueurs.Length; index++)
        {
            DonneesMission mission = missions[index];

            if (mission.marqueur == null)
            {
                GameObject objetMarqueur = chercherObjetParNom(nomsMarqueurs[index]);
                if (objetMarqueur != null) { mission.marqueur = objetMarqueur.transform; }
            }

            if (mission.clocherAssocie == null && index >= 1 && index <= 4)
            {
                GameObject objetClocher = chercherObjetParNom("MissionMarker_M" + (index + 1) + "_Clocher");
                if (objetClocher != null) { mission.clocherAssocie = objetClocher.GetComponentInChildren<Clocher>(true); }
            }

            if (mission.generateur == null && mission.marqueur != null)
            {
                mission.generateur = mission.marqueur.GetComponentInChildren<GenerateurEnnemis>(true);
            }
        }
    }

    private GameObject chercherObjetParNom(string nomObjet)
    {
        GameObject objetTrouve = GameObject.Find(nomObjet);
        if (objetTrouve == null)
        {
            objetTrouve = GameObject.Find(nomObjet + ".001");
        }
        return objetTrouve;
    }

    private void desactiverTousLesGenerateurs()
    {
        foreach (DonneesMission mission in missions)
        {
            if (mission.generateur != null) { mission.generateur.desactiver(); }
        }
    }

    public bool missionEstDisponible(int numeroMission)
    {
        if (!numeroEstValide(numeroMission)) { return false; }
        if (missionActuelle != -1) { return false; }
        if (missions[numeroMission - 1].estTerminee) { return false; }
        if (numeroMission > 1 && !missions[numeroMission - 2].estTerminee) { return false; }
        return true;
    }

    public string nomMission(int numeroMission)
    {
        if (!numeroEstValide(numeroMission)) { return ""; }
        return missions[numeroMission - 1].nom;
    }

    public int ennemisRestants()
    {
        if (!numeroEstValide(missionActuelle)) { return 0; }
        int restants = missions[missionActuelle - 1].nombreEnnemisAVaincre - ennemisVaincus;
        if (restants < 0) { restants = 0; }
        return restants;
    }

    public bool clocherEstActif(Clocher clocher)
    {
        if (!numeroEstValide(missionActuelle)) { return false; }
        return missions[missionActuelle - 1].clocherAssocie == clocher;
    }

    public void commencerMission(int numeroMission)
    {
        if (!missionEstDisponible(numeroMission)) { return; }

        DonneesMission mission = missions[numeroMission - 1];
        missionActuelle = numeroMission;
        ennemisVaincus = 0;
        repliqueEnCoursAffichee = false;
        ennemisDejaComptes.Clear();

        if (numeroMission == 1)
        {
            mission1Lancee = true;
            etapeTutoriel = EtapeTutoriel.Saut;
            minuterieTutoriel = 0.0f;
            objectifTutoriel = "Saute (Espace)";
            mesureDuSautEnCours = false;
        }

        if (numeroMission - 1 < difficulteParMission.Length)
        {
            GestionnaireAttaques.multiplicateurDifficulte = difficulteParMission[numeroMission - 1];
        }

        trouverReferencesDeLaScene();

        if (mission.generateur != null) { mission.generateur.activer(); }

        dire(mission.personnageBriefing, mission.repliqueDebut);
        afficherObjectif();
    }

    public void ennemiElimine(GameObject ennemi)
    {
        if (ennemi == null) { return; }
        if (!numeroEstValide(missionActuelle)) { return; }
        if (missionActuelle == 1) { return; }
        if (ennemisDejaComptes.Contains(ennemi)) { return; }

        // Mission 6 : seul le Grand Cône compte
        if (missionActuelle == 6)
        {
            IntelligenceEnnemi intelligence = ennemi.GetComponent<IntelligenceEnnemi>();
            if (intelligence == null || intelligence.typeEnnemi != TypeEnnemi.GrandCone) { return; }
        }

        ennemisDejaComptes.Add(ennemi);
        ennemisVaincus++;

        DonneesMission mission = missions[missionActuelle - 1];

        if (!repliqueEnCoursAffichee && ennemisVaincus * 2 >= mission.nombreEnnemisAVaincre && ennemisVaincus < mission.nombreEnnemisAVaincre)
        {
            repliqueEnCoursAffichee = true;
            dire(mission.personnageBriefing, mission.repliqueEnCours);
        }

        afficherObjectif();

        if (ennemisVaincus >= mission.nombreEnnemisAVaincre)
        {
            if (mission.generateur != null) { mission.generateur.desactiver(); }

            // Sans clocher à purifier (ou mission 6), la mission est finie
            if (!(missionActuelle != 6 && mission.clocherAssocie != null))
            {
                terminerMission(false);
            }
        }
    }

    public void clocherPurifie(Clocher clocher)
    {
        if (!numeroEstValide(missionActuelle)) { return; }
        if (!clocherEstActif(clocher)) { return; }
        if (ennemisRestants() > 0) { return; }

        donnerPouvoir(clocher.pouvoirDonne);
        terminerMission(true);
    }

    private bool numeroEstValide(int numeroMission)
    {
        return missions != null && numeroMission >= 1 && numeroMission <= missions.Length;
    }

    private bool leJeuEstEnCours()
    {
        if (GestionnaireJeu.instance == null) { return true; }
        return GestionnaireJeu.instance.etatActuel == EtatJeu.Jeu;
    }

    private bool entreeBloquee()
    {
        if (GestionnaireJeu.instance == null) { return false; }
        return GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu || GestionnaireJeu.instance.interfaceOuverte;
    }

    private void dire(string personnage, string texte)
    {
        if (string.IsNullOrEmpty(texte)) { return; }
        if (BoiteDialogue.instance == null) { return; }
        BoiteDialogue.instance.afficherReplique(personnage, texte);
    }

    private void changerObjectifAffichage(string texte)
    {
        if (affichageJoueur == null)
        {
            affichageJoueur = FindFirstObjectByType<AffichageJoueur>();
        }
        if (affichageJoueur != null)
        {
            affichageJoueur.changerObjectif(texte);
        }
    }

    private void afficherObjectif()
    {
        if (!numeroEstValide(missionActuelle)) { return; }
        DonneesMission mission = missions[missionActuelle - 1];

        if (missionActuelle == 1)
        {
            changerObjectifAffichage(objectifTutoriel);
            return;
        }

        if (ennemisVaincus >= mission.nombreEnnemisAVaincre && missionActuelle != 6 && mission.clocherAssocie != null)
        {
            changerObjectifAffichage("Purifie le clocher (maintiens E pendant 3 secondes)");
        }
        else
        {
            changerObjectifAffichage(mission.objectif + " (" + ennemisVaincus + "/" + mission.nombreEnnemisAVaincre + ")");
        }
    }

    private void donnerPouvoir(string nomPouvoir)
    {
        trouverJoueur();
        if (joueur == null) { return; }

        DeplacementJoueur deplacement = joueur.GetComponent<DeplacementJoueur>();
        if (deplacement != null)
        {
            if (nomPouvoir == "SuperSaut") { deplacement.debloquerSuperSaut(); }
            if (nomPouvoir == "SuperVitesse") { deplacement.debloquerSuperVitesse(); }
        }

        Sante santeJoueur = joueur.GetComponent<Sante>();
        if (santeJoueur != null) { santeJoueur.soigner(100); }
    }

    private void trouverJoueur()
    {
        if (joueur == null)
        {
            joueur = GameObject.FindGameObjectWithTag("Player");
            if (joueur != null) { rigidBodyJoueur = joueur.GetComponent<Rigidbody>(); }
        }
    }

    private void terminerMission(bool clocherViensDEtrePurifie)
    {
        int numeroTerminee = missionActuelle;
        DonneesMission mission = missions[numeroTerminee - 1];

        mission.estTerminee = true;
        missionActuelle = -1;

        if (mission.generateur != null) { mission.generateur.desactiver(); }

        dire(mission.personnageBriefing, mission.repliqueFin);

        if (clocherViensDEtrePurifie)
        {
            dire("GINETTE", repliquePurificationGinette);
            dire("MAÎTRE DU JEU", repliquePurificationMaitre);
        }

        int recompense = 0;
        if (numeroTerminee - 1 < recompensesEnArgent.Length) { recompense = recompensesEnArgent[numeroTerminee - 1]; }
        if (recompense > 0 && Portefeuille.instance != null)
        {
            Portefeuille.instance.ajouterArgent(recompense);
        }

        if (numeroTerminee == 6)
        {
            dire("HÉROS", repliqueVictoireJoueur);
            changerObjectifAffichage("Le dernier clocher est purifié. Bravo, Président!");
            StartCoroutine(victoireApresDelai());
            return;
        }

        string texteRecompense = "";
        if (recompense > 0) { texteRecompense = "+" + recompense + " $ ! "; }
        changerObjectifAffichage(texteRecompense + "Prochaine mission : " + missions[numeroTerminee].nom + " (va au marqueur et appuie sur E)");
    }

    // On laisse le temps de lire la dernière réplique avant l'écran de victoire
    private IEnumerator victoireApresDelai()
    {
        yield return new WaitForSecondsRealtime(delaiAvantVictoire);
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.victoire();
        }
    }

    // Tutoriel : saut normal, magasin d'armes, super-saut, super-course jusqu'au marqueur de la mission 2
    private void mettreAJourTutoriel()
    {
        if (etapeTutoriel == EtapeTutoriel.Saut)
        {
            if (!entreeBloquee() && Input.GetKeyDown(KeyCode.Space))
            {
                etapeTutoriel = EtapeTutoriel.ApresSaut;
                minuterieTutoriel = 0.0f;
            }
        }
        else if (etapeTutoriel == EtapeTutoriel.ApresSaut)
        {
            minuterieTutoriel += Time.deltaTime;
            if (minuterieTutoriel >= 1.2f)
            {
                dire("MAÎTRE DU JEU", repliqueSautRate);
                if (MagasinArmes.instance != null)
                {
                    etapeTutoriel = EtapeTutoriel.Magasin;
                    objectifTutoriel = "Va au sous-sol de Ti-Guy (magasin d'armes)";
                    afficherObjectif();
                }
                else
                {
                    commencerEtapeSuperSaut();
                }
            }
        }
        else if (etapeTutoriel == EtapeTutoriel.Magasin)
        {
            // Le pistolet est offert au premier achat ; on attend que le magasin soit refermé
            if (MagasinArmes.instance == null || (MagasinArmes.instance.premierAchatFait && !MagasinArmes.instance.magasinOuvert))
            {
                commencerEtapeSuperSaut();
            }
        }
        else if (etapeTutoriel == EtapeTutoriel.SuperSaut)
        {
            mesurerSuperSaut();
        }
        else if (etapeTutoriel == EtapeTutoriel.SuperCourse)
        {
            verifierArriveeAuMarqueur();
        }
    }

    private void commencerEtapeSuperSaut()
    {
        trouverJoueur();
        if (joueur != null)
        {
            DeplacementJoueur deplacement = joueur.GetComponent<DeplacementJoueur>();
            if (deplacement != null) { deplacement.debloquerSuperSaut(); }
        }
        dire("MAÎTRE DU JEU", repliqueSuperSaut);
        objectifTutoriel = "Essaie ton super-saut (Espace) : saute à " + hauteurSuperSaut + " m de haut";
        afficherObjectif();
        etapeTutoriel = EtapeTutoriel.SuperSaut;
        mesureDuSautEnCours = false;
    }

    // La hauteur se mesure depuis la position de décollage, notée quand on appuie sur Espace au sol
    private void mesurerSuperSaut()
    {
        trouverJoueur();
        if (joueur == null) { return; }

        float vitesseVerticale = 0.0f;
        if (rigidBodyJoueur != null) { vitesseVerticale = rigidBodyJoueur.linearVelocity.y; }

        if (!entreeBloquee() && Input.GetKeyDown(KeyCode.Space) && Mathf.Abs(vitesseVerticale) < 0.5f)
        {
            hauteurDecollage = joueur.transform.position.y;
            mesureDuSautEnCours = true;
            tempsDepuisDecollage = 0.0f;
        }

        if (!mesureDuSautEnCours) { return; }

        tempsDepuisDecollage += Time.deltaTime;
        float hauteurAtteinte = joueur.transform.position.y - hauteurDecollage;

        if (hauteurAtteinte >= hauteurSuperSaut)
        {
            commencerEtapeSuperCourse();
        }
        else if (tempsDepuisDecollage > 0.5f && Mathf.Abs(vitesseVerticale) < 0.1f && hauteurAtteinte < 0.3f)
        {
            mesureDuSautEnCours = false;
        }
    }

    private void commencerEtapeSuperCourse()
    {
        trouverJoueur();
        if (joueur != null)
        {
            DeplacementJoueur deplacement = joueur.GetComponent<DeplacementJoueur>();
            if (deplacement != null) { deplacement.debloquerSuperVitesse(); }
        }
        dire("MAÎTRE DU JEU", repliqueSuperVitesse);
        objectifTutoriel = "Cours jusqu'au marqueur de la mission 2";
        afficherObjectif();
        etapeTutoriel = EtapeTutoriel.SuperCourse;
        minuterieTutoriel = 0.0f;
    }

    private void verifierArriveeAuMarqueur()
    {
        trouverJoueur();
        if (joueur == null) { return; }

        Transform marqueurMission2 = null;
        if (missions.Length > 1) { marqueurMission2 = missions[1].marqueur; }

        // Sans marqueur dans la scène, on termine après un délai pour ne pas bloquer le jeu
        if (marqueurMission2 == null)
        {
            minuterieTutoriel += Time.deltaTime;
            if (minuterieTutoriel >= 8.0f) { finirTutoriel(); }
            return;
        }

        Vector3 difference = marqueurMission2.position - joueur.transform.position;
        difference.y = 0.0f;
        if (difference.magnitude <= distanceArriveeMarqueur)
        {
            finirTutoriel();
        }
    }

    private void finirTutoriel()
    {
        etapeTutoriel = EtapeTutoriel.Fin;
        terminerMission(false);
    }
}
