using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Roue des armes façon Saints Row : maintenir Q, viser avec la souris, relâcher pour équiper.
// À mettre sur un objet toujours actif de l'interface (le panneau, lui, est caché).
public class RoueDesArmes : MonoBehaviour
{
    [Header("Interface")]
    public GameObject panneauRoue;
    [Tooltip("4 cases, index = valeur de TypeArme : haut, droite, bas, gauche")]
    public Image[] casesArmes = new Image[4];
    public TMP_Text texteNomArme;

    [Header("Réglages")]
    [SerializeField] [Range(0.05f, 1f)] private float vitesseRalenti = 0.25f;
    [Tooltip("Distance en pixels depuis le centre sous laquelle la sélection ne bouge pas")]
    [SerializeField] private float zoneMorte = 40f;
    [SerializeField] private Color couleurPossedee = new Color(0.23f, 0.12f, 0.36f, 0.95f);
    [SerializeField] private Color couleurNonPossedee = new Color(0.25f, 0.25f, 0.28f, 0.45f);
    [SerializeField] private Color couleurSurvol = new Color(1f, 0.48f, 0.1f, 1f);

    private bool roueOuverte;
    private int indexSurvole;

    private void Start()
    {
        if (panneauRoue != null)
        {
            panneauRoue.SetActive(false);
        }
    }

    private void Update()
    {
        if (roueOuverte)
        {
            gererRoueOuverte();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Q) && entreeAutorisee())
        {
            ouvrirRoue();
        }
    }

    private bool entreeAutorisee()
    {
        if (SystemeArmes.instance == null || Time.timeScale == 0f)
        {
            return false;
        }
        if (GestionnaireJeu.instance != null && (GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu || GestionnaireJeu.instance.interfaceOuverte))
        {
            return false;
        }
        return true;
    }

    private void ouvrirRoue()
    {
        roueOuverte = true;
        indexSurvole = (int)SystemeArmes.instance.armeEquipee;
        if (panneauRoue != null)
        {
            panneauRoue.SetActive(true);
        }
        Time.timeScale = vitesseRalenti;
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.ouvrirInterface();
        }
        rafraichirCases();
    }

    private void gererRoueOuverte()
    {
        // Pause ou fin de partie pendant la roue : on la ferme sans toucher au temps
        if (GestionnaireJeu.instance != null && (GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu || !GestionnaireJeu.instance.interfaceOuverte))
        {
            fermerRoue();
            return;
        }

        trouverCaseSurvolee();
        rafraichirCases();

        if (!Input.GetKey(KeyCode.Q))
        {
            if (SystemeArmes.instance != null && SystemeArmes.instance.possedeArme((TypeArme)indexSurvole))
            {
                SystemeArmes.instance.equiperArme((TypeArme)indexSurvole);
            }
            fermerRoue();
        }
    }

    // La case choisie suit la direction de la souris depuis le centre de l'écran
    private void trouverCaseSurvolee()
    {
        Vector2 centre = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Vector2 decalage = (Vector2)Input.mousePosition - centre;
        if (decalage.magnitude < zoneMorte)
        {
            return;
        }

        float angle = Mathf.Atan2(decalage.x, decalage.y) * Mathf.Rad2Deg;
        if (angle < 0f)
        {
            angle = angle + 360f;
        }
        indexSurvole = Mathf.RoundToInt(angle / 90f) % 4;
    }

    private void rafraichirCases()
    {
        SystemeArmes armes = SystemeArmes.instance;
        if (armes == null || casesArmes == null)
        {
            return;
        }

        for (int index = 0; index < casesArmes.Length && index < 4; index++)
        {
            if (casesArmes[index] == null)
            {
                continue;
            }

            if (index == indexSurvole)
            {
                casesArmes[index].color = couleurSurvol;
                casesArmes[index].transform.localScale = Vector3.one * 1.12f;
            }
            else
            {
                if (armes.possedeArme((TypeArme)index))
                {
                    casesArmes[index].color = couleurPossedee;
                }
                else
                {
                    casesArmes[index].color = couleurNonPossedee;
                }
                casesArmes[index].transform.localScale = Vector3.one;
            }
        }

        if (texteNomArme != null)
        {
            TypeArme survolee = (TypeArme)indexSurvole;
            string texte = armes.nomArme(survolee).ToUpper();
            if (!armes.possedeArme(survolee))
            {
                texte = texte + "\n(non possédée)";
            }
            else if (armes.armeUtiliseDesMunitions(survolee))
            {
                texte = texte + "\n" + armes.munitionsEnReserve(survolee) + " en réserve";
            }
            texteNomArme.text = texte;
        }
    }

    private void fermerRoue()
    {
        roueOuverte = false;
        if (panneauRoue != null)
        {
            panneauRoue.SetActive(false);
        }
        if (GestionnaireJeu.instance == null || GestionnaireJeu.instance.etatActuel == EtatJeu.Jeu)
        {
            Time.timeScale = 1f;
        }
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.fermerInterface();
        }
    }
}
