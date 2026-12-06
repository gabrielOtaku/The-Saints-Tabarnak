using UnityEngine;
using UnityEngine.AI;

// Animation procédurale du cône : on bouge seulement l'enfant visuel (en local), jamais la racine.
public class AnimationCone : MonoBehaviour
{
    [Header("Visuel (trouvé tout seul si vide)")]
    [SerializeField] private Transform visuel;

    [Header("Marche")]
    [SerializeField][Range(0.0f, 0.4f)] private float hauteurDuSaut = 0.14f;
    [SerializeField][Range(0.0f, 20.0f)] private float angleDandinement = 9.0f;
    [SerializeField][Range(0.0f, 20.0f)] private float inclinaisonAvant = 7.0f;
    [SerializeField][Range(0.0f, 25.0f)] private float inclinaisonVirage = 12.0f;
    [SerializeField] private float vitesseDeReference = 3.5f;

    [Header("Attaque")]
    [SerializeField][Range(0.0f, 40.0f)] private float angleElanArriere = 22.0f;
    [SerializeField][Range(0.0f, 1.0f)] private float reculElan = 0.2f;
    [SerializeField][Range(0.0f, 50.0f)] private float angleBondAvant = 30.0f;
    [SerializeField][Range(0.0f, 1.0f)] private float distanceBond = 0.35f;
    [SerializeField][Range(0.1f, 0.6f)] private float dureeDuBond = 0.3f;

    [Header("Coup reçu et mort")]
    [SerializeField][Range(0.1f, 1.0f)] private float dureeTremblement = 0.4f;
    [SerializeField][Range(0.2f, 2.0f)] private float dureeChute = 0.7f;
    [SerializeField][Range(0.0f, 1.0f)] private float hauteurCouche = 0.25f;

    private IntelligenceEnnemi intelligence;
    private Sante sante;
    private NavMeshAgent agentNavigation;

    private Vector3 positionLocaleDepart;
    private Quaternion rotationLocaleDepart;

    private float vitesseLissee;
    private float phaseDePas;
    private float dernierAngleRacine;
    private float vitesseDeVirageLissee;

    private float dernierePointsDeVie;
    private float tempsTremblement;

    private bool etaitEnAttaque;
    private float tempsPreparation;
    private float tempsBond;
    private float inclinaisonAttaque;
    private float decalageAttaque;

    private float tempsChute;
    private float sensChute = 1.0f;

    private void Awake()
    {
        intelligence = GetComponent<IntelligenceEnnemi>();
        sante = GetComponent<Sante>();
        agentNavigation = GetComponent<NavMeshAgent>();

        if (visuel == null) { visuel = trouverLeVisuel(); }

        if (visuel == null)
        {
            Debug.LogWarning("AnimationCone : aucun enfant avec un Renderer trouvé sur " + gameObject.name);
            enabled = false;
            return;
        }

        positionLocaleDepart = visuel.localPosition;
        rotationLocaleDepart = visuel.localRotation;
        dernierAngleRacine = transform.eulerAngles.y;
        sensChute = (Random.value < 0.5f) ? 1.0f : -1.0f;
        phaseDePas = Random.Range(0.0f, Mathf.PI * 2.0f);

        dernierePointsDeVie = -1.0f;
    }

    // Le premier enfant direct qui contient un Renderer
    private Transform trouverLeVisuel()
    {
        foreach (Transform enfant in transform)
        {
            if (enfant.GetComponentInChildren<Renderer>() != null) { return enfant; }
        }
        return null;
    }

    private void LateUpdate()
    {
        if (visuel == null) { return; }

        float duree = Time.deltaTime;
        float inclinaisonAvantTotale = 0.0f;
        float rotationRoulisTotale = 0.0f;
        Vector3 decalage = Vector3.zero;

        if (sante != null && sante.estMort)
        {
            animerLaMort(duree);
            return;
        }

        bool aEteTouche = detecterCoupRecu();
        mettreAJourVitesse(duree);
        float intensite = Mathf.Clamp01(vitesseLissee / Mathf.Max(0.1f, vitesseDeReference));

        // Sautillement et dandinement : un pas = un petit bond
        if (duree > 0.0f)
        {
            float frequence = Mathf.Lerp(1.6f, 3.4f, intensite);
            phaseDePas += duree * frequence * Mathf.PI * 2.0f;
        }
        float bond = Mathf.Abs(Mathf.Sin(phaseDePas * 0.5f));
        decalage.y = bond * hauteurDuSaut * intensite;
        rotationRoulisTotale += Mathf.Sin(phaseDePas * 0.5f) * angleDandinement * intensite;
        inclinaisonAvantTotale += inclinaisonAvant * intensite;

        // Respiration quand il est presque immobile
        decalage.y += Mathf.Sin(Time.time * 2.0f + phaseDePas) * 0.01f * (1.0f - intensite);

        rotationRoulisTotale += calculerInclinaisonDeVirage(duree);
        mettreAJourAttaque(duree, aEteTouche);
        inclinaisonAvantTotale += inclinaisonAttaque;
        decalage.z += decalageAttaque;

        // Tremblement quand il est touché
        if (tempsTremblement > 0.0f)
        {
            tempsTremblement -= duree;
            float force = Mathf.Clamp01(tempsTremblement / dureeTremblement);
            decalage += new Vector3(Random.Range(-1.0f, 1.0f), 0.0f, Random.Range(-1.0f, 1.0f)) * 0.06f * force;
            rotationRoulisTotale += Mathf.Sin(Time.time * 70.0f) * 10.0f * force;
            inclinaisonAvantTotale -= 14.0f * force;
        }

        visuel.localPosition = positionLocaleDepart + decalage;
        visuel.localRotation = rotationLocaleDepart * Quaternion.Euler(inclinaisonAvantTotale, 0.0f, rotationRoulisTotale);
    }

