using UnityEngine;
using Unity.Cinemachine;

public enum TypeBugDecor { TraverseUnMur, TombeSousLaCarte, ObjetQuiFlotte, TextureQuiClignote }

// Bug volontaire caché dans le décor (collider « Is Trigger »). Trouvé une seule fois par le joueur.
public class ZoneBugDecor : MonoBehaviour
{
    public static int nombreBugsTrouves;
    public static int nombreBugsTotal;

    [Header("Bug")]
    public TypeBugDecor typeDeBug = TypeBugDecor.TraverseUnMur;
    [TextArea(2, 4)] public string repliqueMaitreDuJeu = "T'es rendu dans le mur. Littéralement. Comme le budget du MTQ.";
    public bool remettreLeJoueurEnPlace;
    public Transform pointDeRetour;

    [Header("Cinématique")]
    [SerializeField][Range(1.0f, 6.0f)] private float dureeCinematique = 3.0f;
    [SerializeField][Range(0.1f, 1.0f)] private float echelleDeTempsCinematique = 0.4f;
    [SerializeField] private int prioriteCameraBug = 100;

    private bool dejaTrouve;
    private bool cinematiqueEnCours;
    private float tempsCinematique;
    private CinemachineCamera cameraBug;
    private bool cameraBugEtaitActive;
    private int prioriteInitiale;
    private bool prioriteEtaitActivee;
    private GameObject joueurDansLaZone;

    private static GameObject joueurEnCache;
    private static Vector3 dernierePositionSure;
    private static bool positionSureConnue;
    private static float prochaineMemorisation;
    public static bool uneCinematiqueEstEnCours;

    void Reset()
    {
        Collider colliderDeLaZone = GetComponent<Collider>();
        if (colliderDeLaZone != null) { colliderDeLaZone.isTrigger = true; }
        repliqueMaitreDuJeu = repliqueParDefaut(typeDeBug);
    }

    void Start()
    {
        if (string.IsNullOrEmpty(repliqueMaitreDuJeu))
        {
            repliqueMaitreDuJeu = repliqueParDefaut(typeDeBug);
        }

        cameraBug = trouverCameraBug();
        if (cameraBug != null)
        {
            cameraBugEtaitActive = cameraBug.gameObject.activeSelf;
        }

        compterLesBugs();
    }

    void Update()
    {
        if (!cinematiqueEnCours) { return; }

        tempsCinematique += Time.unscaledDeltaTime;
        if (tempsCinematique >= dureeCinematique)
        {
            terminerCinematique();
        }
    }

    void OnTriggerEnter(Collider autreCollider)
    {
        if (dejaTrouve || !autreCollider.CompareTag("Player")) { return; }
        if (GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu) { return; }

        joueurDansLaZone = autreCollider.gameObject;
        commencerDecouverte();
    }

    void OnDisable()
    {
        if (cinematiqueEnCours) { terminerCinematique(); }
    }

    private void commencerDecouverte()
    {
        dejaTrouve = true;
        compterLesBugs();

        if (BoiteDialogue.instance != null)
        {
            BoiteDialogue.instance.afficherReplique("MAÎTRE DU JEU", repliqueMaitreDuJeu);
            BoiteDialogue.instance.afficherAide("BUG TROUVÉ " + nombreBugsTrouves + "/" + nombreBugsTotal);
        }

        cinematiqueEnCours = true;
        uneCinematiqueEstEnCours = true;
        tempsCinematique = 0.0f;
        Time.timeScale = echelleDeTempsCinematique;

        if (cameraBug != null)
        {
            cameraBug.gameObject.SetActive(true);
            prioriteInitiale = cameraBug.Priority.Value;
            prioriteEtaitActivee = cameraBug.Priority.Enabled;
            cameraBug.Priority.Enabled = true;
            cameraBug.Priority.Value = prioriteCameraBug;
        }
    }

