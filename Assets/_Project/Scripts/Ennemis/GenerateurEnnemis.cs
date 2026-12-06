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
    // 0 = sans limite
    public int nombreTotalAFaireApparaitre = 0;
    [SerializeField][Range(1.0f, 15.0f)] private float rayonRecherchePosition = 5.0f;

    [Header("Choix du point d'apparition")]
    [SerializeField][Range(0.0f, 20.0f)] private float distanceMinimaleDuJoueur = 8.0f;
    [SerializeField][Range(0.5f, 6.0f)] private float distanceMinimaleEntreEnnemis = 2.0f;

    private bool generateurActif;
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
        if (!generateurActif) { return; }
        if (GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu) { return; }
        if (nombreTotalAFaireApparaitre > 0 && nombreTotalApparus >= nombreTotalAFaireApparaitre) { return; }

        minuteurApparition += Time.deltaTime;
        if (minuteurApparition < delaiEntreApparitions) { return; }
        if (nombreEnnemisVivants() >= nombreMaximum) { return; }

        minuteurApparition = 0.0f;
        creerEnnemi(choisirPointApparition());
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
        if (prefabChoisi == null) { return; }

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

        Quaternion rotationAleatoire = Quaternion.Euler(0.0f, Random.Range(0.0f, 360.0f), 0.0f);
        GameObject nouvelEnnemi = Instantiate(prefabChoisi, impactNavMesh.position, rotationAleatoire);
        nouvelEnnemi.tag = "Ennemi";

        // L'ennemi sait où est le joueur, sinon il errerait loin du combat
        IntelligenceEnnemi intelligence = nouvelEnnemi.GetComponent<IntelligenceEnnemi>();
        if (intelligence != null) { intelligence.alerter(); }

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
