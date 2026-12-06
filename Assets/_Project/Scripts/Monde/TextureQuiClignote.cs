using UnityEngine;

public class TextureQuiClignote : MonoBehaviour
{
    [Header("Bug volontaire : texture manquante qui clignote")]
    public Material materiauManquant;
    [SerializeField][Range(0.05f, 1.0f)] private float delaiEntreClignotements = 0.25f;

    private Renderer rendu;
    private Material[] materiauxOriginaux;
    private Material[] materiauxBug;
    private bool afficheLeBug;
    private float tempsAvantClignotement;

    void Start()
    {
        rendu = GetComponent<Renderer>();
        if (rendu == null || materiauManquant == null)
        {
            enabled = false;
            return;
        }
        materiauxOriginaux = rendu.sharedMaterials;
        materiauxBug = new Material[materiauxOriginaux.Length];
        for (int index = 0; index < materiauxBug.Length; index++)
        {
            materiauxBug[index] = materiauManquant;
        }
    }

    void Update()
    {
        tempsAvantClignotement -= Time.deltaTime;
        if (tempsAvantClignotement > 0.0f)
        {
            return;
        }
        afficheLeBug = !afficheLeBug;
        rendu.sharedMaterials = afficheLeBug ? materiauxBug : materiauxOriginaux;
        tempsAvantClignotement = delaiEntreClignotements * Random.Range(0.5f, 1.5f);
    }
}
