using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;

// Réglages du joueur : inversion de l'axe Y de la souris et volumes (sauvegardés)
public class Parametres : MonoBehaviour
{
    // Lue par CameraJoueur
    public static bool inversionAxeY;

    [Header("Éléments d'interface")]
    public Toggle caseInversionY;
    public Slider curseurVolumeGeneral;
    public Slider curseurVolumeMusique;
    public Slider curseurVolumeEffets;
    public Slider curseurVolumeVoix;

    [Header("Audio")]
    public AudioMixer melangeurAudio;

    private const float volumeMinimum = 0.0001f;

    private const string cleInversion = "InversionAxeY";
    private const string cleGeneral = "VolumeGeneral";
    private const string cleMusique = "VolumeMusique";
    private const string cleEffets = "VolumeEffets";
    private const string cleVoix = "VolumeVoix";

    private void Awake()
    {
        inversionAxeY = PlayerPrefs.GetInt(cleInversion, 0) == 1;
    }

    private void Start()
    {
        if (caseInversionY != null)
        {
            caseInversionY.SetIsOnWithoutNotify(inversionAxeY);
            caseInversionY.onValueChanged.AddListener(changerInversionY);
        }

        if (curseurVolumeGeneral != null)
        {
            float valeurGenerale = chargerCurseur(curseurVolumeGeneral, cleGeneral, 1f);
            appliquerVolume("VolumeGeneral", valeurGenerale);
            curseurVolumeGeneral.onValueChanged.AddListener(changerVolumeGeneral);
        }
        if (curseurVolumeMusique != null)
        {
            float valeurMusique = chargerCurseur(curseurVolumeMusique, cleMusique, 0.8f);
            appliquerVolume("VolumeMusique", valeurMusique);
            curseurVolumeMusique.onValueChanged.AddListener(changerVolumeMusique);
        }
        if (curseurVolumeEffets != null)
        {
            float valeurEffets = chargerCurseur(curseurVolumeEffets, cleEffets, 1f);
            appliquerVolume("VolumeEffets", valeurEffets);
            curseurVolumeEffets.onValueChanged.AddListener(changerVolumeEffets);
        }
        if (curseurVolumeVoix != null)
        {
            float valeurVoix = chargerCurseur(curseurVolumeVoix, cleVoix, 1f);
            appliquerVolume("VolumeVoix", valeurVoix);
            curseurVolumeVoix.onValueChanged.AddListener(changerVolumeVoix);
        }
    }

    // Prépare un curseur et lui donne la valeur sauvegardée
    private float chargerCurseur(Slider curseur, string cleSauvegarde, float valeurParDefaut)
    {
        curseur.minValue = volumeMinimum;
        curseur.maxValue = 1f;
        curseur.wholeNumbers = false;
        float valeurSauvegardee = PlayerPrefs.GetFloat(cleSauvegarde, valeurParDefaut);
        curseur.SetValueWithoutNotify(valeurSauvegardee);
        return valeurSauvegardee;
    }

    private void changerInversionY(bool estCoche)
    {
        inversionAxeY = estCoche;
        PlayerPrefs.SetInt(cleInversion, estCoche ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void changerVolumeGeneral(float nouvelleValeur)
    {
        appliquerVolume("VolumeGeneral", nouvelleValeur);
        PlayerPrefs.SetFloat(cleGeneral, nouvelleValeur);
        PlayerPrefs.Save();
    }

    private void changerVolumeMusique(float nouvelleValeur)
    {
        appliquerVolume("VolumeMusique", nouvelleValeur);
        PlayerPrefs.SetFloat(cleMusique, nouvelleValeur);
        PlayerPrefs.Save();
    }

    private void changerVolumeEffets(float nouvelleValeur)
    {
        appliquerVolume("VolumeEffets", nouvelleValeur);
        PlayerPrefs.SetFloat(cleEffets, nouvelleValeur);
        PlayerPrefs.Save();
    }

    private void changerVolumeVoix(float nouvelleValeur)
    {
        appliquerVolume("VolumeVoix", nouvelleValeur);
        PlayerPrefs.SetFloat(cleVoix, nouvelleValeur);
        PlayerPrefs.Save();
    }

    // Transforme la valeur du curseur (0 à 1) en décibels et l'envoie au mixer
    private void appliquerVolume(string nomParametreMixer, float valeur)
    {
        float valeurSecurisee = Mathf.Max(valeur, volumeMinimum);
        float decibels = Mathf.Log10(valeurSecurisee) * 20f;

        if (melangeurAudio != null)
        {
            bool reussi = melangeurAudio.SetFloat(nomParametreMixer, decibels);
            if (!reussi)
            {
                Debug.LogWarning("Le paramètre « " + nomParametreMixer + " » n'est pas exposé dans l'AudioMixer.");
            }
        }
        else if (nomParametreMixer == "VolumeGeneral")
        {
            AudioListener.volume = valeurSecurisee;
        }
    }
}
