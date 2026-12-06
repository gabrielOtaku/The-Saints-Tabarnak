using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Répliques : sous-titre en bas si le personnage est proche, sinon encadré façon Borderlands
// (portrait + nom + texte qui s'écrit) à gauche de la mini-carte. Gère aussi le texte d'aide.
public class BoiteDialogue : MonoBehaviour
{
    public static BoiteDialogue instance;

    [Header("Sous-titre (personnage proche)")]
    public TMP_Text texteDialogue;
    public TMP_Text texteAide;
    public GameObject panneauDialogue;

    [Header("Encadré à distance")]
    public GameObject panneauDistant;
    public RectTransform cadrePortrait;
    public Image imagePortrait;
    public TMP_Text texteSansPortrait;
    public TMP_Text texteNomDistant;
    public TMP_Text texteRepliqueDistante;

    [Header("Portraits (clés sans accents ni espaces)")]
    public Sprite[] portraits;
    public string[] clesPortraits;

    [Header("Distance du sous-titre")]
    [SerializeField][Range(5.0f, 40.0f)] private float distanceSousTitre = 15.0f;

    [Header("Durée d'affichage d'une réplique")]
    [SerializeField][Range(1.0f, 5.0f)] private float dureeMinimum = 3.0f;
    [SerializeField][Range(5.0f, 15.0f)] private float dureeMaximum = 8.0f;
    [SerializeField][Range(0.01f, 0.2f)] private float secondesParCaractere = 0.05f;

    [Header("File d'attente")]
    [SerializeField][Range(2, 20)] private int tailleMaximaleFile = 8;

    [Header("Effets de l'encadré")]
    [SerializeField][Range(20.0f, 120.0f)] private float caracteresParSeconde = 60.0f;
    [SerializeField][Range(0.1f, 1.5f)] private float dureeGresillement = 0.6f;
    [SerializeField][Range(1.0f, 15.0f)] private float amplitudeTremblement = 6.0f;
    [SerializeField][Range(2.0f, 20.0f)] private float vitesseGlissement = 9.0f;

    private List<string> nomsEnAttente = new List<string>();
    private List<string> textesEnAttente = new List<string>();
    private bool repliqueAffichee;
    private float tempsRestant;

    private bool repliqueDistanteEnCours;
    private bool distantDoitEtreVisible;
    private float caracteresVisibles;
    private float tempsGresillement;
    private RectTransform rectanglePanneauDistant;
    private Vector2 positionAffichee;
    private Vector2 positionCachee;
    private Vector2 positionPortraitDepart;
    private GameObject joueur;

    void Awake()
    {
        instance = this;

        if (panneauDialogue != null) { panneauDialogue.SetActive(false); }

        if (panneauDistant != null)
        {
            rectanglePanneauDistant = panneauDistant.GetComponent<RectTransform>();
            positionAffichee = rectanglePanneauDistant.anchoredPosition;
            positionCachee = positionAffichee + new Vector2(rectanglePanneauDistant.sizeDelta.x + 450.0f, 0.0f);
            rectanglePanneauDistant.anchoredPosition = positionCachee;
            panneauDistant.SetActive(false);
        }
        if (cadrePortrait != null) { positionPortraitDepart = cadrePortrait.anchoredPosition; }

        cacherAide();
    }

    void Update()
    {
        mettreAJourGlissement();

        if (!repliqueAffichee) { return; }

        // unscaledDeltaTime : le temps continue même si le jeu est en pause (timeScale = 0)
        tempsRestant -= Time.unscaledDeltaTime;

        if (repliqueDistanteEnCours)
        {
            ecrireProgressivement();
            gresillerPortrait();
        }

        if (tempsRestant <= 0.0f)
        {
            afficherProchaineReplique();
        }
    }

    // Ajoute une réplique dans la file. Si rien n'est affiché, elle part tout de suite.
    public void afficherReplique(string personnage, string texte)
    {
        if (string.IsNullOrEmpty(texte)) { return; }

        nomsEnAttente.Add(personnage);
        textesEnAttente.Add(texte);

        while (textesEnAttente.Count > tailleMaximaleFile)
        {
            nomsEnAttente.RemoveAt(0);
            textesEnAttente.RemoveAt(0);
        }

        if (!repliqueAffichee)
        {
            afficherProchaineReplique();
        }
    }

