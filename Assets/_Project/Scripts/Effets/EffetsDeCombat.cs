using UnityEngine;

// Traçantes des balles, étincelles d'impact et retour de touche (réticule et son) quand le joueur blesse un ennemi
public class EffetsDeCombat : MonoBehaviour
{
    public static EffetsDeCombat instance;

    public Material materielTraceur;
    public Material materielEtincelle;
    public Material materielToucheEnnemi;
    [Range(50f, 600f)] public float vitesseTraceur = 260f;
    [Range(0.5f, 8f)] public float longueurTraceur = 3f;

    private float tempsProchainSonDeTouche;

    private void Awake()
    {
        instance = this;
    }

    public void tirerTraceur(Vector3 depart, Vector3 arrivee, bool aToucheQuelqueChose, Vector3 normale, bool toucheEnnemi)
    {
        GameObject objet = new GameObject("TraceurBalle");
        TraceurBalle traceur = objet.AddComponent<TraceurBalle>();
        traceur.preparer(depart, arrivee, aToucheQuelqueChose, normale, toucheEnnemi, materielTraceur, vitesseTraceur, longueurTraceur);
    }

    // Petite gerbe : étincelles jaunes sur un mur, pixels magenta sur un ennemi (ils sont faits de bugs)
    public void jouerImpact(Vector3 point, Vector3 normale, bool surEnnemi)
    {
        GameObject objet = new GameObject("Impact");
        objet.transform.position = point;
        if (normale.sqrMagnitude > 0.01f)
        {
            objet.transform.rotation = Quaternion.LookRotation(normale);
        }
        ParticleSystem particules = objet.AddComponent<ParticleSystem>();
        particules.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule principal = particules.main;
        principal.duration = 0.2f;
        principal.loop = false;
        principal.playOnAwake = false;
        principal.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
        principal.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
        principal.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        principal.gravityModifier = 1.2f;

        ParticleSystem.EmissionModule emission = particules.emission;
        emission.rateOverTime = 0f;
        short nombre = 10;
        if (surEnnemi)
        {
            nombre = 16;
        }
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, nombre) });

        ParticleSystem.ShapeModule forme = particules.shape;
        forme.shapeType = ParticleSystemShapeType.Cone;
        forme.angle = 35f;
        forme.radius = 0.02f;

        ParticleSystemRenderer affichage = objet.GetComponent<ParticleSystemRenderer>();
        affichage.renderMode = ParticleSystemRenderMode.Billboard;
        affichage.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (surEnnemi)
        {
            affichage.sharedMaterial = materielToucheEnnemi;
        }
        else
        {
            affichage.sharedMaterial = materielEtincelle;
        }

        particules.Play();
        Destroy(objet, 1f);

        if (!surEnnemi && SonsDeCombat.instance != null && Random.value < 0.5f)
        {
            SonsDeCombat.instance.jouerImpactMur(point);
        }
    }

    // Appelé chaque fois que le joueur blesse un ennemi, quelle que soit l'arme
    public void signalerTouche(Sante cible, Vector3 point)
    {
        if (cible == null)
        {
            return;
        }
        bool elimination = cible.estMort;
        if (Reticule.instance != null)
        {
            Reticule.instance.signalerTouche(elimination);
        }
        if (SonsDeCombat.instance == null)
        {
            return;
        }
        if (elimination)
        {
            SonsDeCombat.instance.jouerElimination();
            return;
        }
        if (Time.time < tempsProchainSonDeTouche)
        {
            return;
        }
        tempsProchainSonDeTouche = Time.time + 0.08f;
        IntelligenceEnnemi intelligence = cible.GetComponent<IntelligenceEnnemi>();
        bool estUnCone = intelligence != null && (intelligence.typeEnnemi == TypeEnnemi.ConeTueur || intelligence.typeEnnemi == TypeEnnemi.GrandCone);
        SonsDeCombat.instance.jouerToucheEnnemi(point, estUnCone);
    }
}
