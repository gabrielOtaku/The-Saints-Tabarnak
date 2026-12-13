using UnityEngine;
using UnityEngine.Audio;

// Bruitages du combat : tirs, coups dans le vide, touches sur les ennemis, explosions et recharges
public class SonsDeCombat : MonoBehaviour
{
    public static SonsDeCombat instance;

    public AudioMixerGroup groupeEffets;

    [Header("Armes")]
    public AudioClip tirPistolet;
    public AudioClip tirMitraillette;
    public AudioClip tirFusil;
    public AudioClip tirCone;
    public AudioClip jetSlush;
    public AudioClip recharge;
    public AudioClip chargeurVide;

    [Header("Coups")]
    public AudioClip coupVide;
    public AudioClip coupVideLourd;
    public AudioClip coupTouche;
    public AudioClip toucheCone;

    [Header("Retour au joueur")]
    public AudioClip toucheEnnemi;
    public AudioClip elimination;
    public AudioClip joueurTouche;
    public AudioClip impactMur;
    public AudioClip explosion;

    private AudioSource sourceDuJoueur;
    private AudioSource sourceDuSlush;

    private void Awake()
    {
        instance = this;
        sourceDuJoueur = creerSource(false);
        sourceDuSlush = creerSource(true);
        sourceDuSlush.clip = jetSlush;
    }

    private AudioSource creerSource(bool enBoucle)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = enBoucle;
        source.spatialBlend = 0f;
        source.outputAudioMixerGroup = groupeEffets;
        return source;
    }

    public void jouerTir(TypeArme arme)
    {
        if (arme == TypeArme.Pistolet) { jouer(tirPistolet, 0.9f); }
        else if (arme == TypeArme.Mitraillette) { jouer(tirMitraillette, 0.7f); }
        else if (arme == TypeArme.FusilAPompe) { jouer(tirFusil, 1f); }
        else if (arme == TypeArme.LanceCones) { jouer(tirCone, 0.9f); }
    }

    public void jouerCoupDansLeVide(bool armeLourde)
    {
        if (armeLourde) { jouer(coupVideLourd, 0.8f); }
        else { jouer(coupVide, 0.7f); }
    }

    public void jouerRecharge()
    {
        jouer(recharge, 0.7f);
    }

    public void jouerChargeurVide()
    {
        jouer(chargeurVide, 0.8f);
    }

    public void jouerJoueurTouche()
    {
        jouer(joueurTouche, 0.8f);
    }

    public void jouerElimination()
    {
        jouer(elimination, 0.8f);
    }

    // Le « tic » de confirmation au joueur, plus le bruit du coup sur l'ennemi lui-même
    public void jouerToucheEnnemi(Vector3 position, bool estUnCone)
    {
        jouer(toucheEnnemi, 0.55f);
        if (estUnCone) { jouerA(toucheCone, position, 0.8f); }
        else { jouerA(coupTouche, position, 0.9f); }
    }

    public void jouerImpactMur(Vector3 position)
    {
        jouerA(impactMur, position, 0.45f);
    }

    public void jouerExplosion(Vector3 position)
    {
        jouerA(explosion, position, 1f);
    }

    public void demarrerJetDeSlush()
    {
        if (sourceDuSlush.clip != null && !sourceDuSlush.isPlaying)
        {
            sourceDuSlush.volume = 0.6f;
            sourceDuSlush.Play();
        }
    }

    public void arreterJetDeSlush()
    {
        if (sourceDuSlush.isPlaying)
        {
            sourceDuSlush.Stop();
        }
    }

    private void jouer(AudioClip clip, float volume)
    {
        if (clip == null)
        {
            return;
        }
        sourceDuJoueur.pitch = Random.Range(0.94f, 1.06f);
        sourceDuJoueur.PlayOneShot(clip, volume);
    }

    // Un son placé dans le monde : plus faible quand il est loin de la caméra
    private void jouerA(AudioClip clip, Vector3 position, float volume)
    {
        if (clip == null)
        {
            return;
        }
        GameObject objet = new GameObject("Son_" + clip.name);
        objet.transform.position = position;
        AudioSource source = objet.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = 1f;
        source.minDistance = 4f;
        source.maxDistance = 70f;
        source.pitch = Random.Range(0.92f, 1.08f);
        source.outputAudioMixerGroup = groupeEffets;
        source.Play();
        Destroy(objet, clip.length / source.pitch + 0.1f);
    }
}
