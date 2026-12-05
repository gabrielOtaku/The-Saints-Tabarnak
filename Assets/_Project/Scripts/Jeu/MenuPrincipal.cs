using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Menu principal (aussi utilisé pour la pause) : Démarrer, Paramètres, À propos, Quitter
public class MenuPrincipal : MonoBehaviour
{
    [Header("Panneaux")]
    public GameObject panneauMenu;
    public GameObject panneauParametres;
    public GameObject panneauAPropos;

    [Header("Textes")]
    public TMP_Text texteBoutonDemarrer;
    [SerializeField] private TMP_Text texteAPropos;

    // Les boutons sont branchés par le code (AddListener).
    // Si un champ est vide, on cherche le bouton par son nom dans le Canvas.
    [Header("Boutons (optionnels)")]
    [SerializeField] private Button boutonPourDemarrer;
    [SerializeField] private Button boutonPourParametres;
    [SerializeField] private Button boutonPourAPropos;
    [SerializeField] private Button boutonPourQuitter;
    [SerializeField] private Button boutonPourRetourParametres;
    [SerializeField] private Button boutonPourRetourAPropos;

    [Header("À propos")]
    [SerializeField] private string nomDuDeveloppeur = "Gabriel Hervé (Bibi)";

    private void Awake()
    {
        // On cherche les boutons manquants par leur nom
        if (boutonPourDemarrer == null) { boutonPourDemarrer = trouverBouton("BoutonDemarrer"); }
        if (boutonPourParametres == null) { boutonPourParametres = trouverBouton("BoutonParametres"); }
        if (boutonPourAPropos == null) { boutonPourAPropos = trouverBouton("BoutonAPropos"); }
        if (boutonPourQuitter == null) { boutonPourQuitter = trouverBouton("BoutonQuitter"); }
        if (boutonPourRetourParametres == null) { boutonPourRetourParametres = trouverBouton("BoutonRetourParametres"); }
        if (boutonPourRetourAPropos == null) { boutonPourRetourAPropos = trouverBouton("BoutonRetourAPropos"); }

        // On branche chaque bouton à sa méthode
        if (boutonPourDemarrer != null) { boutonPourDemarrer.onClick.AddListener(boutonDemarrer); }
        if (boutonPourParametres != null) { boutonPourParametres.onClick.AddListener(boutonParametres); }
        if (boutonPourAPropos != null) { boutonPourAPropos.onClick.AddListener(boutonAPropos); }
        if (boutonPourQuitter != null) { boutonPourQuitter.onClick.AddListener(boutonQuitter); }
        if (boutonPourRetourParametres != null) { boutonPourRetourParametres.onClick.AddListener(boutonRetour); }
        if (boutonPourRetourAPropos != null) { boutonPourRetourAPropos.onClick.AddListener(boutonRetour); }

        // On retrouve le texte du bouton Démarrer si on ne l'a pas donné
        if (texteBoutonDemarrer == null && boutonPourDemarrer != null)
        {
            texteBoutonDemarrer = boutonPourDemarrer.GetComponentInChildren<TMP_Text>(true);
        }

        // On retrouve le texte de la page À propos si on ne l'a pas donné
        if (texteAPropos == null)
        {
            TMP_Text[] tousLesTextes = GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text texteTrouve in tousLesTextes)
            {
                if (texteTrouve.name == "TexteAPropos")
                {
                    texteAPropos = texteTrouve;
                }
            }
        }

        remplirTexteAPropos();
    }

    // Affiche le menu principal (« Démarrer » au début, « Reprendre » après)
    public void afficherMenu(bool partieCommencee)
    {
        activerPanneau(panneauMenu, true);
        activerPanneau(panneauParametres, false);
        activerPanneau(panneauAPropos, false);

        if (texteBoutonDemarrer != null)
        {
            if (partieCommencee)
            {
                texteBoutonDemarrer.text = "Reprendre";
            }
            else
            {
                texteBoutonDemarrer.text = "Démarrer";
            }
        }
    }

    // Cache tous les panneaux du menu
    public void cacherMenu()
    {
        activerPanneau(panneauMenu, false);
        activerPanneau(panneauParametres, false);
        activerPanneau(panneauAPropos, false);
    }

    public void boutonDemarrer()
    {
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.demarrerOuReprendre();
        }
    }

    public void boutonParametres()
    {
        activerPanneau(panneauMenu, false);
        activerPanneau(panneauParametres, true);
        activerPanneau(panneauAPropos, false);
    }

    public void boutonAPropos()
    {
        activerPanneau(panneauMenu, false);
        activerPanneau(panneauParametres, false);
        activerPanneau(panneauAPropos, true);
    }

    // Sert aux deux boutons « Retour » (paramètres et à propos)
    public void boutonRetour()
    {
        activerPanneau(panneauMenu, true);
        activerPanneau(panneauParametres, false);
        activerPanneau(panneauAPropos, false);
    }

    public void boutonQuitter()
    {
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.quitterLeJeu();
        }
    }

    // Petite méthode pour éviter une erreur si un panneau n'est pas assigné
    private void activerPanneau(GameObject panneau, bool actif)
    {
        if (panneau != null)
        {
            panneau.SetActive(actif);
        }
    }

    // Cherche un bouton par son nom, même s'il est caché
    private Button trouverBouton(string nomDuBouton)
    {
        Button[] tousLesBoutons = GetComponentsInChildren<Button>(true);
        foreach (Button boutonTrouve in tousLesBoutons)
        {
            if (boutonTrouve.name == nomDuBouton)
            {
                return boutonTrouve;
            }
        }
        return null;
    }

    // Écrit le nom du développeur, les contrôles et les règles
    private void remplirTexteAPropos()
    {
        if (texteAPropos == null)
        {
            return;
        }

        string texte = "<b>THE SAINTS OF TABARNAK</b>\n";
        texte += "Développeur : " + nomDuDeveloppeur + "\n\n";

        texte += "<b>CONTRÔLES</b>\n";
        texte += "ZQSD / WASD : bouger\n";
        texte += "Shift : courir\n";
        texte += "Espace : sauter\n";
        texte += "Souris : caméra\n";
        texte += "Clic gauche : frapper / tirer\n";
        texte += "F : coup de pied\n";
        texte += "1 / 2 : changer d'arme\n";
        texte += "R : recharger\n";
        texte += "E : interagir / purifier\n";
        texte += "Échap : pause\n\n";

        texte += "<b>RÈGLES</b>\n";
        texte += "Purifie les clochers en vainquant les ennemis.\n";
        texte += "Bats le Grand Cône.\n";
        texte += "Ne meurs pas !";

        texteAPropos.text = texte;
    }
}