    private void terminerCinematique()
    {
        cinematiqueEnCours = false;
        uneCinematiqueEstEnCours = false;

        bool interfaceOuverte = GestionnaireJeu.instance != null && GestionnaireJeu.instance.interfaceOuverte;
        if ((GestionnaireJeu.instance == null || GestionnaireJeu.instance.etatActuel == EtatJeu.Jeu) && !interfaceOuverte)
        {
            Time.timeScale = 1.0f;
        }

        if (cameraBug != null)
        {
            cameraBug.Priority.Value = prioriteInitiale;
            cameraBug.Priority.Enabled = prioriteEtaitActivee;
            cameraBug.gameObject.SetActive(cameraBugEtaitActive);
        }

        if (BoiteDialogue.instance != null) { BoiteDialogue.instance.cacherAide(); }

        if (remettreLeJoueurEnPlace && joueurDansLaZone != null)
        {
            if (pointDeRetour != null)
            {
                replacerJoueur(joueurDansLaZone, pointDeRetour.position);
            }
            else if (positionSureConnue)
            {
                replacerJoueur(joueurDansLaZone, dernierePositionSure);
            }
        }
    }

    private CinemachineCamera trouverCameraBug()
    {
        CinemachineCamera[] camerasEnfants = GetComponentsInChildren<CinemachineCamera>(true);
        foreach (CinemachineCamera cameraEnfant in camerasEnfants)
        {
            if (cameraEnfant.gameObject.name == "CameraBug") { return cameraEnfant; }
        }
        if (camerasEnfants.Length > 0) { return camerasEnfants[0]; }
        return null;
    }

    private void compterLesBugs()
    {
        ZoneBugDecor[] toutesLesZones = FindObjectsByType<ZoneBugDecor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int trouves = 0;
        foreach (ZoneBugDecor zone in toutesLesZones)
        {
            if (zone.dejaTrouve) { trouves++; }
        }
        nombreBugsTotal = toutesLesZones.Length;
        nombreBugsTrouves = trouves;
    }

    private string repliqueParDefaut(TypeBugDecor type)
    {
        if (type == TypeBugDecor.TraverseUnMur) { return "T'es rendu dans le mur. Littéralement. Comme le budget du MTQ."; }
        if (type == TypeBugDecor.TombeSousLaCarte) { return "La gravité, ça te dit quelque chose?"; }
        return "C'est pas un bug, c'est une fonctionnalité.";
    }

    private static void replacerJoueur(GameObject joueur, Vector3 position)
    {
        Rigidbody rigidBodyJoueur = joueur.GetComponent<Rigidbody>();
        if (rigidBodyJoueur != null)
        {
            rigidBodyJoueur.linearVelocity = Vector3.zero;
            rigidBodyJoueur.position = position + Vector3.up * 0.5f;
        }
        else
        {
            joueur.transform.position = position + Vector3.up * 0.5f;
        }
    }

    // Filet global : appelé chaque frame par GestionnaireMissions. Mémorise une position sûre chaque seconde.
    public static void verifierChuteGlobale()
    {
        if (joueurEnCache == null)
        {
            joueurEnCache = GameObject.FindGameObjectWithTag("Player");
            positionSureConnue = false;
            if (joueurEnCache == null) { return; }
        }
        if (uneCinematiqueEstEnCours) { return; }

        Vector3 position = joueurEnCache.transform.position;

        if (position.y < -50.0f)
        {
            if (positionSureConnue) { replacerJoueur(joueurEnCache, dernierePositionSure); }
            if (BoiteDialogue.instance != null)
            {
                BoiteDialogue.instance.afficherReplique("MAÎTRE DU JEU", "La gravité, ça te dit quelque chose?");
            }
            return;
        }

        if (Time.time < prochaineMemorisation) { return; }
        prochaineMemorisation = Time.time + 1.0f;

        bool auSol = Physics.Raycast(position + Vector3.up * 0.5f, Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore);
        if (auSol || !positionSureConnue)
        {
            dernierePositionSure = position;
            positionSureConnue = true;
        }
    }
}
