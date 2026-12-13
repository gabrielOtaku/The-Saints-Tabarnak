using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Construit l'interface du magasin d'armes et de la roue des armes (appelé par SaintsInterface),
public static class ConstructeurArmes
{
    private const int nombreDeTypes = 9;
    private const string dossierModeles = "Assets/_Project/Models/Armes/";
    private const string dossierPrefabs = "Assets/_Project/Prefabs/Armes";
    private const string dossierMateriaux = "Assets/_Project/Materials/Armes";

    private static string[] nomsDesArmes = { "MainsNues", "BatteSaumon", "BatonHockey", "PelleANeige", "Pistolet", "FusilAPompe", "Mitraillette", "LanceCones", "CanonASlush" };
    private static string[] titresDesArmes = { "MAINS NUES", "BATTE-SAUMON SAUVAGE", "BÂTON DE HOCKEY", "PELLE À NEIGE", "PISTOLET", "FUSIL À POMPE", "MITRAILLETTE", "LANCE-CÔNES", "CANON À SLUSH" };
    private static string[] fichiersModeles = { null, "Batte_Saumon.fbx", "Baton_Hockey.fbx", "Pelle_Deneigeur.fbx", "Pistolet.fbx", "Fusil_A_Pompe.fbx", "Mitraillette.fbx", "Lance_Cones.fbx", "Canon_Slush.fbx" };

    public static void construire(Transform canvas)
    {
        if (canvas == null)
        {
            Debug.LogError("ConstructeurArmes : canvas manquant.");
            return;
        }

        supprimerAncienEnfant(canvas, "PanneauMagasin");
        supprimerAncienEnfant(canvas, "PanneauRoue");
        supprimerAncienEnfant(canvas, "SystemeRoueDesArmes");

        construirePanneauMagasin(canvas);
        construireRoue(canvas);
        Debug.Log("ConstructeurArmes : magasin et roue des armes construits.");
    }

    // Ajoute le collider trigger et le script sur l'objet du monde, puis relie le panneau UI trouvé par nom
    public static void preparerMagasinDansLeMonde(GameObject objet)
    {
        if (objet == null)
        {
            Debug.LogError("ConstructeurArmes : objet du magasin manquant.");
            return;
        }

        bool aDejaUnTrigger = false;
        foreach (Collider collisionneur in objet.GetComponents<Collider>())
        {
            if (collisionneur.isTrigger)
            {
                aDejaUnTrigger = true;
            }
        }
        if (!aDejaUnTrigger)
        {
            BoxCollider zone = objet.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.size = new Vector3(6f, 3f, 6f);
            zone.center = new Vector3(0f, 1.5f, 0f);
        }

        MagasinArmes magasin = objet.GetComponent<MagasinArmes>();
        if (magasin == null)
        {
            magasin = objet.AddComponent<MagasinArmes>();
        }

        Transform panneau = trouverDansLaScene("PanneauMagasin");
        if (panneau == null)
        {
            Debug.LogWarning("ConstructeurArmes : PanneauMagasin introuvable, lance d'abord « Saints/8 - Construire l'interface ».");
            return;
        }

        SerializedObject magasinSerialise = new SerializedObject(magasin);
        magasinSerialise.FindProperty("panneauMagasin").objectReferenceValue = panneau.gameObject;
        assignerTexte(magasinSerialise, "texteArgent", panneau, "TexteArgent");
        assignerTexte(magasinSerialise, "texteDescription", panneau, "TexteDescription");
        assignerBouton(magasinSerialise, "boutonMunitions", panneau, "BoutonMunitions");
        assignerBouton(magasinSerialise, "boutonFermer", panneau, "BoutonFermer");

        SerializedProperty textesArmes = magasinSerialise.FindProperty("textesArmes");
        SerializedProperty boutonsAcheter = magasinSerialise.FindProperty("boutonsAcheter");
        textesArmes.arraySize = nombreDeTypes;
        boutonsAcheter.arraySize = nombreDeTypes;
        for (int index = 2; index < nombreDeTypes; index++)
        {
            Transform texte = trouverEnfantParNom(panneau, "TexteArme_" + nomsDesArmes[index]);
            Transform bouton = trouverEnfantParNom(panneau, "BoutonAcheter_" + nomsDesArmes[index]);
            if (texte != null)
            {
                textesArmes.GetArrayElementAtIndex(index).objectReferenceValue = texte.GetComponent<TMP_Text>();
            }
            if (bouton != null)
            {
                boutonsAcheter.GetArrayElementAtIndex(index).objectReferenceValue = bouton.GetComponent<Button>();
            }
        }
        magasinSerialise.ApplyModifiedProperties();

        EditorUtility.SetDirty(magasin);
        EditorSceneManager.MarkSceneDirty(objet.scene);
        Debug.Log("ConstructeurArmes : « " + objet.name + " » est prêt (trigger + MagasinArmes + panneau relié).");
    }

