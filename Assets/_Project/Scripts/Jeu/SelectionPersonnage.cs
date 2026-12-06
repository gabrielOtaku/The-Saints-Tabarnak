using UnityEngine;

// Choix du président (homme) ou de la présidente (femme) : un seul modèle est visible
public class SelectionPersonnage : MonoBehaviour
{
    [Header("Modèles")]
    public GameObject modeleHomme;
    public GameObject modeleFemme;

    public bool estFemme;

    private const string cleSauvegarde = "PersonnageFemme";

    private void Start()
    {
        trouverLesModeles();
        choisir(PlayerPrefs.GetInt(cleSauvegarde, 0) == 1);
    }

    public void choisir(bool femme)
    {
        trouverLesModeles();
        estFemme = femme;

        if (modeleHomme != null)
        {
            modeleHomme.SetActive(!femme);
        }
        if (modeleFemme != null)
        {
            modeleFemme.SetActive(femme);
        }

        PlayerPrefs.SetInt(cleSauvegarde, femme ? 1 : 0);
        PlayerPrefs.Save();

        Sante sante = GetComponent<Sante>();
        if (sante != null) { sante.rafraichirAnimateur(); }
        DeplacementJoueur deplacement = GetComponent<DeplacementJoueur>();
        if (deplacement != null) { deplacement.rafraichirAnimateur(); }
        CombatJoueur combat = GetComponent<CombatJoueur>();
        if (combat != null) { combat.rafraichirAnimateur(); }
    }

    // Si les modèles ne sont pas glissés dans l'Inspector, on les cherche par leur nom
    private void trouverLesModeles()
    {
        if (modeleHomme == null)
        {
            Transform enfantHomme = transform.Find("Modele_Homme");
            if (enfantHomme != null) { modeleHomme = enfantHomme.gameObject; }
        }
        if (modeleFemme == null)
        {
            Transform enfantFemme = transform.Find("Modele_Femme");
            if (enfantFemme != null) { modeleFemme = enfantFemme.gameObject; }
        }
    }
}
