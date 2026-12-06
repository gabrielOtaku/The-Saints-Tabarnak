using UnityEngine;
using System.Collections.Generic;

public static class GestionnaireAttaques
{
    // Multiplie les dégâts et la cadence des ennemis (réglé par GestionnaireMissions entre 0.8 et 1.2)
    public static float multiplicateurDifficulte = 1f;

    public static int nombreMaximumAttaquants = 2;

    private static List<GameObject> detenteursDeJeton = new List<GameObject>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void reinitialiser()
    {
        multiplicateurDifficulte = 1f;
        detenteursDeJeton.Clear();
    }

    // Un ennemi demande le droit d'attaquer au corps à corps
    public static bool demanderJeton(GameObject ennemi)
    {
        if (ennemi == null) { return false; }

        nettoyerLesDetenteurs();
        if (detenteursDeJeton.Contains(ennemi)) { return true; }
        if (detenteursDeJeton.Count >= nombreMaximumAttaquants) { return false; }

        detenteursDeJeton.Add(ennemi);
        return true;
    }

    public static void rendreJeton(GameObject ennemi)
    {
        detenteursDeJeton.Remove(ennemi);
    }

    public static int nombreDAttaquants()
    {
        nettoyerLesDetenteurs();
        return detenteursDeJeton.Count;
    }

    // Retire de la liste les ennemis détruits, désactivés ou morts
    private static void nettoyerLesDetenteurs()
    {
        for (int index = detenteursDeJeton.Count - 1; index >= 0; index--)
        {
            GameObject ennemi = detenteursDeJeton[index];
            bool doitEtreRetire = (ennemi == null || !ennemi.activeInHierarchy);

            if (!doitEtreRetire)
            {
                Sante santeEnnemi = ennemi.GetComponent<Sante>();
                if (santeEnnemi != null && santeEnnemi.estMort) { doitEtreRetire = true; }
            }

            if (doitEtreRetire) { detenteursDeJeton.RemoveAt(index); }
        }
    }
}
