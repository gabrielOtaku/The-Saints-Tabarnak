using UnityEngine;

public enum TypeArme { MainsNues, BatteSaumon, BatonHockey, PelleANeige, Pistolet, FusilAPompe, Mitraillette, LanceCones, CanonASlush }

// Armes possédées, arme équipée et munitions. À mettre sur JoueurPrincipal.
public class SystemeArmes : MonoBehaviour
{
    public static SystemeArmes instance;

    public TypeArme armeEquipee = TypeArme.MainsNues;
    [Tooltip("Index = valeur de l'enum (0 = mains nues, laissé vide). Enfants de la main droite")]
    public GameObject[] modelesArmes = new GameObject[9];
    [Tooltip("Cône orange du lance-cônes (optionnel : un cône est créé par code s'il manque)")]
    public GameObject prefabCone;

    [Header("Batte-saumon sauvage")]
    [SerializeField] private float degatsBatte = 22f;
    [SerializeField] private float porteeBatte = 1.8f;

    [Header("Bâton de hockey")]
    [SerializeField] private float degatsBaton = 35f;
    [SerializeField] private float porteeBaton = 1.8f;
    [SerializeField] private int prixBaton = 150;

    [Header("Pelle à neige")]
    [SerializeField] private float degatsPelle = 55f;
    [SerializeField] private float porteePelle = 2f;
    [SerializeField] private int prixPelle = 250;

    [Header("Pistolet")]
    [SerializeField] private float degatsPistolet = 15f;
    [SerializeField] private float porteePistolet = 60f;
    [SerializeField] private int tailleChargeurPistolet = 12;
    [SerializeField] private int prixPistolet = 300;
    [SerializeField] private int prixChargeurPistolet = 40;

    [Header("Fusil à pompe")]
    [SerializeField] private float degatsParPlomb = 10f;
    [SerializeField] private int nombreDePlombs = 6;
    [SerializeField] private float angleDuCone = 8f;
    [SerializeField] private float porteeFusil = 18f;
    [SerializeField] private int tailleChargeurFusil = 6;
    [SerializeField] private int prixFusil = 900;
    [SerializeField] private int prixChargeurFusil = 60;

    [Header("Mitraillette")]
    [SerializeField] private float degatsMitraillette = 9f;
    [SerializeField] private float porteeMitraillette = 50f;
    [SerializeField] private int tailleChargeurMitraillette = 30;
    [SerializeField] private int prixMitraillette = 1400;
    [SerializeField] private int prixChargeurMitraillette = 90;

    [Header("Lance-cônes")]
    [SerializeField] private float degatsCone = 60f;
    [SerializeField] private float rayonExplosionCone = 3f;
    [SerializeField] private int tailleChargeurCones = 4;
    [SerializeField] private int prixLanceCones = 2000;
    [SerializeField] private int prixChargeurCones = 120;

    [Header("Canon à slush")]
    [SerializeField] private float degatsSlushParTick = 4f;
    [SerializeField] private float porteeSlush = 8f;
    [SerializeField] private float angleDuJetSlush = 15f;
    [SerializeField] private int tailleReservoirSlush = 100;
    [SerializeField] private int prixSlush = 1600;
    [SerializeField] private int prixReservoirSlush = 100;

    [Header("Réserve")]
    [SerializeField] [Range(1, 10)] private int chargeursMaximumEnReserve = 5;
    [SerializeField] [Range(0, 5)] private int chargeursOffertsALAchat = 2;

    private const int nombreDeTypes = 9;
    private bool[] armesPossedees = new bool[nombreDeTypes];
    private int[] ballesDansLeChargeur = new int[nombreDeTypes];
    private int[] ballesEnReserve = new int[nombreDeTypes];
    private Animator animateur;
    private Sante santeJoueur;

    private void Awake()
    {
        instance = this;
        if (modelesArmes == null || modelesArmes.Length < nombreDeTypes)
        {
            modelesArmes = new GameObject[nombreDeTypes];
        }
    }

    private void Start()
    {
        santeJoueur = GetComponent<Sante>();
        synchroniserAnimateur();
    }

