// Outils d'interface partagés (style « Saints Row adapté ») : panneaux, textes, boutons, images.
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class OutilsInterface
{
    public static Color violet = new Color32(0x3B, 0x1E, 0x5C, 255);
    public static Color noir = new Color32(0x0B, 0x0B, 0x12, 255);
    public static Color blanc = Color.white;
    public static Color orange = new Color32(0xFF, 0x7A, 0x1A, 255);
    public static Color bleuGlace = new Color32(0x7F, 0xD4, 0xFF, 255);

    const string cheminPoliceTitre = "Assets/_Project/UI/Polices/Police_Titre SDF.asset";
    const string cheminPoliceTexte = "Assets/_Project/UI/Polices/Police_Texte SDF.asset";
    const string cheminSpriteBlanc = "Assets/_Project/UI/Sprites/Blanc.png";

    public static TMP_FontAsset policeTitre()
    {
        TMP_FontAsset police = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(cheminPoliceTitre);
        if (police == null) { police = TMP_Settings.defaultFontAsset; }
        return police;
    }

    public static TMP_FontAsset policeTexte()
    {
        TMP_FontAsset police = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(cheminPoliceTexte);
        if (police == null) { police = TMP_Settings.defaultFontAsset; }
        return police;
    }

    // Petit carré blanc enregistré une seule fois dans le projet
    public static Sprite spriteBlanc()
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(cheminSpriteBlanc);
        if (sprite != null) { return sprite; }

        string dossier = Path.GetDirectoryName(cheminSpriteBlanc);
        if (!Directory.Exists(dossier)) { Directory.CreateDirectory(dossier); }
        Texture2D texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[16];
        for (int index = 0; index < pixels.Length; index++) { pixels[index] = Color.white; }
        texture.SetPixels(pixels);
        texture.Apply();
        File.WriteAllBytes(cheminSpriteBlanc, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(cheminSpriteBlanc);

        TextureImporter importeur = AssetImporter.GetAtPath(cheminSpriteBlanc) as TextureImporter;
        if (importeur != null)
        {
            importeur.textureType = TextureImporterType.Sprite;
            importeur.spriteImportMode = SpriteImportMode.Single;
            importeur.alphaIsTransparency = true;
            importeur.mipmapEnabled = false;
            importeur.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(cheminSpriteBlanc);
    }

    public static GameObject panneau(Transform parent, string nom, Color couleur, Vector2 ancreMin, Vector2 ancreMax)
    {
        GameObject objet = new GameObject(nom, typeof(RectTransform), typeof(Image));
        objet.transform.SetParent(parent, false);
        placer(objet.GetComponent<RectTransform>(), ancreMin, ancreMax);
        Image image = objet.GetComponent<Image>();
        image.sprite = spriteBlanc();
        image.color = couleur;
        image.raycastTarget = couleur.a > 0.5f;
        return objet;
    }

    public static GameObject panneauIncline(Transform parent, string nom, Color couleur, Vector2 ancreMin, Vector2 ancreMax, float angle)
    {
        GameObject objet = panneau(parent, nom, couleur, ancreMin, ancreMax);
        objet.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        return objet;
    }

    // Texte lisible (police de texte)
    public static TMP_Text texte(Transform parent, string nom, string contenu, float taille, TextAlignmentOptions alignement, Vector2 ancreMin, Vector2 ancreMax)
    {
        GameObject objet = new GameObject(nom, typeof(RectTransform), typeof(TextMeshProUGUI));
        objet.transform.SetParent(parent, false);
        placer(objet.GetComponent<RectTransform>(), ancreMin, ancreMax);
        TextMeshProUGUI composant = objet.GetComponent<TextMeshProUGUI>();
        composant.font = policeTexte();
        composant.text = contenu;
        composant.fontSize = taille;
        composant.alignment = alignement;
        composant.color = blanc;
        composant.raycastTarget = false;
        return composant;
    }

    // Gros titre : police condensée, capitales italiques
    public static TMP_Text titre(Transform parent, string nom, string contenu, float taille, TextAlignmentOptions alignement, Vector2 ancreMin, Vector2 ancreMax)
    {
        TMP_Text composant = texte(parent, nom, contenu, taille, alignement, ancreMin, ancreMax);
        composant.font = policeTitre();
        composant.fontStyle = FontStyles.Italic | FontStyles.UpperCase | FontStyles.Bold;
        return composant;
    }

    // Bouton Saints Row : fond noir semi-transparent, bandeau orange qui glisse au survol, texte qui se décale
    public static Button bouton(Transform parent, string nom, string libelle, Vector2 ancreMin, Vector2 ancreMax)
    {
        GameObject objet = panneau(parent, nom, new Color(noir.r, noir.g, noir.b, 0.78f), ancreMin, ancreMax);
        objet.GetComponent<Image>().raycastTarget = true;

        GameObject bandeau = panneau(objet.transform, "Bandeau", orange, Vector2.zero, Vector2.one);
        bandeau.GetComponent<Image>().raycastTarget = false;
        RectTransform rectangleBandeau = bandeau.GetComponent<RectTransform>();
        rectangleBandeau.pivot = new Vector2(0f, 0.5f);
        rectangleBandeau.localScale = new Vector3(0f, 1f, 1f);

        GameObject accent = panneau(objet.transform, "Accent", bleuGlace, new Vector2(0f, 0f), new Vector2(0f, 1f));
        accent.GetComponent<Image>().raycastTarget = false;
        RectTransform rectangleAccent = accent.GetComponent<RectTransform>();
        rectangleAccent.pivot = new Vector2(0f, 0.5f);
        rectangleAccent.sizeDelta = new Vector2(10f, 0f);

        TMP_Text etiquette = titre(objet.transform, "Texte", libelle, 42f, TextAlignmentOptions.MidlineLeft, Vector2.zero, Vector2.one);
        etiquette.rectTransform.offsetMin = new Vector2(32f, 0f);
        etiquette.rectTransform.offsetMax = new Vector2(-12f, 0f);

        Button composantBouton = objet.AddComponent<Button>();
        composantBouton.targetGraphic = objet.GetComponent<Image>();
        ColorBlock couleurs = composantBouton.colors;
        couleurs.normalColor = Color.white;
        couleurs.highlightedColor = Color.white;
        couleurs.selectedColor = Color.white;
        couleurs.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        couleurs.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        couleurs.colorMultiplier = 1f;
        composantBouton.colors = couleurs;
        Navigation navigation = composantBouton.navigation;
        navigation.mode = Navigation.Mode.Automatic;
        composantBouton.navigation = navigation;

        EffetBoutonSaints effet = objet.AddComponent<EffetBoutonSaints>();
        effet.bandeau = rectangleBandeau;
        effet.texte = etiquette;
        return composantBouton;
    }

    public static Image image(Transform parent, string nom, Sprite sprite, Vector2 ancreMin, Vector2 ancreMax)
    {
        GameObject objet = new GameObject(nom, typeof(RectTransform), typeof(Image));
        objet.transform.SetParent(parent, false);
        placer(objet.GetComponent<RectTransform>(), ancreMin, ancreMax);
        Image image = objet.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    static void placer(RectTransform rectangle, Vector2 ancreMin, Vector2 ancreMax)
    {
        rectangle.anchorMin = ancreMin;
        rectangle.anchorMax = ancreMax;
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;
    }
}
