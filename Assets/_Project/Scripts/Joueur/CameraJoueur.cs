using UnityEngine;
using Unity.Cinemachine;

// Contrôle la caméra de 3e personne avec la souris.
// À mettre sur CM_Joueur_3ePersonne (CinemachineCamera + CinemachineOrbitalFollow).
public class CameraJoueur : MonoBehaviour
{
    [Header("Sensibilité de la souris")]
    [SerializeField] [Range(0.1f, 10f)] private float sensibiliteHorizontale = 2f;
    [SerializeField] [Range(0.1f, 10f)] private float sensibiliteVerticale = 1.5f;

    private CinemachineOrbitalFollow orbitalFollow;

    private void Start()
    {
        orbitalFollow = GetComponent<CinemachineOrbitalFollow>();
        if (orbitalFollow == null)
        {
            Debug.LogWarning("CameraJoueur : il manque le composant CinemachineOrbitalFollow sur cet objet.");
        }
    }

    private void Update()
    {
        // On ignore le clavier et la souris quand on n'est pas en train de jouer (menu, pause, fin)
        if (GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu)
        {
            return;
        }
        if (orbitalFollow == null)
        {
            return;
        }

        // La caméra ne bouge pas en pause ou dans les menus
        if (Time.timeScale == 0f)
        {
            return;
        }

        float sourisX = Input.GetAxis("Mouse X");
        float sourisY = Input.GetAxis("Mouse Y");

        // Rotation autour du joueur (gauche / droite)
        float nouvelleValeurHorizontale = orbitalFollow.HorizontalAxis.Value + sourisX * sensibiliteHorizontale;
        orbitalFollow.HorizontalAxis.Value = limiterAxe(nouvelleValeurHorizontale, orbitalFollow.HorizontalAxis.Range, orbitalFollow.HorizontalAxis.Wrap);

        // Rotation haut / bas : souris vers le haut = on regarde vers le haut (valeur plus petite)
        float deplacementVertical = -sourisY * sensibiliteVerticale;
        if (Parametres.inversionAxeY)
        {
            deplacementVertical = -deplacementVertical;
        }
        float nouvelleValeurVerticale = orbitalFollow.VerticalAxis.Value + deplacementVertical;
        orbitalFollow.VerticalAxis.Value = limiterAxe(nouvelleValeurVerticale, orbitalFollow.VerticalAxis.Range, orbitalFollow.VerticalAxis.Wrap);
    }

    // Garde la valeur dans les limites de l'axe (ou la fait faire un tour complet si l'axe boucle)
    private float limiterAxe(float valeur, Vector2 limites, bool boucle)
    {
        if (boucle)
        {
            float tailleIntervalle = limites.y - limites.x;
            if (tailleIntervalle <= 0f)
            {
                return valeur;
            }
            return limites.x + Mathf.Repeat(valeur - limites.x, tailleIntervalle);
        }
        return Mathf.Clamp(valeur, limites.x, limites.y);
    }
}
