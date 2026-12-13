using System.Collections.Generic;
using UnityEngine;

// Cône orange du lance-cônes : vole en cloche (Rigidbody) et explose à l'impact.
public class ProjectileCone : MonoBehaviour
{
    public float degats = 60f;
    public float rayonExplosion = 3f;
    public float dureeDeVie = 6f;

    private bool aExplose;

    private void Start()
    {
        Invoke("exploser", dureeDeVie);
    }

    public void lancer(Vector3 vitesseDepart, float degatsExplosion, float rayon)
    {
        degats = degatsExplosion;
        rayonExplosion = rayon;
        Rigidbody corps = GetComponent<Rigidbody>();
        if (corps != null)
        {
            corps.linearVelocity = vitesseDepart;
            corps.angularVelocity = Random.insideUnitSphere * 6f;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.GetComponentInParent<SystemeArmes>() != null)
        {
            return;
        }
        exploser();
    }

    // Dégâts de zone sur tous les ennemis vivants (tag Ennemi + Sante) dans le rayon
    private void exploser()
    {
        if (aExplose)
        {
            return;
        }
        aExplose = true;

        Collider[] collisionneurs = Physics.OverlapSphere(transform.position, rayonExplosion);
        List<Sante> ennemisTouches = new List<Sante>();
        foreach (Collider collisionneur in collisionneurs)
        {
            Sante santeTouchee = collisionneur.GetComponentInParent<Sante>();
            if (santeTouchee == null || santeTouchee.estMort || !santeTouchee.gameObject.CompareTag("Ennemi"))
            {
                continue;
            }
            if (ennemisTouches.Contains(santeTouchee))
            {
                continue;
            }
            ennemisTouches.Add(santeTouchee);
            santeTouchee.recevoirDegats(degats);
            if (EffetsDeCombat.instance != null)
            {
                EffetsDeCombat.instance.signalerTouche(santeTouchee, santeTouchee.transform.position + Vector3.up);
            }
        }

        EffetsArmes.jouerExplosionOrange(transform.position, rayonExplosion);
        if (SonsDeCombat.instance != null)
        {
            SonsDeCombat.instance.jouerExplosion(transform.position);
        }
        Destroy(gameObject);
    }

    // Construit un cône en étages (cylindres) avec Rigidbody, collider et ce script. Matériel nul : couleur orange par code.
    public static GameObject creerCone(Material materielOrange)
    {
        GameObject racine = new GameObject("Projectile_Cone");
        Rigidbody corps = racine.AddComponent<Rigidbody>();
        corps.mass = 1f;
        corps.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        SphereCollider zone = racine.AddComponent<SphereCollider>();
        zone.radius = 0.28f;
        zone.center = new Vector3(0f, 0.3f, 0f);
        racine.AddComponent<ProjectileCone>();

        ajouterEtage(racine.transform, "Base", new Vector3(0f, 0.03f, 0f), new Vector3(0.6f, 0.03f, 0.6f), materielOrange, Color.white);
        ajouterEtage(racine.transform, "Bas", new Vector3(0f, 0.17f, 0f), new Vector3(0.44f, 0.12f, 0.44f), materielOrange, new Color(1f, 0.48f, 0.1f));
        ajouterEtage(racine.transform, "Milieu", new Vector3(0f, 0.37f, 0f), new Vector3(0.32f, 0.1f, 0.32f), materielOrange, new Color(1f, 0.48f, 0.1f));
        ajouterEtage(racine.transform, "Haut", new Vector3(0f, 0.54f, 0f), new Vector3(0.18f, 0.08f, 0.18f), materielOrange, new Color(1f, 0.48f, 0.1f));
        return racine;
    }

    private static void ajouterEtage(Transform parent, string nom, Vector3 position, Vector3 taille, Material materiel, Color couleur)
    {
        GameObject etage = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        etage.name = nom;
        Collider collisionneur = etage.GetComponent<Collider>();
        if (collisionneur != null)
        {
            Object.DestroyImmediate(collisionneur);
        }
        etage.transform.SetParent(parent, false);
        etage.transform.localPosition = position;
        etage.transform.localScale = taille;

        Renderer affichage = etage.GetComponent<Renderer>();
        if (materiel != null)
        {
            affichage.sharedMaterial = materiel;
        }
        else
        {
            affichage.material.color = couleur;
        }
    }
}
