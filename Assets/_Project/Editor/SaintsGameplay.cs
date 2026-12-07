using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class SaintsGameplay
{
    const string dossierPrefabs = "Assets/_Project/Prefabs";
    const string cheminMelangeur = "Assets/_Project/Audio/MelangeurPrincipal.mixer";
    static readonly System.Text.StringBuilder journal = new System.Text.StringBuilder();

    [MenuItem("Saints/5 - Brancher le gameplay")]
    public static void brancherLeGameplay()
    {
        journal.Clear();
        creerLesTags();
        AudioMixer melangeur = creerMelangeurAudio();
        GameObject prefabContravention = creerPrefabContravention();
        Dictionary<TypeEnnemi, GameObject> prefabsEnnemis = preparerPrefabsEnnemis(prefabContravention);

        GameObject joueur = preparerJoueur();
        preparerCamera();
        GameObject systemes = preparerSystemes(melangeur);
        preparerMissions(systemes, prefabsEnnemis);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("[Saints/5] Terminé :\n" + journal);
    }

    [MenuItem("Saints/6 - Cuire le NavMesh")]
    public static void cuireLeNavMesh()
    {
        GameObject systemes = GameObject.Find("Systemes");
        if (systemes == null) { systemes = new GameObject("Systemes"); }
        Transform objetNavMesh = systemes.transform.Find("NavMesh");
        if (objetNavMesh == null) { objetNavMesh = new GameObject("NavMesh").transform; objetNavMesh.SetParent(systemes.transform); }
        NavMeshSurface surface = recuperer<NavMeshSurface>(objetNavMesh.gameObject);
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = ~(1 << LayerMask.NameToLayer("UI"));
        GameObject joueur = GameObject.FindGameObjectWithTag("Player");
        bool joueurActif = joueur != null && joueur.activeSelf;
        if (joueur != null) { joueur.SetActive(false); }
        surface.BuildNavMesh();
        if (joueur != null) { joueur.SetActive(joueurActif); }
        EditorUtility.SetDirty(surface);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[Saints/6] NavMesh cuit : " + (surface.navMeshData != null ? surface.navMeshData.sourceBounds.ToString() : "aucune donnée"));
    }

    static T recuperer<T>(GameObject objet) where T : Component
    {
        T composant = objet.GetComponent<T>();
        if (composant == null) { composant = objet.AddComponent<T>(); }
        return composant;
    }

    static void definirChamp(UnityEngine.Object cible, string nomChamp, UnityEngine.Object valeur)
    {
        SerializedObject objetSerialise = new SerializedObject(cible);
        SerializedProperty propriete = objetSerialise.FindProperty(nomChamp);
        if (propriete == null) { journal.AppendLine("  champ introuvable : " + cible.GetType().Name + "." + nomChamp); return; }
        propriete.objectReferenceValue = valeur;
        objetSerialise.ApplyModifiedPropertiesWithoutUndo();
    }

    static void definirReel(UnityEngine.Object cible, string nomChamp, float valeur)
    {
        SerializedObject objetSerialise = new SerializedObject(cible);
        SerializedProperty propriete = objetSerialise.FindProperty(nomChamp);
        if (propriete == null) { return; }
        propriete.floatValue = valeur;
        objetSerialise.ApplyModifiedPropertiesWithoutUndo();
    }

    static void definirBooleen(UnityEngine.Object cible, string nomChamp, bool valeur)
    {
        SerializedObject objetSerialise = new SerializedObject(cible);
        SerializedProperty propriete = objetSerialise.FindProperty(nomChamp);
        if (propriete == null) { return; }
        propriete.boolValue = valeur;
        objetSerialise.ApplyModifiedPropertiesWithoutUndo();
    }

    static Transform trouverMarqueur(string debutDuNom)
    {
        Transform meilleur = null;
        foreach (Transform transformTrouve in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (!transformTrouve.name.StartsWith(debutDuNom)) { continue; }
            if (meilleur == null || transformTrouve.name.Length < meilleur.name.Length) { meilleur = transformTrouve; }
        }
        return meilleur;
    }

    static Material materiauUni(string nom, Color couleur, bool emissif)
    {
        string chemin = "Assets/_Project/Materials/Gameplay/" + nom + ".mat";
        Material materiau = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (materiau == null)
        {
            System.IO.Directory.CreateDirectory("Assets/_Project/Materials/Gameplay");
            materiau = new Material(Shader.Find(emissif ? "HDRP/Unlit" : "HDRP/Lit"));
            AssetDatabase.CreateAsset(materiau, chemin);
        }
        if (emissif)
        {
            materiau.SetColor("_UnlitColor", couleur);
            materiau.SetColor("_EmissiveColor", couleur.linear * 3f);
            materiau.SetFloat("_EmissiveExposureWeight", 0f);
        }
        else { materiau.SetColor("_BaseColor", couleur); }
        EditorUtility.SetDirty(materiau);
        return materiau;
    }

    // ---------- 1. Tags ----------
    static void creerLesTags()
    {
        SerializedObject gestionnaireTags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tags = gestionnaireTags.FindProperty("tags");
        foreach (string nouveauTag in new[] { "Ennemi", "Clocher" })
        {
            bool existe = false;
            for (int index = 0; index < tags.arraySize; index++) { if (tags.GetArrayElementAtIndex(index).stringValue == nouveauTag) { existe = true; } }
            if (!existe) { tags.InsertArrayElementAtIndex(tags.arraySize); tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = nouveauTag; }
        }
        gestionnaireTags.ApplyModifiedPropertiesWithoutUndo();
        journal.AppendLine("Tags : Ennemi, Clocher");
    }

    // ---------- 2. AudioMixer (API interne de Unity, par réflexion) ----------
    static AudioMixer creerMelangeurAudio()
    {
        AudioMixer existant = AssetDatabase.LoadAssetAtPath<AudioMixer>(cheminMelangeur);
        if (existant != null && existant.GetFloat("VolumeMusique", out float valeurTest)) { journal.AppendLine("Mixer : déjà prêt"); return existant; }
        if (existant != null) { AssetDatabase.DeleteAsset(cheminMelangeur); }
        try
        {
            BindingFlags tout = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            Type typeControleur = Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor");
            object controleur = typeControleur.GetMethod("CreateMixerControllerAtPath", tout).Invoke(null, new object[] { cheminMelangeur });
            object groupePrincipal = typeControleur.GetProperty("masterGroup", tout).GetValue(controleur);
            Type typeChemin = Type.GetType("UnityEditor.Audio.AudioGroupParameterPath, UnityEditor");
            Dictionary<string, string> nomsExposes = new Dictionary<string, string>();

            List<object> groupes = new List<object> { groupePrincipal };
            foreach (string nomGroupe in new[] { "Musique", "Effets", "Voix" })
            {
                object groupe = typeControleur.GetMethod("CreateNewGroup", tout).Invoke(controleur, new object[] { nomGroupe, false });
                typeControleur.GetMethod("AddChildToParent", tout).Invoke(controleur, new object[] { groupe, groupePrincipal });
                try { typeControleur.GetMethod("AddGroupToCurrentView", tout).Invoke(controleur, new object[] { groupe }); } catch (Exception) { }
                groupes.Add(groupe);
            }
            string[] nomsParametres = { "VolumeGeneral", "VolumeMusique", "VolumeEffets", "VolumeVoix" };
            for (int index = 0; index < groupes.Count; index++)
            {
                object identifiant = groupes[index].GetType().GetMethod("GetGUIDForVolume", tout).Invoke(groupes[index], null);
                object chemin = Activator.CreateInstance(typeChemin, tout, null, new object[] { groupes[index], identifiant }, null);
                typeControleur.GetMethod("AddExposedParameter", tout).Invoke(controleur, new object[] { chemin });
                nomsExposes[identifiant.ToString()] = nomsParametres[index];
            }
            PropertyInfo proprieteExposes = typeControleur.GetProperty("exposedParameters", tout);
            Array parametres = (Array)proprieteExposes.GetValue(controleur);
            for (int index = 0; index < parametres.Length; index++)
            {
                object parametre = parametres.GetValue(index);
                FieldInfo champIdentifiant = parametre.GetType().GetField("guid", tout);
                FieldInfo champNom = parametre.GetType().GetField("name", tout);
                string cle = champIdentifiant.GetValue(parametre).ToString();
                if (nomsExposes.ContainsKey(cle)) { champNom.SetValue(parametre, nomsExposes[cle]); parametres.SetValue(parametre, index); }
            }
            proprieteExposes.SetValue(controleur, parametres);
            EditorUtility.SetDirty((UnityEngine.Object)controleur);
            AssetDatabase.SaveAssets();
        }
        catch (Exception erreur)
        {
            journal.AppendLine("Mixer : ERREUR " + erreur.GetBaseException().Message);
        }
        AudioMixer melangeur = AssetDatabase.LoadAssetAtPath<AudioMixer>(cheminMelangeur);
        bool fonctionne = melangeur != null && melangeur.GetFloat("VolumeVoix", out float valeur);
        journal.AppendLine("Mixer : " + (fonctionne ? "créé avec 4 volumes exposés" : "À FAIRE À LA MAIN (Audio > Audio Mixer)"));
        return melangeur;
    }

    // ---------- 3. Prefabs ----------
    static GameObject creerPrefabContravention()
    {
        string chemin = dossierPrefabs + "/Armes/P_Contravention.prefab";
        System.IO.Directory.CreateDirectory(dossierPrefabs + "/Armes");
        GameObject modele = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Armes/Contravention.fbx");
        GameObject racine = new GameObject("P_Contravention");
        if (modele != null)
        {
            GameObject visuel = (GameObject)PrefabUtility.InstantiatePrefab(modele);
            visuel.transform.SetParent(racine.transform, false);
            visuel.transform.localScale = Vector3.one * 2f;
        }
        SphereCollider zone = racine.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = 0.3f;
        Rigidbody corps = racine.AddComponent<Rigidbody>();
        corps.isKinematic = true;
        corps.useGravity = false;
        Projectile projectile = racine.AddComponent<Projectile>();
        projectile.degats = 10f;
        projectile.vitesse = 18f;
        projectile.tagCible = "Player";
        Light lueur = new GameObject("Lueur").AddComponent<Light>();
        lueur.transform.SetParent(racine.transform, false);
        lueur.type = LightType.Point;
        lueur.color = new Color(1f, 0.3f, 0.2f);
        lueur.intensity = 2000f;
        lueur.range = 3f;
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(racine, chemin);
        UnityEngine.Object.DestroyImmediate(racine);
        journal.AppendLine("Prefab : P_Contravention");
        return prefab;
    }

    static Dictionary<TypeEnnemi, GameObject> preparerPrefabsEnnemis(GameObject prefabContravention)
    {
        Dictionary<TypeEnnemi, GameObject> resultat = new Dictionary<TypeEnnemi, GameObject>();
        string dossierPersos = dossierPrefabs + "/Personnages/";
        resultat[TypeEnnemi.DeneigeurZombie] = preparerEnnemiHumain(dossierPersos + "P_Zombie_Deneigeur.prefab", TypeEnnemi.DeneigeurZombie, null, "Assets/_Project/Models/Armes/Pelle_Deneigeur.fbx");
        resultat[TypeEnnemi.InspecteurSAAQ] = preparerEnnemiHumain(dossierPersos + "P_Inspecteur_SAAQ.prefab", TypeEnnemi.InspecteurSAAQ, prefabContravention, null);
        resultat[TypeEnnemi.ColBleu] = preparerEnnemiHumain(dossierPersos + "P_Col_Bleu.prefab", TypeEnnemi.ColBleu, null, null);
        resultat[TypeEnnemi.ConeTueur] = creerEnnemiCone("P_Cone_Tueur", "Cone_Tueur", TypeEnnemi.ConeTueur, 1.15f, 0.4f, null);
        resultat[TypeEnnemi.GrandCone] = creerEnnemiCone("P_Grand_Cone", "Grand_Cone", TypeEnnemi.GrandCone, 4.2f, 1.4f, prefabContravention);
        resultat[TypeEnnemi.EliteGrandCone] = creerEliteGrandCone(dossierPersos + "P_Col_Bleu.prefab");
        return resultat;
    }

    // Un col bleu coiffé d'un casque-cône : l'élite du Grand Cône
    static GameObject creerEliteGrandCone(string cheminColBleu)
    {
        string chemin = dossierPrefabs + "/Ennemis/P_Elite_Grand_Cone.prefab";
        AssetDatabase.DeleteAsset(chemin);
        if (!AssetDatabase.CopyAsset(cheminColBleu, chemin)) { journal.AppendLine("Élite : copie du col bleu impossible"); return null; }
        GameObject elite = preparerEnnemiHumain(chemin, TypeEnnemi.EliteGrandCone, null, null);
        GameObject contenu = PrefabUtility.LoadPrefabContents(chemin);
        Animator animateur = contenu.GetComponentInChildren<Animator>();
        GameObject modeleCasque = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Ennemis/Casque_Cone.fbx");
        if (animateur != null && animateur.isHuman && modeleCasque != null)
        {
            Transform tete = animateur.GetBoneTransform(HumanBodyBones.Head);
            GameObject casque = (GameObject)PrefabUtility.InstantiatePrefab(modeleCasque);
            casque.name = "Casque_Cone";
            casque.transform.SetParent(contenu.transform, false);
            casque.transform.position = tete.position + Vector3.up * 0.12f;
            CasqueSurLaTete suivi = casque.AddComponent<CasqueSurLaTete>();
            suivi.tete = tete;
            foreach (Collider collision in casque.GetComponentsInChildren<Collider>()) { UnityEngine.Object.DestroyImmediate(collision); }
        }
        contenu.name = "P_Elite_Grand_Cone";
        PrefabUtility.SaveAsPrefabAsset(contenu, chemin);
        PrefabUtility.UnloadPrefabContents(contenu);
        return elite != null ? AssetDatabase.LoadAssetAtPath<GameObject>(chemin) : null;
    }

    static void ajouterComposantsEnnemi(GameObject racine, TypeEnnemi type, float hauteur, float rayon, GameObject prefabProjectile)
    {
        racine.tag = "Ennemi";
        CapsuleCollider capsule = recuperer<CapsuleCollider>(racine);
        capsule.height = hauteur;
        capsule.radius = rayon;
        capsule.center = new Vector3(0f, hauteur * 0.5f, 0f);
        NavMeshAgent agent = recuperer<NavMeshAgent>(racine);
        agent.height = hauteur;
        agent.radius = rayon;
        agent.stoppingDistance = 1.2f;
        agent.angularSpeed = 360f;
        agent.acceleration = 12f;
        recuperer<Sante>(racine);
        IntelligenceEnnemi intelligence = recuperer<IntelligenceEnnemi>(racine);
        intelligence.typeEnnemi = type;
        intelligence.prefabProjectile = prefabProjectile;
    }

    static GameObject preparerEnnemiHumain(string cheminPrefab, TypeEnnemi type, GameObject prefabProjectile, string cheminArme)
    {
        GameObject contenu = PrefabUtility.LoadPrefabContents(cheminPrefab);
        if (contenu == null) { journal.AppendLine("Prefab manquant : " + cheminPrefab); return null; }
        ajouterComposantsEnnemi(contenu, type, 1.8f, 0.35f, prefabProjectile);
        Animator animateur = contenu.GetComponentInChildren<Animator>();
        if (cheminArme != null && animateur != null && animateur.isHuman)
        {
            Transform main = animateur.GetBoneTransform(HumanBodyBones.RightHand);
            GameObject modeleArme = AssetDatabase.LoadAssetAtPath<GameObject>(cheminArme);
            if (main != null && modeleArme != null && main.Find("Arme") == null)
            {
                GameObject arme = (GameObject)PrefabUtility.InstantiatePrefab(modeleArme);
                arme.name = "Arme";
                arme.transform.SetParent(main, false);
                arme.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            }
        }
        PrefabUtility.SaveAsPrefabAsset(contenu, cheminPrefab);
        PrefabUtility.UnloadPrefabContents(contenu);
        journal.AppendLine("Ennemi prêt : " + System.IO.Path.GetFileNameWithoutExtension(cheminPrefab) + " (" + type + ")");
        return AssetDatabase.LoadAssetAtPath<GameObject>(cheminPrefab);
    }

    static GameObject creerEnnemiCone(string nomPrefab, string nomModele, TypeEnnemi type, float hauteur, float rayon, GameObject prefabProjectile)
    {
        System.IO.Directory.CreateDirectory(dossierPrefabs + "/Ennemis");
        string chemin = dossierPrefabs + "/Ennemis/" + nomPrefab + ".prefab";
        GameObject modele = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Ennemis/" + nomModele + ".fbx");
        GameObject racine = new GameObject(nomPrefab);
        if (modele != null)
        {
            GameObject visuel = (GameObject)PrefabUtility.InstantiatePrefab(modele);
            visuel.transform.SetParent(racine.transform, false);
            Animator animateurVide = visuel.GetComponent<Animator>();
            if (animateurVide != null) { UnityEngine.Object.DestroyImmediate(animateurVide); }
        }
        ajouterComposantsEnnemi(racine, type, hauteur, rayon, prefabProjectile);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(racine, chemin);
        UnityEngine.Object.DestroyImmediate(racine);
        journal.AppendLine("Ennemi prêt : " + nomPrefab);
        return prefab;
    }

    // ---------- 4. Joueur et caméra ----------
    static GameObject preparerJoueur()
    {
        GameObject joueur = GameObject.Find("JoueurPrincipal");
        if (joueur == null) { joueur = GameObject.Find("Joueur_Boss"); }
        if (joueur == null) { journal.AppendLine("JOUEUR INTROUVABLE"); return null; }
        joueur.name = "JoueurPrincipal";
        joueur.tag = "Player";
        foreach (MonoBehaviour script in joueur.GetComponents<MonoBehaviour>())
        {
            if (script != null && script.GetType().Name == "mainCharacter") { UnityEngine.Object.DestroyImmediate(script); }
        }
        Rigidbody corps = recuperer<Rigidbody>(joueur);
        corps.mass = 80f;
        corps.interpolation = RigidbodyInterpolation.Interpolate;
        corps.collisionDetectionMode = CollisionDetectionMode.Continuous;
        corps.freezeRotation = true;
        CapsuleCollider capsule = recuperer<CapsuleCollider>(joueur);
        capsule.height = 1.8f;
        capsule.radius = 0.3f;
        capsule.center = new Vector3(0f, 0.9f, 0f);
        Sante santeJoueur = recuperer<Sante>(joueur);
        SerializedObject santeSerialisee = new SerializedObject(santeJoueur);
        santeSerialisee.FindProperty("pointsDeVieMaximum").floatValue = 150f;
        santeSerialisee.ApplyModifiedPropertiesWithoutUndo();
        recuperer<DeplacementJoueur>(joueur);
        CombatJoueur combat = recuperer<CombatJoueur>(joueur);
        string[] nomsDelais = { "delaiEntreCoupsDePoing", "delaiApresCoupDePied", "delaiAvantImpact", "delaiAvantImpactPied", "delaiEntreCoupsDeBatte",
                                "delaiAvantImpactBatte", "delaiEntreCoupsDeBaton", "delaiAvantImpactBaton", "delaiEntreCoupsDePelle", "delaiAvantImpactPelle" };
        float[] valeursDelais = { 0.42f, 0.6f, 0.2f, 0.32f, 0.55f, 0.3f, 0.6f, 0.32f, 0.85f, 0.38f };
        for (int index = 0; index < nomsDelais.Length; index++)
        {
            definirReel(combat, nomsDelais[index], valeursDelais[index]);
        }
        definirReel(recuperer<SystemeArmes>(joueur), "angleDuCone", 5f);

        Animator animateur = joueur.GetComponentInChildren<Animator>();
        if (animateur != null) { animateur.applyRootMotion = false; }
        EditorUtility.SetDirty(joueur);
        journal.AppendLine("Joueur : JoueurPrincipal prêt (Rigidbody, capsule, Sante, DeplacementJoueur, CombatJoueur, pistolet en main)");
        return joueur;
    }

    static void preparerCamera()
    {
        GameObject cameraJoueur = GameObject.Find("CM_Joueur_3ePersonne");
        if (cameraJoueur == null) { journal.AppendLine("Caméra CM_Joueur_3ePersonne introuvable"); return; }
        foreach (MonoBehaviour script in cameraJoueur.GetComponents<MonoBehaviour>())
        {
            if (script.GetType().Name == "CinemachineInputAxisController") { script.enabled = false; }
        }
        recuperer<CameraJoueur>(cameraJoueur);
        GameObject cameraPrincipale = GameObject.Find("Main Camera");
        if (cameraPrincipale != null) { cameraPrincipale.tag = "MainCamera"; recuperer<AudioListener>(cameraPrincipale); }
        journal.AppendLine("Caméra : CameraJoueur ajouté, InputAxisController désactivé");
    }

    // ---------- 5. Gestionnaires ----------
    static GameObject preparerSystemes(AudioMixer melangeur)
    {
        GameObject systemes = GameObject.Find("Systemes");
        if (systemes == null) { systemes = new GameObject("Systemes"); }
        GameObject objetJeu = enfant(systemes, "GestionnaireJeu");
        recuperer<GestionnaireJeu>(objetJeu);
        recuperer<GestionnaireGlitch>(objetJeu);
        GameObject objetMissions = enfant(systemes, "GestionnaireMissions");
        recuperer<GestionnaireMissions>(objetMissions);
        GameObject objetMusique = enfant(systemes, "GestionnaireMusique");
        GestionnaireMusique musique = recuperer<GestionnaireMusique>(objetMusique);
        if (melangeur != null)
        {
            AudioMixerGroup[] groupes = melangeur.FindMatchingGroups("Musique");
            if (groupes.Length > 0) { definirChamp(musique, "groupeMusique", groupes[0]); }
        }
        brancherMusiques(musique);
        preparerEffetsDeCombat(systemes, melangeur);
        journal.AppendLine("Systèmes : GestionnaireJeu, GestionnaireGlitch, GestionnaireMissions, GestionnaireMusique, EffetsDeCombat");
        return systemes;
    }

    // Bruitages (Audio/Effets) et matériaux lumineux des traçantes et des impacts
    static void preparerEffetsDeCombat(GameObject systemes, AudioMixer melangeur)
    {
        GameObject objet = enfant(systemes, "EffetsDeCombat");
        EffetsDeCombat effets = recuperer<EffetsDeCombat>(objet);
        effets.materielTraceur = materiauUni("M_Traceur", new Color(1f, 0.85f, 0.45f), true);
        effets.materielEtincelle = materiauUni("M_Etincelle", new Color(1f, 0.65f, 0.25f), true);
        effets.materielToucheEnnemi = materiauUni("M_ToucheEnnemi", new Color(1f, 0.2f, 0.85f), true);

        SonsDeCombat sons = recuperer<SonsDeCombat>(objet);
        if (melangeur != null)
        {
            AudioMixerGroup[] groupes = melangeur.FindMatchingGroups("Effets");
            if (groupes.Length > 0) { sons.groupeEffets = groupes[0]; }
        }
        string dossier = "Assets/_Project/Audio/Effets/";
        sons.tirPistolet = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Tir_Pistolet.wav");
        sons.tirMitraillette = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Tir_Mitraillette.wav");
        sons.tirFusil = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Tir_Fusil.wav");
        sons.tirCone = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Tir_Cone.wav");
        sons.jetSlush = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Jet_Slush.wav");
        sons.recharge = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Recharge.wav");
        sons.chargeurVide = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Chargeur_Vide.wav");
        sons.coupVide = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Coup_Vide.wav");
        sons.coupVideLourd = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Coup_Vide_Lourd.wav");
        sons.coupTouche = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Coup_Touche.wav");
        sons.toucheCone = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Touche_Cone.wav");
        sons.toucheEnnemi = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Touche_Ennemi.wav");
        sons.elimination = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Elimination.wav");
        sons.joueurTouche = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Joueur_Touche.wav");
        sons.impactMur = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Impact_Mur.wav");
        sons.explosion = AssetDatabase.LoadAssetAtPath<AudioClip>(dossier + "Explosion.wav");
        EditorUtility.SetDirty(effets);
        EditorUtility.SetDirty(sons);
        journal.AppendLine("Effets de combat : bruitages " + (sons.tirPistolet != null ? "branchés" : "MANQUANTS (Audio/Effets)"));
    }

    [MenuItem("Saints/7 - Brancher les musiques")]
    public static void brancherMusiquesMenu()
    {
        GestionnaireMusique musique = UnityEngine.Object.FindAnyObjectByType<GestionnaireMusique>();
        if (musique != null) { brancherMusiques(musique); EditorSceneManager.MarkSceneDirty(musique.gameObject.scene); EditorSceneManager.SaveOpenScenes(); }
    }

    static void brancherMusiques(GestionnaireMusique musique)
    {
        string[] noms = { "Musique_Menu", "Musique_Exploration", "Musique_Combat", "Musique_Boss", "Musique_Victoire", "Musique_Defaite" };
        AudioClip[] clips = new AudioClip[noms.Length];
        int trouves = 0;
        for (int index = 0; index < noms.Length; index++)
        {
            foreach (string suffixe in new[] { "", "_v1", "_v2" })
            {
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Musique/" + noms[index] + suffixe + ".wav");
                if (clip != null && clips[index] == null) { clips[index] = clip; trouves++; }
            }
        }
        musique.musiquesParAmbiance = clips;
        EditorUtility.SetDirty(musique);
        journal.AppendLine("Musiques branchées : " + trouves + "/6");
    }

    static GameObject enfant(GameObject parent, string nom)
    {
        Transform trouve = parent.transform.Find(nom);
        if (trouve != null) { return trouve.gameObject; }
        GameObject nouveau = new GameObject(nom);
        nouveau.transform.SetParent(parent.transform, false);
        return nouveau;
    }

    // ---------- 7. Missions : déclencheurs, clochers, générateurs, balises ----------
    static void preparerMissions(GameObject systemes, Dictionary<TypeEnnemi, GameObject> prefabs)
    {
        GestionnaireMissions gestionnaire = UnityEngine.Object.FindAnyObjectByType<GestionnaireMissions>();
        if (gestionnaire.missions == null || gestionnaire.missions.Length == 0) { gestionnaire.remplirMissionsParDefaut(); }

        string[] debutsMarqueurs = { "MissionMarker_M1_Tutoriel", "MissionMarker_M2_Fraude", "MissionMarker_M3_Depanneur", "MissionMarker_M4_Chantier", "MissionMarker_M5_Demenagement", "MissionMarker_M6_Dernier" };
        TypeEnnemi[][] ennemisParMission =
        {
            new[] { TypeEnnemi.ConeTueur },
            new[] { TypeEnnemi.InspecteurSAAQ, TypeEnnemi.ConeTueur },
            new[] { TypeEnnemi.DeneigeurZombie, TypeEnnemi.ConeTueur },
            new[] { TypeEnnemi.ConeTueur, TypeEnnemi.ColBleu, TypeEnnemi.ConeTueur, TypeEnnemi.EliteGrandCone },
            new[] { TypeEnnemi.ColBleu, TypeEnnemi.DeneigeurZombie, TypeEnnemi.InspecteurSAAQ, TypeEnnemi.EliteGrandCone },
            new[] { TypeEnnemi.GrandCone }
        };
        string[] pouvoirs = { "", "Vie", "Vie", "Vie", "Vie", "" };
        Material materiauBalise = materiauUni("M_BaliseMission", new Color(1f, 0.55f, 0.1f), true);
        Material materiauClocher = materiauUni("M_BaliseClocher", new Color(0.4f, 0.75f, 1f), true);

        for (int index = 0; index < debutsMarqueurs.Length; index++)
        {
            Transform marqueur = trouverMarqueur(debutsMarqueurs[index]);
            if (marqueur == null) { journal.AppendLine("Marqueur manquant : " + debutsMarqueurs[index]); continue; }
            int numeroMission = index + 1;
            GameObject objetMarqueur = marqueur.gameObject;
            SphereCollider zone = recuperer<SphereCollider>(objetMarqueur);
            zone.isTrigger = true;
            zone.radius = 4f;
            DeclencheurMission declencheur = recuperer<DeclencheurMission>(objetMarqueur);
            declencheur.numeroMission = numeroMission;
            ajouterBalise(objetMarqueur, materiauBalise, new Color(1f, 0.55f, 0.1f));

            if (numeroMission == 1)
            {
                Transform ancienGenerateur = objetMarqueur.transform.Find("Generateur_M1");
                if (ancienGenerateur != null) { UnityEngine.Object.DestroyImmediate(ancienGenerateur.gameObject); }
                if (gestionnaire.missions.Length > 0) { gestionnaire.missions[0].marqueur = marqueur; gestionnaire.missions[0].generateur = null; }
                continue;
            }
            GameObject objetGenerateur = enfant(objetMarqueur, "Generateur_M" + numeroMission);
            GenerateurEnnemis generateur = recuperer<GenerateurEnnemis>(objetGenerateur);
            List<GameObject> listePrefabs = new List<GameObject>();
            foreach (TypeEnnemi type in ennemisParMission[index]) { if (prefabs.ContainsKey(type) && prefabs[type] != null) { listePrefabs.Add(prefabs[type]); } }
            generateur.prefabsEnnemis = listePrefabs.ToArray();
            Transform[] points = new Transform[4];
            for (int indexPoint = 0; indexPoint < 4; indexPoint++)
            {
                GameObject point = enfant(objetGenerateur, "Point_" + indexPoint);
                float angle = indexPoint * 90f * Mathf.Deg2Rad;
                point.transform.position = marqueur.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 14f;
                points[indexPoint] = point.transform;
            }
            generateur.pointsApparition = points;
            generateur.actifAuDemarrage = false;
            bool missionDeBoss = numeroMission == 6;
            generateur.nombreMaximum = missionDeBoss ? 1 : 4;
            generateur.nombreTotalAFaireApparaitre = missionDeBoss ? 1 : 0;
            generateur.delaiEntreApparitions = 3f;

            if (gestionnaire.missions.Length > index)
            {
                gestionnaire.missions[index].marqueur = marqueur;
                gestionnaire.missions[index].generateur = numeroMission == 1 ? null : generateur;
            }

            if (numeroMission >= 2 && numeroMission <= 5)
            {
                Transform transformClocher = trouverMarqueur("MissionMarker_M" + numeroMission + "_Clocher");
                if (transformClocher != null)
                {
                    GameObject objetClocher = transformClocher.gameObject;
                    objetClocher.tag = "Clocher";
                    SphereCollider zoneClocher = recuperer<SphereCollider>(objetClocher);
                    zoneClocher.isTrigger = true;
                    zoneClocher.radius = 6f;
                    Clocher clocher = recuperer<Clocher>(objetClocher);
                    clocher.pouvoirDonne = pouvoirs[index];
                    ajouterBalise(objetClocher, materiauClocher, new Color(0.4f, 0.75f, 1f));
                    if (gestionnaire.missions.Length > index) { gestionnaire.missions[index].clocherAssocie = clocher; }
                }
            }
        }
        EditorUtility.SetDirty(gestionnaire);
        journal.AppendLine("Missions : 6 marqueurs avec déclencheur, générateur et balise ; 4 clochers");
    }

    // Une colonne lumineuse visible de loin pour trouver les missions
    static void ajouterBalise(GameObject marqueur, Material materiau, Color couleur)
    {
        Transform baliseExistante = marqueur.transform.Find("Balise");
        if (baliseExistante != null)
        {
            baliseExistante.localScale = new Vector3(1.4f, 40f, 1.4f);
            baliseExistante.GetComponent<MeshRenderer>().sharedMaterial = materiau;
            return;
        }
        GameObject balise = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        balise.name = "Balise";
        UnityEngine.Object.DestroyImmediate(balise.GetComponent<Collider>());
        balise.transform.SetParent(marqueur.transform, false);
        balise.transform.localPosition = new Vector3(0f, 40f, 0f);
        balise.transform.localScale = new Vector3(1.4f, 40f, 1.4f);
        balise.GetComponent<MeshRenderer>().sharedMaterial = materiau;
        balise.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Light lumiere = new GameObject("LumiereBalise").AddComponent<Light>();
        lumiere.transform.SetParent(marqueur.transform, false);
        lumiere.transform.localPosition = new Vector3(0f, 2f, 0f);
        lumiere.type = LightType.Point;
        lumiere.color = couleur;
        lumiere.intensity = 30000f;
        lumiere.range = 12f;
    }
}
