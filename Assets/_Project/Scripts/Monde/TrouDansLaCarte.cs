using UnityEngine;

public class TrouDansLaCarte : MonoBehaviour
{
    [Header("Bug volontaire : le joueur passe à travers le sol")]
    [SerializeField][Range(0.5f, 3.0f)] private float dureeSansCollision = 1.2f;

    private CapsuleCollider capsuleJoueur;
    private float tempsRestantSansCollision;

    // Le joueur qui marche sur la plaque perd sa collision quelques instants et tombe sous la carte
    private void OnTriggerEnter(Collider autre)
    {
        if (!autre.CompareTag("Player") || tempsRestantSansCollision > 0.0f)
        {
            return;
        }
        capsuleJoueur = autre.GetComponent<CapsuleCollider>();
        if (capsuleJoueur != null)
        {
            capsuleJoueur.enabled = false;
            tempsRestantSansCollision = dureeSansCollision;
        }
    }

    void Update()
    {
        if (tempsRestantSansCollision <= 0.0f)
        {
            return;
        }
        tempsRestantSansCollision -= Time.deltaTime;
        if (tempsRestantSansCollision <= 0.0f && capsuleJoueur != null)
        {
            capsuleJoueur.enabled = true;
        }
    }
}