    private static void construirePanneauMagasin(Transform canvas)
    {
        GameObject racine = OutilsInterface.panneau(canvas, "PanneauMagasin", new Color(0f, 0f, 0f, 0.65f), Vector2.zero, Vector2.one);

        OutilsInterface.panneauIncline(racine.transform, "FondViolet", OutilsInterface.violet, new Vector2(0.1f, 0.06f), new Vector2(0.9f, 0.94f), -6f);
        OutilsInterface.panneauIncline(racine.transform, "BandeauTitre", OutilsInterface.orange, new Vector2(0.12f, 0.79f), new Vector2(0.64f, 0.91f), -6f);

        TMP_Text titre = OutilsInterface.texte(racine.transform, "TexteTitre", "SOUS-SOL À TI-GUY", 56f, TextAlignmentOptions.Left, new Vector2(0.14f, 0.79f), new Vector2(0.64f, 0.91f));
        titre.font = OutilsInterface.policeTitre();
        titre.fontStyle = FontStyles.Bold | FontStyles.Italic;
        titre.color = OutilsInterface.noir;

        TMP_Text sousTitre = OutilsInterface.texte(racine.transform, "TexteSousTitre", "CKTB 666 FM  ·  ARMURERIE  ·  « LA SEULE RADIO QUI JOUE ENCORE »", 26f, TextAlignmentOptions.Left, new Vector2(0.14f, 0.73f), new Vector2(0.86f, 0.79f));
        sousTitre.color = OutilsInterface.bleuGlace;

        TMP_Text argent = OutilsInterface.texte(racine.transform, "TexteArgent", "50 $", 52f, TextAlignmentOptions.Right, new Vector2(0.64f, 0.79f), new Vector2(0.86f, 0.91f));
        argent.font = OutilsInterface.policeTitre();
        argent.fontStyle = FontStyles.Bold | FontStyles.Italic;
        argent.color = OutilsInterface.orange;

        for (int index = 2; index < nombreDeTypes; index++)
        {
            int position = index - 2;
            int colonne = position % 2;
            int rangee = position / 2;
            float gauche = 0.14f + colonne * 0.37f;
            float haut = 0.72f - rangee * 0.115f;
            string nomArme = nomsDesArmes[index];

            GameObject ligne = OutilsInterface.panneau(racine.transform, "Ligne_" + nomArme, new Color(0.04f, 0.04f, 0.07f, 0.85f), new Vector2(gauche, haut - 0.105f), new Vector2(gauche + 0.35f, haut));
            TMP_Text texteArme = OutilsInterface.texte(ligne.transform, "TexteArme_" + nomArme, titresDesArmes[index], 24f, TextAlignmentOptions.Left, new Vector2(0.03f, 0.05f), new Vector2(0.58f, 0.95f));
            texteArme.color = OutilsInterface.blanc;
            Button boutonAchat = OutilsInterface.bouton(ligne.transform, "BoutonAcheter_" + nomArme, "ACHETER", new Vector2(0.6f, 0.12f), new Vector2(0.97f, 0.88f));
            TMP_Text libelleAchat = boutonAchat.GetComponentInChildren<TMP_Text>();
            if (libelleAchat != null)
            {
                libelleAchat.fontSize = 28f;
            }
        }

        TMP_Text description = OutilsInterface.texte(racine.transform, "TexteDescription", "", 26f, TextAlignmentOptions.TopLeft, new Vector2(0.14f, 0.2f), new Vector2(0.86f, 0.265f));
        description.color = OutilsInterface.blanc;

        OutilsInterface.bouton(racine.transform, "BoutonMunitions", "MUNITIONS", new Vector2(0.14f, 0.09f), new Vector2(0.5f, 0.19f));
        OutilsInterface.bouton(racine.transform, "BoutonFermer", "FERMER", new Vector2(0.62f, 0.09f), new Vector2(0.86f, 0.19f));

        racine.SetActive(false);
    }

