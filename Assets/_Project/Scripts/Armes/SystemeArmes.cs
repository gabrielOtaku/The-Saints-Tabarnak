using UnityEngine;

public enum TypeArme { MainsNues, BatonHockey, Pistolet, FusilAPompe }

// Armes possédées, arme équipée et munitions. À mettre sur JoueurPrincipal.
public class SystemeArmes : MonoBehaviour
{
    public static SystemeArmes instance;

    public TypeArme armeEquipee = TypeArme.MainsNues;
    [Tooltip("Index = valeur de l'enum (0 = mains nues, laissé vide). Enfants de la main droite")]
    public GameObject[] modelesArmes = new GameObject[4];

    [Header("Bâton de hockey")]
    [SerializeField] private float degatsBaton = 35f;
    [SerializeField] private float porteeBaton = 1.8f;
    [SerializeField] private int prixBaton = 150;

    [Header("Pistolet")]
    [SerializeField] private float degatsPistolet = 15f;
    [SerializeField] private float porteePistolet = 60f;
    [SerializeField] private int tailleChargeurPistolet = 12;
    [SerializeField] private int prixPistolet = 300;
    [SerializeField] private int prixChargeurPistolet = 40;

    [Header("Fusil à pompe")]
    [SerializeField] private float degatsParPlomb = 12f;
    [SerializeField] private int nombreDePlombs = 6;
    [SerializeField] private float angleDuCone = 8f;
    [SerializeField] private float porteeFusil = 18f;
    [SerializeField] private int tailleChargeurFusil = 6;
    [SerializeField] private int prixFusil = 900;
    [SerializeField] private int prixChargeurFusil = 60;

    [Header("Réserve")]
    [SerializeField] [Range(1, 10)] private int chargeursMaximumEnReserve = 5;
    [SerializeField] [Range(0, 5)] private int chargeursOffertsALAchat = 2;

    private bool[] armesPossedees = new bool[4];
    private int[] ballesDansLeChargeur = new int[4];
    private int[] ballesEnReserve = new int[4];
    private Animator animateur;
    private Sante santeJoueur;

    private void Awake()
    {
        instance = this;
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
        for (int index = 0; index < 4; index++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + index) && possedeArme((TypeArme)index))
            {
                equiperArme((TypeArme)index);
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
            animateur.SetInteger("TypeArme", (int)armeEquipee);
            animateur.SetBool("Arme", (int)armeEquipee >= (int)TypeArme.Pistolet);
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

    public bool armeUtiliseDesMunitions(TypeArme type)
    {
        return type == TypeArme.Pistolet || type == TypeArme.FusilAPompe;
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

    // Retire une balle du chargeur de l'arme équipée. Faux s'il est vide.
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
        if (type == TypeArme.Pistolet)
        {
            return tailleChargeurPistolet;
        }
        if (type == TypeArme.FusilAPompe)
        {
            return tailleChargeurFusil;
        }
        return 0;
    }

    public int prixDuChargeur(TypeArme type)
    {
        if (type == TypeArme.Pistolet)
        {
            return prixChargeurPistolet;
        }
        if (type == TypeArme.FusilAPompe)
        {
            return prixChargeurFusil;
        }
        return 0;
    }

    public string nomArme(TypeArme type)
    {
        if (type == TypeArme.BatonHockey)
        {
            return "Bâton de hockey";
        }
        if (type == TypeArme.Pistolet)
        {
            return "Pistolet";
        }
        if (type == TypeArme.FusilAPompe)
        {
            return "Fusil à pompe";
        }
        return "Mains nues";
    }

    // Le premier pistolet est offert par Ti-Guy, ensuite il coûte le prix normal
    public int prixArme(TypeArme type)
    {
        if (type == TypeArme.BatonHockey)
        {
            return prixBaton;
        }
        if (type == TypeArme.Pistolet)
        {
            if (MagasinArmes.instance != null && !MagasinArmes.instance.premierAchatFait)
            {
                return 0;
            }
            return prixPistolet;
        }
        if (type == TypeArme.FusilAPompe)
        {
            return prixFusil;
        }
        return 0;
    }

    // Dégâts d'un coup, d'une balle ou d'un seul plomb
    public float degatsArme(TypeArme type)
    {
        if (type == TypeArme.BatonHockey)
        {
            return degatsBaton;
        }
        if (type == TypeArme.Pistolet)
        {
            return degatsPistolet;
        }
        if (type == TypeArme.FusilAPompe)
        {
            return degatsParPlomb;
        }
        return 0f;
    }

    public float porteeArme(TypeArme type)
    {
        if (type == TypeArme.BatonHockey)
        {
            return porteeBaton;
        }
        if (type == TypeArme.Pistolet)
        {
            return porteePistolet;
        }
        if (type == TypeArme.FusilAPompe)
        {
            return porteeFusil;
        }
        return 0f;
    }

    public int nombreDePlombsDuFusil()
    {
        return nombreDePlombs;
    }

    public float angleDuConeDuFusil()
    {
        return angleDuCone;
    }

    public string descriptionArme(TypeArme type)
    {
        if (type == TypeArme.BatonHockey)
        {
            return "Mêlée : " + degatsBaton + " dégâts, coup large, portée " + porteeBaton + " m.";
        }
        if (type == TypeArme.Pistolet)
        {
            return degatsPistolet + " dégâts, chargeur de " + tailleChargeurPistolet + " balles.";
        }
        if (type == TypeArme.FusilAPompe)
        {
            return nombreDePlombs + " plombs de " + degatsParPlomb + " dégâts, portée " + porteeFusil + " m, " + tailleChargeurFusil + " cartouches.";
        }
        return "Poing et pied. Gratuit, comme les conseils de ton beau-frère.";
    }
}