    private void Update()
    {
        if (!entreeAutorisee())
        {
            return;
        }

        for (int index = 1; index < nombreDeTypes; index++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + index - 1) && possedeArme((TypeArme)index))
            {
                equiperArme((TypeArme)index);
            }
        }

        float molette = Input.GetAxis("Mouse ScrollWheel");
        if (!Input.GetKey(KeyCode.M))
        {
            if (molette > 0.01f)
            {
                changerArmeAvecMolette(1);
            }
            else if (molette < -0.01f)
            {
                changerArmeAvecMolette(-1);
            }
        }
    }

    private bool entreeAutorisee()
    {
        if (GestionnaireJeu.instance != null && (GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu || GestionnaireJeu.instance.interfaceOuverte))
        {
            return false;
        }
        if (Time.timeScale == 0f)
        {
            return false;
        }
        if (santeJoueur != null && santeJoueur.estMort)
        {
            return false;
        }
        return true;
    }

    // Passe à l'arme possédée suivante (sens 1) ou précédente (sens -1), mains nues comprises
    private void changerArmeAvecMolette(int sens)
    {
        int index = (int)armeEquipee;
        for (int essai = 0; essai < nombreDeTypes; essai++)
        {
            index = (index + sens + nombreDeTypes) % nombreDeTypes;
            if (possedeArme((TypeArme)index))
            {
                equiperArme((TypeArme)index);
                return;
            }
        }
    }

    public bool possedeArme(TypeArme type)
    {
        if (type == TypeArme.MainsNues)
        {
            return true;
        }
        return armesPossedees[(int)type];
    }

    public void ajouterArme(TypeArme type)
    {
        if (type == TypeArme.MainsNues || armesPossedees[(int)type])
        {
            return;
        }
        armesPossedees[(int)type] = true;

        int tailleChargeur = tailleDuChargeur(type);
        ballesDansLeChargeur[(int)type] = tailleChargeur;
        ballesEnReserve[(int)type] = tailleChargeur * chargeursOffertsALAchat;
    }

    public void equiperArme(TypeArme type)
    {
        if (!possedeArme(type))
        {
            return;
        }
        armeEquipee = type;
        synchroniserAnimateur();
    }

    // Envoie l'arme à l'Animator et n'affiche que le modèle de l'arme équipée
    public void synchroniserAnimateur()
    {
        animateur = GetComponentInChildren<Animator>();
        if (animateur != null)
        {
            int typeAnimation = typeAnimationArme(armeEquipee);
            animateur.SetInteger("TypeArme", typeAnimation);
            animateur.SetBool("Arme", typeAnimation >= 2);
        }

        if (modelesArmes == null)
        {
            return;
        }
        for (int index = 0; index < modelesArmes.Length; index++)
        {
            if (modelesArmes[index] != null)
            {
                modelesArmes[index].SetActive(index == (int)armeEquipee);
            }
        }
    }

    // Valeur du paramètre Animator TypeArme : 0 mains nues, 1 mêlée, 2 pistolet, 3 arme longue
    public int typeAnimationArme(TypeArme type)
    {
        switch (type)
        {
            case TypeArme.BatteSaumon:
            case TypeArme.BatonHockey:
            case TypeArme.PelleANeige:
                return 1;
            case TypeArme.Pistolet:
                return 2;
            case TypeArme.FusilAPompe:
            case TypeArme.Mitraillette:
            case TypeArme.LanceCones:
            case TypeArme.CanonASlush:
                return 3;
            default:
                return 0;
        }
    }

    public bool armeUtiliseDesMunitions(TypeArme type)
    {
        return tailleDuChargeur(type) > 0;
    }

    public bool armeEstDeMelee(TypeArme type)
    {
        return type == TypeArme.BatteSaumon || type == TypeArme.BatonHockey || type == TypeArme.PelleANeige;
    }

    // La batte-saumon est donnée par la mission 1, elle n'est jamais en vente
    public bool armeEstEnVente(TypeArme type)
    {
        return type != TypeArme.MainsNues && type != TypeArme.BatteSaumon;
    }

    public int munitionsActuelles()
    {
        return ballesDansLeChargeur[(int)armeEquipee];
    }

    public int munitionsMaximum()
    {
        return tailleDuChargeur(armeEquipee);
    }

    public int munitionsEnReserve(TypeArme type)
    {
        return ballesEnReserve[(int)type];
    }

    public int reserveMaximum(TypeArme type)
    {
        return tailleDuChargeur(type) * chargeursMaximumEnReserve;
    }

    public void ajouterMunitions(TypeArme type, int quantite)
    {
        if (!armeUtiliseDesMunitions(type) || quantite <= 0)
        {
            return;
        }
        int nouvelleReserve = ballesEnReserve[(int)type] + quantite;
        ballesEnReserve[(int)type] = Mathf.Min(nouvelleReserve, reserveMaximum(type));
    }

    public bool reserveEstPleine(TypeArme type)
    {
        return ballesEnReserve[(int)type] >= reserveMaximum(type);
    }

    // Retire une balle (ou un cône, ou une dose de slush) de l'arme équipée. Faux si c'est vide.
    public bool utiliserMunition()
    {
        if (ballesDansLeChargeur[(int)armeEquipee] <= 0)
        {
            return false;
        }
        ballesDansLeChargeur[(int)armeEquipee] = ballesDansLeChargeur[(int)armeEquipee] - 1;
        return true;
    }

    public bool peutRecharger()
    {
        if (!armeUtiliseDesMunitions(armeEquipee))
        {
            return false;
        }
        return ballesDansLeChargeur[(int)armeEquipee] < tailleDuChargeur(armeEquipee) && ballesEnReserve[(int)armeEquipee] > 0;
    }

    // Remplit le chargeur avec ce qu'il y a en réserve
    public void remplirChargeur()
    {
        int index = (int)armeEquipee;
        int manque = tailleDuChargeur(armeEquipee) - ballesDansLeChargeur[index];
        int ajoutees = Mathf.Min(manque, ballesEnReserve[index]);
        ballesDansLeChargeur[index] = ballesDansLeChargeur[index] + ajoutees;
        ballesEnReserve[index] = ballesEnReserve[index] - ajoutees;
    }

    public int tailleDuChargeur(TypeArme type)
    {
        switch (type)
        {
            case TypeArme.Pistolet:
                return tailleChargeurPistolet;
            case TypeArme.FusilAPompe:
                return tailleChargeurFusil;
            case TypeArme.Mitraillette:
                return tailleChargeurMitraillette;
            case TypeArme.LanceCones:
                return tailleChargeurCones;
            case TypeArme.CanonASlush:
                return tailleReservoirSlush;
            default:
                return 0;
        }
    }

    public int prixDuChargeur(TypeArme type)
    {
        switch (type)
        {
            case TypeArme.Pistolet:
                return prixChargeurPistolet;
            case TypeArme.FusilAPompe:
                return prixChargeurFusil;
            case TypeArme.Mitraillette:
                return prixChargeurMitraillette;
            case TypeArme.LanceCones:
                return prixChargeurCones;
            case TypeArme.CanonASlush:
                return prixReservoirSlush;
            default:
                return 0;
        }
    }

    public string nomArme(TypeArme type)
    {
        switch (type)
        {
            case TypeArme.BatteSaumon:
                return "Batte-saumon sauvage";
            case TypeArme.BatonHockey:
                return "Bâton de hockey";
            case TypeArme.PelleANeige:
                return "Pelle à neige";
            case TypeArme.Pistolet:
                return "Pistolet";
            case TypeArme.FusilAPompe:
                return "Fusil à pompe";
            case TypeArme.Mitraillette:
                return "Mitraillette";
            case TypeArme.LanceCones:
                return "Lance-cônes";
            case TypeArme.CanonASlush:
                return "Canon à slush";
            default:
                return "Mains nues";
        }
    }

    // Le premier pistolet est offert par Ti-Guy, ensuite il coûte le prix normal
    public int prixArme(TypeArme type)
    {
        switch (type)
        {
            case TypeArme.BatonHockey:
                return prixBaton;
            case TypeArme.PelleANeige:
                return prixPelle;
            case TypeArme.Pistolet:
                if (MagasinArmes.instance != null && !MagasinArmes.instance.premierAchatFait)
                {
                    return 0;
                }
                return prixPistolet;
            case TypeArme.FusilAPompe:
                return prixFusil;
            case TypeArme.Mitraillette:
                return prixMitraillette;
            case TypeArme.LanceCones:
                return prixLanceCones;
            case TypeArme.CanonASlush:
                return prixSlush;
            default:
                return 0;
        }
    }

    // Dégâts d'un coup, d'une balle, d'un plomb, d'un cône (explosion) ou d'un tick de slush
    public float degatsArme(TypeArme type)
    {
        switch (type)
        {
            case TypeArme.BatteSaumon:
                return degatsBatte;
            case TypeArme.BatonHockey:
                return degatsBaton;
            case TypeArme.PelleANeige:
                return degatsPelle;
            case TypeArme.Pistolet:
                return degatsPistolet;
            case TypeArme.FusilAPompe:
                return degatsParPlomb;
            case TypeArme.Mitraillette:
                return degatsMitraillette;
            case TypeArme.LanceCones:
                return degatsCone;
            case TypeArme.CanonASlush:
                return degatsSlushParTick;
            default:
                return 0f;
        }
    }

    public float porteeArme(TypeArme type)
    {
        switch (type)
        {
            case TypeArme.BatteSaumon:
                return porteeBatte;
            case TypeArme.BatonHockey:
                return porteeBaton;
            case TypeArme.PelleANeige:
                return porteePelle;
            case TypeArme.Pistolet:
                return porteePistolet;
            case TypeArme.FusilAPompe:
                return porteeFusil;
            case TypeArme.Mitraillette:
                return porteeMitraillette;
            case TypeArme.CanonASlush:
                return porteeSlush;
            default:
                return 0f;
        }
    }

    public int nombreDePlombsDuFusil()
    {
        return nombreDePlombs;
    }

    public float angleDuConeDuFusil()
    {
        return angleDuCone;
    }

    public float rayonExplosionDuCone()
    {
        return rayonExplosionCone;
    }

    public float angleDuJetDeSlush()
    {
        return angleDuJetSlush;
    }

    public string descriptionArme(TypeArme type)
    {
        switch (type)
        {
            case TypeArme.BatteSaumon:
                return "Objet bogué de la Matrice : un saumon qui a glitché hors d'une texture de poissonnerie. Hitbox douteuse, efficacité confirmée. " + degatsBatte + " dégâts, mêlée rapide.";
            case TypeArme.BatonHockey:
                return "Mêlée : " + degatsBaton + " dégâts, coup large, portée " + porteeBaton + " m.";
            case TypeArme.PelleANeige:
                return "Mêlée lourde et lente : " + degatsPelle + " dégâts, repousse l'ennemi.";
            case TypeArme.Pistolet:
                return degatsPistolet + " dégâts, chargeur de " + tailleChargeurPistolet + " balles.";
            case TypeArme.FusilAPompe:
                return nombreDePlombs + " plombs de " + degatsParPlomb + " dégâts, portée " + porteeFusil + " m, " + tailleChargeurFusil + " cartouches.";
            case TypeArme.Mitraillette:
                return "Automatique (maintiens le clic) : " + degatsMitraillette + " dégâts par balle, chargeur de " + tailleChargeurMitraillette + ". Plus tu tires, plus ça s'éparpille.";
            case TypeArme.LanceCones:
                return "Tire un cône orange qui explose : " + degatsCone + " dégâts sur " + rayonExplosionCone + " m, " + tailleChargeurCones + " cônes. Vengeance ironique.";
            case TypeArme.CanonASlush:
                return "Jet continu sur " + porteeSlush + " m : ralentit les ennemis et gèle les ambitions. Réservoir de " + tailleReservoirSlush + ".";
            default:
                return "Poing et pied. Gratuit, comme les conseils de ton beau-frère.";
        }
    }
}
