using UnityEngine;

public class ObjetQuiFlotte : MonoBehaviour
{
    [Header("Bug volontaire : objet qui flotte")]
    [SerializeField][Range(0.5f, 5.0f)] private float hauteurDeFlottaison = 2.5f;
    [SerializeField][Range(0.1f, 2.0f)] private float amplitude = 0.4f;
    [SerializeField][Range(5.0f, 90.0f)] private float vitesseDeRotation = 20.0f;

    private Vector3 positionDeDepart;

    void Start()
    {
        positionDeDepart = transform.position;
    }

    void Update()
    {
        float oscillation = Mathf.Sin(Time.time * 1.5f) * amplitude;
        transform.position = positionDeDepart + Vector3.up * (hauteurDeFlottaison + oscillation);
        transform.Rotate(0, vitesseDeRotation * Time.deltaTime, 0, Space.World);
    }
}
