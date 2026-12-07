using UnityEngine;
using UnityEngine.UI;

// Construit le réticule au centre de l'écran : 4 barres, un point et un X de touche
public static class ConstructeurReticule
{
    public static void construire(Transform canvas)
    {
        Transform ancien = canvas.Find("Reticule");
        if (ancien != null) { Object.DestroyImmediate(ancien.gameObject); }

        GameObject racine = new GameObject("Reticule", typeof(RectTransform), typeof(CanvasGroup));
        racine.transform.SetParent(canvas, false);
        RectTransform zone = racine.GetComponent<RectTransform>();
        zone.anchorMin = new Vector2(0.5f, 0.5f);
        zone.anchorMax = new Vector2(0.5f, 0.5f);
        zone.sizeDelta = new Vector2(120f, 120f);
        CanvasGroup groupe = racine.GetComponent<CanvasGroup>();
        groupe.blocksRaycasts = false;
        groupe.interactable = false;

        Reticule reticule = racine.AddComponent<Reticule>();
        reticule.barreHaut = creerBarre(racine.transform, "BarreHaut", new Vector2(3f, 12f), 0f, Vector2.zero).rectTransform;
        reticule.barreBas = creerBarre(racine.transform, "BarreBas", new Vector2(3f, 12f), 0f, Vector2.zero).rectTransform;
        reticule.barreGauche = creerBarre(racine.transform, "BarreGauche", new Vector2(12f, 3f), 0f, Vector2.zero).rectTransform;
        reticule.barreDroite = creerBarre(racine.transform, "BarreDroite", new Vector2(12f, 3f), 0f, Vector2.zero).rectTransform;
        reticule.pointCentral = creerBarre(racine.transform, "Point", new Vector2(4f, 4f), 0f, Vector2.zero);

        GameObject marqueur = new GameObject("MarqueurTouche", typeof(RectTransform));
        marqueur.transform.SetParent(racine.transform, false);
        reticule.marqueurTouche = marqueur.GetComponent<RectTransform>();
        reticule.marqueurTouche.sizeDelta = new Vector2(60f, 60f);
        Image[] branches = new Image[4];
        float[] angles = { 45f, 135f, 225f, 315f };
        for (int index = 0; index < 4; index++)
        {
            float radians = angles[index] * Mathf.Deg2Rad;
            Vector2 position = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * 13f;
            branches[index] = creerBarre(marqueur.transform, "Branche_" + index, new Vector2(3f, 10f), angles[index] + 90f, position);
        }
        reticule.imagesDuMarqueur = branches;
    }

    private static Image creerBarre(Transform parent, string nom, Vector2 taille, float angle, Vector2 position)
    {
        GameObject objet = new GameObject(nom, typeof(RectTransform), typeof(Image), typeof(Outline));
        objet.transform.SetParent(parent, false);
        RectTransform zone = objet.GetComponent<RectTransform>();
        zone.anchorMin = new Vector2(0.5f, 0.5f);
        zone.anchorMax = new Vector2(0.5f, 0.5f);
        zone.sizeDelta = taille;
        zone.anchoredPosition = position;
        zone.localRotation = Quaternion.Euler(0f, 0f, angle);
        Image image = objet.GetComponent<Image>();
        image.color = Color.white;
        image.raycastTarget = false;
        Outline contour = objet.GetComponent<Outline>();
        contour.effectColor = new Color(0f, 0f, 0f, 0.8f);
        contour.effectDistance = new Vector2(1f, -1f);
        return image;
    }
}
