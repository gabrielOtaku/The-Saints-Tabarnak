using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

// Bouton style Saints Row : un bandeau glisse derrière le texte quand le bouton est survolé ou sélectionné
public class EffetBoutonSaints : MonoBehaviour
{
    [Header("Éléments")]
    public RectTransform bandeau;
    public TMP_Text texte;

    [Header("Réglages")]
    public Color couleurTexteNormal = Color.white;
    public Color couleurTexteActif = new Color(0.04f, 0.04f, 0.07f);
    public float decalageTexte = 24f;
    public float vitesse = 7f;

    private float progression;
    private Vector2 positionDepartTexte;
    private bool positionDepartMemorisee;
    private Vector3 dernierePositionSouris;

    private void OnEnable()
    {
        progression = 0f;
        appliquer();
    }

    private void Update()
    {
        bool actif = estActif();
        float cible = actif ? 1f : 0f;
        progression = Mathf.MoveTowards(progression, cible, vitesse * Time.unscaledDeltaTime);
        appliquer();
    }

    // La souris sélectionne le bouton qu'elle survole, pour qu'il n'y ait jamais deux boutons allumés
    private bool estActif()
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        bool sourisBougee = Input.mousePosition != dernierePositionSouris;
        dernierePositionSouris = Input.mousePosition;

        RectTransform rectangle = GetComponent<RectTransform>();
        bool sourisDessus = rectangle != null && RectTransformUtility.RectangleContainsScreenPoint(rectangle, Input.mousePosition, null);
        if (sourisDessus && sourisBougee && EventSystem.current.currentSelectedGameObject != gameObject)
        {
            EventSystem.current.SetSelectedGameObject(gameObject);
        }

        return EventSystem.current.currentSelectedGameObject == gameObject;
    }

    private void appliquer()
    {
        float progressionLissee = progression * progression * (3f - 2f * progression);

        if (bandeau != null)
        {
            bandeau.localScale = new Vector3(progressionLissee, 1f, 1f);
        }

        if (texte != null)
        {
            RectTransform rectangleTexte = texte.rectTransform;
            if (!positionDepartMemorisee)
            {
                positionDepartTexte = rectangleTexte.anchoredPosition;
                positionDepartMemorisee = true;
            }
            rectangleTexte.anchoredPosition = positionDepartTexte + new Vector2(decalageTexte * progressionLissee, 0f);
            texte.color = Color.Lerp(couleurTexteNormal, couleurTexteActif, progressionLissee);
        }
    }
}
