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

public enum EtapeTutoriel { Saut, ApresSaut, Liberation, ApresLiberation, Magasin, SuperSaut, SuperCourse, Fin }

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
    [SerializeField][Range(1, 30)] private int nombreConesALiberer = 10;

    public int missionActuelle = -1;

    private int ennemisVaincus;
    private bool repliqueEnCoursAffichee;
    private bool mission1Lancee;
    private float tempsDepuisDebutJeu;
    private List<GameObject> ennemisDejaComptes = new List<GameObject>();

    private EtapeTutoriel etapeTutoriel;
    private float minuterieTutoriel;
    private string objectifTutoriel = "Saute (Espace)";
    private GenerateurEnnemis generateurSousSol;
    private Transform grandConeVivant;
    private float minuterieRechercheGrandCone;
    private float hauteurDecollage;

    private AffichageJoueur affichageJoueur;
    private GameObject joueur;
    private Rigidbody rigidBodyJoueur;

    private string repliqueSautRate = "C'était un saut, ça? J'ai vu des nids-de-poule plus ambitieux.";
    private string repliqueBatteSaumon = "Ça, c'est la Batte-saumon sauvage. Un objet bogué : ton formulaire de la SAAQ a planté pendant la création du personnage, pis la matrice t'a donné un poisson avec des ambitions. Frappe avec. Lui aussi, il est pas content.";
    private string repliqueTiGuyLibere = "Président! Tu m'as sauvé! Ça faisait trois jours que j'étais pogné en bas avec mes cartes de hockey pis une sécheuse qui chante. Les cônes m'avaient même offert un poste de gestionnaire. Descends, j'ai un petit cadeau pour toi. C'est pas légal, mais c'est pas illégal non plus : c'est québécois.";
    private string repliqueSuperSaut = "Félicitations. Tu sautes plus haut que les loyers à Montréal. Pis c'est pas peu dire.";
    private string repliqueSuperVitesse = "Pis maintenant tu cours plus vite qu'un col bleu qui entend « heures supplémentaires »… dans l'autre sens.";
    private string repliquePurificationGinette = "Merci Seigneur! Pis merci à toi aussi, j'imagine.";
    private string repliquePurificationMaitre = "Clocher purifié. Ta vie maximale augmente. Essaie-la pas sur les touristes. … Bon, juste un peu.";
    private string repliqueVictoireJoueur = "Bonne Saint-Jean, gang!";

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
        GestionnaireAttaques.reinitialiser();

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
        trouverGenerateurSousSol();
        if (generateurSousSol != null) { generateurSousSol.desactiver(); }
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
        if (missionActuelle == 1)
        {
            if (etapeTutoriel != EtapeTutoriel.Liberation) { return 0; }
            return Mathf.Max(0, nombreConesALiberer - ennemisVaincus);
        }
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
            donnerBatteSaumon();
        }

        if (numeroMission - 1 < difficulteParMission.Length)
        {
            GestionnaireAttaques.multiplicateurDifficulte = difficulteParMission[numeroMission - 1];
        }

        trouverReferencesDeLaScene();

        if (mission.generateur != null && numeroMission != 1) { mission.generateur.activer(); }

        dire(mission.personnageBriefing, mission.repliqueDebut);
        afficherObjectif();
    }

    public void ennemiElimine(GameObject ennemi)
    {
        if (ennemi == null) { return; }
        if (!numeroEstValide(missionActuelle)) { return; }
        IntelligenceEnnemi intelligenceEnnemi = ennemi.GetComponent<IntelligenceEnnemi>();
        if (intelligenceEnnemi != null && intelligenceEnnemi.estEnnemiDeRue) { return; }
        if (missionActuelle == 1)
        {
            compterEnnemiLiberation(ennemi);
            return;
        }
        if (ennemisDejaComptes.Contains(ennemi)) { return; }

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

            if (!(missionActuelle != 6 && mission.clocherAssocie != null))
            {
                terminerMission(false);
            }
        }
    }

    private void compterEnnemiLiberation(GameObject ennemi)
    {
        if (etapeTutoriel != EtapeTutoriel.Liberation) { return; }
        if (ennemisDejaComptes.Contains(ennemi)) { return; }

        ennemisDejaComptes.Add(ennemi);
        ennemisVaincus++;

        if (ennemisVaincus >= nombreConesALiberer)
        {
            objectifTutoriel = texteObjectifLiberation();
            if (generateurSousSol != null) { generateurSousSol.desactiver(); }
            dire("TI-GUY", repliqueTiGuyLibere);
            etapeTutoriel = EtapeTutoriel.ApresLiberation;
            minuterieTutoriel = 0.0f;
        }
        else
        {
            objectifTutoriel = texteObjectifLiberation();
        }
        afficherObjectif();
    }

    private string texteObjectifLiberation()
    {
        return "Libère le sous-sol de Ti-Guy : élimine les cônes (" + ennemisVaincus + "/" + nombreConesALiberer + ")";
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
        if (santeJoueur == null) { return; }
        if (nomPouvoir == "Vie") { santeJoueur.augmenterVieMaximum(25f); }
        else { santeJoueur.soigner(100); }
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

    // Tutoriel : saut, libération du sous-sol de Ti-Guy, magasin, super-saut, super-course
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
                commencerEtapeLiberation();
            }
        }
        else if (etapeTutoriel == EtapeTutoriel.ApresLiberation)
        {
            minuterieTutoriel += Time.deltaTime;
            if (minuterieTutoriel >= 1.5f) { commencerEtapeMagasin(); }
        }
        else if (etapeTutoriel == EtapeTutoriel.Magasin)
        {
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

    private void donnerBatteSaumon()
    {
        if (SystemeArmes.instance == null) { return; }
        SystemeArmes.instance.ajouterArme(TypeArme.BatteSaumon);
        SystemeArmes.instance.equiperArme(TypeArme.BatteSaumon);
    }

    private void trouverGenerateurSousSol()
    {
        if (generateurSousSol != null) { return; }
        GameObject objetGenerateur = chercherObjetParNom("Generateur_SousSol_TiGuy");
        if (objetGenerateur != null) { generateurSousSol = objetGenerateur.GetComponentInChildren<GenerateurEnnemis>(true); }
    }

    private void commencerEtapeLiberation()
    {
        trouverGenerateurSousSol();
        if (generateurSousSol == null)
        {
            commencerEtapeMagasin();
            return;
        }

        dire("MAÎTRE DU JEU", repliqueBatteSaumon);
        etapeTutoriel = EtapeTutoriel.Liberation;
        ennemisVaincus = 0;
        ennemisDejaComptes.Clear();
        objectifTutoriel = texteObjectifLiberation();
        afficherObjectif();
        generateurSousSol.activer();
    }

    private void commencerEtapeMagasin()
    {
        if (MagasinArmes.instance == null)
        {
            commencerEtapeSuperSaut();
            return;
        }
        etapeTutoriel = EtapeTutoriel.Magasin;
        objectifTutoriel = "Entre au sous-sol de Ti-Guy (E)";
        afficherObjectif();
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
        objectifTutoriel = "Charge ton super-saut (maintiens Espace) : monte à " + hauteurSuperSaut + " m";
        afficherObjectif();
        etapeTutoriel = EtapeTutoriel.SuperSaut;
        hauteurDecollage = 0.0f;
    }

    // La hauteur se mesure depuis la dernière position immobile au sol (le saut chargé part au relâchement d'Espace)
    private void mesurerSuperSaut()
    {
        trouverJoueur();
        if (joueur == null) { return; }

        float vitesseVerticale = 0.0f;
        if (rigidBodyJoueur != null) { vitesseVerticale = rigidBodyJoueur.linearVelocity.y; }

        if (Mathf.Abs(vitesseVerticale) < 0.1f)
        {
            hauteurDecollage = joueur.transform.position.y;
            return;
        }

        if (joueur.transform.position.y - hauteurDecollage >= hauteurSuperSaut)
        {
            commencerEtapeSuperCourse();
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

    public Transform cibleActuelle()
    {
        if (missions == null) { return null; }

        if (missionActuelle == -1)
        {
            for (int numero = 1; numero <= missions.Length; numero++)
            {
                if (missionEstDisponible(numero)) { return missions[numero - 1].marqueur; }
            }
            return null;
        }

        if (missionActuelle == 1)
        {
            if (etapeTutoriel == EtapeTutoriel.Liberation && generateurSousSol != null) { return generateurSousSol.transform; }
            if (etapeTutoriel == EtapeTutoriel.ApresLiberation || etapeTutoriel == EtapeTutoriel.Magasin)
            {
                if (MagasinArmes.instance != null) { return MagasinArmes.instance.transform; }
            }
            if (etapeTutoriel == EtapeTutoriel.SuperCourse && missions.Length > 1) { return missions[1].marqueur; }
            return null;
        }

        DonneesMission mission = missions[missionActuelle - 1];

        if (missionActuelle == 6)
        {
            Transform grandCone = chercherGrandConeVivant();
            if (grandCone != null) { return grandCone; }
            return mission.marqueur;
        }

        if (ennemisRestants() <= 0 && mission.clocherAssocie != null) { return mission.clocherAssocie.transform; }
        return mission.marqueur;
    }

    public string nomCibleActuelle()
    {
        if (cibleActuelle() == null) { return ""; }

        if (missionActuelle == -1)
        {
            for (int numero = 1; numero <= missions.Length; numero++)
            {
                if (missionEstDisponible(numero)) { return missions[numero - 1].nom; }
            }
            return "";
        }

        if (missionActuelle == 1)
        {
            if (etapeTutoriel == EtapeTutoriel.Liberation) { return "Sous-sol de Ti-Guy"; }
            if (etapeTutoriel == EtapeTutoriel.SuperCourse) { return missions[1].nom; }
            return "Magasin de Ti-Guy";
        }

        if (missionActuelle == 6) { return "Grand Cône"; }
        DonneesMission mission = missions[missionActuelle - 1];
        if (ennemisRestants() <= 0 && mission.clocherAssocie != null) { return "Clocher"; }
        return mission.nom;
    }

    private Transform chercherGrandConeVivant()
    {
        if (grandConeVivant != null)
        {
            Sante santeGrandCone = grandConeVivant.GetComponent<Sante>();
            if (santeGrandCone == null || !santeGrandCone.estMort) { return grandConeVivant; }
            grandConeVivant = null;
        }

        if (Time.time < minuterieRechercheGrandCone) { return null; }
        minuterieRechercheGrandCone = Time.time + 1.0f;

        IntelligenceEnnemi[] ennemis = FindObjectsByType<IntelligenceEnnemi>(FindObjectsSortMode.None);
        foreach (IntelligenceEnnemi ennemi in ennemis)
        {
            if (ennemi.typeEnnemi != TypeEnnemi.GrandCone) { continue; }
            Sante santeEnnemi = ennemi.GetComponent<Sante>();
            if (santeEnnemi != null && santeEnnemi.estMort) { continue; }
            grandConeVivant = ennemi.transform;
            return grandConeVivant;
        }
        return null;
    }

    private void finirTutoriel()
    {
        etapeTutoriel = EtapeTutoriel.Fin;
        terminerMission(false);
    }
}
