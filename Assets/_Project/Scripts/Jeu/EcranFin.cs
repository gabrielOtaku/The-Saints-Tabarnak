using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

// Fenêtre de fin de partie : « MISSION RÉUSSIE » ou « T'ES MORT »
public class EcranFin : MonoBehaviour
{
    [Header("Éléments d'interface")]
    [SerializeField] private GameObject panneauFin;
    [SerializeField] private Image imageBandeau;
    [SerializeField] private TMP_Text texteTitre;
    [SerializeField] private TMP_Text texteMessage;
    [SerializeField] private Button boutonPourRetourMenu;

    [Header("Couleurs")]
    [SerializeField] private Color couleurBandeauVictoire = new Color(0.23f, 0.12f, 0.36f, 0.96f);
    [SerializeField] private Color couleurBandeauDefaite = new Color(0.45f, 0.04f, 0.06f, 0.96f);
    [SerializeField] private Color couleurTitreVictoire = new Color(1f, 0.48f, 0.1f);
    [SerializeField] private Color couleurTitreDefaite = Color.white;

    private void Awake()
    {
        if (boutonPourRetourMenu == null)
        {
            Button[] tousLesBoutons = GetComponentsInChildren<Button>(true);
            foreach (Button boutonTrouve in tousLesBoutons)
            {
                if (boutonTrouve.name == "BoutonRetourMenu")
                {
                    boutonPourRetourMenu = boutonTrouve;
                }
            }
        }

        if (boutonPourRetourMenu != null)
        {
            boutonPourRetourMenu.onClick.AddListener(boutonRetourMenu);
        }

        cacher();
    }

    public void afficher(bool estVictoire, string message)
    {
        if (panneauFin != null)
        {
            panneauFin.SetActive(true);
        }

        if (texteTitre != null)
        {
            texteTitre.text = estVictoire ? "MISSION RÉUSSIE" : "T'ES MORT";
            texteTitre.color = estVictoire ? couleurTitreVictoire : couleurTitreDefaite;
        }

        if (imageBandeau != null)
        {
            imageBandeau.color = estVictoire ? couleurBandeauVictoire : couleurBandeauDefaite;
        }

        if (texteMessage != null)
        {
            texteMessage.text = message;
        }

        if (boutonPourRetourMenu != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(boutonPourRetourMenu.gameObject);
        }
    }

    public void cacher()
    {
        if (panneauFin != null)
        {
            panneauFin.SetActive(false);
        }
    }

    public void boutonRetourMenu()
    {
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.retourAuMenu();
        }
    }
}
