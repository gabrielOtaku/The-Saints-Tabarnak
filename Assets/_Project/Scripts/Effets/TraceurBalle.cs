using UnityEngine;

// Un trait lumineux qui file du canon jusqu'au point touché, puis laisse une gerbe d'étincelles
public class TraceurBalle : MonoBehaviour
{
    private LineRenderer ligne;
    private Vector3 depart;
    private Vector3 direction;
    private Vector3 normaleImpact;
    private float distanceTotale;
    private float distanceParcourue;
    private float vitesse;
    private float longueur;
    private bool aToucheQuelqueChose;
    private bool toucheEnnemi;
    private bool impactMontre;

    public void preparer(Vector3 pointDepart, Vector3 pointArrivee, bool aTouche, Vector3 normale, bool surEnnemi, Material materiel, float vitesseDuTrait, float longueurDuTrait)
    {
        depart = pointDepart;
        distanceTotale = Vector3.Distance(pointDepart, pointArrivee);
        direction = (pointArrivee - pointDepart).normalized;
        normaleImpact = normale;
        aToucheQuelqueChose = aTouche;
        toucheEnnemi = surEnnemi;
        vitesse = vitesseDuTrait;
        longueur = longueurDuTrait;

        ligne = gameObject.AddComponent<LineRenderer>();
        ligne.positionCount = 2;
        ligne.useWorldSpace = true;
        ligne.startWidth = 0.012f;
        ligne.endWidth = 0.045f;
        ligne.sharedMaterial = materiel;
        ligne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ligne.receiveShadows = false;
        ligne.SetPosition(0, depart);
        ligne.SetPosition(1, depart);
    }

    private void Update()
    {
        distanceParcourue = distanceParcourue + vitesse * Time.deltaTime;
        float tete = Mathf.Min(distanceParcourue, distanceTotale);
        float queue = Mathf.Clamp(distanceParcourue - longueur, 0f, distanceTotale);
        ligne.SetPosition(0, depart + direction * queue);
        ligne.SetPosition(1, depart + direction * tete);

        if (!impactMontre && distanceParcourue >= distanceTotale)
        {
            impactMontre = true;
            if (aToucheQuelqueChose && EffetsDeCombat.instance != null)
            {
                EffetsDeCombat.instance.jouerImpact(depart + direction * distanceTotale, normaleImpact, toucheEnnemi);
            }
        }
        if (queue >= distanceTotale)
        {
            Destroy(gameObject);
        }
    }
}
