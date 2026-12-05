using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Les données d'une mission (visibles et modifiables dans l'Inspector)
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

// Gère les 6 missions : ordre, ennemis à vaincre, clochers, répliques et objectif affiché.
// Les numéros de mission vont de 1 à 6. missionActuelle vaut -1 quand aucune mission n'est en cours.
public class GestionnaireMissions : MonoBehaviour
{
    public static GestionnaireMissions instance;

    [Header("Missions (6)")]
    public DonneesMission[] missions;

    [Header("Réglages")]
    [SerializeField][Range(0.0f, 10.0f)] private float delaiAvantMission1 = 2.0f;
    [SerializeField][Range(0.0f, 10.0f)] private float delaiAvantVictoire = 4.0f;

    // -1 = aucune mission en cours, sinon numéro de 1 à 6
    public int missionActuelle = -1;

    // Variables de suivi
    private int ennemisVaincus;
    private bool repliqueEnCoursAffichee;
    private bool mission1Lancee;
    private float tempsDepuisDebutJeu;
    private List<GameObject> ennemisDejaComptes = new List<GameObject>();

    // Variables du tutoriel (mission 1)
    private int etapeTutoriel;
    private float minuterieTutoriel;
    private float tempsDeCourse;

    // Références gardées en mémoire
    private AffichageJoueur affichageJoueur;
    private GameObject joueur;

    // Répliques du tutoriel et des purifications (tirées du document de dialogues)
    private string repliqueSuperSaut = "Félicitations. Tu sautes plus haut que les loyers à Montréal. Pis c'est pas peu dire.";
    private string repliqueSuperVitesse = "Pis maintenant tu cours plus vite qu'un col bleu qui entend « heures supplémentaires »… dans l'autre sens.";
    private string repliquePurificationGinette = "Merci Seigneur! Pis merci à toi aussi, j'imagine.";
    private string repliquePurificationMaitre = "Nouveau pouvoir débloqué. Essaie-le pas sur les touristes. … Bon, juste un peu.";
    private string repliqueVictoireJoueur = "Bonne Saint-Jean, gang!";

    // Noms des objets de la scène (on teste aussi la version avec le suffixe « .001 »)
    private string[] nomsMarqueurs = new string[]
    {
        "MissionMarker_M1_Tutoriel",
        "MissionMarker_M2_Fraude_SAAQ",
        "MissionMarker_M3_Depanneur",
        "MissionMarker_M4_Chantier_MTQ",
        "MissionMarker_M5_Demenagement",
        "MissionMarker_M6_Dernier_Clocher"
    };

    // Appelé par Unity quand on ajoute le script ou qu'on clique sur « Reset » dans l'Inspector
    void Reset()
    {
        remplirMissionsParDefaut();
    }

