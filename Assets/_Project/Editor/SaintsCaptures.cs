// Outil d'éditeur : capture les portraits des personnages et la carte du monde, et crée les polices TMP.
// Menus : Saints/10 - Capturer portraits et carte, Saints/11 - Créer les polices TMP
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class SaintsCaptures
{
    const string dossierPersonnages = "Assets/_Project/Prefabs/Personnages/";
    const string dossierEnnemis = "Assets/_Project/Prefabs/Ennemis/";
    const string dossierPortraits = "Assets/_Project/UI/Portraits/";
    const string dossierCarte = "Assets/_Project/UI/Carte/";
    const string dossierPolices = "Assets/_Project/UI/Polices/";
    const string cheminClipRepos = "Assets/_Project/Animation/Mixamo/Idle_Respiration_AvecSkin.fbx";

    const int taillePortrait = 512;
    const int tailleCarte = 4096;
    const float hauteurIsolement = -2000f;
    const float limiteTailleObjet = 3000f;
    const float angleTroisQuarts = 20f;
    const float rotationFaceCone = 0f;
    const float intensiteCle = 25000f;
    const float intensiteContreJour = 15000f;

    static readonly Color vertFond = new Color(0f, 1f, 0f, 1f);

    static readonly string[] clesPortraits = { "Heros", "Heros_F", "TiGuy", "Ginette", "Inspecteur", "ColBleu", "Deneigeur", "GrandCone" };
    static readonly string[] cheminsPrefabs =
    {
        dossierPersonnages + "P_Boss_H.prefab",
        dossierPersonnages + "P_Boss_F.prefab",
        dossierPersonnages + "P_Ti_Guy.prefab",
        dossierPersonnages + "P_Ginette.prefab",
        dossierPersonnages + "P_Inspecteur_SAAQ.prefab",
        dossierPersonnages + "P_Col_Bleu.prefab",
        dossierPersonnages + "P_Zombie_Deneigeur.prefab",
        dossierEnnemis + "P_Grand_Cone.prefab"
    };

    const string caracteresPolices = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~"
        + "àâäçéèêëîïôöùûüÿœæÀÂÄÇÉÈÊËÎÏÔÖÙÛÜŸŒÆ«»…’‘“”–—·°€•×";

    [Serializable]
    class LimitesCarte
    {
        public float minX;
        public float minZ;
        public float maxX;
        public float maxZ;
    }

    [MenuItem("Saints/10 - Capturer portraits et carte")]
    public static void capturerPortraitsEtCarte()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Saints/10] Quitte le mode Play avant de capturer.");
            return;
        }
        try
        {
            capturerPortraits();
            capturerCarte();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.Refresh();
        }
        Debug.Log("[Saints/10] Terminé : portraits Brut_<Cle>.png dans " + dossierPortraits + ", Carte_Brute.png et limites dans " + dossierCarte);
    }

    [MenuItem("Saints/11 - Créer les polices TMP")]
    public static void creerPolicesTextMeshPro()
    {
        creerPolice("Police_Titre");
        creerPolice("Police_Texte");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static void creerPolice(string nom)
    {
        string cheminPolice = dossierPolices + nom + ".ttf";
        string cheminAsset = dossierPolices + nom + " SDF.asset";
        Font police = AssetDatabase.LoadAssetAtPath<Font>(cheminPolice);
        if (police == null)
        {
            Debug.LogWarning("[Saints/11] Police introuvable : " + cheminPolice + " (lance d'abord telecharger_polices.ps1).");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(cheminAsset) != null)
        {
            Debug.Log("[Saints/11] " + cheminAsset + " existe déjà : supprime-le pour le recréer.");
            return;
        }

        TMP_FontAsset policeTexte = TMP_FontAsset.CreateFontAsset(police, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (policeTexte == null)
        {
            Debug.LogWarning("[Saints/11] Création impossible pour " + nom);
            return;
        }
        policeTexte.name = nom + " SDF";
        AssetDatabase.CreateAsset(policeTexte, cheminAsset);

        if (policeTexte.atlasTextures != null && policeTexte.atlasTextures.Length > 0 && policeTexte.atlasTextures[0] != null)
        {
            policeTexte.atlasTextures[0].name = nom + " Atlas";
            AssetDatabase.AddObjectToAsset(policeTexte.atlasTextures[0], policeTexte);
        }
        if (policeTexte.material != null)
        {
            policeTexte.material.name = nom + " Material";
            AssetDatabase.AddObjectToAsset(policeTexte.material, policeTexte);
        }
        policeTexte.TryAddCharacters(caracteresPolices);
        EditorUtility.SetDirty(policeTexte);
        AssetDatabase.SaveAssetIfDirty(policeTexte);
        Debug.Log("[Saints/11] Créé : " + cheminAsset);
    }

    static void capturerPortraits()
    {
        Directory.CreateDirectory(dossierPortraits);
        AnimationClip clipRepos = chargerClipRepos();
        if (clipRepos == null)
        {
            Debug.LogWarning("[Saints/10] Clip de repos introuvable (" + cheminClipRepos + ") : les humanoïdes resteront en pose de base.");
        }

        List<Light> lumieresDesactivees = new List<Light>();
        foreach (Light lumiere in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (lumiere.enabled)
            {
                lumiere.enabled = false;
                lumieresDesactivees.Add(lumiere);
            }
        }

        GameObject racineTemporaire = new GameObject("TEMP_StudioPortraits");
        racineTemporaire.transform.position = new Vector3(0f, hauteurIsolement, 0f);
        Camera camera = creerCameraPortrait(racineTemporaire.transform);
        Light lumiereCle = creerLumiere(racineTemporaire.transform, "TEMP_Cle", new Color(1f, 0.95f, 0.88f), intensiteCle);
        Light lumiereContreJour = creerLumiere(racineTemporaire.transform, "TEMP_ContreJour", new Color(0.5f, 0.75f, 1f), intensiteContreJour);
        GameObject fond = creerFondVert(racineTemporaire.transform);
        RenderTexture textureRendu = new RenderTexture(taillePortrait, taillePortrait, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        camera.targetTexture = textureRendu;

        bool modeAnimationDemarre = false;
        try
        {
            AnimationMode.StartAnimationMode();
            modeAnimationDemarre = true;
            for (int index = 0; index < clesPortraits.Length; index++)
            {
                EditorUtility.DisplayProgressBar("Saints/10", "Portrait " + clesPortraits[index], (float)index / clesPortraits.Length);
                capturerUnPortrait(index, clipRepos, camera, lumiereCle, lumiereContreJour, fond, textureRendu);
            }
        }
        finally
        {
            if (modeAnimationDemarre) { AnimationMode.StopAnimationMode(); }
            camera.targetTexture = null;
            textureRendu.Release();
            UnityEngine.Object.DestroyImmediate(textureRendu);
            Material materielFond = fond.GetComponent<MeshRenderer>().sharedMaterial;
            if (materielFond != null) { UnityEngine.Object.DestroyImmediate(materielFond); }
            UnityEngine.Object.DestroyImmediate(racineTemporaire);
            foreach (Light lumiere in lumieresDesactivees)
            {
                if (lumiere != null) { lumiere.enabled = true; }
            }
        }
    }

    static AnimationClip chargerClipRepos()
    {
        UnityEngine.Object[] objets = AssetDatabase.LoadAllAssetsAtPath(cheminClipRepos);
        foreach (UnityEngine.Object objet in objets)
        {
            AnimationClip clip = objet as AnimationClip;
            if (clip != null && !clip.name.StartsWith("__preview__")) { return clip; }
        }
        return null;
    }

    static void capturerUnPortrait(int index, AnimationClip clipRepos, Camera camera, Light lumiereCle, Light lumiereContreJour, GameObject fond, RenderTexture textureRendu)
    {
        string cle = clesPortraits[index];
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(cheminsPrefabs[index]);
        if (prefab == null)
        {
            Debug.LogWarning("[Saints/10] Prefab introuvable : " + cheminsPrefabs[index]);
            return;
        }

        GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        instance.transform.position = new Vector3(0f, hauteurIsolement, 0f);
        instance.transform.rotation = Quaternion.identity;
        try
        {
            Vector3 centre;
            float hauteurCadre;
            Vector3 avant;
            Animator animateur = instance.GetComponentInChildren<Animator>();
            bool humanoide = animateur != null && animateur.avatar != null && animateur.avatar.isHuman;
            if (humanoide)
            {
                poserHumanoide(animateur, clipRepos, cle);
                cadrerHumanoide(animateur, out centre, out hauteurCadre, out avant);
            }
            else
            {
                cadrerObjet(instance, out centre, out hauteurCadre, out avant);
            }

            placerCameraEtLumieres(camera, lumiereCle, lumiereContreJour, fond, centre, hauteurCadre, avant);
            string chemin = dossierPortraits + "Brut_" + cle + ".png";
            ecrireImage(camera, textureRendu, chemin);
            Debug.Log("[Saints/10] Portrait écrit : " + chemin);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(instance);
        }
    }

    // Pose le personnage avec le clip de repos ; essaie le mode Animation puis SampleAnimation
    static void poserHumanoide(Animator animateur, AnimationClip clipRepos, string cle)
    {
        if (clipRepos == null) { return; }
        GameObject racineAnimee = animateur.gameObject;
        AnimationMode.BeginSampling();
        AnimationMode.SampleAnimationClip(racineAnimee, clipRepos, 0f);
        AnimationMode.EndSampling();
        if (!estDebout(animateur))
        {
            clipRepos.SampleAnimation(racineAnimee, 0f);
        }
        if (!estDebout(animateur))
        {
            Debug.LogWarning("[Saints/10] " + cle + " semble toujours couché après l'échantillonnage du clip.");
        }
    }

    static bool estDebout(Animator animateur)
    {
        Transform tete = animateur.GetBoneTransform(HumanBodyBones.Head);
        Transform bassin = animateur.GetBoneTransform(HumanBodyBones.Hips);
        if (tete == null || bassin == null) { return true; }
        float distance = Vector3.Distance(tete.position, bassin.position);
        return distance > 0.01f && (tete.position.y - bassin.position.y) > 0.5f * distance;
    }

    static void cadrerHumanoide(Animator animateur, out Vector3 centre, out float hauteurCadre, out Vector3 avant)
    {
        Transform tete = animateur.GetBoneTransform(HumanBodyBones.Head);
        Transform pied = animateur.GetBoneTransform(HumanBodyBones.LeftFoot);
        Transform autrePied = animateur.GetBoneTransform(HumanBodyBones.RightFoot);
        float basPieds = tete.position.y - 1.6f;
        if (pied != null) { basPieds = pied.position.y; }
        if (autrePied != null) { basPieds = Mathf.Min(basPieds, autrePied.position.y); }
        float hauteurPersonnage = Mathf.Max(0.5f, (tete.position.y - basPieds) / 0.9f);

        centre = tete.position + Vector3.up * (hauteurPersonnage * 0.015f);
        hauteurCadre = hauteurPersonnage * 0.26f;
        avant = Vector3.forward;

        Transform epauleGauche = animateur.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        Transform epauleDroite = animateur.GetBoneTransform(HumanBodyBones.RightUpperArm);
        if (epauleGauche != null && epauleDroite != null)
        {
            Vector3 droite = epauleDroite.position - epauleGauche.position;
            droite.y = 0f;
            if (droite.sqrMagnitude > 0.0001f)
            {
                avant = Vector3.Cross(droite.normalized, Vector3.up);
            }
        }
    }

    static void cadrerObjet(GameObject instance, out Vector3 centre, out float hauteurCadre, out Vector3 avant)
    {
        Bounds englobant = new Bounds(instance.transform.position, Vector3.zero);
        bool premier = true;
        foreach (Renderer rendu in instance.GetComponentsInChildren<Renderer>())
        {
            if (premier) { englobant = rendu.bounds; premier = false; }
            else { englobant.Encapsulate(rendu.bounds); }
        }
        centre = new Vector3(englobant.center.x, englobant.min.y + englobant.size.y * 0.72f, englobant.center.z);
        hauteurCadre = Mathf.Max(0.3f, englobant.size.y * 0.45f);
        avant = Quaternion.Euler(0f, rotationFaceCone, 0f) * instance.transform.forward;
        avant.y = 0f;
        if (avant.sqrMagnitude < 0.0001f) { avant = Vector3.forward; }
        avant.Normalize();
    }

    static void placerCameraEtLumieres(Camera camera, Light lumiereCle, Light lumiereContreJour, GameObject fond, Vector3 centre, float hauteurCadre, Vector3 avant)
    {
        Vector3 direction = Quaternion.AngleAxis(angleTroisQuarts, Vector3.up) * avant;
        float distance = (hauteurCadre * 0.5f) / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        camera.transform.position = centre + direction * distance;
        camera.transform.rotation = Quaternion.LookRotation(-direction, Vector3.up);

        Vector3 droiteCamera = camera.transform.right;
        Vector3 versCle = direction - droiteCamera * 0.7f + Vector3.up * 0.6f;
        lumiereCle.transform.position = centre + versCle.normalized * 3f;
        lumiereCle.transform.rotation = Quaternion.LookRotation(-versCle.normalized, Vector3.up);
        Vector3 versContreJour = -direction + droiteCamera * 0.9f + Vector3.up * 0.4f;
        lumiereContreJour.transform.position = centre + versContreJour.normalized * 3f;
        lumiereContreJour.transform.rotation = Quaternion.LookRotation(-versContreJour.normalized, Vector3.up);

        fond.transform.position = centre - direction * (hauteurCadre * 2.5f);
        fond.transform.rotation = Quaternion.LookRotation(-direction, Vector3.up);
        fond.transform.localScale = new Vector3(hauteurCadre * 8f, hauteurCadre * 8f, 1f);
    }

    static Camera creerCameraPortrait(Transform parent)
    {
        GameObject objet = new GameObject("TEMP_CameraPortrait");
        objet.transform.SetParent(parent, false);
        Camera camera = objet.AddComponent<Camera>();
        camera.enabled = false;
        camera.fieldOfView = 24f;
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = 60f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = vertFond;
        configurerCameraPipeline(objet);
        return camera;
    }

    static Light creerLumiere(Transform parent, string nom, Color couleur, float intensite)
    {
        GameObject objet = new GameObject(nom);
        objet.transform.SetParent(parent, false);
        Light lumiere = objet.AddComponent<Light>();
        lumiere.type = LightType.Directional;
        lumiere.color = couleur;
        lumiere.shadows = LightShadows.None;
        lumiere.intensity = intensite;
        composantPipeline(objet, "HDAdditionalLightData");
        lumiere.intensity = intensite;
        return lumiere;
    }

    static GameObject creerFondVert(Transform parent)
    {
        GameObject fond = GameObject.CreatePrimitive(PrimitiveType.Quad);
        fond.name = "TEMP_FondVert";
        UnityEngine.Object.DestroyImmediate(fond.GetComponent<Collider>());
        fond.transform.SetParent(parent, false);
        Shader nuanceur = Shader.Find("HDRP/Unlit");
        if (nuanceur == null) { nuanceur = Shader.Find("Unlit/Color"); }
        Material materiel = new Material(nuanceur);
        materiel.SetColor("_UnlitColor", vertFond);
        materiel.SetColor("_Color", vertFond);
        MeshRenderer rendu = fond.GetComponent<MeshRenderer>();
        rendu.sharedMaterial = materiel;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendu.receiveShadows = false;
        return fond;
    }

    // Le pipeline HDRP est utilisé par réflexion pour que l'outil compile même sans ce paquet
    static Component composantPipeline(GameObject objet, string nomType)
    {
        Component existant = objet.GetComponent(nomType);
        if (existant != null) { return existant; }
        Type type = Type.GetType("UnityEngine.Rendering.HighDefinition." + nomType + ", Unity.RenderPipelines.HighDefinition.Runtime");
        if (type == null) { return null; }
        return objet.AddComponent(type);
    }

    static void configurerCameraPipeline(GameObject objetCamera)
    {
        Component donnees = composantPipeline(objetCamera, "HDAdditionalCameraData");
        if (donnees == null) { return; }
        definirPropriete(donnees, "clearColorMode", "Color", null);
        definirPropriete(donnees, "backgroundColorHDR", null, vertFond);
        definirPropriete(donnees, "antialiasing", "SubpixelMorphologicalAntiAliasing", null);
    }

    static void definirPropriete(Component composant, string nomPropriete, string nomValeurEnum, object valeur)
    {
        try
        {
            PropertyInfo propriete = composant.GetType().GetProperty(nomPropriete);
            if (propriete == null) { return; }
            object valeurFinale = valeur;
            if (nomValeurEnum != null) { valeurFinale = Enum.Parse(propriete.PropertyType, nomValeurEnum); }
            propriete.SetValue(composant, valeurFinale);
        }
        catch (Exception erreur)
        {
            Debug.LogWarning("[Saints/10] Réglage ignoré (" + nomPropriete + ") : " + erreur.Message);
        }
    }

    static void ecrireImage(Camera camera, RenderTexture textureRendu, string chemin)
    {
        camera.Render();
        camera.Render();
        RenderTexture precedente = RenderTexture.active;
        RenderTexture.active = textureRendu;
        Texture2D image = new Texture2D(textureRendu.width, textureRendu.height, TextureFormat.RGBA32, false);
        image.ReadPixels(new Rect(0f, 0f, textureRendu.width, textureRendu.height), 0, 0);
        image.Apply();
        RenderTexture.active = precedente;

        Color32[] pixels = image.GetPixels32();
        for (int index = 0; index < pixels.Length; index++) { pixels[index].a = 255; }
        image.SetPixels32(pixels);
        File.WriteAllBytes(chemin, image.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(image);
    }

    static void capturerCarte()
    {
        Directory.CreateDirectory(dossierCarte);
        Bounds zone;
        if (!calculerZoneCarte(out zone))
        {
            Debug.LogWarning("[Saints/10] Carte annulée : Map_Plateau_QuartierLatin / Decor_MontRoyal_Alentours introuvables.");
            return;
        }

        int pixelsLargeur = tailleCarte;
        int pixelsHauteur = tailleCarte;
        if (zone.size.x >= zone.size.z)
        {
            pixelsHauteur = Mathf.Max(1, Mathf.RoundToInt(tailleCarte * zone.size.z / zone.size.x));
        }
        else
        {
            pixelsLargeur = Mathf.Max(1, Mathf.RoundToInt(tailleCarte * zone.size.x / zone.size.z));
        }

        float demiHauteurMonde = zone.size.z * 0.5f;
        float demiLargeurMonde = demiHauteurMonde * pixelsLargeur / pixelsHauteur;
        LimitesCarte limites = new LimitesCarte();
        limites.minX = zone.center.x - demiLargeurMonde;
        limites.maxX = zone.center.x + demiLargeurMonde;
        limites.minZ = zone.center.z - demiHauteurMonde;
        limites.maxZ = zone.center.z + demiHauteurMonde;

        List<GameObject> masques = masquerObjetsDeLaCarte();
        GameObject objetCamera = new GameObject("TEMP_CameraCarte");
        RenderTexture textureRendu = new RenderTexture(pixelsLargeur, pixelsHauteur, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        try
        {
            EditorUtility.DisplayProgressBar("Saints/10", "Carte " + pixelsLargeur + " x " + pixelsHauteur, 0.5f);
            Camera camera = objetCamera.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = demiHauteurMonde;
            camera.nearClipPlane = 1f;
            camera.farClipPlane = zone.size.y + 600f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.8f, 0.85f, 0.9f, 1f);
            camera.targetTexture = textureRendu;
            objetCamera.transform.position = new Vector3(zone.center.x, zone.max.y + 200f, zone.center.z);
            objetCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            composantPipeline(objetCamera, "HDAdditionalCameraData");

            string chemin = dossierCarte + "Carte_Brute.png";
            ecrireImage(camera, textureRendu, chemin);
            File.WriteAllText(dossierCarte + "Carte_Montreal_limites.json", JsonUtility.ToJson(limites));
            camera.targetTexture = null;
            Debug.Log("[Saints/10] Carte écrite : " + chemin + " (" + pixelsLargeur + " x " + pixelsHauteur + "), limites x " + limites.minX + " à " + limites.maxX + ", z " + limites.minZ + " à " + limites.maxZ);
        }
        finally
        {
            textureRendu.Release();
            UnityEngine.Object.DestroyImmediate(textureRendu);
            UnityEngine.Object.DestroyImmediate(objetCamera);
            foreach (GameObject objet in masques)
            {
                if (objet != null) { objet.SetActive(true); }
            }
        }
    }

    static bool calculerZoneCarte(out Bounds zone)
    {
        zone = new Bounds();
        bool trouve = false;
        string[] noms = { "Map_Plateau_QuartierLatin", "Decor_MontRoyal_Alentours" };
        foreach (string nom in noms)
        {
            GameObject racine = GameObject.Find(nom);
            if (racine == null)
            {
                Debug.LogWarning("[Saints/10] Objet introuvable dans la scène : " + nom);
                continue;
            }
            foreach (Renderer rendu in racine.GetComponentsInChildren<Renderer>())
            {
                trouve = ajouterSiRaisonnable(rendu.bounds, ref zone, trouve);
            }
            foreach (Terrain terrain in racine.GetComponentsInChildren<Terrain>())
            {
                Vector3 taille = terrain.terrainData.size;
                trouve = ajouterSiRaisonnable(new Bounds(terrain.transform.position + taille * 0.5f, taille), ref zone, trouve);
            }
        }
        return trouve;
    }

    static bool ajouterSiRaisonnable(Bounds candidat, ref Bounds zone, bool dejaTrouve)
    {
        if (candidat.size.x > limiteTailleObjet || candidat.size.z > limiteTailleObjet) { return dejaTrouve; }
        if (!dejaTrouve)
        {
            zone = candidat;
            return true;
        }
        zone.Encapsulate(candidat);
        return true;
    }

    static List<GameObject> masquerObjetsDeLaCarte()
    {
        List<GameObject> masques = new List<GameObject>();
        foreach (Transform transformation in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (transformation.name == "Balise" || transformation.name == "LumiereBalise")
            {
                masquer(transformation.gameObject, masques);
            }
        }
        masquer(GameObject.Find("Interface"), masques);
        masquer(GameObject.Find("JoueurPrincipal"), masques);
        return masques;
    }

    static void masquer(GameObject objet, List<GameObject> masques)
    {
        if (objet == null || !objet.activeSelf) { return; }
        objet.SetActive(false);
        masques.Add(objet);
    }
}
