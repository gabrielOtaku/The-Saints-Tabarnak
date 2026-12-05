using UnityEngine;
using UnityEngine.UI;

// À mettre sur un objet MissionMarker_Mx_Clocher avec un collider en « Is Trigger ».
// Quand les ennemis de la mission sont vaincus, on maintient E pendant 3 secondes pour purifier.
public class Clocher : MonoBehaviour
{
    [Header("Pouvoir donné")]
    // Valeurs possibles : "SuperSaut", "SuperVitesse", "Vie"
    public string pouvoirDonne = "SuperSaut";

    [Header("Purification")]
    [SerializeField][Range(1.0f, 10.0f)] private float dureePurification = 3.0f;

    [Header("Facultatif")]
    // Image de type « Filled » : sa valeur fillAmount montre la progression
    [SerializeField] private Image barreProgression;
    // Objet activé quand le clocher est purifié (lumière, particules...)
    [SerializeField] private GameObject effetPurification;

    private bool joueurDansZone;
    private bool estPurifie;
    private bool aideAffichee;
    private float progression;

    void Reset()
    {
        // Le collider doit être un trigger pour détecter le joueur
        Collider colliderDeLaZone = GetComponent<Collider>();
        if (colliderDeLaZone != null) { colliderDeLaZone.isTrigger = true; }
    }

    void Start()
    {
        // Au départ : pas d'effet et pas de barre
        if (effetPurification != null) { effetPurification.SetActive(false); }
        mettreAJourBarre();
    }

    void Update()
    {
        if (estPurifie || !joueurDansZone) { return; }

        GestionnaireMissions gestionnaire = GestionnaireMissions.instance;
        if (gestionnaire == null) { return; }

        // Pas d'action quand le jeu n'est pas en cours (pause, menu...)
        if (GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu) { return; }

        // Cas 1 : ce n'est pas le clocher de la mission en cours
        if (!gestionnaire.clocherEstActif(this))
        {
            progression = 0.0f;
            afficherAideTexte("Ce clocher n'est pas accessible pour l'instant.");
        }
        // Cas 2 : il reste des ennemis à vaincre
        else if (gestionnaire.ennemisRestants() > 0)
        {
            progression = 0.0f;
            afficherAideTexte("Élimine d'abord les ennemis (" + gestionnaire.ennemisRestants() + " restants)");
        }
        // Cas 3 : tout est prêt, il faut maintenir E
        else if (Input.GetKey(KeyCode.E))
        {
            progression += Time.deltaTime / dureePurification;
            afficherAideTexte("Purification en cours...");
            if (progression >= 1.0f)
            {
                purifier();
            }
        }
        else
        {
            // E relâchée : on recommence à zéro
            progression = 0.0f;
            afficherAideTexte("[E] Maintiens pour purifier le clocher");
        }

        mettreAJourBarre();
    }

    void OnTriggerEnter(Collider autreCollider)
    {
        if (autreCollider.CompareTag("Player")) { joueurDansZone = true; }
    }

    void OnTriggerExit(Collider autreCollider)
    {
        if (autreCollider.CompareTag("Player"))
        {
            joueurDansZone = false;
            progression = 0.0f;
            cacherAideSiNecessaire();
            mettreAJourBarre();
        }
    }

    void OnDisable()
    {
        joueurDansZone = false;
        cacherAideSiNecessaire();
    }

    // Le clocher est purifié : on prévient le gestionnaire qui donne le pouvoir
    private void purifier()
    {
        estPurifie = true;
        progression = 1.0f;
        cacherAideSiNecessaire();

        if (effetPurification != null) { effetPurification.SetActive(true); }
        if (barreProgression != null) { barreProgression.gameObject.SetActive(false); }

        if (GestionnaireMissions.instance != null)
        {
            GestionnaireMissions.instance.clocherPurifie(this);
        }
    }

    private void afficherAideTexte(string texte)
    {
        if (BoiteDialogue.instance != null)
        {
            BoiteDialogue.instance.afficherAide(texte);
            aideAffichee = true;
        }
    }

    private void cacherAideSiNecessaire()
    {
        if (aideAffichee && BoiteDialogue.instance != null)
        {
            BoiteDialogue.instance.cacherAide();
        }
        aideAffichee = false;
    }

    // La barre n'est visible que pendant qu'on purifie
    private void mettreAJourBarre()
    {
        if (barreProgression == null || estPurifie) { return; }
        barreProgression.fillAmount = progression;
        barreProgression.gameObject.SetActive(progression > 0.0f);
    }
}
