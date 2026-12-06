using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Construit l'interface du magasin d'armes et de la roue des armes (appelé par SaintsInterface).
public static class ConstructeurArmes
{
    private static string[] nomsDesArmes = { "MainsNues", "BatonHockey", "Pistolet", "FusilAPompe" };
    private static string[] titresDesArmes = { "MAINS NUES", "BÂTON DE HOCKEY", "PISTOLET", "FUSIL À POMPE" };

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
        textesArmes.arraySize = 4;
        boutonsAcheter.arraySize = 4;
        for (int index = 1; index < 4; index++)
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

        for (int index = 1; index < 4; index++)
        {
            float haut = 0.71f - (index - 1) * 0.14f;
            string nomArme = nomsDesArmes[index];

            GameObject ligne = OutilsInterface.panneau(racine.transform, "Ligne_" + nomArme, new Color(0.04f, 0.04f, 0.07f, 0.85f), new Vector2(0.14f, haut - 0.12f), new Vector2(0.86f, haut));
            TMP_Text texteArme = OutilsInterface.texte(ligne.transform, "TexteArme_" + nomArme, titresDesArmes[index], 30f, TextAlignmentOptions.Left, new Vector2(0.03f, 0.05f), new Vector2(0.66f, 0.95f));
            texteArme.color = OutilsInterface.blanc;
            OutilsInterface.bouton(ligne.transform, "BoutonAcheter_" + nomArme, "ACHETER", new Vector2(0.7f, 0.12f), new Vector2(0.97f, 0.88f));
        }

        TMP_Text description = OutilsInterface.texte(racine.transform, "TexteDescription", "", 26f, TextAlignmentOptions.TopLeft, new Vector2(0.14f, 0.18f), new Vector2(0.86f, 0.27f));
        description.color = OutilsInterface.blanc;

        OutilsInterface.bouton(racine.transform, "BoutonMunitions", "MUNITIONS", new Vector2(0.14f, 0.1f), new Vector2(0.5f, 0.21f));
        OutilsInterface.bouton(racine.transform, "BoutonFermer", "FERMER", new Vector2(0.62f, 0.1f), new Vector2(0.86f, 0.21f));

        racine.SetActive(false);
    }

    private static void construireRoue(Transform canvas)
    {
        GameObject racine = OutilsInterface.panneau(canvas, "PanneauRoue", new Color(0.04f, 0.02f, 0.1f, 0.55f), Vector2.zero, Vector2.one);

        Vector2[] centres =
        {
            new Vector2(0.5f, 0.74f),
            new Vector2(0.66f, 0.5f),
            new Vector2(0.5f, 0.26f),
            new Vector2(0.34f, 0.5f)
        };

        Image[] cases = new Image[4];
        for (int index = 0; index < 4; index++)
        {
            Vector2 minimum = centres[index] - new Vector2(0.08f, 0.1f);
            Vector2 maximum = centres[index] + new Vector2(0.08f, 0.1f);
            GameObject caseArme = OutilsInterface.panneauIncline(racine.transform, "CaseArme_" + nomsDesArmes[index], OutilsInterface.violet, minimum, maximum, -6f);
            cases[index] = caseArme.GetComponent<Image>();

            TMP_Text nomCase = OutilsInterface.texte(caseArme.transform, "TexteCase", titresDesArmes[index], 26f, TextAlignmentOptions.Center, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
            nomCase.font = OutilsInterface.policeTitre();
            nomCase.fontStyle = FontStyles.Bold | FontStyles.Italic;
            nomCase.color = OutilsInterface.blanc;
        }

        TMP_Text nomArme = OutilsInterface.texte(racine.transform, "TexteNomArme", "", 30f, TextAlignmentOptions.Center, new Vector2(0.4f, 0.43f), new Vector2(0.6f, 0.57f));
        nomArme.font = OutilsInterface.policeTitre();
        nomArme.fontStyle = FontStyles.Bold | FontStyles.Italic;
        nomArme.color = OutilsInterface.bleuGlace;

        TMP_Text conseil = OutilsInterface.texte(racine.transform, "TexteConseil", "BOUGE LA SOURIS  ·  RELÂCHE Q POUR ÉQUIPER", 20f, TextAlignmentOptions.Center, new Vector2(0.3f, 0.05f), new Vector2(0.7f, 0.11f));
        conseil.color = OutilsInterface.blanc;

        racine.SetActive(false);

        GameObject systeme = new GameObject("SystemeRoueDesArmes");
        systeme.transform.SetParent(canvas, false);
        RoueDesArmes roue = systeme.AddComponent<RoueDesArmes>();

        SerializedObject roueSerialisee = new SerializedObject(roue);
        roueSerialisee.FindProperty("panneauRoue").objectReferenceValue = racine;
        roueSerialisee.FindProperty("texteNomArme").objectReferenceValue = nomArme;
        SerializedProperty casesArmes = roueSerialisee.FindProperty("casesArmes");
        casesArmes.arraySize = 4;
        for (int index = 0; index < 4; index++)
        {
            casesArmes.GetArrayElementAtIndex(index).objectReferenceValue = cases[index];
        }
        roueSerialisee.ApplyModifiedProperties();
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
