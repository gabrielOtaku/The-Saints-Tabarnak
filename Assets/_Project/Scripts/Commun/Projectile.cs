using UnityEngine;

// Le prefab doit avoir un Collider "Is Trigger" et un Rigidbody "Is Kinematic".
public class Projectile : MonoBehaviour
{
    public float degats = 10f;
    public float vitesse = 20f;
    public float dureeDeVie = 5f;
    public string tagCible = "Player";

    private bool dejaTouche;

    private void Start()
    {
        Destroy(gameObject, dureeDeVie);
    }

    private void Update()
    {
        if (dejaTouche) { return; }

        float distanceParcourue = vitesse * Time.deltaTime;

        // Un rayon devant le projectile évite de traverser un mur mince quand il va vite
        RaycastHit impactRayon;
        if (Physics.Raycast(transform.position, transform.forward, out impactRayon, distanceParcourue, ~0, QueryTriggerInteraction.Ignore))
        {
            traiterContact(impactRayon.collider);
            if (dejaTouche) { return; }
        }

        transform.position = transform.position + transform.forward * distanceParcourue;
    }

    private void OnTriggerEnter(Collider other)
    {
        traiterContact(other);
    }

    private void traiterContact(Collider autreCollider)
    {
        if (dejaTouche || autreCollider == null) { return; }

        Sante santeCible = autreCollider.GetComponentInParent<Sante>();
        bool estLaCible = autreCollider.CompareTag(tagCible) || (santeCible != null && santeCible.CompareTag(tagCible));

        if (estLaCible)
        {
            if (santeCible != null)
            {
                santeCible.recevoirDegats(degatsAvecDifficulte());
            }
            detruireProjectile();
        }
        else if (!autreCollider.isTrigger && !estUnEnnemi(autreCollider))
        {
            detruireProjectile();
        }
    }

    // La difficulté ne change que les projectiles lancés contre le joueur
    private float degatsAvecDifficulte()
    {
        if (tagCible == "Player") { return degats * GestionnaireAttaques.multiplicateurDifficulte; }
        return degats;
    }

    private bool estUnEnnemi(Collider autreCollider)
    {
        if (autreCollider.CompareTag("Ennemi")) { return true; }
        return autreCollider.GetComponentInParent<IntelligenceEnnemi>() != null;
    }

    private void detruireProjectile()
    {
        dejaTouche = true;
        Destroy(gameObject);
    }
}
