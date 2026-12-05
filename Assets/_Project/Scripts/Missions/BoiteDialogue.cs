using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Boîte de dialogue en bas de l'écran : affiche les répliques une après l'autre
// et le petit texte d'aide (ex. « [E] Commencer : ... »).
public class BoiteDialogue : MonoBehaviour
{
    // Singleton simple : les autres scripts appellent BoiteDialogue.instance
    public static BoiteDialogue instance;

    [Header("Interface")]
    public TMP_Text texteDialogue;
    public TMP_Text texteAide;
    public GameObject panneauDialogue;

    [Header("Durée d'affichage d'une réplique")]
    [SerializeField][Range(1.0f, 5.0f)] private float dureeMinimum = 3.0f;
    [SerializeField][Range(5.0f, 15.0f)] private float dureeMaximum = 8.0f;
    [SerializeField][Range(0.01f, 0.2f)] private float secondesParCaractere = 0.05f;

    [Header("File d'attente")]
    [SerializeField][Range(2, 20)] private int tailleMaximaleFile = 8;

    // Répliques en attente (déjà formatées « NOM : texte »)
    private List<string> fileDeRepliques = new List<string>();
    private bool repliqueAffichee;
    private float tempsRestant;

    void Awake()
    {
        instance = this;
        // Au départ, rien n'est affiché
        if (panneauDialogue != null) { panneauDialogue.SetActive(false); }
        cacherAide();
    }

    void Update()
    {
        // On attend que la réplique en cours ait fini son temps.
        // unscaledDeltaTime : le temps continue même si le jeu est en pause (timeScale = 0)
        if (!repliqueAffichee) { return; }

        tempsRestant -= Time.unscaledDeltaTime;
        if (tempsRestant <= 0.0f)
        {
            afficherProchaineReplique();
        }
    }

    // Ajoute une réplique dans la file. Si rien n'est affiché, elle part tout de suite.
    public void afficherReplique(string personnage, string texte)
    {
        if (string.IsNullOrEmpty(texte)) { return; }

        string ligneComplete = personnage + " : " + texte;
        fileDeRepliques.Add(ligneComplete);

        // File trop longue : on enlève la plus vieille pour ne pas prendre de retard
        while (fileDeRepliques.Count > tailleMaximaleFile)
        {
            fileDeRepliques.RemoveAt(0);
        }

        if (!repliqueAffichee)
        {
            afficherProchaineReplique();
        }
    }

    // Vide la file et cache le panneau (utile pour un redémarrage de partie)
    public void viderFile()
    {
        fileDeRepliques.Clear();
        repliqueAffichee = false;
        if (panneauDialogue != null) { panneauDialogue.SetActive(false); }
    }

    // Affiche un texte d'aide (ex. « [E] Commencer : ... »)
    public void afficherAide(string texte)
    {
        if (texteAide == null) { return; }
        texteAide.text = texte;
        texteAide.gameObject.SetActive(true);
    }

    public void cacherAide()
    {
        if (texteAide == null) { return; }
        texteAide.gameObject.SetActive(false);
    }

    // Prend la première réplique de la file et l'affiche
    private void afficherProchaineReplique()
    {
        if (fileDeRepliques.Count == 0)
        {
            // Plus rien à dire : on cache le panneau
            repliqueAffichee = false;
            if (panneauDialogue != null) { panneauDialogue.SetActive(false); }
            return;
        }

        string prochaineLigne = fileDeRepliques[0];
        fileDeRepliques.RemoveAt(0);

        if (panneauDialogue != null) { panneauDialogue.SetActive(true); }
        if (texteDialogue != null) { texteDialogue.text = prochaineLigne; }

        // Plus la réplique est longue, plus elle reste longtemps (entre le minimum et le maximum)
        tempsRestant = Mathf.Clamp(prochaineLigne.Length * secondesParCaractere, dureeMinimum, dureeMaximum);
        repliqueAffichee = true;
    }
}
