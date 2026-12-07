using UnityEngine;
using TMPro;

// Petit texte 3D au-dessus de la tête d'un ennemi : détection, combat, mort
public class RepliqueEnnemi : MonoBehaviour
{
    [Header("Réglages")]
    [SerializeField][Range(1.0f, 5.0f)] private float dureeAffichage = 2.5f;
    [SerializeField][Range(2.0f, 20.0f)] private float delaiMinimumEntreRepliques = 8.0f;
    [SerializeField][Range(0.0f, 1.0f)] private float chanceParSecondeEnCombat = 0.12f;
    [SerializeField][Range(10.0f, 60.0f)] private float distanceMaximaleAffichage = 30.0f;
    [SerializeField][Range(0.0f, 4.0f)] private float hauteurTexte = 0.0f;

    private IntelligenceEnnemi intelligence;
    private Sante sante;
    private Transform joueur;
    private TextMeshPro texteMonde;
    private bool texteIndisponible;
    private bool detectionFaite;
    private bool mortDite;
    private float tempsDerniereReplique = -100.0f;
    private float minuteurAffichage;
    private int dernierIndexDit = -1;

    private void Awake()
    {
        intelligence = GetComponent<IntelligenceEnnemi>();
        sante = GetComponent<Sante>();
    }

    private void Update()
    {
        if (intelligence == null || mortDite) { return; }

        if (GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu) { return; }

        if (sante != null && sante.estMort)
        {
            mortDite = true;
            dire(repliqueDeMort());
            return;
        }

        if (!intelligence.estActif) { return; }

        if (!detectionFaite && intelligence.etatEnnemi != EtatEnnemi.Patrouille)
        {
            detectionFaite = true;
            string[] repliques = repliquesDeCombat();
            dire(intelligence.typeEnnemi == TypeEnnemi.EliteGrandCone ? repliques[0] : choisirReplique(repliques));
            return;
        }

        bool enCombat = (intelligence.etatEnnemi == EtatEnnemi.Poursuite || intelligence.etatEnnemi == EtatEnnemi.Attaque);
        if (enCombat && Time.time - tempsDerniereReplique >= delaiMinimumEntreRepliques)
        {
            if (Random.value < chanceParSecondeEnCombat * Time.deltaTime)
            {
                dire(choisirReplique(repliquesDeCombat()));
            }
        }
    }

    private void LateUpdate()
    {
        if (texteMonde == null || !texteMonde.gameObject.activeSelf) { return; }

        minuteurAffichage -= Time.deltaTime;
        if (minuteurAffichage <= 0.0f)
        {
            texteMonde.gameObject.SetActive(false);
            return;
        }

        Color couleur = texteMonde.color;
        couleur.a = Mathf.Clamp01(minuteurAffichage / 0.5f);
        texteMonde.color = couleur;

        Camera cameraPrincipale = Camera.main;
        if (cameraPrincipale != null)
        {
            texteMonde.transform.rotation = cameraPrincipale.transform.rotation;
        }
    }

    private void dire(string texte)
    {
        if (string.IsNullOrEmpty(texte) || texteIndisponible) { return; }
        if (!joueurEstAssezPres()) { return; }
        if (!preparerLeTexte()) { return; }

        texteMonde.text = texte;
        Color couleur = couleurDuType();
        couleur.a = 1.0f;
        texteMonde.color = couleur;
        texteMonde.gameObject.SetActive(true);

        minuteurAffichage = dureeAffichage;
        tempsDerniereReplique = Time.time;
    }

    private bool joueurEstAssezPres()
    {
        if (joueur == null)
        {
            GameObject objetJoueur = GameObject.FindGameObjectWithTag("Player");
            if (objetJoueur != null) { joueur = objetJoueur.transform; }
        }
        if (joueur == null) { return true; }
        return Vector3.Distance(transform.position, joueur.position) <= distanceMaximaleAffichage;
    }

