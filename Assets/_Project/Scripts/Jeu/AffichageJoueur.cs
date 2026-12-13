using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Affichage en jeu : vie, argent, arme équipée avec munitions, objectif de mission
public class AffichageJoueur : MonoBehaviour
{
    [Header("Vie et argent")]
    [SerializeField] private Image imageBarreDeVie;
    [SerializeField] private TMP_Text texteVie;
    [SerializeField] private TMP_Text texteArgent;
    [SerializeField] private Color couleurVieBasse = new Color(1f, 0.25f, 0.15f);
    [SerializeField] private Color couleurViePleine = new Color(0.5f, 0.83f, 1f);

    [Header("Arme")]
    [SerializeField] private TMP_Text texteNomArme;
    [SerializeField] private TMP_Text texteMunitions;

    [Header("Objectif")]
    [SerializeField] private TMP_Text texteObjectif;
    [SerializeField] private GameObject panneauObjectif;

    [Header("Visibilité")]
    [SerializeField] private GameObject panneauAffichage;
    [SerializeField] private GameObject objetViseur;

    private Sante santeJoueur;
    private float delaiAvantRecherche;
    private int argentAffiche = -1;
    private int vieAffichee = -1;

    private void Start()
    {
        if (imageBarreDeVie != null)
        {
            imageBarreDeVie.type = Image.Type.Filled;
            imageBarreDeVie.fillMethod = Image.FillMethod.Horizontal;
            imageBarreDeVie.fillOrigin = 0;
        }

        trouverJoueur();
        if (texteObjectif != null && string.IsNullOrEmpty(texteObjectif.text))
        {
            changerObjectif("");
        }
    }

    private void Update()
    {
        mettreAJourVisibilite();

        if (santeJoueur == null)
        {
            delaiAvantRecherche -= Time.unscaledDeltaTime;
            if (delaiAvantRecherche <= 0f)
            {
                delaiAvantRecherche = 1f;
                trouverJoueur();
            }
        }

        mettreAJourBarreDeVie();
        mettreAJourArgent();
        mettreAJourArme();
    }

    // Change le texte de l'objectif (appelé par GestionnaireMissions)
    public void changerObjectif(string texte)
    {
        if (texteObjectif != null)
        {
            texteObjectif.text = texte;
        }
        if (panneauObjectif != null)
        {
            panneauObjectif.SetActive(!string.IsNullOrEmpty(texte));
        }
    }

    private void trouverJoueur()
    {
        GameObject joueur = GameObject.FindGameObjectWithTag("Player");
        if (joueur != null)
        {
            santeJoueur = joueur.GetComponent<Sante>();
        }
    }

    private void mettreAJourVisibilite()
    {
        bool enJeu = GestionnaireJeu.instance == null || GestionnaireJeu.instance.etatActuel == EtatJeu.Jeu;
        if (panneauAffichage != null && panneauAffichage.activeSelf != enJeu)
        {
            panneauAffichage.SetActive(enJeu);
        }

        if (objetViseur != null)
        {
            bool interfaceOuverte = GestionnaireJeu.instance != null && GestionnaireJeu.instance.interfaceOuverte;
            if (objetViseur.activeSelf == interfaceOuverte)
            {
                objetViseur.SetActive(!interfaceOuverte);
            }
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
            imageBarreDeVie.color = Color.Lerp(couleurVieBasse, couleurViePleine, pourcentage);
        }

        int vieArrondie = Mathf.CeilToInt(santeJoueur.pointsDeVieActuels);
        if (texteVie != null && vieArrondie != vieAffichee)
        {
            vieAffichee = vieArrondie;
            texteVie.text = vieArrondie.ToString();
        }
    }

    private void mettreAJourArgent()
    {
        if (texteArgent == null || Portefeuille.instance == null)
        {
            return;
        }

        int argent = Portefeuille.instance.argent;
        if (argent != argentAffiche)
        {
            argentAffiche = argent;
            texteArgent.text = "$ " + argent;
        }
    }

    private void mettreAJourArme()
    {
        SystemeArmes systemeArmes = SystemeArmes.instance;
        if (systemeArmes == null)
        {
            return;
        }

        if (texteNomArme != null)
        {
            texteNomArme.text = systemeArmes.nomArme(systemeArmes.armeEquipee);
        }

        if (texteMunitions != null)
        {
            if (systemeArmes.munitionsMaximum() > 0)
            {
                texteMunitions.text = systemeArmes.munitionsActuelles() + " / " + systemeArmes.munitionsMaximum();
            }
            else
            {
                texteMunitions.text = "";
            }
        }
    }
}
