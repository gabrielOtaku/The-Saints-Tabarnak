using UnityEngine;

// Projectile qui avance tout droit (ex : contravention lancée par l'inspecteur SAAQ).
// Le prefab doit avoir un Collider avec "Is Trigger" coché et un Rigidbody "Is Kinematic".
public class Projectile : MonoBehaviour
{
    public float degats = 10f;
    public float vitesse = 20f;
    public float dureeDeVie = 5f;
    public string tagCible = "Player";

    private void Start()
    {
        // Si le projectile ne touche rien, il disparaît après quelques secondes
        Destroy(gameObject, dureeDeVie);
    }

    private void Update()
    {
        // On avance tout droit dans la direction où le projectile regarde
        transform.position = transform.position + transform.forward * vitesse * Time.deltaTime;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(tagCible))
        {
            // Le collider peut être sur un enfant, donc on cherche Sante vers le parent
            Sante santeCible = other.GetComponentInParent<Sante>();
            if (santeCible != null)
            {
                santeCible.recevoirDegats(degats);
            }
            Destroy(gameObject);
        }
        else if (!other.isTrigger && !other.CompareTag("Ennemi"))
        {
            // On a touché un mur ou le sol : le projectile disparaît
            Destroy(gameObject);
        }
    }
}
