using UnityEngine;
using UnityEngine.UI;

// Sur un objet MissionMarker_Mx_Clocher avec un collider « Is Trigger » : maintenir E pour purifier.
public class Clocher : MonoBehaviour
{
    [Header("Pouvoir donné")]
    // "SuperSaut", "SuperVitesse" ou "Vie"
    public string pouvoirDonne = "SuperSaut";

    [Header("Purification")]
    [SerializeField][Range(1.0f, 10.0f)] private float dureePurification = 3.0f;

    [Header("Facultatif")]
    [SerializeField] private Image barreProgression;
    [SerializeField] private GameObject effetPurification;

    private bool joueurDansZone;
    private bool estPurifie;
    private bool aideAffichee;
    private float progression;

    void Reset()
    {
        Collider colliderDeLaZone = GetComponent<Collider>();
        if (colliderDeLaZone != null) { colliderDeLaZone.isTrigger = true; }
    }

    void Start()
    {
        if (effetPurification != null) { effetPurification.SetActive(false); }
        mettreAJourBarre();
    }

    void Update()
    {
        if (estPurifie || !joueurDansZone) { return; }

        GestionnaireMissions gestionnaire = GestionnaireMissions.instance;
        if (gestionnaire == null) { return; }

        if (GestionnaireJeu.instance != null && (GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu || GestionnaireJeu.instance.interfaceOuverte))
        {
            progression = 0.0f;
            mettreAJourBarre();
            return;
        }

        if (!gestionnaire.clocherEstActif(this))
        {
            progression = 0.0f;
            afficherAideTexte("Ce clocher n'est pas accessible pour l'instant.");
        }
        else if (gestionnaire.ennemisRestants() > 0)
        {
            progression = 0.0f;
            afficherAideTexte("Élimine d'abord les ennemis (" + gestionnaire.ennemisRestants() + " restants)");
        }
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

    // Prévient le gestionnaire, qui donne le pouvoir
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

    private void mettreAJourBarre()
    {
        if (barreProgression == null || estPurifie) { return; }
        barreProgression.fillAmount = progression;
        barreProgression.gameObject.SetActive(progression > 0.0f);
    }
}
