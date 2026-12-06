using UnityEngine;
using UnityEngine.Audio;

// Les ambiances musicales (l'index dans le tableau de clips = la valeur de l'enum)
public enum AmbianceMusicale { Menu, Exploration, Combat, Boss, Victoire, Defaite }

// Joue la musique avec un fondu enchaîné entre deux AudioSource
public class GestionnaireMusique : MonoBehaviour
{
    [Header("Musiques (dans l'ordre : Menu, Exploration, Combat, Boss, Victoire, Défaite)")]
    public AudioClip[] musiquesParAmbiance;

    [Header("Audio")]
    [SerializeField] private AudioMixerGroup groupeMusique;
    [SerializeField][Range(0.5f, 10f)] private float dureeDuFondu = 2f;
    [SerializeField][Range(0f, 1f)] private float volumeDesSources = 1f;

    [Header("Musique de combat automatique")]
    [SerializeField] private float distanceDeCombat = 20f;
    [SerializeField] private float delaiRetourExploration = 6f;

    public AmbianceMusicale ambianceActuelle = AmbianceMusicale.Menu;

    private AudioSource sourceActive;
    private AudioSource sourceInactive;
    private float progressionDuFondu = 1f;
    private bool musiqueDejaLancee;

    private GameObject joueur;
    private float delaiAvantVerification;
    private float tempsRestantEnCombat;

    private void Awake()
    {
        sourceActive = creerSource();
        sourceInactive = creerSource();
    }

    private void Update()
    {
        mettreAJourFondu();
        verifierMusiqueDeCombat();
    }

    // Change l'ambiance avec un fondu enchaîné
    public void jouerAmbiance(AmbianceMusicale ambiance)
    {
        if (musiqueDejaLancee && ambiance == ambianceActuelle)
        {
            return;
        }
        musiqueDejaLancee = true;
        ambianceActuelle = ambiance;

        AudioClip nouveauClip = null;
        int index = (int)ambiance;
        if (musiquesParAmbiance != null && index < musiquesParAmbiance.Length)
        {
            nouveauClip = musiquesParAmbiance[index];
        }

        AudioSource sourceTemporaire = sourceActive;
        sourceActive = sourceInactive;
        sourceInactive = sourceTemporaire;

        sourceActive.Stop();
        sourceActive.clip = nouveauClip;
        sourceActive.volume = 0f;
        if (nouveauClip != null)
        {
            sourceActive.Play();
        }

        progressionDuFondu = 0f;
    }

    public void musiqueDeJeu()
    {
        bool musiqueDeMenuOuDeFin = ambianceActuelle == AmbianceMusicale.Menu
            || ambianceActuelle == AmbianceMusicale.Victoire
            || ambianceActuelle == AmbianceMusicale.Defaite;

        if (!musiqueDejaLancee || musiqueDeMenuOuDeFin)
        {
            tempsRestantEnCombat = 0f;
            jouerAmbiance(AmbianceMusicale.Exploration);
        }
    }

    private AudioSource creerSource()
    {
        AudioSource nouvelleSource = gameObject.AddComponent<AudioSource>();
        nouvelleSource.playOnAwake = false;
        nouvelleSource.loop = true;
        nouvelleSource.spatialBlend = 0f;
        nouvelleSource.volume = 0f;
        nouvelleSource.outputAudioMixerGroup = groupeMusique;
        return nouvelleSource;
    }

    // Time.unscaledDeltaTime : le fondu marche aussi quand le jeu est en pause (timeScale = 0)
    private void mettreAJourFondu()
    {
        if (progressionDuFondu >= 1f)
        {
            return;
        }

        progressionDuFondu += Time.unscaledDeltaTime / dureeDuFondu;

        if (progressionDuFondu >= 1f)
        {
            progressionDuFondu = 1f;
            sourceActive.volume = volumeDesSources;
            sourceInactive.volume = 0f;
            sourceInactive.Stop();
        }
        else
        {
            sourceActive.volume = progressionDuFondu * volumeDesSources;
            sourceInactive.volume = (1f - progressionDuFondu) * volumeDesSources;
        }
    }

    // Passe en musique de combat quand un ennemi est proche, et revient après quelques secondes
    private void verifierMusiqueDeCombat()
    {
        if (GestionnaireJeu.instance == null || GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu)
        {
            return;
        }
        if (ambianceActuelle != AmbianceMusicale.Exploration && ambianceActuelle != AmbianceMusicale.Combat)
        {
            return;
        }

        tempsRestantEnCombat -= Time.unscaledDeltaTime;

        delaiAvantVerification -= Time.unscaledDeltaTime;
        if (delaiAvantVerification <= 0f)
        {
            delaiAvantVerification = 0.5f;
            if (ennemiVivantProche())
            {
                tempsRestantEnCombat = delaiRetourExploration;
            }
        }

        if (tempsRestantEnCombat > 0f && ambianceActuelle == AmbianceMusicale.Exploration)
        {
            jouerAmbiance(AmbianceMusicale.Combat);
        }
        else if (tempsRestantEnCombat <= 0f && ambianceActuelle == AmbianceMusicale.Combat)
        {
            jouerAmbiance(AmbianceMusicale.Exploration);
        }
    }

    private bool ennemiVivantProche()
    {
        if (joueur == null)
        {
            joueur = GameObject.FindGameObjectWithTag("Player");
        }
        if (joueur == null)
        {
            return false;
        }

        GameObject[] tousLesEnnemis = GameObject.FindGameObjectsWithTag("Ennemi");
        foreach (GameObject ennemi in tousLesEnnemis)
        {
            Sante santeEnnemi = ennemi.GetComponent<Sante>();
            if (santeEnnemi != null && santeEnnemi.estMort)
            {
                continue;
            }

            float distance = Vector3.Distance(joueur.transform.position, ennemi.transform.position);
            if (distance <= distanceDeCombat)
            {
                return true;
            }
        }
        return false;
    }
}
