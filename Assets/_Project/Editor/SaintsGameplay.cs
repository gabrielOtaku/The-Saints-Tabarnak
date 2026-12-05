// Outil d'éditeur : branche tout le gameplay dans la scène Montreal_2037 en un clic.
// Menu : Saints/5 - Brancher le gameplay (et Saints/6 - Cuire le NavMesh)
// Il peut être relancé sans danger : il réutilise ce qui existe déjà et reconstruit l'interface.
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
        construireInterface(melangeur);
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
        // Le joueur et les ennemis ne doivent pas faire de trous dans le NavMesh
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

    // ---------- Outils généraux ----------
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
        if (emissif) { materiau.SetColor("_UnlitColor", couleur); }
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
                // La vue peut être vide sur un mixer neuf : ce n'est pas grave, le groupe existe quand même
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
            // Renommer les paramètres exposés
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
            visuel.transform.localScale = Vector3.one * 2f; // un peu plus grosse pour être visible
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
        return resultat;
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
            // Pas de clips d'animation pour les cônes : on enlève l'Animator vide pour éviter les avertissements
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
        // L'ancien script d'exercice cherche une "Camera Top" qui n'existe pas ici : on le retire du joueur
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
        santeSerialisee.FindProperty("pointsDeVieMaximum").floatValue = 150f; // le héros encaisse un peu plus
        santeSerialisee.ApplyModifiedPropertiesWithoutUndo();
        recuperer<DeplacementJoueur>(joueur);
        CombatJoueur combat = recuperer<CombatJoueur>(joueur);

        Animator animateur = joueur.GetComponentInChildren<Animator>();
        if (animateur != null) { animateur.applyRootMotion = false; }
        if (combat.modelePistolet == null && animateur != null && animateur.isHuman)
        {
            Transform main = animateur.GetBoneTransform(HumanBodyBones.RightHand);
            GameObject modelePistolet = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Armes/Pistolet.fbx");
            if (main != null && modelePistolet != null)
            {
                GameObject pistolet = (GameObject)PrefabUtility.InstantiatePrefab(modelePistolet);
                pistolet.name = "Pistolet";
                pistolet.transform.SetParent(main, false);
                pistolet.transform.localPosition = new Vector3(0f, 0.08f, 0.03f);
                pistolet.SetActive(false);
                combat.modelePistolet = pistolet;
            }
        }
        if (combat.sonDuTir == null) { combat.sonDuTir = recuperer<AudioSource>(joueur); combat.sonDuTir.playOnAwake = false; combat.sonDuTir.spatialBlend = 0.5f; }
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
            // CameraJoueur lit la souris lui-même (avec l'inversion Y du menu)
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
        journal.AppendLine("Systèmes : GestionnaireJeu, GestionnaireGlitch, GestionnaireMissions, GestionnaireMusique");
        return systemes;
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

    // ---------- 6. Interface (menu, paramètres, à propos, fin, HUD, dialogues) ----------
    static TMP_FontAsset police;

    static void construireInterface(AudioMixer melangeur)
    {
        GameObject ancienne = GameObject.Find("Interface");
        if (ancienne != null) { UnityEngine.Object.DestroyImmediate(ancienne); }
        police = TMP_Settings.defaultFontAsset;

        GameObject canvasObjet = new GameObject("Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObjet.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler echelle = canvasObjet.GetComponent<CanvasScaler>();
        echelle.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        echelle.referenceResolution = new Vector2(1920, 1080);
        echelle.matchWidthOrHeight = 0.5f;

        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        // HUD
        GameObject panneauAffichage = panneau(canvasObjet, "PanneauAffichage", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one);
        GameObject fondVie = panneau(panneauAffichage, "FondVie", new Color(0, 0, 0, 0.6f), new Vector2(0.02f, 0.04f), new Vector2(0.27f, 0.075f));
        GameObject barre = panneau(fondVie, "BarreDeVie", new Color(0.2f, 0.85f, 0.3f), new Vector2(0.01f, 0.12f), new Vector2(0.99f, 0.88f));
        Image imageBarre = barre.GetComponent<Image>();
        imageBarre.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        imageBarre.type = Image.Type.Filled;
        imageBarre.fillMethod = Image.FillMethod.Horizontal;
        TMP_Text texteVie = texte(fondVie, "TexteVie", "100", 24, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
        TMP_Text texteMunitions = texte(panneauAffichage, "TexteMunitions", "Mains nues", 34, TextAlignmentOptions.BottomRight, new Vector2(0.7f, 0.03f), new Vector2(0.98f, 0.1f));
        TMP_Text texteObjectif = texte(panneauAffichage, "TexteObjectif", "", 28, TextAlignmentOptions.TopLeft, new Vector2(0.02f, 0.85f), new Vector2(0.6f, 0.97f));
        texteObjectif.color = new Color(1f, 0.85f, 0.35f);
        TMP_Text viseur = texte(panneauAffichage, "Viseur", "+", 36, TextAlignmentOptions.Center, new Vector2(0.49f, 0.49f), new Vector2(0.51f, 0.53f));

        // Dialogues
        GameObject panneauDialogue = panneau(canvasObjet, "PanneauDialogue", new Color(0, 0, 0, 0.7f), new Vector2(0.2f, 0.12f), new Vector2(0.8f, 0.24f));
        TMP_Text texteDialogue = texte(panneauDialogue, "TexteDialogue", "", 28, TextAlignmentOptions.Center, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));
        TMP_Text texteAide = texte(canvasObjet, "TexteAide", "", 30, TextAlignmentOptions.Center, new Vector2(0.25f, 0.27f), new Vector2(0.75f, 0.33f));
        texteAide.color = new Color(1f, 0.95f, 0.6f);

        // Menu principal
        GameObject panneauMenu = panneau(canvasObjet, "PanneauMenu", new Color(0.03f, 0.05f, 0.09f, 0.88f), Vector2.zero, Vector2.one);
        TMP_Text titre = texte(panneauMenu, "Titre", "THE SAINTS OF TABARNAK", 84, TextAlignmentOptions.Center, new Vector2(0.1f, 0.72f), new Vector2(0.9f, 0.9f));
        titre.fontStyle = FontStyles.Bold;
        titre.color = new Color(0.95f, 0.75f, 0.2f);
        texte(panneauMenu, "SousTitre", "Montréal, 2037. Tout est gelé. Encore.", 30, TextAlignmentOptions.Center, new Vector2(0.1f, 0.66f), new Vector2(0.9f, 0.72f));
        bouton(panneauMenu, "BoutonDemarrer", "Démarrer", 0.55f);
        bouton(panneauMenu, "BoutonParametres", "Paramètres", 0.45f);
        bouton(panneauMenu, "BoutonAPropos", "À propos", 0.35f);
        bouton(panneauMenu, "BoutonQuitter", "Quitter", 0.25f);

        // Paramètres
        GameObject panneauParametres = panneau(canvasObjet, "PanneauParametres", new Color(0.03f, 0.05f, 0.09f, 0.95f), Vector2.zero, Vector2.one);
        texte(panneauParametres, "Titre", "Paramètres", 60, TextAlignmentOptions.Center, new Vector2(0.2f, 0.8f), new Vector2(0.8f, 0.92f));
        Toggle caseInversion = caseACocher(panneauParametres, "CaseInversionY", "Inverser l'axe Y de la souris", 0.7f);
        Slider volumeGeneral = curseur(panneauParametres, "CurseurVolumeGeneral", "Volume général", 0.6f);
        Slider volumeMusique = curseur(panneauParametres, "CurseurVolumeMusique", "Musique", 0.5f);
        Slider volumeEffets = curseur(panneauParametres, "CurseurVolumeEffets", "Effets sonores", 0.4f);
        Slider volumeVoix = curseur(panneauParametres, "CurseurVolumeVoix", "Voix", 0.3f);
        bouton(panneauParametres, "BoutonRetourParametres", "Retour", 0.15f);

        // À propos
        GameObject panneauAPropos = panneau(canvasObjet, "PanneauAPropos", new Color(0.03f, 0.05f, 0.09f, 0.95f), Vector2.zero, Vector2.one);
        TMP_Text texteAPropos = texte(panneauAPropos, "TexteAPropos", "", 28, TextAlignmentOptions.TopLeft, new Vector2(0.15f, 0.22f), new Vector2(0.85f, 0.9f));
        bouton(panneauAPropos, "BoutonRetourAPropos", "Retour", 0.12f);

        // Écran de fin
        GameObject panneauFin = panneau(canvasObjet, "PanneauFin", new Color(0, 0, 0, 0.85f), Vector2.zero, Vector2.one);
        TMP_Text texteTitre = texte(panneauFin, "TexteTitre", "VICTOIRE", 90, TextAlignmentOptions.Center, new Vector2(0.1f, 0.6f), new Vector2(0.9f, 0.8f));
        TMP_Text texteMessage = texte(panneauFin, "TexteMessage", "", 34, TextAlignmentOptions.Center, new Vector2(0.15f, 0.4f), new Vector2(0.85f, 0.6f));
        bouton(panneauFin, "BoutonRetourMenu", "Retour au menu", 0.25f);

        // Scripts sur le Canvas (toujours actif)
        MenuPrincipal menu = canvasObjet.AddComponent<MenuPrincipal>();
        menu.panneauMenu = panneauMenu;
        menu.panneauParametres = panneauParametres;
        menu.panneauAPropos = panneauAPropos;
        menu.texteBoutonDemarrer = panneauMenu.transform.Find("BoutonDemarrer").GetComponentInChildren<TMP_Text>();
        definirChamp(menu, "texteAPropos", texteAPropos);

        Parametres parametres = canvasObjet.AddComponent<Parametres>();
        parametres.caseInversionY = caseInversion;
        parametres.curseurVolumeGeneral = volumeGeneral;
        parametres.curseurVolumeMusique = volumeMusique;
        parametres.curseurVolumeEffets = volumeEffets;
        parametres.curseurVolumeVoix = volumeVoix;
        parametres.melangeurAudio = melangeur;

        EcranFin ecranFin = canvasObjet.AddComponent<EcranFin>();
        definirChamp(ecranFin, "panneauFin", panneauFin);
        definirChamp(ecranFin, "texteTitre", texteTitre);
        definirChamp(ecranFin, "texteMessage", texteMessage);

        AffichageJoueur affichage = canvasObjet.AddComponent<AffichageJoueur>();
        definirChamp(affichage, "imageBarreDeVie", imageBarre);
        definirChamp(affichage, "texteVie", texteVie);
        definirChamp(affichage, "texteMunitions", texteMunitions);
        definirChamp(affichage, "texteObjectif", texteObjectif);
        definirChamp(affichage, "panneauAffichage", panneauAffichage);

        BoiteDialogue boiteDialogue = canvasObjet.AddComponent<BoiteDialogue>();
        boiteDialogue.texteDialogue = texteDialogue;
        boiteDialogue.texteAide = texteAide;
        boiteDialogue.panneauDialogue = panneauDialogue;

        // État de départ : le menu est visible, le reste caché
        panneauParametres.SetActive(false);
        panneauAPropos.SetActive(false);
        panneauFin.SetActive(false);
        panneauDialogue.SetActive(false);

        GestionnaireJeu gestionnaireJeu = UnityEngine.Object.FindAnyObjectByType<GestionnaireJeu>();
        if (gestionnaireJeu != null)
        {
            definirChamp(gestionnaireJeu, "menuPrincipal", menu);
            definirChamp(gestionnaireJeu, "ecranFin", ecranFin);
            definirChamp(gestionnaireJeu, "gestionnaireMusique", UnityEngine.Object.FindAnyObjectByType<GestionnaireMusique>());
        }
        journal.AppendLine("Interface : menu, paramètres, à propos, fin, HUD, dialogues");
    }

    static GameObject panneau(GameObject parent, string nom, Color couleur, Vector2 ancreMin, Vector2 ancreMax)
    {
        GameObject objet = new GameObject(nom, typeof(RectTransform), typeof(Image));
        objet.transform.SetParent(parent.transform, false);
        RectTransform rectangle = objet.GetComponent<RectTransform>();
        rectangle.anchorMin = ancreMin;
        rectangle.anchorMax = ancreMax;
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;
        Image image = objet.GetComponent<Image>();
        image.color = couleur;
        image.raycastTarget = couleur.a > 0.5f;
        return objet;
    }

    static TMP_Text texte(GameObject parent, string nom, string contenu, float taille, TextAlignmentOptions alignement, Vector2 ancreMin, Vector2 ancreMax)
    {
        GameObject objet = new GameObject(nom, typeof(RectTransform), typeof(TextMeshProUGUI));
        objet.transform.SetParent(parent.transform, false);
        RectTransform rectangle = objet.GetComponent<RectTransform>();
        rectangle.anchorMin = ancreMin;
        rectangle.anchorMax = ancreMax;
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;
        TextMeshProUGUI composantTexte = objet.GetComponent<TextMeshProUGUI>();
        if (police != null) { composantTexte.font = police; }
        composantTexte.text = contenu;
        composantTexte.fontSize = taille;
        composantTexte.alignment = alignement;
        composantTexte.color = Color.white;
        composantTexte.raycastTarget = false;
        return composantTexte;
    }

    static Button bouton(GameObject parent, string nom, string libelle, float hauteurCentre)
    {
        GameObject objet = panneau(parent, nom, new Color(0.85f, 0.45f, 0.1f, 0.95f), new Vector2(0.38f, hauteurCentre - 0.035f), new Vector2(0.62f, hauteurCentre + 0.035f));
        objet.GetComponent<Image>().raycastTarget = true;
        Button composantBouton = objet.AddComponent<Button>();
        ColorBlock couleurs = composantBouton.colors;
        couleurs.highlightedColor = new Color(1f, 0.8f, 0.5f);
        couleurs.pressedColor = new Color(0.6f, 0.3f, 0.05f);
        composantBouton.colors = couleurs;
        TMP_Text etiquette = texte(objet, "Texte", libelle, 36, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
        etiquette.fontStyle = FontStyles.Bold;
        return composantBouton;
    }

    static Slider curseur(GameObject parent, string nom, string libelle, float hauteurCentre)
    {
        texte(parent, nom + "_Libelle", libelle, 30, TextAlignmentOptions.MidlineRight, new Vector2(0.15f, hauteurCentre - 0.03f), new Vector2(0.43f, hauteurCentre + 0.03f));
        DefaultControls.Resources ressources = ressourcesParDefaut();
        GameObject objet = DefaultControls.CreateSlider(ressources);
        objet.name = nom;
        objet.transform.SetParent(parent.transform, false);
        RectTransform rectangle = objet.GetComponent<RectTransform>();
        rectangle.anchorMin = new Vector2(0.46f, hauteurCentre - 0.015f);
        rectangle.anchorMax = new Vector2(0.8f, hauteurCentre + 0.015f);
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;
        Slider composant = objet.GetComponent<Slider>();
        composant.minValue = 0.0001f;
        composant.maxValue = 1f;
        composant.value = 0.8f;
        return composant;
    }

    static Toggle caseACocher(GameObject parent, string nom, string libelle, float hauteurCentre)
    {
        texte(parent, nom + "_Libelle", libelle, 30, TextAlignmentOptions.MidlineRight, new Vector2(0.1f, hauteurCentre - 0.03f), new Vector2(0.43f, hauteurCentre + 0.03f));
        GameObject objet = DefaultControls.CreateToggle(ressourcesParDefaut());
        objet.name = nom;
        objet.transform.SetParent(parent.transform, false);
        // On retire l'étiquette par défaut (ancien Text), le libellé TMP est à gauche
        Transform etiquette = objet.transform.Find("Label");
        if (etiquette != null) { UnityEngine.Object.DestroyImmediate(etiquette.gameObject); }
        RectTransform rectangle = objet.GetComponent<RectTransform>();
        rectangle.anchorMin = new Vector2(0.46f, hauteurCentre - 0.02f);
        rectangle.anchorMax = new Vector2(0.49f, hauteurCentre + 0.02f);
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;
        Transform fond = objet.transform.Find("Background");
        if (fond != null)
        {
            RectTransform rectangleFond = (RectTransform)fond;
            rectangleFond.anchorMin = Vector2.zero; rectangleFond.anchorMax = Vector2.one;
            rectangleFond.offsetMin = Vector2.zero; rectangleFond.offsetMax = Vector2.zero;
        }
        Toggle composant = objet.GetComponent<Toggle>();
        composant.isOn = false;
        return composant;
    }

    static DefaultControls.Resources ressourcesParDefaut()
    {
        DefaultControls.Resources ressources = new DefaultControls.Resources();
        ressources.standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        ressources.background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        ressources.knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        ressources.checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
        return ressources;
    }

    // ---------- 7. Missions : déclencheurs, clochers, générateurs, balises ----------
    static void preparerMissions(GameObject systemes, Dictionary<TypeEnnemi, GameObject> prefabs)
    {
        GestionnaireMissions gestionnaire = UnityEngine.Object.FindAnyObjectByType<GestionnaireMissions>();
        if (gestionnaire.missions == null || gestionnaire.missions.Length == 0) { gestionnaire.remplirMissionsParDefaut(); }

        string[] debutsMarqueurs = { "MissionMarker_M1_Tutoriel", "MissionMarker_M2_Fraude", "MissionMarker_M3_Depanneur", "MissionMarker_M4_Chantier", "MissionMarker_M5_Demenagement", "MissionMarker_M6_Dernier" };
        // Ennemis de chaque mission (index 0 = M1)
        TypeEnnemi[][] ennemisParMission =
        {
            new[] { TypeEnnemi.ConeTueur },
            new[] { TypeEnnemi.InspecteurSAAQ, TypeEnnemi.ConeTueur },
            new[] { TypeEnnemi.DeneigeurZombie, TypeEnnemi.ConeTueur },
            new[] { TypeEnnemi.ConeTueur, TypeEnnemi.ColBleu, TypeEnnemi.ConeTueur },
            new[] { TypeEnnemi.ColBleu, TypeEnnemi.DeneigeurZombie, TypeEnnemi.InspecteurSAAQ },
            new[] { TypeEnnemi.GrandCone }
        };
        string[] pouvoirs = { "", "Vie", "SuperSaut", "SuperVitesse", "Vie", "" };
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

            // Le tutoriel (M1) n'a pas d'ennemis : on enlève un éventuel ancien générateur
            if (numeroMission == 1)
            {
                Transform ancienGenerateur = objetMarqueur.transform.Find("Generateur_M1");
                if (ancienGenerateur != null) { UnityEngine.Object.DestroyImmediate(ancienGenerateur.gameObject); }
                if (gestionnaire.missions.Length > 0) { gestionnaire.missions[0].marqueur = marqueur; gestionnaire.missions[0].generateur = null; }
                continue;
            }
            // Générateur d'ennemis avec 4 points d'apparition autour du marqueur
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

            // Clocher des missions 2 à 5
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
        if (marqueur.transform.Find("Balise") != null) { return; }
        GameObject balise = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        balise.name = "Balise";
        UnityEngine.Object.DestroyImmediate(balise.GetComponent<Collider>());
        balise.transform.SetParent(marqueur.transform, false);
        balise.transform.localPosition = new Vector3(0f, 40f, 0f);
        balise.transform.localScale = new Vector3(0.6f, 40f, 0.6f);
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
