// Menu Saints/9 : joueur à deux modèles, limites invisibles, collisions, magasin de Ti-Guy, PNJ et bugs cachés.
// Relançable sans danger : chaque étape réutilise ce qui existe déjà.
using System.Collections.Generic;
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
        string[] fichiers = { null, "Baton_Hockey.fbx", "Pistolet.fbx", "Fusil_A_Pompe.fbx" };
        string[] noms = { null, "Arme_BatonHockey", "Arme_Pistolet", "Arme_FusilAPompe" };
        Vector3[] positions = { Vector3.zero, new Vector3(0f, 0.06f, 0.02f), new Vector3(0f, 0.08f, 0.03f), new Vector3(0f, 0.08f, 0.03f) };
        Vector3[] rotations = { Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(-90f, 0f, 90f), new Vector3(-90f, 0f, 90f) };
        GameObject[] modeles = new GameObject[4];
        for (int index = 1; index < 4; index++)
        {
            Transform existant = main.Find(noms[index]);
            GameObject arme = existant != null ? existant.gameObject : instancier(dossierArmes + fichiers[index], main, noms[index]);
            if (arme == null) { continue; }
            arme.transform.localPosition = positions[index];
            arme.transform.localEulerAngles = rotations[index];
            foreach (Collider collision in arme.GetComponentsInChildren<Collider>()) { Object.DestroyImmediate(collision); }
            arme.SetActive(false);
            modeles[index] = arme;
        }
        armes.modelesArmes = modeles;
        EditorUtility.SetDirty(armes);
        journal.AppendLine("Armes en main : bâton " + (modeles[1] != null) + ", pistolet " + (modeles[2] != null) + ", fusil " + (modeles[3] != null));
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
        if (magasin == null) { magasin = new GameObject("MagasinArmes"); }
        magasin.SetActive(true);
        magasin.transform.SetPositionAndRotation(surLeSol(pointMur + normale * 3.5f), faceAuJoueur);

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
                modeleComptoir.transform.localPosition = new Vector3(0f, 0.55f, -1.5f);
            }
            else
            {
                modeleComptoir.transform.localPosition = new Vector3(0f, 0f, -1.5f);
                modeleComptoir.transform.localRotation = Quaternion.identity;
                foreach (MeshFilter filtre in modeleComptoir.GetComponentsInChildren<MeshFilter>()) { recuperer<MeshCollider>(filtre.gameObject); }
            }
        }
        if (magasin.transform.Find("Enseigne") == null)
        {
            GameObject enseigne = instancier(dossierDecor + "Enseigne_SousSol_TiGuy.fbx", magasin.transform, "Enseigne");
            if (enseigne != null) { enseigne.transform.localPosition = new Vector3(0f, 3.2f, -3.2f); enseigne.transform.localRotation = Quaternion.identity; }
        }
        if (magasin.transform.Find("Lumiere") == null)
        {
            Light lumiere = new GameObject("Lumiere").AddComponent<Light>();
            lumiere.transform.SetParent(magasin.transform, false);
            lumiere.transform.localPosition = new Vector3(0f, 3f, -0.5f);
            lumiere.type = LightType.Point;
            lumiere.color = new Color(1f, 0.75f, 0.45f);
            lumiere.intensity = 20000f;
            lumiere.range = 9f;
        }
        ConstructeurArmes.preparerMagasinDansLeMonde(magasin);

        GameObject tiGuy = GameObject.Find("PNJ_TiGuy");
        if (tiGuy == null) { tiGuy = instancier(dossierPersonnages + "P_Ti_Guy.prefab", null, "PNJ_TiGuy"); }
        if (tiGuy != null)
        {
            Vector3 derriereLeComptoir = magasin.transform.position - normale * 2.6f;
            derriereLeComptoir.y = magasin.transform.position.y;
            tiGuy.transform.SetPositionAndRotation(derriereLeComptoir, faceAuJoueur);
            preparerPnj(tiGuy, "TI-GUY");
        }
        journal.AppendLine("Magasin de Ti-Guy placé en " + magasin.transform.position.ToString("F0"));
        return magasin;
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

        GameObject batiment = GameObject.Find("Avenue Savoie #038");
        if (batiment != null)
        {
            MeshCollider murDuBatiment = batiment.GetComponent<MeshCollider>();
            if (murDuBatiment != null) { murDuBatiment.enabled = false; }
            Bounds limites = batiment.GetComponent<Renderer>().bounds;
            Vector3 centreAuSol = new Vector3(limites.center.x, limites.min.y + 1.5f, limites.center.z);
            creerZoneBug(parent, "Bug_MurFantome", TypeBugDecor.TraverseUnMur, centreAuSol, new Vector3(limites.size.x * 0.6f, 3f, limites.size.z * 0.6f),
                centreAuSol + new Vector3(0f, 6f, -limites.extents.z - 10f), null);
            // le sol du bâtiment devient le NavMesh habituel ; seul le mur est fantôme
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

        GameObject frigo = GameObject.Find("Dep_Frigo_Bieres.001");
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
