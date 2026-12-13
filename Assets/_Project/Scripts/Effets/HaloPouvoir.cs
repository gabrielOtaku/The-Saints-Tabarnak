using UnityEngine;

// Halo lumineux autour du joueur quand un pouvoir est actif ; tout est créé par code
public class HaloPouvoir : MonoBehaviour
{
    [SerializeField] [Range(500f, 20000f)] private float intensiteLumiere = 4000f;
    [SerializeField] [Range(2f, 15f)] private float porteeLumiere = 7f;
    [SerializeField] [Range(5f, 80f)] private float tauxParticules = 40f;
    [SerializeField] [Range(1f, 6f)] private float luminositeParticules = 3f;
    [SerializeField] [Range(1f, 30f)] private float vitessePulsation = 14f;

    private Light lumiere;
    private ParticleSystem systemeParticules;
    private Material materiauParticules;
    private Texture2D textureRonde;

    private bool actif;
    private bool pulsationActive;
    private Color couleurActuelle = Color.white;
    private float niveauCible = 1f;
    private float niveauAffiche;

    private void Awake()
    {
        creerLumiere();
        creerParticules();
        appliquerCouleur(couleurActuelle);
        appliquerNiveau(0f, false);
    }

    private void OnDestroy()
    {
        if (materiauParticules != null)
        {
            Destroy(materiauParticules);
        }
        if (textureRonde != null)
        {
            Destroy(textureRonde);
        }
    }

    public void activer(Color couleur)
    {
        actif = true;
        couleurActuelle = couleur;
        appliquerCouleur(couleur);
        if (systemeParticules != null && !systemeParticules.isPlaying)
        {
            systemeParticules.Play();
        }
    }

    public void desactiver()
    {
        actif = false;
        pulsationActive = false;
    }

    // Niveau 0..1 : taille et force du halo ; la pulsation fait battre l'intensité
    public void regler(float niveau, bool pulsation)
    {
        niveauCible = Mathf.Clamp01(niveau);
        pulsationActive = pulsation;
    }

    private void Update()
    {
        float cible = actif ? niveauCible : 0f;
        niveauAffiche = Mathf.MoveTowards(niveauAffiche, cible, 4f * Time.unscaledDeltaTime);
        appliquerNiveau(niveauAffiche, pulsationActive);
    }

    private void appliquerNiveau(float niveau, bool pulsation)
    {
        float pulse = 1f;
        if (pulsation)
        {
            pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * vitessePulsation);
        }

        if (lumiere != null)
        {
            lumiere.enabled = niveau > 0.01f;
            lumiere.intensity = intensiteLumiere * niveau * pulse;
            lumiere.range = porteeLumiere * (0.5f + 0.5f * niveau);
        }

