using System.Collections.Generic;
using UnityEngine;

// À mettre sur un personnage de la scène : la boîte de dialogue sait ainsi où il se trouve.
public class PersonnageParlant : MonoBehaviour
{
    public string nomPersonnage;

    private static List<PersonnageParlant> personnagesActifs = new List<PersonnageParlant>();

    void OnEnable()
    {
        if (!personnagesActifs.Contains(this)) { personnagesActifs.Add(this); }
    }

    void OnDisable()
    {
        personnagesActifs.Remove(this);
    }

    // Retourne le personnage actif qui porte ce nom (majuscules ignorées), sinon null
    public static PersonnageParlant trouver(string nom)
    {
        if (string.IsNullOrEmpty(nom)) { return null; }

        foreach (PersonnageParlant personnage in personnagesActifs)
        {
            if (personnage == null) { continue; }
            if (string.Equals(personnage.nomPersonnage, nom, System.StringComparison.OrdinalIgnoreCase))
            {
                return personnage;
            }
        }
        return null;
    }
}