    // Vide la file et cache tout (utile pour un redémarrage de partie)
    public void viderFile()
    {
        nomsEnAttente.Clear();
        textesEnAttente.Clear();
        repliqueAffichee = false;
        repliqueDistanteEnCours = false;
        distantDoitEtreVisible = false;
        if (panneauDialogue != null) { panneauDialogue.SetActive(false); }
        if (panneauDistant != null)
        {
            rectanglePanneauDistant.anchoredPosition = positionCachee;
            panneauDistant.SetActive(false);
        }
    }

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

    // Retourne la clé du portrait : « MAÎTRE DU JEU » devient « MaitreDuJeu »
    public static string cleDuPersonnage(string nom)
    {
        if (string.IsNullOrEmpty(nom)) { return ""; }

        string decompose = nom.Normalize(NormalizationForm.FormD);
        StringBuilder resultat = new StringBuilder();
        bool debutDeMot = true;

        foreach (char caractere in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) == UnicodeCategory.NonSpacingMark) { continue; }
            if (!char.IsLetterOrDigit(caractere))
            {
                debutDeMot = true;
                continue;
            }
            if (debutDeMot) { resultat.Append(char.ToUpperInvariant(caractere)); }
            else { resultat.Append(char.ToLowerInvariant(caractere)); }
            debutDeMot = false;
        }
        return resultat.ToString();
    }

    // Prend la première réplique de la file et l'affiche au bon endroit
    private void afficherProchaineReplique()
    {
        if (textesEnAttente.Count == 0)
        {
            repliqueAffichee = false;
            repliqueDistanteEnCours = false;
            distantDoitEtreVisible = false;
            if (panneauDialogue != null) { panneauDialogue.SetActive(false); }
            return;
        }

        string nom = nomsEnAttente[0];
        string texte = textesEnAttente[0];
        nomsEnAttente.RemoveAt(0);
        textesEnAttente.RemoveAt(0);

        // Plus la réplique est longue, plus elle reste longtemps (entre le minimum et le maximum)
        tempsRestant = Mathf.Clamp((nom.Length + texte.Length + 3) * secondesParCaractere, dureeMinimum, dureeMaximum);
        repliqueAffichee = true;

        if (personnageEstProche(nom) || panneauDistant == null)
        {
            afficherSousTitre(nom, texte);
        }
        else
        {
            afficherEncadreDistant(nom, texte);
        }
    }

    private void afficherSousTitre(string nom, string texte)
    {
        repliqueDistanteEnCours = false;
        distantDoitEtreVisible = false;

        if (panneauDialogue != null) { panneauDialogue.SetActive(true); }
        if (texteDialogue != null)
        {
            string couleurHexadecimale = ColorUtility.ToHtmlStringRGB(couleurDuNom(cleDuPersonnage(nom)));
            texteDialogue.text = "<color=#" + couleurHexadecimale + ">" + nom + "</color> : " + texte;
        }
    }

    private void afficherEncadreDistant(string nom, string texte)
    {
        if (panneauDialogue != null) { panneauDialogue.SetActive(false); }

        repliqueDistanteEnCours = true;
        distantDoitEtreVisible = true;
        panneauDistant.SetActive(true);
        caracteresVisibles = 0.0f;
        tempsGresillement = 0.0f;

        string cle = cleDuPersonnage(nom);
        Sprite portrait = portraitDuPersonnage(cle);
        if (imagePortrait != null)
        {
            imagePortrait.sprite = portrait;
            imagePortrait.enabled = portrait != null;
        }
        if (texteSansPortrait != null) { texteSansPortrait.gameObject.SetActive(portrait == null); }

        if (texteNomDistant != null)
        {
            texteNomDistant.text = nom.ToUpperInvariant();
            texteNomDistant.color = couleurDuNom(cle);
        }
        if (texteRepliqueDistante != null)
        {
            texteRepliqueDistante.text = texte;
            texteRepliqueDistante.maxVisibleCharacters = 0;
        }
    }

    // Effet machine à écrire
    private void ecrireProgressivement()
    {
        if (texteRepliqueDistante == null) { return; }
        caracteresVisibles += caracteresParSeconde * Time.unscaledDeltaTime;
        texteRepliqueDistante.maxVisibleCharacters = (int)caracteresVisibles;
    }

    // Petit tremblement et clignotement du portrait à l'ouverture
    private void gresillerPortrait()
    {
        if (tempsGresillement >= dureeGresillement) { return; }
        tempsGresillement += Time.unscaledDeltaTime;

        bool fini = tempsGresillement >= dureeGresillement;
        if (cadrePortrait != null)
        {
            Vector2 secousse = new Vector2(Random.Range(-amplitudeTremblement, amplitudeTremblement), Random.Range(-amplitudeTremblement, amplitudeTremblement));
            if (fini) { secousse = Vector2.zero; }
            cadrePortrait.anchoredPosition = positionPortraitDepart + secousse;
        }
        if (imagePortrait != null)
        {
            bool clignote = !fini && Random.value < 0.35f;
            imagePortrait.color = clignote ? new Color(0.6f, 0.9f, 1.0f, 0.3f) : Color.white;
        }
    }

    // Glisse l'encadré depuis la droite, ou le renvoie à droite quand il n'est plus utile
    private void mettreAJourGlissement()
    {
        if (panneauDistant == null || !panneauDistant.activeSelf) { return; }

        Vector2 cible = distantDoitEtreVisible ? positionAffichee : positionCachee;
        float facteur = Mathf.Clamp01(vitesseGlissement * Time.unscaledDeltaTime);
        rectanglePanneauDistant.anchoredPosition = Vector2.Lerp(rectanglePanneauDistant.anchoredPosition, cible, facteur);

        if (!distantDoitEtreVisible && Vector2.Distance(rectanglePanneauDistant.anchoredPosition, positionCachee) < 2.0f)
        {
            panneauDistant.SetActive(false);
        }
    }

    // Un personnage de la scène à 15 m ou moins : sous-titre. Sinon : communication à distance.
    private bool personnageEstProche(string nom)
    {
        PersonnageParlant personnage = PersonnageParlant.trouver(nom);
        if (personnage == null) { return false; }

        if (joueur == null) { joueur = GameObject.FindGameObjectWithTag("Player"); }
        if (joueur == null) { return true; }

        return Vector3.Distance(personnage.transform.position, joueur.transform.position) <= distanceSousTitre;
    }

    private Sprite portraitDuPersonnage(string cle)
    {
        if (portraits == null || clesPortraits == null || cle == "") { return null; }

        for (int index = 0; index < clesPortraits.Length && index < portraits.Length; index++)
        {
            if (string.Equals(clesPortraits[index], cle, System.StringComparison.OrdinalIgnoreCase)) { return portraits[index]; }
        }
        // « InspecteurSaaq » trouve le portrait « Inspecteur »
        for (int index = 0; index < clesPortraits.Length && index < portraits.Length; index++)
        {
            if (!string.IsNullOrEmpty(clesPortraits[index]) && cle.StartsWith(clesPortraits[index], System.StringComparison.OrdinalIgnoreCase)) { return portraits[index]; }
        }
        return null;
    }

    private Color couleurDuNom(string cle)
    {
        if (cle == "MaitreDuJeu") { return new Color(0.5f, 0.83f, 1.0f); }
        if (cle == "TiGuy") { return new Color(1.0f, 0.48f, 0.1f); }
        if (cle == "Ginette") { return new Color(1.0f, 0.55f, 0.8f); }
        if (cle == "Heros") { return new Color(0.5f, 1.0f, 0.55f); }
        if (cle == "Steve") { return new Color(1.0f, 0.9f, 0.3f); }
        if (cle == "Preposee") { return new Color(0.8f, 0.7f, 1.0f); }
        if (cle.StartsWith("GrandCone")) { return new Color(1.0f, 0.35f, 0.3f); }
        return new Color(1.0f, 0.95f, 0.6f);
    }
}
