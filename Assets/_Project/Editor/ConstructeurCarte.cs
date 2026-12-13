using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Construit la mini-carte, la carte du téléphone et les dialogues avec portraits.
public static class ConstructeurCarte
{
    private const string dossierCarte = "Assets/_Project/UI/Carte/";
    private const string dossierPortraits = "Assets/_Project/UI/Portraits/";
    private static readonly string[] clesPortraits = { "MaitreDuJeu", "TiGuy", "Ginette", "Steve", "GrandCone", "Preposee", "Heros", "Estidecone", "Inspecteur", "ColBleu", "Deneigeur" };

    private static List<Transform> listePoints = new List<Transform>();
    private static List<Sprite> listeIcones = new List<Sprite>();
    private static List<Color> listeCouleurs = new List<Color>();
    private static List<string> listeSymboles = new List<string>();

    private static Vector2 limitesMinimum = new Vector2(-1220.0f, -700.0f);
    private static Vector2 limitesMaximum = new Vector2(1090.0f, 790.0f);

    public static void construire(Transform canvas)
    {
        if (canvas == null)
        {
            Debug.LogWarning("ConstructeurCarte : canvas manquant.");
            return;
        }

        nettoyer(canvas);
        lireLimitesDuMonde();

        Sprite cercle = creerSpriteCercle();
        Sprite flecheJoueur = creerSpriteFleche();
        Texture2D carte = chargerCarte();

        preparerPointsInteret(cercle);
        construireMiniCarte(canvas, cercle, flecheJoueur, carte);
        construireCarteTelephone(canvas, cercle, flecheJoueur, carte);
        construireDialogues(canvas);
        construireIndicateurObjectif(canvas, flecheJoueur);
        ajouterPersonnagesParlants();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("ConstructeurCarte : mini-carte, CarteTelephone et dialogues construits (" + listePoints.Count + " points d'intérêt).");
    }

    private static void nettoyer(Transform canvas)
    {
        foreach (BoiteDialogue ancienne in canvas.GetComponentsInChildren<BoiteDialogue>(true))
        {
            if (ancienne.gameObject == canvas.gameObject) { Object.DestroyImmediate(ancienne); }
            else { Object.DestroyImmediate(ancienne.gameObject); }
        }
        foreach (IndicateurObjectif ancien in canvas.GetComponentsInChildren<IndicateurObjectif>(true))
        {
            Object.DestroyImmediate(ancien);
        }
        string[] nomsASupprimer = { "MiniCarte", "CarteTelephone", "BoiteDialogue", "PanneauDialogue", "TexteAide", "IndicateurObjectif" };
        foreach (string nom in nomsASupprimer)
        {
            Transform ancien = canvas.Find(nom);
            while (ancien != null)
            {
                Object.DestroyImmediate(ancien.gameObject);
                ancien = canvas.Find(nom);
            }
        }
    }

    private static void lireLimitesDuMonde()
    {
        limitesMinimum = new Vector2(-1220.0f, -700.0f);
        limitesMaximum = new Vector2(1090.0f, 790.0f);

        string chemin = dossierCarte + "Carte_Montreal_limites.json";
        if (!File.Exists(chemin))
        {
            Debug.LogWarning("ConstructeurCarte : limites introuvables, valeurs de repli utilisées.");
            return;
        }

        LimitesCarte limites = JsonUtility.FromJson<LimitesCarte>(File.ReadAllText(chemin));
        if (limites != null && limites.maxX > limites.minX && limites.maxZ > limites.minZ)
        {
            limitesMinimum = new Vector2(limites.minX, limites.minZ);
            limitesMaximum = new Vector2(limites.maxX, limites.maxZ);
        }
    }

    [System.Serializable]
    private class LimitesCarte
    {
        public float minX;
        public float minZ;
        public float maxX;
        public float maxZ;
    }

