using System.Collections.Generic;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SaintsMonde
{
    const string dossierPersonnages = "Assets/_Project/Prefabs/Personnages/";
    const string dossierArmes = "Assets/_Project/Models/Armes/";
    const string dossierDecor = "Assets/_Project/Models/Decor/";
    static readonly System.Text.StringBuilder journal = new System.Text.StringBuilder();

    [MenuItem("Saints/9 - Monde, joueur et PNJ")]
    public static void preparerLeMonde()
    {
        journal.Clear();
        brancherLesControleurs();
        retirerLesBlocsSansTexture();
        GameObject joueur = preparerJoueurDeuxModeles();
        rendreLesLimitesInvisibles();
        completerLesCollisions();
        GameObject magasin = placerMagasinDeTiGuy(joueur);
        placerLesPnj();
        placerLesBugsCaches(joueur);
        preparerLesCones();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("[Saints/9] Terminé :\n" + journal);
    }

    static T recuperer<T>(GameObject objet) where T : Component
    {
        T composant = objet.GetComponent<T>();
        if (composant == null) { composant = objet.AddComponent<T>(); }
        return composant;
    }

    static GameObject instancier(string chemin, Transform parent, string nom)
    {
        GameObject modele = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
        if (modele == null) { journal.AppendLine("  manquant : " + chemin); return null; }
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(modele);
        instance.name = nom;
        if (parent != null) { instance.transform.SetParent(parent, false); }
        return instance;
    }

    static Vector3 surLeSol(Vector3 position)
    {
        if (Physics.Raycast(position + Vector3.up * 2f, Vector3.down, out RaycastHit touche, 12f, ~0, QueryTriggerInteraction.Ignore))
        {
            return touche.point;
        }
        return position;
    }



    [MenuItem("Saints/9b - Retirer les blocs gris")]
    public static void retirerLesBlocsSansTexture()
    {
        GameObject carte = GameObject.Find("Map_Plateau_QuartierLatin");
        if (carte == null) { return; }
        int nombre = 0;
        foreach (MeshRenderer rendu in carte.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (rendu.sharedMaterial == null || !rendu.sharedMaterial.name.StartsWith("DefaultHDMaterial")) { continue; }
            if (rendu.name.StartsWith("COL_") || rendu.name.StartsWith("Balise")) { continue; }
            rendu.enabled = false;
            foreach (Collider collision in rendu.GetComponents<Collider>()) { collision.enabled = false; }
            GameObjectUtility.SetStaticEditorFlags(rendu.gameObject, 0);
            nombre++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        journal.AppendLine("Blocs gris retirés : " + nombre);
    }

    // Saints/2 recrée les controllers : on s'assure que chaque prefab et chaque instance de la scène pointe sur le bon
    static void brancherLesControleurs()
    {
        string dossierControleurs = "Assets/_Project/Animation/Controllers/";
        string[] prefabs = { "P_Boss_H", "P_Boss_F", "P_Zombie_Deneigeur", "P_Inspecteur_SAAQ", "P_Col_Bleu", "P_Ti_Guy", "P_Ginette" };
        string[] controleurs = { "AC_Joueur", "AC_Joueur", "AC_Zombie", "AC_Ennemi", "AC_ColBleu", "AC_PNJ", "AC_PNJ" };
        for (int index = 0; index < prefabs.Length; index++)
        {
            RuntimeAnimatorController controleur = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(dossierControleurs + controleurs[index] + ".controller");
            if (controleur == null) { controleur = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(dossierControleurs + "AC_Ennemi.controller"); }
            string chemin = dossierPersonnages + prefabs[index] + ".prefab";
            GameObject contenu = PrefabUtility.LoadPrefabContents(chemin);
            if (contenu == null) { continue; }
            Animator animateur = contenu.GetComponentInChildren<Animator>();
            if (animateur != null) { animateur.runtimeAnimatorController = controleur; animateur.applyRootMotion = false; }
            PrefabUtility.SaveAsPrefabAsset(contenu, chemin);
            PrefabUtility.UnloadPrefabContents(contenu);
        }
        RuntimeAnimatorController controleurJoueur = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(dossierControleurs + "AC_Joueur.controller");
        RuntimeAnimatorController controleurPnj = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(dossierControleurs + "AC_PNJ.controller");
        foreach (Animator animateur in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include))
        {
            if (animateur.name == "Modele_Homme" || animateur.name == "Modele_Femme" || animateur.name == "JoueurPrincipal") { animateur.runtimeAnimatorController = controleurJoueur; }
            else if (animateur.name.StartsWith("PNJ_")) { animateur.runtimeAnimatorController = controleurPnj; }
            EditorUtility.SetDirty(animateur);
        }
        journal.AppendLine("Controllers rebranchés sur les prefabs et la scène");
    }

    // ---------- Joueur : racine physique + modèle Homme / Femme ----------
    static GameObject preparerJoueurDeuxModeles()
    {
        GameObject joueur = GameObject.Find("JoueurPrincipal");
        if (joueur == null) { journal.AppendLine("JOUEUR INTROUVABLE"); return null; }

        if (joueur.transform.Find("Modele_Homme") == null)
        {
            GameObject racine = new GameObject("JoueurPrincipal_Nouveau");
            racine.transform.SetPositionAndRotation(joueur.transform.position, joueur.transform.rotation);
            foreach (MonoBehaviour script in joueur.GetComponents<MonoBehaviour>()) { if (script != null) { Object.DestroyImmediate(script); } }
            foreach (Collider collision in joueur.GetComponents<Collider>()) { Object.DestroyImmediate(collision); }
            foreach (AudioSource ancienneSource in joueur.GetComponents<AudioSource>()) { Object.DestroyImmediate(ancienneSource); }
            Rigidbody ancienCorps = joueur.GetComponent<Rigidbody>();
            if (ancienCorps != null) { Object.DestroyImmediate(ancienCorps); }

            Transform cibleCamera = joueur.transform.Find("Cible_Camera");
            if (cibleCamera != null) { cibleCamera.SetParent(racine.transform, true); }
            joueur.transform.SetParent(racine.transform, true);
            joueur.name = "Modele_Homme";
            joueur.tag = "Untagged";
            racine.name = "JoueurPrincipal";
            racine.tag = "Player";
            joueur = racine;
            journal.AppendLine("Joueur : nouvelle racine JoueurPrincipal + Modele_Homme");
        }

        Transform homme = joueur.transform.Find("Modele_Homme");
        Transform femme = joueur.transform.Find("Modele_Femme");
        if (femme == null)
        {
            GameObject instanceFemme = instancier(dossierPersonnages + "P_Boss_F.prefab", joueur.transform, "Modele_Femme");
            if (instanceFemme != null) { femme = instanceFemme.transform; }
        }
        foreach (Transform modele in new[] { homme, femme })
        {
            if (modele == null) { continue; }
            modele.localPosition = Vector3.zero;
            modele.localRotation = Quaternion.identity;
            Animator animateur = modele.GetComponent<Animator>();
            if (animateur != null) { animateur.applyRootMotion = false; animateur.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
        }
        if (femme != null) { femme.gameObject.SetActive(false); }

        Rigidbody corps = recuperer<Rigidbody>(joueur);
        corps.mass = 80f;
        corps.interpolation = RigidbodyInterpolation.Interpolate;
        corps.collisionDetectionMode = CollisionDetectionMode.Continuous;
        corps.freezeRotation = true;
        CapsuleCollider capsule = recuperer<CapsuleCollider>(joueur);
        capsule.height = 1.8f;
        capsule.radius = 0.3f;
        capsule.center = new Vector3(0f, 0.9f, 0f);

        Sante sante = recuperer<Sante>(joueur);
        SerializedObject santeSerialisee = new SerializedObject(sante);
        SerializedProperty vieMaximum = santeSerialisee.FindProperty("pointsDeVieMaximum");
        if (vieMaximum != null) { vieMaximum.floatValue = 150f; santeSerialisee.ApplyModifiedPropertiesWithoutUndo(); }
        recuperer<DeplacementJoueur>(joueur);
        CombatJoueur combat = recuperer<CombatJoueur>(joueur);
        SystemeArmes armes = recuperer<SystemeArmes>(joueur);
        recuperer<Portefeuille>(joueur);
        SelectionPersonnage selection = recuperer<SelectionPersonnage>(joueur);
        selection.modeleHomme = homme != null ? homme.gameObject : null;
        selection.modeleFemme = femme != null ? femme.gameObject : null;

        AudioSource source = recuperer<AudioSource>(joueur);
        source.playOnAwake = false;
        source.spatialBlend = 0.6f;
        combat.sonDuTir = source;
        combat.sonDeRecharge = source;
        combat.sonDuCoup = source;

        placerLesArmesDansLaMain(homme, armes);

        GameObject cameraJoueur = GameObject.Find("CM_Joueur_3ePersonne");
        Transform cible = joueur.transform.Find("Cible_Camera");
        if (cameraJoueur != null && cible != null)
        {
            CinemachineCamera cameraCinemachine = cameraJoueur.GetComponent<CinemachineCamera>();
            cameraCinemachine.Follow = cible;
            cameraCinemachine.LookAt = cible;
        }
        EditorUtility.SetDirty(joueur);
        journal.AppendLine("Joueur : composants sur la racine, femme " + (femme != null ? "OK" : "manquante"));
        return joueur;
    }

    static void placerLesArmesDansLaMain(Transform modele, SystemeArmes armes)
    {
        if (modele == null) { return; }
        Animator animateur = modele.GetComponent<Animator>();
        if (animateur == null || !animateur.isHuman) { return; }
        Transform main = animateur.GetBoneTransform(HumanBodyBones.RightHand);
        if (main == null) { return; }
        Transform ancienPistolet = main.Find("Pistolet");
        if (ancienPistolet != null && armes.modelesArmes != null && System.Array.IndexOf(armes.modelesArmes, ancienPistolet.gameObject) < 0)
        {
            Object.DestroyImmediate(ancienPistolet.gameObject);
        }
        ConstructeurArmes.preparerModelesArmes(main, armes);
        int nombrePlaces = 0;
        foreach (GameObject modeleArme in armes.modelesArmes) { if (modeleArme != null) { nombrePlaces++; } }
        journal.AppendLine("Armes en main : " + nombrePlaces + " modèles sur 8");
    }

    // ---------- Limites de la carte : murs invisibles mais solides ----------
    static void rendreLesLimitesInvisibles()
    {
        int nombre = 0;
        foreach (Transform objet in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (!objet.name.StartsWith("COL_Limite")) { continue; }
            MeshRenderer rendu = objet.GetComponent<MeshRenderer>();
            if (rendu == null) { continue; }
            Bounds limites = rendu.bounds;
            rendu.enabled = false;
            foreach (MeshCollider ancien in objet.GetComponents<MeshCollider>()) { Object.DestroyImmediate(ancien); }
            BoxCollider boite = recuperer<BoxCollider>(objet.gameObject);
            boite.center = objet.InverseTransformPoint(limites.center);
            Vector3 tailleLocale = objet.InverseTransformVector(limites.size);
            tailleLocale = new Vector3(Mathf.Abs(tailleLocale.x), Mathf.Abs(tailleLocale.y), Mathf.Abs(tailleLocale.z));
            boite.size = new Vector3(Mathf.Max(tailleLocale.x, 4f), Mathf.Max(tailleLocale.y, 4f), Mathf.Max(tailleLocale.z, 4f));
            GameObjectUtility.SetStaticEditorFlags(objet.gameObject, StaticEditorFlags.NavigationStatic);
            nombre++;
        }
        Transform domeArene = GameObject.Find("COL_Arene_Dome_Glace.001") != null ? GameObject.Find("COL_Arene_Dome_Glace.001").transform : null;
        journal.AppendLine("Limites invisibles : " + nombre + " murs (BoxCollider)" + (domeArene != null ? ", dôme de l'aréna conservé" : ""));
    }

    // ---------- Collisions du décor ----------
    static void completerLesCollisions()
    {
        string[] decorsSolides = { "Details_Toits" };
        foreach (string nom in decorsSolides)
        {
            GameObject objet = GameObject.Find(nom);
            if (objet != null && objet.GetComponent<Collider>() == null) { objet.AddComponent<MeshCollider>(); journal.AppendLine("Collision ajoutée : " + nom); }
        }
    }

    // ---------- Magasin d'armes : le sous-sol à Ti-Guy ----------
    static GameObject placerMagasinDeTiGuy(GameObject joueur)
    {
        if (joueur == null) { return null; }
        GameObject magasin = GameObject.Find("MagasinArmes");
        GameObject ancienTiGuy = GameObject.Find("PNJ_TiGuy");
        if (magasin != null) { magasin.SetActive(false); }
        if (ancienTiGuy != null) { ancienTiGuy.SetActive(false); }
        Vector3 depart = joueur.transform.position + Vector3.up;
        Vector3 pointMur = depart + Vector3.back * 20f;
        Vector3 normale = Vector3.forward;
        if (Physics.Raycast(depart, Vector3.back, out RaycastHit touche, 60f, ~0, QueryTriggerInteraction.Ignore))
        {
            pointMur = touche.point;
            normale = new Vector3(touche.normal.x, 0f, touche.normal.z).normalized;
        }
        Quaternion faceAuJoueur = Quaternion.LookRotation(normale);
        if (ancienTiGuy != null) { ancienTiGuy.SetActive(true); }
        bool dejaPlace = magasin != null && magasin.transform.Find("Devanture") != null;
        if (magasin == null) { magasin = new GameObject("MagasinArmes"); }
        magasin.SetActive(true);
        if (dejaPlace)
        {
            faceAuJoueur = magasin.transform.rotation;
            normale = magasin.transform.forward;
        }
        else
        {
            magasin.transform.SetPositionAndRotation(surLeSol(pointMur + normale * 0.4f), faceAuJoueur);
        }

        float facade = placerDevanture(magasin.transform);
        float hauteurPlancher = 0.5f;
        Transform comptoir = magasin.transform.Find("Comptoir");
        if (comptoir == null)
        {
            GameObject modeleComptoir = instancier(dossierDecor + "Comptoir_Armurerie.fbx", magasin.transform, "Comptoir");
            if (modeleComptoir == null)
            {
                modeleComptoir = GameObject.CreatePrimitive(PrimitiveType.Cube);
                modeleComptoir.name = "Comptoir";
                modeleComptoir.transform.SetParent(magasin.transform, false);
                modeleComptoir.transform.localScale = new Vector3(3f, 1.1f, 0.8f);
            }
            else
            {
                foreach (MeshFilter filtre in modeleComptoir.GetComponentsInChildren<MeshFilter>()) { recuperer<MeshCollider>(filtre.gameObject); }
            }
            comptoir = modeleComptoir.transform;
        }
        comptoir.localPosition = new Vector3(0f, hauteurPlancher, facade - 2.9f);
        comptoir.localRotation = Quaternion.identity;

        Transform enseigne = magasin.transform.Find("Enseigne");
        if (enseigne == null)
        {
            GameObject modeleEnseigne = instancier(dossierDecor + "Enseigne_SousSol_TiGuy.fbx", magasin.transform, "Enseigne");
            if (modeleEnseigne != null) { enseigne = modeleEnseigne.transform; }
        }
        if (enseigne != null) { enseigne.localPosition = new Vector3(0f, 3.9f, facade + 0.15f); enseigne.localRotation = Quaternion.identity; }

        Light lumiere = null;
        Transform objetLumiere = magasin.transform.Find("Lumiere");
        if (objetLumiere != null) { lumiere = objetLumiere.GetComponent<Light>(); }
        if (lumiere == null)
        {
            lumiere = new GameObject("Lumiere").AddComponent<Light>();
            lumiere.transform.SetParent(magasin.transform, false);
            lumiere.type = LightType.Point;
            lumiere.color = new Color(1f, 0.75f, 0.45f);
            lumiere.intensity = 20000f;
            lumiere.range = 9f;
        }
        lumiere.transform.localPosition = new Vector3(0f, 2.8f, facade - 2.5f);

        ConstructeurArmes.preparerMagasinDansLeMonde(magasin);
        foreach (BoxCollider zone in magasin.GetComponents<BoxCollider>())
        {
            if (zone.isTrigger) { zone.center = new Vector3(0f, 1.8f, facade - 2.2f); zone.size = new Vector3(5.4f, 3f, 4f); }
        }

        GameObject tiGuy = GameObject.Find("PNJ_TiGuy");
        if (tiGuy == null) { tiGuy = instancier(dossierPersonnages + "P_Ti_Guy.prefab", null, "PNJ_TiGuy"); }
        if (tiGuy != null)
        {
            Vector3 derriereLeComptoir = magasin.transform.TransformPoint(new Vector3(0f, hauteurPlancher, facade - 3.7f));
            tiGuy.transform.SetPositionAndRotation(derriereLeComptoir, faceAuJoueur);
            preparerPnj(tiGuy, "TI-GUY");
        }
        placerGenerateurSousSol(magasin.transform, facade, hauteurPlancher);
        deplacerDepartDevantLeMagasin(joueur, magasin.transform, facade);
        placerGenerateurDeRue();
        journal.AppendLine("Distance mur-joueur : " + Vector3.Distance(pointMur, depart).ToString("F1") + " m, façade à " + facade.ToString("F1") + " m du mur");
        journal.AppendLine("Magasin de Ti-Guy placé en " + magasin.transform.position.ToString("F0"));
        return magasin;
    }

    // La pièce du sous-sol s'adosse au mur : l'arrière ouvert contre le mur, la façade vers la rue. Retourne la distance de la façade.
    static float placerDevanture(Transform racine)
    {
        Transform devanture = racine.Find("Devanture");
        if (devanture == null)
        {
            GameObject modele = instancier(dossierDecor + "Devanture_SousSol_TiGuy.fbx", racine, "Devanture");
            if (modele == null) { return 3.5f; }
            devanture = modele.transform;
            foreach (MeshFilter filtre in devanture.GetComponentsInChildren<MeshFilter>())
            {
                if (!filtre.name.Contains("Decor")) { recuperer<MeshCollider>(filtre.gameObject); }
            }
        }
        devanture.localPosition = Vector3.zero;
        devanture.localRotation = Quaternion.identity;
        Renderer toit = trouverRendu(devanture, "Devanture_Toit");
        if (toit != null) { recuperer<NavMeshModifier>(toit.gameObject).ignoreFromBuild = true; }
        Renderer sol = trouverRendu(devanture, "Devanture_Sol");
        Renderer decor = trouverRendu(devanture, "Devanture_Decor");
        if (sol == null) { return 3.5f; }
        if (decor != null && profondeurLocale(racine, decor, true) < profondeurLocale(racine, sol, true))
        {
            devanture.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }
        Renderer murs = trouverRendu(devanture, "Devanture_Murs");
        if (murs == null) { murs = sol; }
        float arriere = profondeurLocale(racine, murs, false);
        float avant = -profondeurLocale(racine, murs, false, true);
        devanture.localPosition = new Vector3(0f, 0f, 0.05f - arriere);
        return avant - arriere + 0.05f;
    }

    // Profondeur (axe z de la racine) d'un maillage : son centre, son point le plus proche du mur, ou le plus loin
    static float profondeurLocale(Transform racine, Renderer rendu, bool centre, bool plusLoin = false)
    {
        MeshFilter filtre = rendu.GetComponent<MeshFilter>();
        Bounds limites = filtre != null && filtre.sharedMesh != null ? filtre.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.zero);
        if (centre) { return racine.InverseTransformPoint(rendu.transform.TransformPoint(limites.center)).z; }
        float resultat = float.MaxValue;
        for (int coin = 0; coin < 8; coin++)
        {
            Vector3 point = new Vector3((coin & 1) == 0 ? limites.min.x : limites.max.x, (coin & 2) == 0 ? limites.min.y : limites.max.y, (coin & 4) == 0 ? limites.min.z : limites.max.z);
            float profondeur = racine.InverseTransformPoint(rendu.transform.TransformPoint(point)).z;
            if (plusLoin) { profondeur = -profondeur; }
            resultat = Mathf.Min(resultat, profondeur);
        }
        return resultat;
    }

    // L'ancien départ était dans un immeuble creux : le joueur et la mission 1 commencent dans la rue, face au magasin
    static void deplacerDepartDevantLeMagasin(GameObject joueur, Transform magasin, float facade)
    {
        Vector3 departDansLaRue = surLeSol(magasin.TransformPoint(new Vector3(2f, 0f, facade + 9f)));
        joueur.transform.SetPositionAndRotation(departDansLaRue + Vector3.up * 0.05f, Quaternion.LookRotation(-magasin.forward));
        GameObject marqueur = GameObject.Find("MissionMarker_M1_Tutoriel.001");
        if (marqueur == null) { marqueur = GameObject.Find("MissionMarker_M1_Tutoriel"); }
        if (marqueur != null) { marqueur.transform.position = surLeSol(magasin.TransformPoint(new Vector3(-6f, 0f, facade + 9f))); }
        journal.AppendLine("Départ du joueur : " + departDansLaRue.ToString("F1") + ", marqueur M1 " + (marqueur != null ? "déplacé" : "introuvable"));

        GameObject marqueurFraude = GameObject.Find("MissionMarker_M2_Fraude_SAAQ.001");
        if (marqueurFraude == null || !estDansUnImmeuble(marqueurFraude.transform.position)) { return; }
        float[] decalages = { -35f, 35f, -60f, 60f, -90f, 90f };
        foreach (float decalage in decalages)
        {
            Vector3 candidat = surLeSol(magasin.TransformPoint(new Vector3(decalage, 0f, facade + 9f)));
            if (estDansUnImmeuble(candidat) || Mathf.Abs(candidat.y - magasin.position.y) > 2f) { continue; }
            marqueurFraude.transform.position = candidat;
            journal.AppendLine("Marqueur M2 sorti de l'immeuble : " + candidat.ToString("F0"));
            return;
        }
        journal.AppendLine("Marqueur M2 : aucune place libre trouvée");
    }

    static bool estDansUnImmeuble(Vector3 position)
    {
        RaycastHit[] touches = Physics.RaycastAll(position + Vector3.up * 80f, Vector3.down, 79f, ~0, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit touche in touches)
        {
            if (touche.point.y > position.y + 3f && touche.collider.name.StartsWith("Batiments")) { return true; }
        }
        return false;
    }

    static Renderer trouverRendu(Transform parent, string nom)
    {
        foreach (Renderer rendu in parent.GetComponentsInChildren<Renderer>(true))
        {
            if (rendu.name.StartsWith(nom)) { return rendu; }
        }
        return null;
    }

    // Les cônes qui squattent le sous-sol de Ti-Guy (mission 1) : 10 au total, 4 à la fois
    static void placerGenerateurSousSol(Transform magasin, float facade, float hauteurPlancher)
    {
        GameObject ancien = GameObject.Find("Generateur_SousSol_TiGuy");
        if (ancien != null) { Object.DestroyImmediate(ancien); }
        GameObject objet = new GameObject("Generateur_SousSol_TiGuy");
        objet.transform.SetParent(magasin, false);
        objet.transform.localPosition = new Vector3(0f, hauteurPlancher, facade - 2.5f);
        GenerateurEnnemis generateur = objet.AddComponent<GenerateurEnnemis>();
        GameObject prefabCone = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Ennemis/P_Cone_Tueur.prefab");
        generateur.prefabsEnnemis = new GameObject[] { prefabCone };
        Vector3[] positions = { new Vector3(-1.9f, hauteurPlancher, facade - 1.4f), new Vector3(1.9f, hauteurPlancher, facade - 1.4f),
                                new Vector3(-2f, hauteurPlancher, facade - 4.2f), new Vector3(2f, hauteurPlancher, facade - 4.2f) };
        Transform[] points = new Transform[positions.Length];
        for (int index = 0; index < positions.Length; index++)
        {
            GameObject point = new GameObject("Point_" + index);
            point.transform.SetParent(magasin, false);
            point.transform.localPosition = positions[index];
            point.transform.SetParent(objet.transform, true);
            points[index] = point.transform;
        }
        generateur.pointsApparition = points;
        generateur.nombreMaximum = 4;
        generateur.nombreTotalAFaireApparaitre = 10;
        generateur.actifAuDemarrage = false;
        journal.AppendLine("Générateur du sous-sol : " + (prefabCone != null ? "cône OK" : "cône manquant"));
    }

    // Quelques cônes et déneigeurs qui patrouillent les rues hors des missions
    static void placerGenerateurDeRue()
    {
        GameObject ancien = GameObject.Find("Generateur_Rue");
        if (ancien != null) { Object.DestroyImmediate(ancien); }
        GameObject objet = new GameObject("Generateur_Rue");
        GenerateurEnnemis generateur = objet.AddComponent<GenerateurEnnemis>();
        List<GameObject> prefabs = new List<GameObject>();
        foreach (string chemin in new string[] { "Assets/_Project/Prefabs/Ennemis/P_Cone_Tueur.prefab", "Assets/_Project/Prefabs/Personnages/P_Zombie_Deneigeur.prefab" })
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (prefab != null) { prefabs.Add(prefab); }
        }
        generateur.prefabsEnnemis = prefabs.ToArray();
        generateur.pointsApparition = new Transform[0];
        generateur.modePatrouilleDeRue = true;
        generateur.actifAuDemarrage = true;
        journal.AppendLine("Générateur de rue : " + prefabs.Count + " types d'ennemis");
    }

    // ---------- PNJ ----------
    static void placerLesPnj()
    {
        placerPnjPresDuMarqueur("PNJ_Ginette", "P_Ginette.prefab", "MissionMarker_M4_Chantier_MTQ", "GINETTE");
        placerPnjPresDuMarqueur("PNJ_Ginette_Demenagement", "P_Ginette.prefab", "MissionMarker_M5_Demenagement", "GINETTE");
    }

    static void placerPnjPresDuMarqueur(string nom, string prefab, string debutMarqueur, string nomPersonnage)
    {
        Transform marqueur = trouverParDebutDeNom(debutMarqueur);
        if (marqueur == null) { journal.AppendLine("Marqueur manquant pour " + nom); return; }
        GameObject pnj = GameObject.Find(nom);
        if (pnj == null) { pnj = instancier(dossierPersonnages + prefab, null, nom); }
        if (pnj == null) { return; }
        Vector3 position = surLeSol(marqueur.position + new Vector3(3f, 0f, 3f));
        pnj.transform.SetPositionAndRotation(position, Quaternion.LookRotation(new Vector3(marqueur.position.x - position.x, 0f, marqueur.position.z - position.z)));
        preparerPnj(pnj, nomPersonnage);
    }

    static void preparerPnj(GameObject pnj, string nomPersonnage)
    {
        pnj.tag = "Untagged";
        Animator animateur = pnj.GetComponent<Animator>();
        if (animateur != null) { animateur.applyRootMotion = false; }
        CapsuleCollider capsule = recuperer<CapsuleCollider>(pnj);
        capsule.height = 1.8f;
        capsule.radius = 0.3f;
        capsule.center = new Vector3(0f, 0.9f, 0f);
        PersonnageMission pnjMission = recuperer<PersonnageMission>(pnj);
        pnjMission.nomPersonnage = nomPersonnage;
        PersonnageParlant parlant = recuperer<PersonnageParlant>(pnj);
        parlant.nomPersonnage = nomPersonnage;
        EditorUtility.SetDirty(pnj);
        journal.AppendLine("PNJ : " + pnj.name + " (" + nomPersonnage + ")");
    }

    static Transform trouverParDebutDeNom(string debut)
    {
        Transform meilleur = null;
        foreach (Transform objet in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (objet.name.StartsWith(debut) && (meilleur == null || objet.name.Length < meilleur.name.Length)) { meilleur = objet; }
        }
        return meilleur;
    }

    // ---------- Bugs volontaires cachés dans le décor ----------
    static void placerLesBugsCaches(GameObject joueur)
    {
        GameObject parent = GameObject.Find("Bugs_Caches");
        if (parent != null) { Object.DestroyImmediate(parent); }
        parent = new GameObject("Bugs_Caches");

        GameObject batiment = premierTrouve("Dep_Murs.001", "Dep_Murs");
        if (batiment != null)
        {
            MeshCollider murDuBatiment = batiment.GetComponent<MeshCollider>();
            if (murDuBatiment != null) { murDuBatiment.enabled = false; }
            Bounds limites = batiment.GetComponent<Renderer>().bounds;
            Vector3 centreAuSol = new Vector3(limites.center.x, limites.min.y + 1.5f, limites.center.z);
            creerZoneBug(parent, "Bug_MurFantome", TypeBugDecor.TraverseUnMur, centreAuSol, new Vector3(limites.size.x * 0.6f, 3f, limites.size.z * 0.6f),
                centreAuSol + new Vector3(0f, 6f, -limites.extents.z - 10f), null);
        }

        if (joueur != null)
        {
            Vector3 positionTrou = surLeSol(joueur.transform.position + new Vector3(-12f, 0f, 8f));
            GameObject plaque = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plaque.name = "Plaque_Egout_Louche";
            plaque.transform.SetParent(parent.transform, false);
            plaque.transform.position = positionTrou + Vector3.up * 0.02f;
            plaque.transform.localScale = new Vector3(1.4f, 0.02f, 1.4f);
            Object.DestroyImmediate(plaque.GetComponent<Collider>());
            plaque.GetComponent<MeshRenderer>().sharedMaterial = materiau("M_PlaqueEgout", new Color(0.12f, 0.12f, 0.13f));
            BoxCollider zoneTrou = plaque.AddComponent<BoxCollider>();
            zoneTrou.isTrigger = true;
            zoneTrou.size = new Vector3(0.8f, 60f, 0.8f);
            plaque.AddComponent<TrouDansLaCarte>();
            GameObject retour = new GameObject("Retour_Trou");
            retour.transform.SetParent(parent.transform, false);
            retour.transform.position = positionTrou + new Vector3(2.5f, 0.5f, 0f);
            creerZoneBug(parent, "Bug_SousLaCarte", TypeBugDecor.TombeSousLaCarte, positionTrou + Vector3.down * 18f, new Vector3(8f, 20f, 8f),
                positionTrou + new Vector3(0f, -8f, -6f), retour.transform);
        }

        GameObject divan = GameObject.Find("Divan_Ginette_Trottoir");
        if (divan != null)
        {
            GameObjectUtility.SetStaticEditorFlags(divan, 0);
            MeshCollider collisionDivan = divan.GetComponent<MeshCollider>();
            if (collisionDivan != null) { collisionDivan.enabled = false; }
            recuperer<ObjetQuiFlotte>(divan);
            Vector3 centre = divan.GetComponent<Renderer>().bounds.center;
            creerZoneBug(parent, "Bug_DivanVolant", TypeBugDecor.ObjetQuiFlotte, centre, new Vector3(6f, 4f, 6f), centre + new Vector3(5f, 2f, -5f), null);
        }

        GameObject frigo = premierTrouve("Chantier_Pelle_Mecanique.001", "Chantier_Pelle_Mecanique", "Dep_Frigo_Bieres.001");
        if (frigo != null)
        {
            GameObjectUtility.SetStaticEditorFlags(frigo, 0);
            TextureQuiClignote clignote = recuperer<TextureQuiClignote>(frigo);
            clignote.materiauManquant = materiauTextureManquante();
            Vector3 centre = frigo.GetComponent<Renderer>().bounds.center;
            creerZoneBug(parent, "Bug_FrigoClignotant", TypeBugDecor.TextureQuiClignote, centre, new Vector3(7f, 4f, 7f), centre + new Vector3(-4f, 1.5f, -4f), null);
        }
        journal.AppendLine("Bugs cachés : " + parent.transform.childCount + " objets");
    }

    static GameObject premierTrouve(params string[] noms)
    {
        foreach (string nom in noms)
        {
            GameObject trouve = GameObject.Find(nom);
            if (trouve != null && trouve.GetComponent<Renderer>() != null) { return trouve; }
        }
        return null;
    }

    static void creerZoneBug(GameObject parent, string nom, TypeBugDecor type, Vector3 centre, Vector3 taille, Vector3 positionCamera, Transform pointDeRetour)
    {
        GameObject zone = new GameObject(nom);
        zone.transform.SetParent(parent.transform, false);
        zone.transform.position = centre;
        BoxCollider boite = zone.AddComponent<BoxCollider>();
        boite.isTrigger = true;
        boite.size = taille;
        ZoneBugDecor bug = zone.AddComponent<ZoneBugDecor>();
        bug.typeDeBug = type;
        bug.remettreLeJoueurEnPlace = pointDeRetour != null;
        bug.pointDeRetour = pointDeRetour;

        GameObject objetCamera = new GameObject("CameraBug");
        objetCamera.transform.SetParent(zone.transform, false);
        objetCamera.transform.position = positionCamera;
        objetCamera.transform.LookAt(centre);
        CinemachineCamera cameraBug = objetCamera.AddComponent<CinemachineCamera>();
        cameraBug.Priority.Value = 0;
        cameraBug.Lens.FieldOfView = 45f;
        objetCamera.SetActive(false);
    }

    static Material materiau(string nom, Color couleur)
    {
        string chemin = "Assets/_Project/Materials/Gameplay/" + nom + ".mat";
        Material resultat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (resultat == null)
        {
            System.IO.Directory.CreateDirectory("Assets/_Project/Materials/Gameplay");
            resultat = new Material(Shader.Find("HDRP/Lit"));
            AssetDatabase.CreateAsset(resultat, chemin);
        }
        resultat.SetColor("_BaseColor", couleur);
        return resultat;
    }

    static Material materiauTextureManquante()
    {
        string cheminTexture = "Assets/_Project/Materials/Gameplay/T_TextureManquante.png";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTexture) == null)
        {
            Texture2D damier = new Texture2D(64, 64);
            for (int ligne = 0; ligne < 64; ligne++)
            {
                for (int colonne = 0; colonne < 64; colonne++)
                {
                    bool caseRose = ((ligne / 8) + (colonne / 8)) % 2 == 0;
                    damier.SetPixel(colonne, ligne, caseRose ? new Color(1f, 0f, 1f) : Color.black);
                }
            }
            System.IO.Directory.CreateDirectory("Assets/_Project/Materials/Gameplay");
            System.IO.File.WriteAllBytes(cheminTexture, damier.EncodeToPNG());
            AssetDatabase.ImportAsset(cheminTexture);
            TextureImporter importeur = (TextureImporter)AssetImporter.GetAtPath(cheminTexture);
            importeur.filterMode = FilterMode.Point;
            importeur.SaveAndReimport();
        }
        string cheminMateriau = "Assets/_Project/Materials/Gameplay/M_TextureManquante.mat";
        Material resultat = AssetDatabase.LoadAssetAtPath<Material>(cheminMateriau);
        if (resultat == null)
        {
            resultat = new Material(Shader.Find("HDRP/Unlit"));
            AssetDatabase.CreateAsset(resultat, cheminMateriau);
        }
        resultat.SetTexture("_UnlitColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTexture));
        resultat.SetColor("_UnlitColor", Color.white);
        resultat.SetTextureScale("_UnlitColorMap", new Vector2(4f, 4f));
        EditorUtility.SetDirty(resultat);
        return resultat;
    }

    // ---------- Cônes : animation procédurale ----------
    static void preparerLesCones()
    {
        foreach (string chemin in new[] { "Assets/_Project/Prefabs/Ennemis/P_Cone_Tueur.prefab", "Assets/_Project/Prefabs/Ennemis/P_Grand_Cone.prefab" })
        {
            GameObject contenu = PrefabUtility.LoadPrefabContents(chemin);
            if (contenu == null) { continue; }
            recuperer<AnimationCone>(contenu);
            PrefabUtility.SaveAsPrefabAsset(contenu, chemin);
            PrefabUtility.UnloadPrefabContents(contenu);
        }
        journal.AppendLine("Cônes : AnimationCone ajoutée");
    }
}
