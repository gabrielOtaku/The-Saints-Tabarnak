using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class GenerateurEnnemis : MonoBehaviour
{
    [Header("Ennemis à faire apparaître")]
    public GameObject[] prefabsEnnemis;
    public Transform[] pointsApparition;

    [Header("Réglages")]
    // Nombre maximum d'ennemis vivants en même temps
    public int nombreMaximum = 5;
    public float delaiEntreApparitions = 4.0f;
    public bool actifAuDemarrage = false;
    // Nombre total d'ennemis à faire apparaître pendant la mission (0 = sans limite)
    public int nombreTotalAFaireApparaitre = 0;
    [SerializeField][Range(1.0f, 15.0f)] private float rayonRecherchePosition = 5.0f;

    private bool generateurActif;
    private float minuteurApparition;
    private int nombreTotalApparus;
    private bool avertissementNavMeshFait;
    // Liste des ennemis créés par ce générateur
    private List<GameObject> ennemisCrees = new List<GameObject>();

    private void Start()
    {
        generateurActif = actifAuDemarrage;
        // Le premier ennemi apparaît tout de suite à l'activation
        minuteurApparition = delaiEntreApparitions;
    }

    private void Update()
    {
        if (!generateurActif) { return; }

        // Rien n'apparaît si le jeu est en pause ou dans le menu
        if (GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu) { return; }

        // Si on a atteint le total prévu, on arrête
        if (nombreTotalAFaireApparaitre > 0 && nombreTotalApparus >= nombreTotalAFaireApparaitre) { return; }

        minuteurApparition += Time.deltaTime;
        if (minuteurApparition < delaiEntreApparitions) { return; }

        // On ne dépasse jamais le nombre maximum d'ennemis vivants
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

    // Appelé par le Col bleu : fait apparaître des ennemis autour d'une position
    public void faireApparaitreRenforts(Vector3 position, int nombre)
    {
        for (int index = 0; index < nombre; index++)
        {
            // Même pour les renforts, on respecte le maximum
            if (nombreEnnemisVivants() >= nombreMaximum) { break; }
            creerEnnemi(position);
        }
    }

    // Compte les ennemis encore vivants (et enlève de la liste les morts)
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

    private Vector3 choisirPointApparition()
    {
        // Sans points d'apparition, on utilise la position du générateur
        if (pointsApparition == null || pointsApparition.Length == 0) { return transform.position; }

        Transform point = pointsApparition[Random.Range(0, pointsApparition.Length)];
        if (point == null) { return transform.position; }
        return point.position;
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

        // Petit décalage au hasard pour que les ennemis ne soient pas empilés
        Vector3 decalage = Random.insideUnitSphere * 1.5f;
        decalage.y = 0.0f;

        // On place l'ennemi sur le NavMesh, sinon le NavMeshAgent ne marche pas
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

        ennemisCrees.Add(nouvelEnnemi);
        nombreTotalApparus++;
    }

    // Montre les points d'apparition dans l'éditeur (sélectionner le générateur)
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