        if (systemeParticules != null)
        {
            ParticleSystem.EmissionModule emission = systemeParticules.emission;
            emission.rateOverTime = tauxParticules * niveau * pulse;
            ParticleSystem.ShapeModule forme = systemeParticules.shape;
            forme.radius = 0.4f + 0.6f * niveau;
            ParticleSystem.MainModule principal = systemeParticules.main;
            principal.startSize = 0.25f + 0.45f * niveau;

            if (niveau <= 0.01f && systemeParticules.isPlaying)
            {
                systemeParticules.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }

    private void creerLumiere()
    {
        GameObject objetLumiere = new GameObject("LumierePouvoir");
        objetLumiere.transform.SetParent(transform, false);
        objetLumiere.transform.localPosition = new Vector3(0f, 1f, 0f);
        lumiere = objetLumiere.AddComponent<Light>();
        lumiere.type = LightType.Point;
        lumiere.shadows = LightShadows.None;
        lumiere.range = porteeLumiere;
        lumiere.intensity = 0f;
        lumiere.enabled = false;
    }

    private void creerParticules()
    {
        GameObject objetParticules = new GameObject("ParticulesPouvoir");
        objetParticules.transform.SetParent(transform, false);
        objetParticules.transform.localPosition = new Vector3(0f, 1f, 0f);
        systemeParticules = objetParticules.AddComponent<ParticleSystem>();
        systemeParticules.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule principal = systemeParticules.main;
        principal.loop = true;
        principal.playOnAwake = false;
        principal.startLifetime = 0.8f;
        principal.startSpeed = 0.4f;
        principal.startSize = 0.3f;
        principal.simulationSpace = ParticleSystemSimulationSpace.World;
        principal.maxParticles = 200;

        ParticleSystem.ShapeModule forme = systemeParticules.shape;
        forme.enabled = true;
        forme.shapeType = ParticleSystemShapeType.Sphere;
        forme.radius = 0.5f;

        ParticleSystem.SizeOverLifetimeModule tailleDansLeTemps = systemeParticules.sizeOverLifetime;
        tailleDansLeTemps.enabled = true;
        tailleDansLeTemps.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

        ParticleSystemRenderer affichage = objetParticules.GetComponent<ParticleSystemRenderer>();
        affichage.renderMode = ParticleSystemRenderMode.Billboard;
        affichage.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        affichage.receiveShadows = false;
        creerMateriau();
        if (materiauParticules != null)
        {
            affichage.sharedMaterial = materiauParticules;
        }
    }

    // Matériau additif : shader HDRP Unlit, sinon un shader de particules simple
    private void creerMateriau()
    {
        textureRonde = creerTextureRonde();

        Shader shaderUnlit = Shader.Find("HDRP/Unlit");
        if (shaderUnlit != null)
        {
            materiauParticules = new Material(shaderUnlit);
            materiauParticules.name = "MateriauHaloPouvoir";
            materiauParticules.SetOverrideTag("RenderType", "Transparent");
            materiauParticules.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            materiauParticules.SetFloat("_SurfaceType", 1f);
            materiauParticules.SetFloat("_BlendMode", 1f);
            materiauParticules.SetFloat("_SrcBlend", 1f);
            materiauParticules.SetFloat("_DstBlend", 1f);
            materiauParticules.SetFloat("_ZWrite", 0f);
            materiauParticules.SetFloat("_CullMode", 0f);
            materiauParticules.SetFloat("_DoubleSidedEnable", 1f);
            materiauParticules.renderQueue = 3000;
            materiauParticules.SetShaderPassEnabled("MotionVectors", false);
            materiauParticules.SetShaderPassEnabled("DistortionVectors", false);
            if (materiauParticules.HasProperty("_UnlitColorMap"))
            {
                materiauParticules.SetTexture("_UnlitColorMap", textureRonde);
            }
            return;
        }

        string[] nomsRepli = { "Universal Render Pipeline/Particles/Unlit", "Particles/Standard Unlit", "Legacy Shaders/Particles/Additive", "Sprites/Default" };
        for (int index = 0; index < nomsRepli.Length; index++)
        {
            Shader shaderRepli = Shader.Find(nomsRepli[index]);
            if (shaderRepli != null)
            {
                materiauParticules = new Material(shaderRepli);
                materiauParticules.name = "MateriauHaloPouvoir";
                if (materiauParticules.HasProperty("_MainTex"))
                {
                    materiauParticules.SetTexture("_MainTex", textureRonde);
                }
                return;
            }
        }
    }

    private Texture2D creerTextureRonde()
    {
        int taille = 32;
        Texture2D texture = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        float centre = (taille - 1) * 0.5f;
        for (int ligne = 0; ligne < taille; ligne++)
        {
            for (int colonne = 0; colonne < taille; colonne++)
            {
                float distance = Vector2.Distance(new Vector2(colonne, ligne), new Vector2(centre, centre)) / centre;
                float valeur = Mathf.Clamp01(1f - distance);
                valeur = valeur * valeur;
                texture.SetPixel(colonne, ligne, new Color(valeur, valeur, valeur, valeur));
            }
        }
        texture.Apply();
        return texture;
    }

    private void appliquerCouleur(Color couleur)
    {
        if (lumiere != null)
        {
            lumiere.color = couleur;
        }
        if (materiauParticules == null)
        {
            return;
        }

        Color couleurBrillante = new Color(couleur.r * luminositeParticules, couleur.g * luminositeParticules, couleur.b * luminositeParticules, 1f);
        if (materiauParticules.HasProperty("_UnlitColor"))
        {
            materiauParticules.SetColor("_UnlitColor", couleurBrillante);
        }
        if (materiauParticules.HasProperty("_Color"))
        {
            materiauParticules.SetColor("_Color", couleurBrillante);
        }
        if (materiauParticules.HasProperty("_BaseColor"))
        {
            materiauParticules.SetColor("_BaseColor", couleurBrillante);
        }
    }
}