    void Awake()
    {
        instance = this;

        // Si le tableau est vide, on le remplit avec les valeurs du document
        if (missions == null || missions.Length == 0)
        {
            remplirMissionsParDefaut();
        }

        // Au début de la partie, aucune mission n'est terminée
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
        // Rien ne se passe si le jeu n'est pas en cours (menu, pause, fin)
        if (!leJeuEstEnCours()) { return; }

        // La mission 1 démarre toute seule peu après le début de la partie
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

    // ------------------------------------------------------------------
    // Données par défaut
    // ------------------------------------------------------------------

    // Remplit les 6 missions avec les noms, personnages et répliques du document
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

    // Petite méthode qui crée une mission (évite de répéter le même code 6 fois)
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

    // ------------------------------------------------------------------
    // Recherche automatique des objets de la scène
    // ------------------------------------------------------------------

    // Cherche les marqueurs, clochers et générateurs qui n'ont pas été assignés à la main.
    // GameObject.Find ne trouve que les objets ACTIFS de la scène.
    private void trouverReferencesDeLaScene()
    {
        for (int index = 0; index < missions.Length && index < nomsMarqueurs.Length; index++)
        {
            DonneesMission mission = missions[index];

            // Marqueur de la mission
            if (mission.marqueur == null)
            {
                GameObject objetMarqueur = chercherObjetParNom(nomsMarqueurs[index]);
                if (objetMarqueur != null) { mission.marqueur = objetMarqueur.transform; }
            }

            // Clocher des missions 2 à 5 (le clocher de la mission 6 est le marqueur, on ne le cherche pas)
            if (mission.clocherAssocie == null && index >= 1 && index <= 4)
            {
                GameObject objetClocher = chercherObjetParNom("MissionMarker_M" + (index + 1) + "_Clocher");
                if (objetClocher != null) { mission.clocherAssocie = objetClocher.GetComponentInChildren<Clocher>(true); }
            }

            // Générateur d'ennemis : on regarde sur le marqueur et ses enfants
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

    // Les générateurs ne doivent travailler que pendant leur mission
    private void desactiverTousLesGenerateurs()
    {
        foreach (DonneesMission mission in missions)
        {
            if (mission.generateur != null) { mission.generateur.desactiver(); }
        }
    }

    // ------------------------------------------------------------------
    // Méthodes publiques (utilisées par les autres scripts)
    // ------------------------------------------------------------------

    // Vrai si la mission peut démarrer : bonne mission, pas déjà finie, aucune autre en cours, précédente terminée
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

    // Nombre d'ennemis qu'il reste à vaincre dans la mission en cours
    public int ennemisRestants()
    {
        if (!numeroEstValide(missionActuelle)) { return 0; }
        int restants = missions[missionActuelle - 1].nombreEnnemisAVaincre - ennemisVaincus;
        if (restants < 0) { restants = 0; }
        return restants;
    }

    // Vrai si ce clocher est celui de la mission en cours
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
            etapeTutoriel = 0;
            minuterieTutoriel = 0.0f;
            tempsDeCourse = 0.0f;
        }

        // On cherche encore les références, au cas où elles seraient apparues depuis le début
        trouverReferencesDeLaScene();

        // Les ennemis de la mission commencent à apparaître
        if (mission.generateur != null) { mission.generateur.activer(); }

        // Briefing du personnage et objectif
        dire(mission.personnageBriefing, mission.repliqueDebut);
        afficherObjectif();
    }

    // Appelé par Sante.cs quand un ennemi meurt
    public void ennemiElimine(GameObject ennemi)
    {
        if (ennemi == null) { return; }
        if (!numeroEstValide(missionActuelle)) { return; }

        // Le tutoriel ne demande pas d'ennemi
        if (missionActuelle == 1) { return; }

        // Un ennemi ne compte qu'une seule fois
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

        // À la moitié des ennemis, le personnage donne son conseil
        if (!repliqueEnCoursAffichee && ennemisVaincus * 2 >= mission.nombreEnnemisAVaincre && ennemisVaincus < mission.nombreEnnemisAVaincre)
        {
            repliqueEnCoursAffichee = true;
            dire(mission.personnageBriefing, mission.repliqueEnCours);
        }

        afficherObjectif();

        // Tous les ennemis sont vaincus
        if (ennemisVaincus >= mission.nombreEnnemisAVaincre)
        {
            // Plus besoin de nouveaux ennemis : on arrête le générateur pour laisser le joueur aller au clocher
            if (mission.generateur != null) { mission.generateur.desactiver(); }
            // S'il y a un clocher à purifier, l'objectif a déjà changé (afficherObjectif plus haut)
            if (!(missionActuelle != 6 && mission.clocherAssocie != null))
            {
                // Mission 6 (ou pas de clocher dans la scène) : la mission est finie
                terminerMission(false);
            }
        }
    }

    // Appelé par Clocher.cs quand le joueur a fini de purifier
    public void clocherPurifie(Clocher clocher)
    {
        if (!numeroEstValide(missionActuelle)) { return; }
        if (!clocherEstActif(clocher)) { return; }
        if (ennemisRestants() > 0) { return; }

        donnerPouvoir(clocher.pouvoirDonne);
        terminerMission(true);
    }

    // ------------------------------------------------------------------
    // Méthodes privées
    // ------------------------------------------------------------------

    private bool numeroEstValide(int numeroMission)
    {
        return missions != null && numeroMission >= 1 && numeroMission <= missions.Length;
    }

    private bool leJeuEstEnCours()
    {
        // Sans gestionnaire de jeu (test d'une scène seule), on considère que le jeu tourne
        if (GestionnaireJeu.instance == null) { return true; }
        return GestionnaireJeu.instance.etatActuel == EtatJeu.Jeu;
    }

    // Envoie une réplique à la boîte de dialogue (si elle existe et si le texte n'est pas vide)
    private void dire(string personnage, string texte)
    {
        if (string.IsNullOrEmpty(texte)) { return; }
        if (BoiteDialogue.instance == null) { return; }
        BoiteDialogue.instance.afficherReplique(personnage, texte);
    }

    // Change le texte d'objectif dans le HUD
    private void changerObjectifHud(string texte)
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

    // Écrit l'objectif de la mission en cours (avec le compteur d'ennemis)
    private void afficherObjectif()
    {
        if (!numeroEstValide(missionActuelle)) { return; }
        DonneesMission mission = missions[missionActuelle - 1];

        // Mission 1 : l'objectif change selon l'étape du tutoriel (voir mettreAJourTutoriel)
        if (missionActuelle == 1)
        {
            changerObjectifHud("Saute (Espace)");
            return;
        }

        if (ennemisVaincus >= mission.nombreEnnemisAVaincre && missionActuelle != 6 && mission.clocherAssocie != null)
        {
            changerObjectifHud("Purifie le clocher (maintiens E pendant 3 secondes)");
        }
        else
        {
            changerObjectifHud(mission.objectif + " (" + ennemisVaincus + "/" + mission.nombreEnnemisAVaincre + ")");
        }
    }

    // Donne le pouvoir du clocher et un bonus de vie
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

        // Chaque clocher purifié redonne de la vie
        Sante santeJoueur = joueur.GetComponent<Sante>();
        if (santeJoueur != null) { santeJoueur.soigner(100); }
    }

