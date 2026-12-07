using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.Rendering.HighDefinition;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Réglages d'import automatiques : personnages CC5, animations Mixamo, carte de Montréal, véhicules et signalisation
public class SaintsImport : AssetPostprocessor
{
    const string dossierPersonnages = "Assets/_Project/Models/Personnages/";
    const string dossierAnimations = "Assets/_Project/Animation/Mixamo/";
    const string prefixeCarte = "Assets/_Project/Models/Map/Map_";
    const string prefixeDecorCarte = "Assets/_Project/Models/Map/Decor_";
    const string dossierVehicules = "Assets/_Project/Models/Vehicules/";
    const string dossierSignalisation = "Assets/_Project/Models/Signalisation/";
    const string dossierTexturesCarte = "Assets/_Project/Materials/Textures_Map/";

    static HashSet<string> objetsSansCollision = new HashSet<string>();
    static string[] animationsEnBoucle = { "Idle", "Marche", "Course", "Zombie_Marche", "Zombie_Idle", "Pistolet_Idle", "Pistolet_Course", "Conduite" };
    static string[] animationsACouper = { "Baton_Frappe" };
    static float[] debutsDeCoupe = { 0.24f };
    static float[] finsDeCoupe = { 0.72f };

    void OnPreprocessModel()
    {
        ModelImporter importeur = (ModelImporter)assetImporter;
        if (assetPath.StartsWith(dossierPersonnages))
        {
            importeur.animationType = ModelImporterAnimationType.Human;
            importeur.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importeur.importAnimation = false;
            importeur.importBlendShapes = true;
            importeur.importCameras = false;
            importeur.importLights = false;
            importeur.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        }
        else if (assetPath.StartsWith(dossierAnimations))
        {
            importeur.animationType = ModelImporterAnimationType.Human;
            importeur.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importeur.importAnimation = true;
            importeur.materialImportMode = ModelImporterMaterialImportMode.None;
            importeur.importCameras = false;
            importeur.importLights = false;
        }
        else if (assetPath.StartsWith(prefixeCarte) || assetPath.StartsWith(prefixeDecorCarte))
        {
            importeur.addCollider = false;
            importeur.isReadable = false;
            importeur.meshCompression = ModelImporterMeshCompression.Off;
            importeur.importCameras = false;
            importeur.importLights = false;
            importeur.animationType = ModelImporterAnimationType.None;
            importeur.importAnimation = false;
            importeur.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importeur.indexFormat = ModelImporterIndexFormat.UInt32;
            objetsSansCollision.Clear();
        }
    }

