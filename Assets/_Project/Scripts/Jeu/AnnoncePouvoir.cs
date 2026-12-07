using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Bandeau façon Saints Row IV quand un pouvoir est débloqué : glisse, grossit, flash, reste quelques secondes
public class AnnoncePouvoir : MonoBehaviour
{
    public static AnnoncePouvoir instance;

    [Header("Éléments (assignés par ConstructeurAnnonce)")]
    [SerializeField] private RectTransform bandeau;
    [SerializeField] private TMP_Text texteTitre;
    [SerializeField] private TMP_Text texteDescription;
    [SerializeField] private Image imageFlash;
    [SerializeField] private CanvasGroup groupeAffichage;

    [Header("Durées (secondes)")]
    [SerializeField] [Range(0.1f, 1.5f)] private float dureeEntree = 0.45f;
    [SerializeField] [Range(1f, 6f)] private float dureeAffichage = 3f;
    [SerializeField] [Range(0.1f, 1.5f)] private float dureeSortie = 0.4f;

    [Header("Mouvement")]
    [SerializeField] [Range(200f, 2500f)] private float decalageEntree = 1200f;
    [SerializeField] [Range(1f, 3f)] private float echelleEntree = 1.8f;

    private bool enCours;
    private float temps;

    private void Awake()
    {
        instance = this;
        cacher();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public void afficher(string titre, string description)
    {
        if (texteTitre != null)
        {
            texteTitre.text = titre;
        }
        if (texteDescription != null)
        {
            texteDescription.text = description;
        }
        temps = 0f;
        enCours = true;
    }

    private void Update()
    {
        if (!enCours)
        {
            return;
        }

        temps = temps + Time.unscaledDeltaTime;
        float dureeTotale = dureeEntree + dureeAffichage + dureeSortie;
        if (temps >= dureeTotale)
        {
            enCours = false;
            cacher();
            return;
        }

        float positionX = 0f;
        float echelle = 1f;
        float transparence = 1f;
        float intensiteFlash = 0f;

        if (temps < dureeEntree)
        {
            float progression = temps / dureeEntree;
            float douceur = 1f - (1f - progression) * (1f - progression) * (1f - progression);
            positionX = Mathf.Lerp(decalageEntree, 0f, douceur);
            echelle = Mathf.Lerp(echelleEntree, 1f, douceur);
            transparence = Mathf.Clamp01(progression * 3f);
            intensiteFlash = 0.8f * (1f - progression);
        }
        else if (temps < dureeEntree + dureeAffichage)
        {
            float tempsAffiche = temps - dureeEntree;
            echelle = 1f + 0.02f * Mathf.Sin(tempsAffiche * 6f);
        }
        else
        {
            float progression = (temps - dureeEntree - dureeAffichage) / dureeSortie;
            positionX = Mathf.Lerp(0f, -decalageEntree, progression * progression);
            transparence = 1f - progression;
        }

        appliquer(positionX, echelle, transparence, intensiteFlash);
    }

    private void cacher()
    {
        appliquer(0f, 1f, 0f, 0f);
    }

    private void appliquer(float positionX, float echelle, float transparence, float intensiteFlash)
    {
        if (bandeau != null)
        {
            bandeau.anchoredPosition = new Vector2(positionX, 0f);
            bandeau.localScale = new Vector3(echelle, echelle, 1f);
        }
        if (groupeAffichage != null)
        {
            groupeAffichage.alpha = transparence;
        }
        if (imageFlash != null)
        {
            Color couleur = imageFlash.color;
            couleur.a = intensiteFlash;
            imageFlash.color = couleur;
        }
    }
}