    private void trouverJoueur()
    {
        if (joueur == null)
        {
            joueur = GameObject.FindGameObjectWithTag("Player");
        }
    }

    // Termine la mission en cours : répliques de fin, générateur coupé, objectif suivant
    private void terminerMission(bool clocherViensDEtrePurifie)
    {
        int numeroTerminee = missionActuelle;
        DonneesMission mission = missions[numeroTerminee - 1];

        mission.estTerminee = true;
        missionActuelle = -1;

        // On arrête les apparitions d'ennemis
        if (mission.generateur != null) { mission.generateur.desactiver(); }

        // Réplique de fin du personnage
        dire(mission.personnageBriefing, mission.repliqueFin);

        // Répliques de la purification d'un clocher
        if (clocherViensDEtrePurifie)
        {
            dire("GINETTE", repliquePurificationGinette);
            dire("MAÎTRE DU JEU", repliquePurificationMaitre);
        }

        // Mission 6 finie : victoire après un petit délai
        if (numeroTerminee == 6)
        {
            dire("HÉROS", repliqueVictoireJoueur);
            changerObjectifHud("Le dernier clocher est purifié. Bravo, Président!");
            StartCoroutine(victoireApresDelai());
            return;
        }

        // Sinon on indique la mission suivante
        changerObjectifHud("Prochaine mission : " + missions[numeroTerminee].nom + " (va au marqueur et appuie sur E)");
    }

    // Petite coroutine : on laisse le temps de lire la dernière réplique avant l'écran de victoire
    private IEnumerator victoireApresDelai()
    {
        yield return new WaitForSecondsRealtime(delaiAvantVictoire);
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.victoire();
        }
    }

    // ------------------------------------------------------------------
    // Tutoriel (mission 1)
    // ------------------------------------------------------------------

    private void mettreAJourTutoriel()
    {
        if (etapeTutoriel == 0)
        {
            // Étape 0 : on attend que le joueur saute
            if (Input.GetKeyDown(KeyCode.Space))
            {
                etapeTutoriel = 1;
                minuterieTutoriel = 0.0f;
            }
        }
        else if (etapeTutoriel == 1)
        {
            // Étape 1 : on laisse le saut se faire, puis on débloque le super-saut
            minuterieTutoriel += Time.deltaTime;
            if (minuterieTutoriel >= 1.0f)
            {
                trouverJoueur();
                if (joueur != null)
                {
                    DeplacementJoueur deplacement = joueur.GetComponent<DeplacementJoueur>();
                    if (deplacement != null) { deplacement.debloquerSuperSaut(); }
                }
                dire("MAÎTRE DU JEU", repliqueSuperSaut);
                changerObjectifHud("Cours (Shift + direction)");
                etapeTutoriel = 2;
            }
        }
        else if (etapeTutoriel == 2)
        {
            // Étape 2 : le joueur doit courir (Shift + déplacement) pendant 1,5 seconde
            bool veutBouger = Mathf.Abs(Input.GetAxis("Horizontal")) > 0.1f || Mathf.Abs(Input.GetAxis("Vertical")) > 0.1f;
            if (Input.GetKey(KeyCode.LeftShift) && veutBouger)
            {
                tempsDeCourse += Time.deltaTime;
            }

            if (tempsDeCourse >= 1.5f)
            {
                trouverJoueur();
                if (joueur != null)
                {
                    DeplacementJoueur deplacement = joueur.GetComponent<DeplacementJoueur>();
                    if (deplacement != null) { deplacement.debloquerSuperVitesse(); }
                }
                dire("MAÎTRE DU JEU", repliqueSuperVitesse);
                changerObjectifHud("Écoute le Maître du Jeu");
                etapeTutoriel = 3;
                minuterieTutoriel = 0.0f;
            }
        }
        else if (etapeTutoriel == 3)
        {
            // Étape 3 : on laisse le temps de lire, puis le tutoriel est fini
            minuterieTutoriel += Time.deltaTime;
            if (minuterieTutoriel >= 4.0f)
            {
                etapeTutoriel = 4;
                terminerMission(false);
            }
        }
    }
}
