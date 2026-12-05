using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Affichage en jeu : barre de vie, munitions et objectif de mission
public class AffichageJoueur : MonoBehaviour
{
    [Header("Barre de vie")]
    [SerializeField] private Image imageBarreDeVie;
    [SerializeField] private TMP_Text texteVie;
    [SerializeField] private Color couleurVieBasse = Color.red;
    [SerializeField] private Color couleurViePleine = Color.green;

    [Header("Munitions")]
    [SerializeField] private TMP_Text texteMunitions;

    [Header("Objectif")]
    [SerializeField] private TMP_Text texteObjectif;

    [Header("Visibilité")]
    // Cet objet est caché dans les menus et à l'écran de fin
    [SerializeField] private GameObject panneauAffichage;

    private Sante santeJoueur;
    private CombatJoueur combatJoueur;
    private float delaiAvantRecherche;

    private void Start()
    {
        // La barre de vie doit être en mode « Filled » pour utiliser fillAmount
        if (imageBarreDeVie != null)
        {
            imageBarreDeVie.type = Image.Type.Filled;
            imageBarreDeVie.fillMethod = Image.FillMethod.Horizontal;
            imageBarreDeVie.fillOrigin = 0;
        }

        trouverJoueur();
    }

    private void Update()
    {
        // On montre l'affichage seulement pendant la partie
        if (panneauAffichage != null)
        {
            bool doitEtreVisible = true;
            if (GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu)
            {
                doitEtreVisible = false;
            }
            if (panneauAffichage.activeSelf != doitEtreVisible)
            {
                panneauAffichage.SetActive(doitEtreVisible);
            }
        }

        // Si le joueur n'est pas encore trouvé, on réessaie une fois par seconde
        if (santeJoueur == null && combatJoueur == null)
        {
            delaiAvantRecherche -= Time.unscaledDeltaTime;
            if (delaiAvantRecherche <= 0f)
            {
                delaiAvantRecherche = 1f;
                trouverJoueur();
            }
            return;
        }

        mettreAJourBarreDeVie();
        mettreAJourMunitions();
    }

    // Change le texte de l'objectif (appelé par GestionnaireMissions)
    public void changerObjectif(string texte)
    {
        if (texteObjectif != null)
        {
            texteObjectif.text = texte;
        }
    }

    private void trouverJoueur()
    {
        GameObject joueur = GameObject.FindGameObjectWithTag("Player");
        if (joueur != null)
        {
            santeJoueur = joueur.GetComponent<Sante>();
            combatJoueur = joueur.GetComponent<CombatJoueur>();
        }
    }

    private void mettreAJourBarreDeVie()
    {
        if (santeJoueur == null)
        {
            return;
        }

        float pourcentage = santeJoueur.pourcentageDeVie();

        if (imageBarreDeVie != null)
        {
            imageBarreDeVie.fillAmount = pourcentage;
            // La barre passe du rouge au vert selon la vie restante
            imageBarreDeVie.color = Color.Lerp(couleurVieBasse, couleurViePleine, pourcentage);
        }

        if (texteVie != null)
        {
            texteVie.text = Mathf.CeilToInt(santeJoueur.pointsDeVieActuels).ToString();
        }
    }

    private void mettreAJourMunitions()
    {
        if (texteMunitions == null || combatJoueur == null)
        {
            return;
        }

        // Le pistolet est en main si son modèle est visible
        bool armeEnMain = combatJoueur.modelePistolet != null && combatJoueur.modelePistolet.activeSelf;

        if (armeEnMain)
        {
            texteMunitions.text = "Munitions : " + combatJoueur.munitionsActuelles + " / " + combatJoueur.munitionsMaximum;
        }
        else
        {
            texteMunitions.text = "Mains nues";
        }
    }
}