    private static Texture2D chargerCarte()
    {
        string chemin = dossierCarte + "Carte_Montreal.png";
        if (!File.Exists(chemin))
        {
            Debug.LogWarning("ConstructeurCarte : " + chemin + " introuvable.");
            return null;
        }

        TextureImporter importateur = AssetImporter.GetAtPath(chemin) as TextureImporter;
        if (importateur != null && (importateur.wrapMode != TextureWrapMode.Clamp || importateur.mipmapEnabled || importateur.maxTextureSize < 4096))
        {
            importateur.wrapMode = TextureWrapMode.Clamp;
            importateur.mipmapEnabled = false;
            importateur.maxTextureSize = 4096;
            importateur.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
    }

    private static Sprite chargerSprite(string chemin)
    {
        if (!File.Exists(chemin)) { return null; }

        TextureImporter importateur = AssetImporter.GetAtPath(chemin) as TextureImporter;
        if (importateur == null)
        {
            AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceSynchronousImport);
            importateur = AssetImporter.GetAtPath(chemin) as TextureImporter;
        }
        if (importateur != null && importateur.textureType != TextureImporterType.Sprite)
        {
            importateur.textureType = TextureImporterType.Sprite;
            importateur.spriteImportMode = SpriteImportMode.Single;
            importateur.alphaIsTransparency = true;
            importateur.mipmapEnabled = false;
            importateur.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(chemin);
    }

    // Sprites simples dessinés par le code (cercle blanc, flèche) si le fichier n'existe pas encore
    private static Sprite creerSpriteCercle()
    {
        string chemin = dossierCarte + "Cercle.png";
        if (File.Exists(chemin)) { return chargerSprite(chemin); }

        int taille = 256;
        Color32[] pixels = new Color32[taille * taille];
        float centre = (taille - 1) * 0.5f;
        float rayon = taille * 0.5f - 1.0f;
        for (int ligne = 0; ligne < taille; ligne++)
        {
            for (int colonne = 0; colonne < taille; colonne++)
            {
                float distance = Vector2.Distance(new Vector2(colonne, ligne), new Vector2(centre, centre));
                float opacite = Mathf.Clamp01(rayon - distance + 0.5f);
                pixels[ligne * taille + colonne] = new Color(1.0f, 1.0f, 1.0f, opacite);
            }
        }
        return ecrireSprite(chemin, pixels, taille);
    }

    private static Sprite creerSpriteFleche()
    {
        string chemin = dossierCarte + "FlecheJoueur.png";
        if (File.Exists(chemin)) { return chargerSprite(chemin); }

        int taille = 128;
        Color32[] pixels = new Color32[taille * taille];
        float centre = (taille - 1) * 0.5f;
        for (int ligne = 0; ligne < taille; ligne++)
        {
            float hauteur = ligne / (float)(taille - 1);
            float demiLargeur = (1.0f - hauteur) * centre * 0.9f;
            float encoche = hauteur < 0.35f ? (0.35f - hauteur) / 0.35f * centre * 0.5f : -1.0f;
            for (int colonne = 0; colonne < taille; colonne++)
            {
                float ecart = Mathf.Abs(colonne - centre);
                bool dedans = ecart <= demiLargeur && ecart > encoche;
                pixels[ligne * taille + colonne] = dedans ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
        }
        return ecrireSprite(chemin, pixels, taille);
    }

    private static Sprite ecrireSprite(string chemin, Color32[] pixels, int taille)
    {
        Directory.CreateDirectory(dossierCarte);
        Texture2D texture = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(chemin, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(chemin, ImportAssetOptions.ForceSynchronousImport);
        return chargerSprite(chemin);
    }

    // Marqueurs de missions, clochers, magasin d'armes et PNJ trouvés par leur nom
    private static void preparerPointsInteret(Sprite cercle)
    {
        listePoints.Clear();
        listeIcones.Clear();
        listeCouleurs.Clear();
        listeSymboles.Clear();

        Sprite iconeMission = chargerSprite(dossierCarte + "Icone_Mission.png");
        Sprite iconeClocher = chargerSprite(dossierCarte + "Icone_Clocher.png");
        Sprite iconeMagasin = chargerSprite(dossierCarte + "Icone_Magasin.png");
        Sprite iconePersonnage = chargerSprite(dossierCarte + "Icone_Pnj.png");

        Transform[] tousLesObjets = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform objet in tousLesObjets)
        {
            if (!objet.name.StartsWith("MissionMarker_")) { continue; }

            if (objet.name.EndsWith("_Clocher"))
            {
                ajouterPoint(objet, iconeClocher, cercle, OutilsInterface.bleuGlace, "");
            }
            else
            {
                ajouterPoint(objet, iconeMission, cercle, OutilsInterface.orange, "!");
            }
        }

        GameObject magasin = GameObject.Find("MagasinArmes");
        if (magasin != null) { ajouterPoint(magasin.transform, iconeMagasin, cercle, new Color(0.4f, 1.0f, 0.5f), "$"); }

        string[] nomsPersonnages = { "PNJ_Ginette", "PNJ_TiGuy" };
        foreach (string nomPersonnage in nomsPersonnages)
        {
            GameObject personnage = GameObject.Find(nomPersonnage);
            if (personnage != null) { ajouterPoint(personnage.transform, iconePersonnage, cercle, Color.white, ""); }
        }
    }

    private static void ajouterPoint(Transform point, Sprite iconePersonnalisee, Sprite cercle, Color couleur, string symbole)
    {
        listePoints.Add(point);
        if (iconePersonnalisee != null)
        {
            listeIcones.Add(iconePersonnalisee);
            listeCouleurs.Add(Color.white);
            listeSymboles.Add("");
        }
        else
        {
            listeIcones.Add(cercle);
            listeCouleurs.Add(couleur);
            listeSymboles.Add(symbole);
        }
    }

    private static void assignerPointsInteret(MiniCarte miniCarte)
    {
        miniCarte.pointsInteret = listePoints.ToArray();
        miniCarte.iconesPointsInteret = listeIcones.ToArray();
        miniCarte.couleursPointsInteret = listeCouleurs.ToArray();
        miniCarte.symbolesPointsInteret = listeSymboles.ToArray();
        miniCarte.coinMondeMinimum = limitesMinimum;
        miniCarte.coinMondeMaximum = limitesMaximum;
    }

    private static void construireMiniCarte(Transform canvas, Sprite cercle, Sprite flecheJoueur, Texture2D carte)
    {
        GameObject racine = new GameObject("MiniCarte", typeof(RectTransform));
        racine.transform.SetParent(canvas, false);
        RectTransform rectangleRacine = racine.GetComponent<RectTransform>();
        rectangleRacine.anchorMin = Vector2.one;
        rectangleRacine.anchorMax = Vector2.one;
        rectangleRacine.pivot = Vector2.one;
        rectangleRacine.sizeDelta = new Vector2(320.0f, 320.0f);
        rectangleRacine.anchoredPosition = new Vector2(-20.0f, -20.0f);

        GameObject contenu = new GameObject("Contenu", typeof(RectTransform));
        contenu.transform.SetParent(racine.transform, false);
        etirer(contenu.GetComponent<RectTransform>(), 0.0f);

        Image anneauExterieur = creerImage(contenu.transform, "AnneauExterieur", cercle, OutilsInterface.blanc, 0.0f);
        Image anneauInterieur = creerImage(contenu.transform, "AnneauInterieur", cercle, OutilsInterface.violet, 6.0f);
        Image masque = creerImage(contenu.transform, "Masque", cercle, Color.white, 14.0f);
        masque.gameObject.AddComponent<Mask>().showMaskGraphic = false;

        RawImage imageCarte = creerImageCarte(masque.transform, carte);
        RectTransform conteneurTrace = creerConteneur(masque.transform, "Trace");
        RectTransform conteneurIcones = creerConteneur(masque.transform, "Icones");
        RectTransform fleche = creerFleche(conteneurIcones.parent, flecheJoueur, 44.0f);

        MiniCarte miniCarte = racine.AddComponent<MiniCarte>();
        miniCarte.imageCarte = imageCarte;
        miniCarte.conteneurIcones = conteneurIcones;
        miniCarte.fleche = fleche;
        miniCarte.contenu = contenu;
        miniCarte.conteneurTrace = conteneurTrace;
        miniCarte.carteComplete = false;
        miniCarte.cadreRond = true;
        assignerPointsInteret(miniCarte);
    }

    private static void construireCarteTelephone(Transform canvas, Sprite cercle, Sprite flecheJoueur, Texture2D carte)
    {
        float largeurMonde = limitesMaximum.x - limitesMinimum.x;
        float hauteurMonde = limitesMaximum.y - limitesMinimum.y;
        float rapport = hauteurMonde / largeurMonde;
        float largeur = 1300.0f;
        float hauteur = largeur * rapport;
        if (hauteur > 820.0f)
        {
            hauteur = 820.0f;
            largeur = hauteur / rapport;
        }

        GameObject racine = new GameObject("CarteTelephone", typeof(RectTransform), typeof(Image));
        racine.transform.SetParent(canvas, false);
        RectTransform rectangleRacine = racine.GetComponent<RectTransform>();
        rectangleRacine.anchorMin = new Vector2(0.5f, 0.5f);
        rectangleRacine.anchorMax = new Vector2(0.5f, 0.5f);
        rectangleRacine.pivot = new Vector2(0.5f, 0.5f);
        rectangleRacine.sizeDelta = new Vector2(largeur + 16.0f, hauteur + 16.0f);
        rectangleRacine.anchoredPosition = Vector2.zero;
        racine.GetComponent<Image>().color = OutilsInterface.blanc;
        racine.GetComponent<Image>().raycastTarget = false;

        Image fond = creerImage(racine.transform, "Fond", OutilsInterface.spriteBlanc(), OutilsInterface.noir, 8.0f);
        RawImage imageCarte = creerImageCarte(fond.transform, carte);
        RectTransform conteneurTrace = creerConteneur(fond.transform, "Trace");
        RectTransform conteneurIcones = creerConteneur(fond.transform, "Icones");
        RectTransform fleche = creerFleche(fond.transform, flecheJoueur, 48.0f);

        MiniCarte miniCarte = racine.AddComponent<MiniCarte>();
        miniCarte.imageCarte = imageCarte;
        miniCarte.conteneurIcones = conteneurIcones;
        miniCarte.fleche = fleche;
        miniCarte.contenu = null;
        miniCarte.conteneurTrace = conteneurTrace;
        miniCarte.carteComplete = true;
        miniCarte.cadreRond = false;
        assignerPointsInteret(miniCarte);

        racine.SetActive(false);
    }

    private static void construireDialogues(Transform canvas)
    {
        GameObject racine = new GameObject("BoiteDialogue", typeof(RectTransform));
        racine.transform.SetParent(canvas, false);
        etirer(racine.GetComponent<RectTransform>(), 0.0f);

        GameObject panneauSousTitre = OutilsInterface.panneau(racine.transform, "PanneauDialogue", new Color(0.04f, 0.03f, 0.08f, 0.85f), new Vector2(0.2f, 0.1f), new Vector2(0.8f, 0.22f));
        panneauSousTitre.GetComponent<Image>().raycastTarget = false;
        TMP_Text texteSousTitre = OutilsInterface.texte(panneauSousTitre.transform, "TexteDialogue", "", 32.0f, TextAlignmentOptions.Center, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));
        texteSousTitre.enableAutoSizing = true;
        texteSousTitre.fontSizeMin = 26.0f;
        texteSousTitre.fontSizeMax = 32.0f;

        TMP_Text texteAide = OutilsInterface.texte(racine.transform, "TexteAide", "", 32.0f, TextAlignmentOptions.Center, new Vector2(0.25f, 0.26f), new Vector2(0.75f, 0.32f));
        texteAide.color = new Color(1.0f, 0.95f, 0.6f);
        texteAide.fontStyle = FontStyles.Bold;

        GameObject panneauDistant = OutilsInterface.panneau(racine.transform, "PanneauDistant", OutilsInterface.orange, new Vector2(1.0f, 1.0f), new Vector2(1.0f, 1.0f));
        RectTransform rectangleDistant = panneauDistant.GetComponent<RectTransform>();
        rectangleDistant.pivot = Vector2.one;
        rectangleDistant.sizeDelta = new Vector2(860.0f, 320.0f);
        rectangleDistant.anchoredPosition = new Vector2(-360.0f, -20.0f);
        panneauDistant.GetComponent<Image>().raycastTarget = false;

        GameObject fondDistant = OutilsInterface.panneau(panneauDistant.transform, "Fond", new Color(0.04f, 0.03f, 0.08f, 0.96f), Vector2.zero, Vector2.one);
        etirer(fondDistant.GetComponent<RectTransform>(), 5.0f);
        fondDistant.GetComponent<Image>().raycastTarget = false;

        GameObject cadre = OutilsInterface.panneau(panneauDistant.transform, "CadrePortrait", OutilsInterface.blanc, new Vector2(0.0f, 0.5f), new Vector2(0.0f, 0.5f));
        RectTransform rectangleCadre = cadre.GetComponent<RectTransform>();
        rectangleCadre.sizeDelta = new Vector2(240.0f, 240.0f);
        rectangleCadre.anchoredPosition = new Vector2(145.0f, 0.0f);
        cadre.GetComponent<Image>().raycastTarget = false;

        GameObject fondPortrait = OutilsInterface.panneau(cadre.transform, "FondPortrait", OutilsInterface.violet, Vector2.zero, Vector2.one);
        etirer(fondPortrait.GetComponent<RectTransform>(), 8.0f);
        fondPortrait.GetComponent<Image>().raycastTarget = false;

        Image imagePortrait = OutilsInterface.image(fondPortrait.transform, "ImagePortrait", null, Vector2.zero, Vector2.one);
        etirer(imagePortrait.rectTransform, 0.0f);
        imagePortrait.preserveAspect = true;
        imagePortrait.raycastTarget = false;
        imagePortrait.enabled = false;

        TMP_Text texteSansPortrait = OutilsInterface.texte(fondPortrait.transform, "SansPortrait", "?", 120.0f, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
        texteSansPortrait.fontStyle = FontStyles.Bold;
        texteSansPortrait.color = OutilsInterface.bleuGlace;

        TMP_Text texteNom = OutilsInterface.texte(panneauDistant.transform, "NomDistant", "", 38.0f, TextAlignmentOptions.Left, new Vector2(0.32f, 0.78f), new Vector2(0.97f, 0.97f));
        texteNom.fontStyle = FontStyles.Bold | FontStyles.Italic;
        texteNom.font = OutilsInterface.policeTitre();

        TMP_Text texteReplique = OutilsInterface.texte(panneauDistant.transform, "RepliqueDistante", "", 30.0f, TextAlignmentOptions.TopLeft, new Vector2(0.32f, 0.05f), new Vector2(0.97f, 0.77f));
        texteReplique.enableAutoSizing = true;
        texteReplique.fontSizeMin = 26.0f;
        texteReplique.fontSizeMax = 30.0f;
        texteReplique.overflowMode = TextOverflowModes.Overflow;

        BoiteDialogue boiteDialogue = racine.AddComponent<BoiteDialogue>();
        boiteDialogue.texteDialogue = texteSousTitre;
        boiteDialogue.texteAide = texteAide;
        boiteDialogue.panneauDialogue = panneauSousTitre;
        boiteDialogue.panneauDistant = panneauDistant;
        boiteDialogue.cadrePortrait = rectangleCadre;
        boiteDialogue.imagePortrait = imagePortrait;
        boiteDialogue.texteSansPortrait = texteSansPortrait;
        boiteDialogue.texteNomDistant = texteNom;
        boiteDialogue.texteRepliqueDistante = texteReplique;
        chargerPortraits(boiteDialogue);

        panneauSousTitre.SetActive(false);
        panneauDistant.SetActive(false);
        texteAide.gameObject.SetActive(false);
    }

    // Losange orange, distance et flèche de bord ; le script IndicateurObjectif va sur le Canvas
    private static void construireIndicateurObjectif(Transform canvas, Sprite flecheJoueur)
    {
        GameObject racine = new GameObject("IndicateurObjectif", typeof(RectTransform));
        racine.transform.SetParent(canvas, false);
        etirer(racine.GetComponent<RectTransform>(), 0.0f);
        racine.transform.SetAsFirstSibling();

        Vector2 centre = new Vector2(0.5f, 0.5f);
        Image losange = OutilsInterface.image(racine.transform, "Losange", OutilsInterface.spriteBlanc(), centre, centre);
        losange.rectTransform.sizeDelta = new Vector2(34.0f, 34.0f);
        losange.rectTransform.localEulerAngles = new Vector3(0.0f, 0.0f, 45.0f);
        losange.color = OutilsInterface.orange;
        Outline contourLosange = losange.gameObject.AddComponent<Outline>();
        contourLosange.effectColor = Color.black;
        contourLosange.effectDistance = new Vector2(3.0f, -3.0f);

        Image fleche = OutilsInterface.image(racine.transform, "FlecheBord", flecheJoueur, centre, centre);
        fleche.rectTransform.sizeDelta = new Vector2(64.0f, 64.0f);
        fleche.color = OutilsInterface.orange;
        Outline contourFleche = fleche.gameObject.AddComponent<Outline>();
        contourFleche.effectColor = Color.black;
        contourFleche.effectDistance = new Vector2(3.0f, -3.0f);
        fleche.gameObject.SetActive(false);

        TMP_Text texteDistance = OutilsInterface.texte(racine.transform, "TexteDistance", "", 28.0f, TextAlignmentOptions.Center, centre, centre);
        texteDistance.rectTransform.sizeDelta = new Vector2(220.0f, 44.0f);
        texteDistance.fontStyle = FontStyles.Bold;
        texteDistance.color = OutilsInterface.blanc;

        IndicateurObjectif indicateur = canvas.gameObject.GetComponent<IndicateurObjectif>();
        if (indicateur == null) { indicateur = canvas.gameObject.AddComponent<IndicateurObjectif>(); }
        indicateur.racineIndicateur = racine;
        indicateur.losange = losange.rectTransform;
        indicateur.fleche = fleche.rectTransform;
        indicateur.texteDistance = texteDistance;
        EditorUtility.SetDirty(indicateur);
    }

    private static void chargerPortraits(BoiteDialogue boiteDialogue)
    {
        boiteDialogue.clesPortraits = (string[])clesPortraits.Clone();
        boiteDialogue.portraits = new Sprite[clesPortraits.Length];

        for (int index = 0; index < clesPortraits.Length; index++)
        {
            string chemin = dossierPortraits + "Portrait_" + clesPortraits[index] + ".png";
            boiteDialogue.portraits[index] = chargerSprite(chemin);
            if (boiteDialogue.portraits[index] == null) { Debug.LogWarning("ConstructeurCarte : portrait manquant " + chemin); }
        }
    }

    // PNJ et joueur : ajoute PersonnageParlant s'ils existent dans la scène
    private static void ajouterPersonnagesParlants()
    {
        ajouterPersonnageParlant("PNJ_Ginette", "GINETTE");
        ajouterPersonnageParlant("PNJ_TiGuy", "TI-GUY");
        ajouterPersonnageParlant("JoueurPrincipal", "HÉROS");
    }

    private static void ajouterPersonnageParlant(string nomObjet, string nomPersonnage)
    {
        GameObject objet = GameObject.Find(nomObjet);
        if (objet == null) { return; }

        PersonnageParlant personnage = objet.GetComponent<PersonnageParlant>();
        if (personnage == null) { personnage = objet.AddComponent<PersonnageParlant>(); }
        personnage.nomPersonnage = nomPersonnage;
        EditorUtility.SetDirty(personnage);
    }

    private static Image creerImage(Transform parent, string nom, Sprite sprite, Color couleur, float marge)
    {
        Image image = OutilsInterface.image(parent, nom, sprite, Vector2.zero, Vector2.one);
        etirer(image.rectTransform, marge);
        image.color = couleur;
        image.raycastTarget = false;
        return image;
    }

    private static RawImage creerImageCarte(Transform parent, Texture2D carte)
    {
        GameObject objet = new GameObject("Carte", typeof(RectTransform), typeof(RawImage));
        objet.transform.SetParent(parent, false);
        etirer(objet.GetComponent<RectTransform>(), 0.0f);
        RawImage imageCarte = objet.GetComponent<RawImage>();
        imageCarte.texture = carte;
        imageCarte.color = carte != null ? Color.white : new Color(0.2f, 0.2f, 0.25f);
        imageCarte.raycastTarget = false;
        return imageCarte;
    }

    private static RectTransform creerConteneur(Transform parent, string nom)
    {
        GameObject objet = new GameObject(nom, typeof(RectTransform));
        objet.transform.SetParent(parent, false);
        RectTransform rectangle = objet.GetComponent<RectTransform>();
        etirer(rectangle, 0.0f);
        return rectangle;
    }

    private static RectTransform creerFleche(Transform parent, Sprite sprite, float taille)
    {
        GameObject objet = new GameObject("FlecheJoueur", typeof(RectTransform), typeof(Image));
        objet.transform.SetParent(parent, false);
        RectTransform rectangle = objet.GetComponent<RectTransform>();
        rectangle.anchorMin = new Vector2(0.5f, 0.5f);
        rectangle.anchorMax = new Vector2(0.5f, 0.5f);
        rectangle.sizeDelta = new Vector2(taille, taille);
        rectangle.anchoredPosition = Vector2.zero;

        Image image = objet.GetComponent<Image>();
        image.sprite = sprite;
        image.color = OutilsInterface.orange;
        image.raycastTarget = false;

        Outline contour = objet.AddComponent<Outline>();
        contour.effectColor = Color.black;
        contour.effectDistance = new Vector2(3.0f, -3.0f);
        return rectangle;
    }

    private static void etirer(RectTransform rectangle, float marge)
    {
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.offsetMin = new Vector2(marge, marge);
        rectangle.offsetMax = new Vector2(-marge, -marge);
    }
}
