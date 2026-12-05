using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Fenêtre de fin de partie (victoire ou défaite)
public class EcranFin : MonoBehaviour
{
    [Header("Éléments d'interface")]
    [SerializeField] private GameObject panneauFin;
    [SerializeField] private TMP_Text texteTitre;
    [SerializeField] private TMP_Text texteMessage;
    [SerializeField] private Button boutonPourRetourMenu;

    [Header("Couleurs du titre")]
    [SerializeField] private Color couleurVictoire = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color couleurDefaite = new Color(0.9f, 0.15f, 0.15f);

    private void Awake()
    {
        // Si le bouton n'est pas assigné, on le cherche par son nom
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

        // La fenêtre est cachée au départ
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
            if (estVictoire)
            {
                texteTitre.text = "VICTOIRE !";
                texteTitre.color = couleurVictoire;
            }
            else
            {
                texteTitre.text = "DÉFAITE";
                texteTitre.color = couleurDefaite;
            }
        }

        if (texteMessage != null)
        {
            texteMessage.text = message;
        }
    }

    public void cacher()
    {
        if (panneauFin != null)
        {
            panneauFin.SetActive(false);
        }
    }

    // Bouton « Retour au menu »
    public void boutonRetourMenu()
    {
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.retourAuMenu();
        }
    }
}