    // Clip nommé comme le fichier, boucle pour la locomotion, et coupe des animations trop longues
    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(dossierAnimations))
        {
            return;
        }
        ModelImporter importeur = (ModelImporter)assetImporter;
        string nomFichier = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool enBoucle = false;
        foreach (string debutDeNom in animationsEnBoucle)
        {
            if (nomFichier.StartsWith(debutDeNom)) { enBoucle = true; }
        }
        ModelImporterClipAnimation[] clips = importeur.defaultClipAnimations;
        for (int index = 0; index < clips.Length; index++)
        {
            clips[index].name = nomFichier;
            clips[index].loopTime = enBoucle;
            clips[index].lockRootRotation = true;
            clips[index].lockRootHeightY = true;
            clips[index].lockRootPositionXZ = enBoucle;
            clips[index].keepOriginalOrientation = true;
            clips[index].keepOriginalPositionY = true;
            clips[index].keepOriginalPositionXZ = true;
            for (int coupe = 0; coupe < animationsACouper.Length; coupe++)
            {
                if (nomFichier != animationsACouper[coupe]) { continue; }
                float longueur = clips[index].lastFrame - clips[index].firstFrame;
                float premiereImage = clips[index].firstFrame;
                clips[index].firstFrame = Mathf.Round(premiereImage + longueur * debutsDeCoupe[coupe]);
                clips[index].lastFrame = Mathf.Round(premiereImage + longueur * finsDeCoupe[coupe]);
            }
        }
        importeur.clipAnimations = clips;
    }

    void OnPostprocessGameObjectWithUserProperties(GameObject objet, string[] noms, object[] valeurs)
    {
        if (!assetPath.StartsWith(prefixeCarte))
        {
            return;
        }
        for (int index = 0; index < noms.Length; index++)
        {
            if (noms[index] == "unity_collider" && valeurs[index] is bool && !(bool)valeurs[index])
            {
                objetsSansCollision.Add(objet.name);
            }
        }
    }

    // Carte : un MeshCollider sur tout, sauf les fils d'Hydro, les détails de toits et les objets marqués sans collision
    void OnPostprocessModel(GameObject racine)
    {
        if (!assetPath.StartsWith(prefixeCarte))
        {
            return;
        }
        int nombre = 0;
        foreach (MeshFilter filtre in racine.GetComponentsInChildren<MeshFilter>(true))
        {
            string nomObjet = filtre.gameObject.name;
            if (objetsSansCollision.Contains(nomObjet) || nomObjet.StartsWith("Details_Fils") || nomObjet.StartsWith("Details_Toits"))
            {
                continue;
            }
            if (filtre.sharedMesh == null || filtre.sharedMesh.vertexCount < 3)
            {
                continue;
            }
            filtre.gameObject.AddComponent<MeshCollider>().sharedMesh = filtre.sharedMesh;
            nombre++;
        }
        Debug.Log("[SaintsImport] " + assetPath + " : " + nombre + " MeshCollider ajoutés (" + objetsSansCollision.Count + " objets sans collision)");
    }

    // Passe après le préprocesseur HDRP des MaterialDescription, sinon il écrase nos réglages
    public override int GetPostprocessOrder()
    {
        return 100;
    }

    void OnPreprocessMaterialDescription(UnityEditor.AssetImporters.MaterialDescription description, Material materiau, AnimationClip[] animations)
    {
        OnPostprocessMaterial(materiau);
    }

    void OnPostprocessMaterial(Material materiau)
    {
        if (assetPath.StartsWith(prefixeCarte))
        {
            materiauDeLaCarte(materiau);
            return;
        }
        if (assetPath.StartsWith(dossierVehicules) || assetPath.StartsWith(dossierSignalisation))
        {
            lumieresDesVehicules(materiau);
            return;
        }
        if (assetPath.StartsWith(dossierPersonnages) && materiau.shader != null && materiau.shader.name.StartsWith("HDRP/Lit"))
        {
            materiauDePersonnage(materiau);
        }
    }

    // Les matériaux « MT_* » de Blender passent par des noeuds (givre) que l'export FBX ne suit pas : on rebranche la texture
    void materiauDeLaCarte(Material materiau)
    {
        if (!materiau.name.StartsWith("MT_") || !materiau.HasProperty("_BaseColorMap"))
        {
            return;
        }
        string nomTexture = "T_" + materiau.name.Substring(3);
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(dossierTexturesCarte + nomTexture + "_Gele.png");
        if (texture == null)
        {
            texture = AssetDatabase.LoadAssetAtPath<Texture2D>(dossierTexturesCarte + nomTexture + ".png");
        }
        if (texture == null)
        {
            return;
        }
        materiau.SetTexture("_BaseColorMap", texture);
        materiau.SetColor("_BaseColor", Color.white);
        if (materiau.name.StartsWith("MT_Panneau"))
        {
            materiau.SetTexture("_EmissiveColorMap", texture);
            materiau.SetColor("_EmissiveColor", Color.white * 0.6f);
        }
        float lustre = 0.25f;
        if (materiau.name.Contains("Verre")) { lustre = 0.8f; }
        definirReel(materiau, "_Smoothness", lustre);
        validerMateriau(materiau);
    }

    // Peau, cheveux et yeux des personnages CC5
    void materiauDePersonnage(Material materiau)
    {
        string nom = materiau.name.ToLowerInvariant();
        bool decoupe = nom.Contains("hair") || nom.Contains("eyelash") || nom.Contains("brow") || nom.Contains("scalp") || nom.Contains("beard");
        bool transparent = nom.Contains("cornea") || nom.Contains("tearline") || nom.Contains("occlusion");
        if (decoupe)
        {
            definirReel(materiau, "_AlphaCutoffEnable", 1f);
            definirReel(materiau, "_AlphaCutoff", 0.35f);
            definirReel(materiau, "_DoubleSidedEnable", 1f);
        }
        else if (transparent)
        {
            definirReel(materiau, "_SurfaceType", 1f);
            definirReel(materiau, "_Smoothness", 0.95f);
        }
        else if (nom.StartsWith("std_skin"))
        {
            definirReel(materiau, "_Smoothness", 0.45f);
        }
        else if (materiau.HasProperty("_Smoothness"))
        {
            materiau.SetFloat("_Smoothness", Mathf.Min(materiau.GetFloat("_Smoothness"), 0.35f));
        }
        validerMateriau(materiau);
    }

    // Phares et feux faiblement allumés, gyrophares, enseigne de taxi et feu rouge bien visibles
    void lumieresDesVehicules(Material materiau)
    {
        string nom = materiau.name;
        float intensite = 0f;
        if (nom.Contains("Phare") || nom.Contains("Feu_Arriere") || nom.Contains("Clignotant")) { intensite = 0.4f; }
        if (nom.Contains("Gyrophare") || nom.Contains("Enseigne") || nom.Contains("Lentille_Rouge")) { intensite = 2.5f; }
        if (intensite <= 0f || !materiau.HasProperty("_EmissiveColor"))
        {
            return;
        }
        Color couleur = Color.white;
        if (materiau.HasProperty("_BaseColor")) { couleur = materiau.GetColor("_BaseColor"); }
        materiau.SetColor("_EmissiveColor", couleur.linear * intensite);
        definirReel(materiau, "_EmissiveExposureWeight", 0f);
        validerMateriau(materiau);
    }

    static void definirReel(Material materiau, string propriete, float valeur)
    {
        if (materiau.HasProperty(propriete))
        {
            materiau.SetFloat(propriete, valeur);
        }
    }

    // HDMaterial.ValidateMaterial recalcule les mots-clés HDRP ; appelé par réflexion car l'API change selon la version
    static void validerMateriau(Material materiau)
    {
        foreach (MethodInfo methode in typeof(HDMaterial).GetMethods())
        {
            if (methode.Name == "ValidateMaterial" && methode.GetParameters().Length == 1)
            {
                try
                {
                    methode.Invoke(null, new object[] { materiau });
                }
                catch (System.Exception erreur)
                {
                    Debug.LogWarning("[SaintsImport] ValidateMaterial : " + erreur.Message);
                }
                return;
            }
        }
    }
}
