using UnityEngine;

// Argent du joueur. À mettre sur JoueurPrincipal.
public class Portefeuille : MonoBehaviour
{
    public static Portefeuille instance;

    public int argent = 99999;

    private void Awake()
    {
        instance = this;
    }

    public void ajouterArgent(int montant)
    {
        if (montant <= 0)
        {
            return;
        }
        argent = argent + montant;
    }

    // Retire l'argent et renvoie vrai si le joueur avait assez de sous
    public bool depenser(int montant)
    {
        if (montant < 0 || argent < montant)
        {
            return false;
        }
        argent = argent - montant;
        return true;
    }
}
