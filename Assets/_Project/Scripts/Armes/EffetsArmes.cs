using UnityEngine;

// Effets visuels des armes créés par code (aucun asset requis) : explosion orange et jet de slush.
public static class EffetsArmes
{
    private static Material materielParticules;
    private static Texture2D textureRonde;

    public static Material trouverMaterielParticules()
    {
        if (materielParticules != null)
        {
            return materielParticules;
        }
        textureRonde = creerTextureRonde();

        Shader shaderUnlit = Shader.Find("HDRP/Unlit");
        if (shaderUnlit != null)
        {
            materielParticules = new Material(shaderUnlit);
            materielParticules.name = "MaterielParticulesArmes";
            materielParticules.SetOverrideTag("RenderType", "Transparent");
            materielParticules.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            materielParticules.SetFloat("_SurfaceType", 1f);
            materielParticules.SetFloat("_BlendMode", 1f);
            materielParticules.SetFloat("_SrcBlend", 1f);
            materielParticules.SetFloat("_DstBlend", 1f);
            materielParticules.SetFloat("_ZWrite", 0f);
            materielParticules.SetFloat("_CullMode", 0f);
            materielParticules.SetFloat("_DoubleSidedEnable", 1f);
            materielParticules.renderQueue = 3000;
            materielParticules.SetShaderPassEnabled("MotionVectors", false);
            materielParticules.SetShaderPassEnabled("DistortionVectors", false);
            if (materielParticules.HasProperty("_UnlitColorMap"))
            {
                materielParticules.SetTexture("_UnlitColorMap", textureRonde);
            }
            return materielParticules;
        }

        string[] nomsDeRepli = { "Universal Render Pipeline/Particles/Unlit", "Particles/Standard Unlit", "Legacy Shaders/Particles/Additive", "Sprites/Default" };
        for (int index = 0; index < nomsDeRepli.Length; index++)
        {
            Shader shaderDeRepli = Shader.Find(nomsDeRepli[index]);
            if (shaderDeRepli != null)
            {
                materielParticules = new Material(shaderDeRepli);
                materielParticules.name = "MaterielParticulesArmes";
                if (materielParticules.HasProperty("_MainTex"))
                {
                    materielParticules.SetTexture("_MainTex", textureRonde);
                }
                return materielParticules;
            }
        }
        return null;
    }

    private static Texture2D creerTextureRonde()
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

    // Éclat orange et jaune qui se disperse sur le rayon de l'explosion
    public static void jouerExplosionOrange(Vector3 position, float rayon)
    {
        GameObject objet = new GameObject("ExplosionCone");
        objet.transform.position = position;
        ParticleSystem particules = objet.AddComponent<ParticleSystem>();
        particules.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule principal = particules.main;
        principal.duration = 0.5f;
        principal.loop = false;
        principal.playOnAwake = false;
        principal.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
        principal.startSpeed = new ParticleSystem.MinMaxCurve(rayon * 0.8f, rayon * 2f);
        principal.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
        principal.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.48f, 0.1f, 0.9f), new Color(1f, 0.9f, 0.3f, 0.9f));
        principal.gravityModifier = -0.1f;

        ParticleSystem.EmissionModule emission = particules.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)60) });

        ParticleSystem.ShapeModule forme = particules.shape;
        forme.shapeType = ParticleSystemShapeType.Sphere;
        forme.radius = 0.3f;

        ParticleSystem.SizeOverLifetimeModule tailleDansLeTemps = particules.sizeOverLifetime;
        tailleDansLeTemps.enabled = true;
        tailleDansLeTemps.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

        ParticleSystemRenderer affichage = objet.GetComponent<ParticleSystemRenderer>();
        affichage.renderMode = ParticleSystemRenderMode.Billboard;
        Material materiel = trouverMaterielParticules();
        if (materiel != null)
        {
            affichage.sharedMaterial = materiel;
        }

        particules.Play();
        Object.Destroy(objet, 2f);
    }

    // Jet continu bleu glacé, sans émission au départ : l'appelant fait Play et Stop
    public static ParticleSystem creerJetDeSlush(Transform parent, float portee, float angleDuCone)
    {
        GameObject objet = new GameObject("JetDeSlush");
        objet.transform.SetParent(parent, false);
        ParticleSystem particules = objet.AddComponent<ParticleSystem>();
        particules.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule principal = particules.main;
        principal.loop = true;
        principal.playOnAwake = false;
        principal.simulationSpace = ParticleSystemSimulationSpace.World;
        float vitesse = portee * 1.6f;
        principal.startSpeed = new ParticleSystem.MinMaxCurve(vitesse * 0.8f, vitesse);
        principal.startLifetime = portee / (vitesse * 0.9f);
        principal.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
        principal.startColor = new ParticleSystem.MinMaxGradient(new Color(0.5f, 0.85f, 1f, 0.8f), new Color(0.9f, 0.4f, 0.9f, 0.8f));
        principal.gravityModifier = 0.15f;

        ParticleSystem.EmissionModule emission = particules.emission;
        emission.rateOverTime = 120f;

        ParticleSystem.ShapeModule forme = particules.shape;
        forme.shapeType = ParticleSystemShapeType.Cone;
        forme.angle = angleDuCone;
        forme.radius = 0.05f;

        ParticleSystem.SizeOverLifetimeModule tailleDansLeTemps = particules.sizeOverLifetime;
        tailleDansLeTemps.enabled = true;
        tailleDansLeTemps.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.4f)));

        ParticleSystemRenderer affichage = objet.GetComponent<ParticleSystemRenderer>();
        affichage.renderMode = ParticleSystemRenderMode.Billboard;
        Material materiel = trouverMaterielParticules();
        if (materiel != null)
        {
            affichage.sharedMaterial = materiel;
        }
        return particules;
    }
}
