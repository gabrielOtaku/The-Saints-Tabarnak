// Menu Saints/1 : construit la scene Montreal_2037 (map, decor, soleil d'hiver, brouillard, post-process, lampadaires)
// et Saints/3 : place le joueur. Aucun code de gameplay : uniquement de la mise en scene.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public static class SaintsScene
{
    const string ScenePath = "Assets/_Project/Scenes/Montreal_2037.unity";
    const string ProfilPath = "Assets/_Project/Materials/VP_Montreal_Hiver.asset";

    [MenuItem("Saints/1 - Construire la scene Montreal 2037")]
    public static void Construire()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var map = Instancier("Assets/_Project/Models/Map/Map_Plateau_QuartierLatin.fbx", "Map_Plateau_QuartierLatin");
        var decor = Instancier("Assets/_Project/Models/Map/Decor_MontRoyal_Alentours.fbx", "Decor_MontRoyal_Alentours");
        foreach (var go in new[] { map, decor })
        {
            if (go == null) continue;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic |
                    StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        }
        Soleil();
        Volume();
        Camera();
        if (map != null) Lampadaires(map);
        Directory(ScenePath);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[Saints] scene construite : " + ScenePath);
    }

    static void Directory(string p) => System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(p));

    static GameObject Instancier(string chemin, string nom)
    {
        var a = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
        if (a == null) { Debug.LogWarning("[Saints] absent : " + chemin); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(a);
        go.name = nom;
        return go;
    }

    // Soleil bas d'hiver (fin d'apres-midi, ciel voile) : lumiere froide, ombres longues
    static void Soleil()
    {
        var go = new GameObject("Soleil_Hiver");
        var l = go.AddComponent<Light>();
        go.AddComponent<HDAdditionalLightData>();
        l.type = LightType.Directional;
        l.lightUnit = LightUnit.Lux;
        l.intensity = 20000f;
        l.useColorTemperature = true;
        l.colorTemperature = 6300f;
        l.shadows = LightShadows.Soft;
        go.transform.rotation = Quaternion.Euler(22f, 215f, 0f);
    }

    static T Ajout<T>(VolumeProfile p) where T : VolumeComponent
    {
        var c = p.Add<T>(true);
        return c;
    }

    static void Volume()
    {
        Directory(ProfilPath);
        AssetDatabase.DeleteAsset(ProfilPath);
        var p = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(p, ProfilPath);

        var ve = Ajout<VisualEnvironment>(p); ve.skyType.Override((int)SkyType.PhysicallyBased);
        Ajout<PhysicallyBasedSky>(p);
        var fog = Ajout<Fog>(p);
        fog.enabled.Override(true);
        fog.meanFreePath.Override(450f);             // brume de froid : on voit ~400 m
        fog.baseHeight.Override(30f);
        fog.maximumHeight.Override(220f);
        fog.albedo.Override(new Color(0.9f, 0.92f, 0.97f));
        fog.enableVolumetricFog.Override(true);      // halos des lampadaires
        var ex = Ajout<Exposure>(p);
        ex.mode.Override(ExposureMode.AutomaticHistogram);
        ex.limitMin.Override(5f); ex.limitMax.Override(14f);
        ex.compensation.Override(1.5f);
        Ajout<Tonemapping>(p).mode.Override(TonemappingMode.ACES);
        var ca = Ajout<ColorAdjustments>(p);
        ca.contrast.Override(22f);                   // contraste un peu pousse, look realiste "hiver gris"
        ca.saturation.Override(-15f);
        var wb = Ajout<WhiteBalance>(p); wb.temperature.Override(-4f); wb.tint.Override(3f);
        var bl = Ajout<Bloom>(p); bl.intensity.Override(0.22f); bl.threshold.Override(1.1f);
        Ajout<Vignette>(p).intensity.Override(0.2f);
        Ajout<FilmGrain>(p).intensity.Override(0.12f);
        Ajout<ScreenSpaceAmbientOcclusion>(p).intensity.Override(1.1f);
        Ajout<ContactShadows>(p).enable.Override(true);
        Ajout<HDShadowSettings>(p).maxShadowDistance.Override(180f);
        Ajout<ScreenSpaceReflection>(p).enabled.Override(true);   // glace et neige mouillee
        foreach (var c in p.components)                           // sinon les reglages ne sont pas ecrits dans l'asset
        {
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, p);
        }
        EditorUtility.SetDirty(p);
        AssetDatabase.SaveAssets();

        var go = new GameObject("Volume_Global_Hiver");
        var v = go.AddComponent<Volume>();
        v.isGlobal = true;
        v.sharedProfile = p;
    }

    static void Camera()
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var c = go.AddComponent<UnityEngine.Camera>();
        c.nearClipPlane = 0.1f; c.farClipPlane = 1500f; c.fieldOfView = 55f;
        var hd = go.AddComponent<HDAdditionalCameraData>();
        hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
        go.AddComponent<AudioListener>();
        go.transform.position = new Vector3(0, 30, -60);
        go.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
    }

    // Une lumiere de rue sur deux (sodium 2200 K, sans ombre, s'eteint au loin) a partir des empties LUM_* de Blender
    static void Lampadaires(GameObject map)
    {
        var racine = new GameObject("Eclairage_Rues");
        int i = 0, n = 0;
        foreach (var t in map.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("LUM_Lampadaire")) continue;
            if (i++ % 2 == 1) continue;
            var go = new GameObject("Lumiere_" + t.name);
            go.transform.SetParent(racine.transform);
            go.transform.SetPositionAndRotation(t.position, Quaternion.Euler(90f, 0f, 0f));
            var l = go.AddComponent<Light>();
            var hd = go.AddComponent<HDAdditionalLightData>();
            l.type = LightType.Spot;
            l.lightUnit = LightUnit.Lumen;
            l.intensity = 4200f;
            l.range = 24f;
            l.spotAngle = 125f; l.innerSpotAngle = 60f;
            l.useColorTemperature = true; l.colorTemperature = 2200f;
            l.shadows = LightShadows.None;
            hd.fadeDistance = 160f;
            hd.volumetricDimmer = 0.6f;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI);
            n++;
        }
        Debug.Log($"[Saints] {n} lampadaires eclaires (sur {i})");
    }

    [MenuItem("Saints/3 - Placer le joueur (Boss_H) dans la scene")]
    public static void PlacerJoueur()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Personnages/P_Boss_H.prefab");
        if (prefab == null) { Debug.LogWarning("[Saints] lancer d'abord Saints/2"); return; }
        var ancien = GameObject.Find("Joueur_Boss");
        if (ancien != null) Object.DestroyImmediate(ancien);
        Vector3 pos = new Vector3(0, 60, 0);
        GameObject spawn = null;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name.StartsWith("SPAWN_Joueur") || t.name.StartsWith("MissionMarker_M1_Tutoriel")) { spawn = t.gameObject; break; }
        Vector3 depart = spawn != null ? spawn.transform.position + new Vector3(4f, 0f, 0f) : Vector3.zero;
        // rayon lance juste au-dessus du repere (sinon il touche un toit ou un arbre)
        if (Physics.Raycast(depart + Vector3.up * (spawn != null ? 2f : 400f), Vector3.down, out var hit, 1000f)) pos = hit.point;
        else pos = depart;
        var j = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        j.name = "Joueur_Boss";
        j.transform.position = pos;
        j.transform.rotation = Quaternion.Euler(0f, 35f, 0f);   // dos au soleil : la camera voit les facades eclairees
        var cam = UnityEngine.Camera.main;
        if (cam != null)
        {
            cam.transform.position = pos + new Vector3(0, 2.1f, -4.2f);
            cam.transform.LookAt(pos + Vector3.up * 1.5f);
        }
        Selection.activeGameObject = j;
        EditorSceneManager.MarkSceneDirty(j.scene);
        Debug.Log("[Saints] joueur place a " + pos + (spawn ? " (" + spawn.name + ")" : " (centre de la map)"));
    }
}