    private void mettreAJourVitesse(float duree)
    {
        float vitesseActuelle = 0.0f;
        if (agentNavigation != null && agentNavigation.enabled) { vitesseActuelle = agentNavigation.velocity.magnitude; }
        vitesseLissee = Mathf.Lerp(vitesseLissee, vitesseActuelle, 1.0f - Mathf.Exp(-10.0f * duree));
    }

    // Penche le cône du côté où il tourne
    private float calculerInclinaisonDeVirage(float duree)
    {
        float angleRacine = transform.eulerAngles.y;
        if (duree > 0.0f)
        {
            float vitesseDeVirage = Mathf.DeltaAngle(dernierAngleRacine, angleRacine) / duree;
            vitesseDeVirageLissee = Mathf.Lerp(vitesseDeVirageLissee, vitesseDeVirage, 1.0f - Mathf.Exp(-8.0f * duree));
        }
        dernierAngleRacine = angleRacine;

        return Mathf.Clamp(-vitesseDeVirageLissee * 0.1f, -inclinaisonVirage, inclinaisonVirage);
    }

    // Élan vers l'arrière pendant la préparation, puis bond vers l'avant au moment du coup
    private void mettreAJourAttaque(float duree, bool aEteTouche)
    {
        bool enAttaque = (intelligence != null && intelligence.etatEnnemi == EtatEnnemi.Attaque);

        if (aEteTouche)
        {
            tempsBond = 0.0f;
            tempsPreparation = 0.0f;
        }
        else if (enAttaque)
        {
            tempsPreparation += duree;
        }
        else if (etaitEnAttaque)
        {
            tempsBond = dureeDuBond;
            tempsPreparation = 0.0f;
        }
        etaitEnAttaque = enAttaque;

        float inclinaisonVoulue = 0.0f;
        float decalageVoulu = 0.0f;

        if (enAttaque)
        {
            float progression = Mathf.Clamp01(tempsPreparation / 0.45f);
            inclinaisonVoulue = -angleElanArriere * progression;
            decalageVoulu = -reculElan * progression;
        }
        else if (tempsBond > 0.0f)
        {
            tempsBond -= duree;
            inclinaisonVoulue = angleBondAvant;
            decalageVoulu = distanceBond;
        }

        float lissage = 1.0f - Mathf.Exp(-18.0f * duree);
        inclinaisonAttaque = Mathf.Lerp(inclinaisonAttaque, inclinaisonVoulue, lissage);
        decalageAttaque = Mathf.Lerp(decalageAttaque, decalageVoulu, lissage);
    }

    // Une baisse de vie déclenche le tremblement
    private bool detecterCoupRecu()
    {
        if (sante == null) { return false; }

        // La vie est fixée par IntelligenceEnnemi au Start : on mémorise la première valeur lue
        if (dernierePointsDeVie < 0.0f)
        {
            dernierePointsDeVie = sante.pointsDeVieActuels;
            return false;
        }

        bool aEteTouche = sante.pointsDeVieActuels < dernierePointsDeVie - 0.01f;
        dernierePointsDeVie = sante.pointsDeVieActuels;
        if (aEteTouche) { tempsTremblement = dureeTremblement; }
        return aEteTouche;
    }

    // Le cône bascule sur le côté et rebondit un peu
    private void animerLaMort(float duree)
    {
        tempsChute += duree;

        float progression = Mathf.Clamp01(tempsChute / dureeChute);
        float progressionRapide = 1.0f - (1.0f - progression) * (1.0f - progression);
        float angleChute = 90.0f * progressionRapide;

        float tempsApresImpact = Mathf.Max(0.0f, tempsChute - dureeChute);
        float rebond = Mathf.Exp(-tempsApresImpact * 7.0f) * Mathf.Sin(tempsApresImpact * 22.0f) * 5.0f;

        Vector3 decalage = new Vector3(0.0f, hauteurCouche * progressionRapide, 0.0f);
        visuel.localPosition = positionLocaleDepart + decalage;
        visuel.localRotation = rotationLocaleDepart * Quaternion.Euler(0.0f, 0.0f, sensChute * (angleChute + rebond));
    }
}
