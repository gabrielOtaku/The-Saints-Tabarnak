// Reglages d'import automatiques (art / scene) - The Saints of Tabarnak
// Personnages CC5  : Models/Personnages/**  -> rig Humanoid, materiaux HDRP corriges (peau SSS, cheveux/cils en alpha clip)
// Animations       : Animation/Mixamo/**     -> rig Humanoid, clip nomme comme le fichier, boucle pour la locomotion
// Map              : Models/Map/Map_*.fbx    -> MeshCollider sur tout sauf les objets marques unity_collider = false
//                    (fils d'Hydro, details de toits) et les empties ; le decor hors-jeu n'a pas de collision
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Rendering.HighDefinition;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public class SaintsImport : AssetPostprocessor
{
    const string Persos = "Assets/_Project/Models/Personnages/";
    const string Anims = "Assets/_Project/Animation/Mixamo/";
    const string Map = "Assets/_Project/Models/Map/Map_";
    static readonly HashSet<string> SansCollision = new HashSet<string>();

    static readonly string[] Boucles = { "Idle", "Marche", "Course", "Zombie_Marche", "Zombie_Idle", "Pistolet_Idle", "Pistolet_Course", "Conduite" };

    void OnPreprocessModel()
    {
        var mi = (ModelImporter)assetImporter;
        if (assetPath.StartsWith(Persos))
        {
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = false;
            mi.importBlendShapes = true;
            mi.importCameras = false; mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        }
        else if (assetPath.StartsWith(Anims))
        {
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importCameras = false; mi.importLights = false;
        }
        else if (assetPath.StartsWith(Map) || assetPath.StartsWith("Assets/_Project/Models/Map/Decor_"))
        {
            mi.addCollider = false;                  // ajoutes au cas par cas dans OnPostprocessModel
            mi.isReadable = false;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.importCameras = false; mi.importLights = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importAnimation = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.indexFormat = ModelImporterIndexFormat.UInt32;
            SansCollision.Clear();
        }
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(Anims)) return;
        var mi = (ModelImporter)assetImporter;
        string nom = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool boucle = System.Array.Exists(Boucles, b => nom.StartsWith(b));
        var clips = mi.defaultClipAnimations;
        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].name = nom;
            clips[i].loopTime = boucle;
            clips[i].lockRootRotation = true;              // animations "sur place" : rotation/hauteur laissees au controleur
            clips[i].lockRootHeightY = true;
            clips[i].lockRootPositionXZ = boucle;
            clips[i].keepOriginalOrientation = true;
            clips[i].keepOriginalPositionY = true;
            clips[i].keepOriginalPositionXZ = true;
        }
        mi.clipAnimations = clips;
    }

    void OnPostprocessGameObjectWithUserProperties(GameObject go, string[] noms, object[] valeurs)
    {
        if (!assetPath.StartsWith(Map)) return;
        for (int i = 0; i < noms.Length; i++)
            if (noms[i] == "unity_collider" && valeurs[i] is bool b && !b) SansCollision.Add(go.name);
    }

    void OnPostprocessModel(GameObject racine)
    {
        if (!assetPath.StartsWith(Map)) return;
        int n = 0;
        foreach (var mf in racine.GetComponentsInChildren<MeshFilter>(true))
        {
            string nm = mf.gameObject.name;
            if (SansCollision.Contains(nm) || nm.StartsWith("Details_Fils") || nm.StartsWith("Details_Toits")) continue;
            if (mf.sharedMesh == null || mf.sharedMesh.vertexCount < 3) continue;
            mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            n++;
        }
        Debug.Log($"[SaintsImport] {assetPath} : {n} MeshCollider ajoutes ({SansCollision.Count} objets sans collision)");
    }

    // Map : les materiaux "MT_*" de Blender passent par des noeuds (givre) que l'export FBX ne suit pas ;
    // on rebranche la texture T_<nom>_Gele.png (ou T_<nom>.png) copiee dans Materials/Textures_Map.
    const string TexMap = "Assets/_Project/Materials/Textures_Map/";
    void MateriauMap(Material m)
    {
        if (!m.name.StartsWith("MT_") || !m.HasProperty("_BaseColorMap")) return;
        string b = "T_" + m.name.Substring(3);
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexMap + b + "_Gele.png") ?? AssetDatabase.LoadAssetAtPath<Texture2D>(TexMap + b + ".png");
        if (t == null) return;
        m.SetTexture("_BaseColorMap", t);
        m.SetColor("_BaseColor", Color.white);
        if (m.name.StartsWith("MT_Panneau"))
        {
            m.SetTexture("_EmissiveColorMap", t);
            m.SetColor("_EmissiveColor", Color.white * 0.6f);
        }
        Prop(m, "_Smoothness", m.name.Contains("Verre") ? 0.8f : 0.25f);
        Appel("ValidateMaterial", m);
    }

    // apres le preprocesseur HDRP des MaterialDescription (sinon il ecrase nos reglages)
    public override int GetPostprocessOrder() => 100;

    void OnPreprocessMaterialDescription(UnityEditor.AssetImporters.MaterialDescription d, Material m, AnimationClip[] anims)
    {
        OnPostprocessMaterial(m);
    }

    void OnPostprocessMaterial(Material m)
    {
        if (assetPath.StartsWith(Map)) { MateriauMap(m); return; }
        if (!assetPath.StartsWith(Persos) || m.shader == null || !m.shader.name.StartsWith("HDRP/Lit")) return;
        string n = m.name.ToLowerInvariant();
        bool alpha = n.Contains("hair") || n.Contains("eyelash") || n.Contains("brow") || n.Contains("scalp") || n.Contains("beard");
        bool transp = n.Contains("cornea") || n.Contains("tearline") || n.Contains("occlusion");
        if (alpha)
        {
            Prop(m, "_AlphaCutoffEnable", 1f);
            Prop(m, "_AlphaCutoff", 0.35f);
            Prop(m, "_DoubleSidedEnable", 1f);
        }
        else if (transp)
        {
            Prop(m, "_SurfaceType", 1f);                    // transparent
            Prop(m, "_Smoothness", 0.95f);
        }
        else if (n.StartsWith("std_skin"))
        {
            // Lit standard : passer en Subsurface Scattering sans profil de diffusion assigne rend la peau magenta.
            // (A faire a la main si voulu : Material Type = Subsurface Scattering + Diffusion Profile = Skin.)
            Prop(m, "_Smoothness", 0.45f);
        }
        else if (m.HasProperty("_Smoothness"))
        {
            m.SetFloat("_Smoothness", Mathf.Min(m.GetFloat("_Smoothness"), 0.35f));   // tissus mats
        }
        Appel("ValidateMaterial", m);                       // recalcule les mots-cles HDRP
    }

    static void Prop(Material m, string p, float v) { if (m.HasProperty(p)) m.SetFloat(p, v); }

    // appels HDMaterial par reflexion : l'API change d'une version de HDRP a l'autre
    static void Appel(string methode, params object[] args)
    {
        foreach (var mi in typeof(HDMaterial).GetMethods())
            if (mi.Name == methode && mi.GetParameters().Length == args.Length)
            {
                try { mi.Invoke(null, args); } catch (System.Exception e) { Debug.LogWarning("[SaintsImport] " + methode + " : " + e.Message); }
                return;
            }
    }

    static DiffusionProfileSettings _peau;
    static DiffusionProfileSettings ProfilPeau()
    {
        if (_peau != null) return _peau;
        foreach (var g in AssetDatabase.FindAssets("t:DiffusionProfileSettings"))
        {
            var p = AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(AssetDatabase.GUIDToAssetPath(g));
            if (p != null && p.name.ToLowerInvariant().Contains("skin")) return _peau = p;
        }
        return null;
    }
}