    // Crée le texte une seule fois ; sans TMP par défaut, on n'affiche rien
    private bool preparerLeTexte()
    {
        if (texteMonde != null) { return true; }

        if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
        {
            texteIndisponible = true;
            return false;
        }

        GameObject objetTexte = new GameObject("RepliqueEnnemi");
        objetTexte.transform.SetParent(transform, false);
        objetTexte.transform.position = transform.position + Vector3.up * hauteurDuType();

        Vector3 echelleParent = transform.lossyScale;
        if (echelleParent.x > 0.001f && echelleParent.y > 0.001f && echelleParent.z > 0.001f)
        {
            objetTexte.transform.localScale = new Vector3(1.0f / echelleParent.x, 1.0f / echelleParent.y, 1.0f / echelleParent.z);
        }

        texteMonde = objetTexte.AddComponent<TextMeshPro>();
        texteMonde.fontSize = 4.0f;
        texteMonde.alignment = TextAlignmentOptions.Center;
        texteMonde.textWrappingMode = TextWrappingModes.Normal;
        texteMonde.overflowMode = TextOverflowModes.Overflow;
        texteMonde.fontStyle = FontStyles.Bold;
        texteMonde.outlineWidth = 0.25f;
        texteMonde.outlineColor = new Color32(0, 0, 0, 255);
        texteMonde.rectTransform.sizeDelta = new Vector2(6.0f, 1.5f);

        objetTexte.SetActive(false);
        return true;
    }

    private float hauteurDuType()
    {
        if (hauteurTexte > 0.0f) { return hauteurTexte; }

        switch (intelligence.typeEnnemi)
        {
            case TypeEnnemi.ConeTueur: return 1.5f;
            case TypeEnnemi.ColBleu: return 2.4f;
            case TypeEnnemi.EliteGrandCone: return 2.7f;
            default: return 2.3f;
        }
    }

    private Color couleurDuType()
    {
        switch (intelligence.typeEnnemi)
        {
            case TypeEnnemi.ConeTueur: return new Color(1.0f, 0.85f, 0.4f);
            case TypeEnnemi.EliteGrandCone: return new Color(1.0f, 0.48f, 0.1f);
            default: return Color.white;
        }
    }

    private string choisirReplique(string[] repliques)
    {
        if (repliques == null || repliques.Length == 0) { return null; }

        int index = Random.Range(0, repliques.Length);
        if (repliques.Length > 1 && index == dernierIndexDit) { index = (index + 1) % repliques.Length; }
        dernierIndexDit = index;
        return repliques[index];
    }

    private string repliqueDeMort()
    {
        switch (intelligence.typeEnnemi)
        {
            case TypeEnnemi.DeneigeurZombie: return "Enfin… la retraite…";
            case TypeEnnemi.ColBleu: return "J'vais faire un grief…";
            case TypeEnnemi.InspecteurSAAQ: return "Mon… quota…";
            default: return "*crrrrac*";
        }
    }

    private string[] repliquesDeCombat()
    {
        switch (intelligence.typeEnnemi)
        {
            case TypeEnnemi.DeneigeurZombie:
                return new string[] { "Déneiiiiiger…", "Pelle… pelle…", "Ta voiture… est… sur… mon… trottoir…", "Remorquage… 450 piasses…" };

            case TypeEnnemi.ColBleu:
                return new string[] { "C'est pas ma job!", "Pause syndicale!", "Remplis un formulaire, on t'en reparle en mars!", "Je travaille pas, mais je t'arrête pareil!", "Toi, tu vas finir comme mon chantier : jamais!" };

            case TypeEnnemi.InspecteurSAAQ:
                return new string[] { "Votre permis est expiré depuis 2031!", "Prenez un numéro!", "Contravention!", "Ça, c'est un 3 points d'inaptitude! Pis un 4! Pis un 5!", "Zone de remorquage!", "Vous avez le droit de garder le silence… pis de payer." };

            case TypeEnnemi.EliteGrandCone:
                return new string[] { "Le Grand Cône voit tout!", "T'es fini, Président! Ton mandat expire!", "J'ai trois diplômes en ralentissement de circulation!" };

            default:
                return new string[] { "*couic*", "*crrrrac*" };
        }
    }
}
