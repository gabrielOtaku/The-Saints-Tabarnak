using UnityEngine;

// Garde le casque-cône droit sur la tête de l'élite, peu importe l'animation
public class CasqueSurLaTete : MonoBehaviour
{
    public Transform tete;
    public float hauteurAuDessusDeLaTete = 0.12f;

    private void LateUpdate()
    {
        if (tete == null) { return; }
        transform.position = tete.position + Vector3.up * hauteurAuDessusDeLaTete;
        transform.rotation = Quaternion.Euler(0f, tete.eulerAngles.y, 0f);
    }
}