    private static void construireRoue(Transform canvas)
    {
        GameObject racine = OutilsInterface.panneau(canvas, "PanneauRoue", new Color(0.04f, 0.02f, 0.1f, 0.55f), Vector2.zero, Vector2.one);

        Image[] cases = new Image[nombreDeTypes];
        for (int index = 0; index < nombreDeTypes; index++)
        {
            Vector2 centre = new Vector2(0.5f, 0.5f);
            Vector2 demiTaille = new Vector2(0.055f, 0.04f);
            float taillePolice = 20f;
            if (index == 0)
            {
                demiTaille = new Vector2(0.05f, 0.07f);
                taillePolice = 24f;
            }
            else
            {
                float angle = (index - 1) * 45f * Mathf.Deg2Rad;
                centre = new Vector2(0.5f + 0.177f * Mathf.Sin(angle), 0.5f + 0.315f * Mathf.Cos(angle));
            }

            GameObject caseArme = OutilsInterface.panneauIncline(racine.transform, "CaseArme_" + nomsDesArmes[index], OutilsInterface.violet, centre - demiTaille, centre + demiTaille, -6f);
            cases[index] = caseArme.GetComponent<Image>();

            TMP_Text nomCase = OutilsInterface.texte(caseArme.transform, "TexteCase", titresDesArmes[index], taillePolice, TextAlignmentOptions.Center, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
            nomCase.font = OutilsInterface.policeTitre();
            nomCase.fontStyle = FontStyles.Bold | FontStyles.Italic;
            nomCase.color = OutilsInterface.blanc;
        }

        TMP_Text nomArme = OutilsInterface.texte(racine.transform, "TexteNomArme", "", 28f, TextAlignmentOptions.Center, new Vector2(0.4f, 0.31f), new Vector2(0.6f, 0.42f));
        nomArme.font = OutilsInterface.policeTitre();
        nomArme.fontStyle = FontStyles.Bold | FontStyles.Italic;
        nomArme.color = OutilsInterface.bleuGlace;

        TMP_Text conseil = OutilsInterface.texte(racine.transform, "TexteConseil", "BOUGE LA SOURIS  ·  RELÂCHE Q POUR ÉQUIPER  ·  TOUCHES 1 À 8  ·  MOLETTE", 20f, TextAlignmentOptions.Center, new Vector2(0.25f, 0.03f), new Vector2(0.75f, 0.09f));
        conseil.color = OutilsInterface.blanc;

        racine.SetActive(false);

        GameObject systeme = new GameObject("SystemeRoueDesArmes");
        systeme.transform.SetParent(canvas, false);
        RoueDesArmes roue = systeme.AddComponent<RoueDesArmes>();

        SerializedObject roueSerialisee = new SerializedObject(roue);
        roueSerialisee.FindProperty("panneauRoue").objectReferenceValue = racine;
        roueSerialisee.FindProperty("texteNomArme").objectReferenceValue = nomArme;
        SerializedProperty casesArmes = roueSerialisee.FindProperty("casesArmes");
        casesArmes.arraySize = nombreDeTypes;
        for (int index = 0; index < nombreDeTypes; index++)
        {
            casesArmes.GetArrayElementAtIndex(index).objectReferenceValue = cases[index];
        }
        roueSerialisee.ApplyModifiedProperties();
    }

    // Instancie les 8 modèles FBX sous la main droite (ceux qui manquent sont ignorés), sans collider, et remplit modelesArmes
    public static void preparerModelesArmes(Transform mainDroite, SystemeArmes systeme)
    {
        if (mainDroite == null || systeme == null)
        {
            Debug.LogError("ConstructeurArmes : main droite ou SystemeArmes manquant.");
            return;
        }

        Vector3[] positions = new Vector3[nombreDeTypes];
        Vector3[] rotations = new Vector3[nombreDeTypes];
        for (int index = 1; index < nombreDeTypes; index++)
        {
            bool armeDeMelee = index <= 3;
            positions[index] = armeDeMelee ? new Vector3(0f, 0.06f, 0.02f) : new Vector3(0f, 0.08f, 0.03f);
            rotations[index] = armeDeMelee ? new Vector3(0f, 0f, 90f) : new Vector3(-90f, 0f, 90f);
        }

        GameObject[] modeles = new GameObject[nombreDeTypes];
        string manquants = "";
        for (int index = 1; index < nombreDeTypes; index++)
        {
            string nomObjet = "Arme_" + nomsDesArmes[index];
            Transform existant = mainDroite.Find(nomObjet);
            GameObject arme = null;
            if (existant != null)
            {
                arme = existant.gameObject;
            }
            else
            {
                GameObject fichier = AssetDatabase.LoadAssetAtPath<GameObject>(dossierModeles + fichiersModeles[index]);
                if (fichier == null)
                {
                    manquants = manquants + " " + fichiersModeles[index];
                    continue;
                }
                arme = (GameObject)PrefabUtility.InstantiatePrefab(fichier);
                arme.name = nomObjet;
                arme.transform.SetParent(mainDroite, false);
            }

            arme.transform.localPosition = positions[index];
            arme.transform.localEulerAngles = rotations[index];
            foreach (Collider collisionneur in arme.GetComponentsInChildren<Collider>())
            {
                Object.DestroyImmediate(collisionneur);
            }
            arme.SetActive(false);
            modeles[index] = arme;
        }

        systeme.modelesArmes = modeles;
        systeme.prefabCone = construirePrefabCone();
        EditorUtility.SetDirty(systeme);
        if (manquants != "")
        {
            Debug.LogWarning("ConstructeurArmes : modèles manquants (ignorés) :" + manquants);
        }
        Debug.Log("ConstructeurArmes : modèles d'armes placés dans la main droite.");
    }

    // Cône orange physique (Rigidbody + ProjectileCone), sauvegardé en prefab
    private static GameObject construirePrefabCone()
    {
        creerDossier(dossierPrefabs);
        creerDossier(dossierMateriaux);

        string cheminMateriel = dossierMateriaux + "/Mat_ConeOrange.mat";
        Material materiel = AssetDatabase.LoadAssetAtPath<Material>(cheminMateriel);
        if (materiel == null)
        {
            Shader nuanceur = Shader.Find("HDRP/Lit");
            if (nuanceur != null)
            {
                materiel = new Material(nuanceur);
                materiel.SetColor("_BaseColor", new Color32(0xFF, 0x7A, 0x1A, 255));
                AssetDatabase.CreateAsset(materiel, cheminMateriel);
            }
        }

        GameObject cone = ProjectileCone.creerCone(materiel);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(cone, dossierPrefabs + "/Projectile_Cone.prefab");
        Object.DestroyImmediate(cone);
        return prefab;
    }

    private static void creerDossier(string chemin)
    {
        if (AssetDatabase.IsValidFolder(chemin))
        {
            return;
        }
        int dernierSlash = chemin.LastIndexOf('/');
        string parent = chemin.Substring(0, dernierSlash);
        creerDossier(parent);
        AssetDatabase.CreateFolder(parent, chemin.Substring(dernierSlash + 1));
    }

    private static void assignerTexte(SerializedObject cible, string champ, Transform racine, string nomEnfant)
    {
        Transform enfant = trouverEnfantParNom(racine, nomEnfant);
        if (enfant != null)
        {
            cible.FindProperty(champ).objectReferenceValue = enfant.GetComponent<TMP_Text>();
        }
    }

    private static void assignerBouton(SerializedObject cible, string champ, Transform racine, string nomEnfant)
    {
        Transform enfant = trouverEnfantParNom(racine, nomEnfant);
        if (enfant != null)
        {
            cible.FindProperty(champ).objectReferenceValue = enfant.GetComponent<Button>();
        }
    }

    private static void supprimerAncienEnfant(Transform parent, string nom)
    {
        Transform ancien = trouverEnfantParNom(parent, nom);
        while (ancien != null)
        {
            Object.DestroyImmediate(ancien.gameObject);
            ancien = trouverEnfantParNom(parent, nom);
        }
    }

    private static Transform trouverEnfantParNom(Transform parent, string nom)
    {
        foreach (Transform enfant in parent)
        {
            if (enfant.name == nom)
            {
                return enfant;
            }
            Transform enfantProfond = trouverEnfantParNom(enfant, nom);
            if (enfantProfond != null)
            {
                return enfantProfond;
            }
        }
        return null;
    }

    // Cherche aussi parmi les objets désactivés de la scène ouverte
    private static Transform trouverDansLaScene(string nom)
    {
        Transform[] tousLesObjets = Resources.FindObjectsOfTypeAll<Transform>();
        foreach (Transform candidat in tousLesObjets)
        {
            if (candidat.name == nom && candidat.gameObject.scene.IsValid() && !EditorUtility.IsPersistent(candidat))
            {
                return candidat;
            }
        }
        return null;
    }
}
