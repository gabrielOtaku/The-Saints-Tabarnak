using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Construit le bandeau d'annonce des pouvoirs sur le Canvas
public static class ConstructeurAnnonce
{
    public static void construire(Transform canvas)
    {
        if (canvas == null)
        {
            return;
        }

        Transform ancien = canvas.Find("AnnoncePouvoir");
        if (ancien != null)
        {
            Object.DestroyImmediate(ancien.gameObject);
        }

        GameObject racine = OutilsInterface.panneau(canvas, "AnnoncePouvoir", new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.one);
        CanvasGroup groupe = racine.AddComponent<CanvasGroup>();
        groupe.alpha = 0f;
        groupe.blocksRaycasts = false;
        groupe.interactable = false;

        GameObject flash = OutilsInterface.panneau(racine.transform, "Flash", new Color(1f, 1f, 1f, 0f), Vector2.zero, Vector2.one);
        flash.GetComponent<Image>().raycastTarget = false;

        GameObject bandeau = OutilsInterface.panneauIncline(racine.transform, "Bandeau", new Color(OutilsInterface.violet.r, OutilsInterface.violet.g, OutilsInterface.violet.b, 0.92f), new Vector2(0.18f, 0.74f), new Vector2(0.82f, 0.92f), -3f);
        bandeau.GetComponent<Image>().raycastTarget = false;

        GameObject lisere = OutilsInterface.panneau(bandeau.transform, "Liseré", OutilsInterface.orange, Vector2.zero, new Vector2(1f, 0.05f));
        lisere.GetComponent<Image>().raycastTarget = false;
        GameObject accent = OutilsInterface.panneau(bandeau.transform, "Accent", OutilsInterface.bleuGlace, new Vector2(0f, 0f), new Vector2(0.015f, 1f));
        accent.GetComponent<Image>().raycastTarget = false;

        TMP_Text titre = OutilsInterface.titre(bandeau.transform, "Titre", "SUPER-SAUT DÉBLOQUÉ", 80f, TextAlignmentOptions.Center, new Vector2(0.03f, 0.42f), new Vector2(0.97f, 0.97f));
        titre.enableAutoSizing = true;
        titre.fontSizeMin = 30f;
        titre.fontSizeMax = 90f;
        titre.color = OutilsInterface.blanc;

        TMP_Text description = OutilsInterface.texte(bandeau.transform, "Description", "", 30f, TextAlignmentOptions.Center, new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.42f));
        description.enableAutoSizing = true;
        description.fontSizeMin = 14f;
        description.fontSizeMax = 32f;
        description.color = OutilsInterface.bleuGlace;

        AnnoncePouvoir annonce = racine.AddComponent<AnnoncePouvoir>();
        SerializedObject objetSerialise = new SerializedObject(annonce);
        objetSerialise.FindProperty("bandeau").objectReferenceValue = bandeau.GetComponent<RectTransform>();
        objetSerialise.FindProperty("texteTitre").objectReferenceValue = titre;
        objetSerialise.FindProperty("texteDescription").objectReferenceValue = description;
        objetSerialise.FindProperty("imageFlash").objectReferenceValue = flash.GetComponent<Image>();
        objetSerialise.FindProperty("groupeAffichage").objectReferenceValue = groupe;
        objetSerialise.ApplyModifiedPropertiesWithoutUndo();
    }
}
