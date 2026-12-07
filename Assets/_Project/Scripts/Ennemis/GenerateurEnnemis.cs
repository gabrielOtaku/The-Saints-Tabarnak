using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class GenerateurEnnemis : MonoBehaviour
{
    [Header("Ennemis à faire apparaître")]
    public GameObject[] prefabsEnnemis;
    public Transform[] pointsApparition;

    [Header("Réglages")]
    public int nombreMaximum = 5;
    public float delaiEntreApparitions = 4.0f;
    public bool actifAuDemarrage = false;
    public int nombreTotalAFaireApparaitre = 0;
    [SerializeField][Range(1.0f, 15.0f)] private float rayonRecherchePosition = 5.0f;

    [Header("Choix du point d'apparition")]
    [SerializeField][Range(0.0f, 20.0f)] private float distanceMinimaleDuJoueur = 8.0f;
    [SerializeField][Range(0.5f, 6.0f)] private float distanceMinimaleEntreEnnemis = 2.0f;

    [Header("Patrouille de rue (hors mission)")]
    public bool modePatrouilleDeRue = false;
    [SerializeField][Range(1, 4)] private int nombreMinimumRue = 2;
    [SerializeField][Range(2, 6)] private int nombreMaximumRue = 3;
    [SerializeField][Range(25.0f, 60.0f)] private float distanceApparitionRueMinimum = 30.0f;
    [SerializeField][Range(30.0f, 100.0f)] private float distanceApparitionRueMaximum = 55.0f;
    [SerializeField][Range(60.0f, 200.0f)] private float distanceDisparitionRue = 110.0f;
    [SerializeField][Range(40.0f, 150.0f)] private float distanceMarqueurMission = 80.0f;
    [SerializeField][Range(1.0f, 10.0f)] private float delaiEntreApparitionsRue = 3.0f;

    private const float distanceAbsolueMinimaleDuJoueur = 25.0f;

    private bool generateurActif;
    private float minuteurRue;
    private int cibleRue;
    private bool avertissementPrefabFaibleFait;
    private float minuteurApparition;
    private int nombreTotalApparus;
    private bool avertissementNavMeshFait;
    private List<GameObject> ennemisCrees = new List<GameObject>();

    private void Start()
    {
        generateurActif = actifAuDemarrage;
        minuteurApparition = delaiEntreApparitions;
    }

    private void Update()
    {
        if (GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu) { return; }

        if (modePatrouilleDeRue)
        {
            gererPatrouilleDeRue();
            return;
        }

        if (!generateurActif) { return; }
        if (nombreTotalAFaireApparaitre > 0 && nombreTotalApparus >= nombreTotalAFaireApparaitre) { return; }

        minuteurApparition += Time.deltaTime;
        if (minuteurApparition < delaiEntreApparitions) { return; }
        if (nombreEnnemisVivants() >= nombreMaximum) { return; }

        minuteurApparition = 0.0f;
        creerEnnemi(choisirPointApparition());
    }

    // Garde 2 ou 3 ennemis faibles autour du joueur, sauf pendant une mission dont le marqueur est proche
    private void gererPatrouilleDeRue()
    {
        minuteurRue += Time.deltaTime;
        if (minuteurRue < delaiEntreApparitionsRue) { return; }
        minuteurRue = 0.0f;

        GameObject objetJoueur = GameObject.FindGameObjectWithTag("Player");
        if (objetJoueur == null) { return; }
        if (missionProcheDuJoueur(objetJoueur.transform.position)) { return; }

        retirerEnnemisTropLoin(objetJoueur.transform.position);

        if (cibleRue < nombreMinimumRue) { cibleRue = Random.Range(nombreMinimumRue, Mathf.Max(nombreMinimumRue, nombreMaximumRue) + 1); }
        if (nombreEnnemisVivants() >= cibleRue) { return; }

        GameObject prefabFaible = choisirPrefabFaible();
        if (prefabFaible == null) { return; }

        Vector3 position;
        if (!trouverPositionDeRue(objetJoueur.transform.position, out position)) { return; }

        creerEnnemiAvecPrefab(prefabFaible, position, false);
        cibleRue = Random.Range(nombreMinimumRue, Mathf.Max(nombreMinimumRue, nombreMaximumRue) + 1);
    }

    private bool missionProcheDuJoueur(Vector3 positionJoueur)
    {
        GestionnaireMissions gestionnaire = GestionnaireMissions.instance;
        if (gestionnaire == null || gestionnaire.missionActuelle == -1) { return false; }

        Transform cible = gestionnaire.cibleActuelle();
        if (cible != null && Vector3.Distance(positionJoueur, cible.position) < distanceMarqueurMission) { return true; }

        bool numeroValide = gestionnaire.missions != null && gestionnaire.missionActuelle >= 1 && gestionnaire.missionActuelle <= gestionnaire.missions.Length;
        if (numeroValide)
        {
            Transform marqueur = gestionnaire.missions[gestionnaire.missionActuelle - 1].marqueur;
            if (marqueur != null && Vector3.Distance(positionJoueur, marqueur.position) < distanceMarqueurMission) { return true; }
        }
        return false;
    }

    // Les patrouilleurs restés loin derrière le joueur sont retirés pour être recréés près de lui
    private void retirerEnnemisTropLoin(Vector3 positionJoueur)
    {
        for (int index = ennemisCrees.Count - 1; index >= 0; index--)
        {
            GameObject ennemi = ennemisCrees[index];
            if (ennemi == null) { continue; }
            if (Vector3.Distance(ennemi.transform.position, positionJoueur) < distanceDisparitionRue) { continue; }

            IntelligenceEnnemi intelligence = ennemi.GetComponent<IntelligenceEnnemi>();
            if (intelligence != null && intelligence.etatEnnemi != EtatEnnemi.Patrouille) { continue; }

            ennemisCrees.RemoveAt(index);
            Destroy(ennemi);
        }
    }

    private GameObject choisirPrefabFaible()
    {
        List<GameObject> prefabsFaibles = new List<GameObject>();
        if (prefabsEnnemis != null)
        {
            foreach (GameObject prefab in prefabsEnnemis)
            {
                if (prefab == null) { continue; }
                IntelligenceEnnemi intelligence = prefab.GetComponent<IntelligenceEnnemi>();
                if (intelligence == null) { continue; }
                if (intelligence.typeEnnemi == TypeEnnemi.ConeTueur || intelligence.typeEnnemi == TypeEnnemi.DeneigeurZombie)
                {
                    prefabsFaibles.Add(prefab);
                }
            }
        }

        if (prefabsFaibles.Count == 0)
        {
            if (!avertissementPrefabFaibleFait)
            {
                avertissementPrefabFaibleFait = true;
                Debug.LogWarning("GenerateurEnnemis : le mode patrouille de rue demande un prefab de cône ou de déneigeur dans prefabsEnnemis.");
            }
            return null;
        }
        return prefabsFaibles[Random.Range(0, prefabsFaibles.Count)];
    }

    // Point sur le NavMesh, hors de la vue de la caméra et à plus de 25 m du joueur
    private bool trouverPositionDeRue(Vector3 positionJoueur, out Vector3 position)
    {
        position = Vector3.zero;
        Camera cameraPrincipale = Camera.main;
        float distanceMinimale = Mathf.Max(distanceAbsolueMinimaleDuJoueur, distanceApparitionRueMinimum);
        float distanceMaximale = Mathf.Max(distanceMinimale + 1.0f, distanceApparitionRueMaximum);

        for (int essai = 0; essai < 8; essai++)
        {
            float angle = Random.Range(0.0f, Mathf.PI * 2.0f);
            float distance = Random.Range(distanceMinimale, distanceMaximale);
            Vector3 pointSouhaite = positionJoueur + new Vector3(Mathf.Cos(angle), 0.0f, Mathf.Sin(angle)) * distance;

            NavMeshHit impactNavMesh;
            if (!NavMesh.SamplePosition(pointSouhaite, out impactNavMesh, 8.0f, NavMesh.AllAreas)) { continue; }

            Vector3 versPoint = impactNavMesh.position - positionJoueur;
            versPoint.y = 0.0f;
            if (versPoint.magnitude < distanceAbsolueMinimaleDuJoueur) { continue; }
            if (estVisibleParLaCamera(impactNavMesh.position, cameraPrincipale)) { continue; }
            if (!pointEstLibre(impactNavMesh.position, null)) { continue; }

            position = impactNavMesh.position;
            return true;
        }
        return false;
    }

    public void activer()
    {
        generateurActif = true;
        minuteurApparition = delaiEntreApparitions;
    }

    public void desactiver()
    {
        generateurActif = false;
    }

    public void faireApparaitreRenforts(Vector3 position, int nombre)
    {
        for (int index = 0; index < nombre; index++)
        {
            if (nombreEnnemisVivants() >= nombreMaximum) { break; }
            creerEnnemi(position);
        }
    }

    public int nombreEnnemisVivants()
    {
        for (int index = ennemisCrees.Count - 1; index >= 0; index--)
        {
            GameObject ennemi = ennemisCrees[index];
            bool estDetruit = (ennemi == null);
            bool estMort = false;
            if (!estDetruit)
            {
                Sante santeEnnemi = ennemi.GetComponent<Sante>();
                if (santeEnnemi != null) { estMort = santeEnnemi.estMort; }
            }

            if (estDetruit || estMort) { ennemisCrees.RemoveAt(index); }
        }
        return ennemisCrees.Count;
    }

    // Préfère un point libre hors de la vue du joueur, et le plus loin de la caméra
    private Vector3 choisirPointApparition()
    {
        if (pointsApparition == null || pointsApparition.Length == 0) { return transform.position; }

        Camera cameraPrincipale = Camera.main;
        GameObject objetJoueur = GameObject.FindGameObjectWithTag("Player");

        Transform meilleurPoint = null;
        bool meilleurPointHorsVue = false;
        float meilleureDistance = -1.0f;

        foreach (Transform point in pointsApparition)
        {
            if (point == null) { continue; }
            if (!pointEstLibre(point.position, objetJoueur)) { continue; }

            bool horsVue = !estVisibleParLaCamera(point.position, cameraPrincipale);
            float distanceCamera = Random.value;
            if (cameraPrincipale != null)
            {
                distanceCamera = Vector3.Distance(cameraPrincipale.transform.position, point.position);
            }

            bool estMeilleur = false;
            if (meilleurPoint == null) { estMeilleur = true; }
            else if (horsVue && !meilleurPointHorsVue) { estMeilleur = true; }
            else if (horsVue == meilleurPointHorsVue && distanceCamera > meilleureDistance) { estMeilleur = true; }

            if (estMeilleur)
            {
                meilleurPoint = point;
                meilleurPointHorsVue = horsVue;
                meilleureDistance = distanceCamera;
            }
        }

        if (meilleurPoint == null)
        {
            Transform pointAuHasard = pointsApparition[Random.Range(0, pointsApparition.Length)];
            if (pointAuHasard == null) { return transform.position; }
            return pointAuHasard.position;
        }
        return meilleurPoint.position;
    }

    private bool pointEstLibre(Vector3 position, GameObject objetJoueur)
    {
        if (objetJoueur != null && Vector3.Distance(position, objetJoueur.transform.position) < distanceMinimaleDuJoueur)
        {
            return false;
        }

        foreach (GameObject ennemi in ennemisCrees)
        {
            if (ennemi != null && Vector3.Distance(position, ennemi.transform.position) < distanceMinimaleEntreEnnemis)
            {
                return false;
            }
        }
        return true;
    }

    private bool estVisibleParLaCamera(Vector3 position, Camera cameraPrincipale)
    {
        if (cameraPrincipale == null) { return false; }

        Vector3 positionEcran = cameraPrincipale.WorldToViewportPoint(position + Vector3.up);
        bool devantLaCamera = positionEcran.z > 0.0f;
        bool dansLEcran = positionEcran.x > -0.05f && positionEcran.x < 1.05f && positionEcran.y > -0.05f && positionEcran.y < 1.05f;
        return devantLaCamera && dansLEcran;
    }

    private void creerEnnemi(Vector3 positionSouhaitee)
    {
        if (prefabsEnnemis == null || prefabsEnnemis.Length == 0)
        {
            Debug.LogWarning("GenerateurEnnemis : la liste prefabsEnnemis est vide.");
            return;
        }

        GameObject prefabChoisi = prefabsEnnemis[Random.Range(0, prefabsEnnemis.Length)];
        if (estUnElite(prefabChoisi) && eliteDejaVivant()) { prefabChoisi = premierPrefabOrdinaire(); }
        if (prefabChoisi == null) { return; }

        creerEnnemiAvecPrefab(prefabChoisi, positionSouhaitee, true);
    }

    // Un seul élite à la fois par générateur, sinon le combat devient injouable
    private bool eliteDejaVivant()
    {
        foreach (GameObject ennemi in ennemisCrees)
        {
            if (ennemi == null || !estUnElite(ennemi)) { continue; }
            Sante santeEnnemi = ennemi.GetComponent<Sante>();
            if (santeEnnemi == null || !santeEnnemi.estMort) { return true; }
        }
        return false;
    }

    private bool estUnElite(GameObject objet)
    {
        if (objet == null) { return false; }
        IntelligenceEnnemi intelligence = objet.GetComponent<IntelligenceEnnemi>();
        return intelligence != null && intelligence.typeEnnemi == TypeEnnemi.EliteGrandCone;
    }

    private GameObject premierPrefabOrdinaire()
    {
        foreach (GameObject prefab in prefabsEnnemis)
        {
            if (prefab != null && !estUnElite(prefab)) { return prefab; }
        }
        return null;
    }

    private void creerEnnemiAvecPrefab(GameObject prefabChoisi, Vector3 positionSouhaitee, bool alerterLEnnemi)
    {
        Vector3 decalage = Random.insideUnitSphere * 1.5f;
        decalage.y = 0.0f;

        NavMeshHit impactNavMesh;
        if (!NavMesh.SamplePosition(positionSouhaitee + decalage, out impactNavMesh, rayonRecherchePosition, NavMesh.AllAreas))
        {
            if (!avertissementNavMeshFait)
            {
                avertissementNavMeshFait = true;
                Debug.LogWarning("GenerateurEnnemis : aucun NavMesh près de " + positionSouhaitee + ". Vérifie que le NavMesh est bien baké.");
            }
            return;
        }
        if (alerterLEnnemi && Mathf.Abs(impactNavMesh.position.y - positionSouhaitee.y) > 2.5f) { return; }

        if (!alerterLEnnemi)
        {
            GameObject objetJoueur = GameObject.FindGameObjectWithTag("Player");
            if (objetJoueur != null && Vector3.Distance(impactNavMesh.position, objetJoueur.transform.position) < distanceAbsolueMinimaleDuJoueur) { return; }
        }

        Quaternion rotationAleatoire = Quaternion.Euler(0.0f, Random.Range(0.0f, 360.0f), 0.0f);
        GameObject nouvelEnnemi = Instantiate(prefabChoisi, impactNavMesh.position, rotationAleatoire);
        nouvelEnnemi.tag = "Ennemi";

        IntelligenceEnnemi intelligence = nouvelEnnemi.GetComponent<IntelligenceEnnemi>();
        if (intelligence != null && alerterLEnnemi) { intelligence.alerter(); }
        if (intelligence != null) { intelligence.estEnnemiDeRue = modePatrouilleDeRue; }

        ennemisCrees.Add(nouvelEnnemi);
        nombreTotalApparus++;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        if (pointsApparition != null)
        {
            foreach (Transform point in pointsApparition)
            {
                if (point != null) { Gizmos.DrawWireSphere(point.position, rayonRecherchePosition); }
            }
        }
        Gizmos.DrawWireCube(transform.position, Vector3.one);
    }
}
