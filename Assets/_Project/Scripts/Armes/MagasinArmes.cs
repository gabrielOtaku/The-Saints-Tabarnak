using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Le Sous-sol à Ti-Guy : armurerie avec sa radio CKTB 666. À mettre sur un objet du monde avec un collider trigger.
public class MagasinArmes : MonoBehaviour
{
    public static MagasinArmes instance;

    public bool magasinOuvert;
    public bool premierAchatFait;

    [Header("Interface (boutons trouvés par nom si laissés vides)")]
    public GameObject panneauMagasin;
    public TMP_Text texteArgent;
    public TMP_Text texteDescription;
    [Tooltip("9 cases, index = valeur de TypeArme (mains nues et batte restent vides : elles ne sont pas en vente)")]
    public TMP_Text[] textesArmes = new TMP_Text[9];
    public Button[] boutonsAcheter = new Button[9];
    public Button boutonMunitions;
    public Button boutonFermer;

    private bool joueurDansLaZone;
    private bool aideAffichee;

    private string[] repliquesPremierPistolet =
    {
        "Ton premier pistolet est gratuit! Pas de permis, pas de formulaire, pas de guichet 3. C'est le seul deal gratuit de 2037, profites-en avant que le gouvernement l'apprenne.",
        "Tiens, un pistolet, cadeau de la maison! Je l'ai trouvé entre la sécheuse pis ma collection de cartes de hockey. Traite-le mieux que mes cartes.",
        "Premier pistolet : zéro piasse! Les suivants, c'est du cash. Je suis généreux, pas fou."
    };
    private string[] repliquesAchatBaton =
    {
        "Un bâton de hockey! Signé par personne, mais ça fait mal pareil. Tire pas dans la rondelle, c'est un cône.",
        "Bon choix! Avec ça, t'es la première étoile de la soirée. Les cônes, eux, sont la troisième."
    };
    private string[] repliquesAchatPistolet =
    {
        "Un pistolet de plus! Garde-le pour les cônes, pas pour ta belle-mère.",
        "Vendu! Rappel : viser, c'est fermer un œil. Les deux, c'est de la prière."
    };
    private string[] repliquesAchatPelle =
    {
        "Une pelle à neige! L'outil officiel de l'hiver québécois, pis maintenant du recyclage de cônes.",
        "Lourde, lente, mais ça replace un cône dans le banc de neige. Fais attention à ton dos."
    };
    private string[] repliquesAchatMitraillette =
    {
        "Une mitraillette! Maintiens le clic pis prie. Plus tu tires, plus ça part dans tous les sens, comme ma belle-sœur.",
        "Ça crache vite, ça! Garde des chargeurs, le Grand Cône aime pas les surprises."
    };
    private string[] repliquesAchatLanceCones =
    {
        "Un lance-cônes! Ironique, hein? On leur renvoie leur propre cocktail. 2 000 piasses de justice poétique.",
        "Tire un cône orange qui explose. Je sais pas qui a inventé ça, mais je le paye en cartes de hockey."
    };
    private string[] repliquesAchatSlush =
    {
        "Le canon à slush! Ça ralentit tout ce qui bouge. Même mon beau-frère au buffet.",
        "Du slush à haute pression! Goût framboise bleue, effet : lenteur. Pas pour boire."
    };
    private string[] repliquesAchatFusil =
    {
        "Le fusil à pompe! Ça fait un trou de la grosseur d'un chantier du MTQ. Pis ça, ça finit jamais.",
        "Wow, tu sors le gros calibre! Avec ça, même le Grand Cône va demander un rendez-vous."
    };
    private string[] repliquesMunitions =
    {
        "Des balles fraîches! Elles viennent du même fournisseur que mes cartes de hockey : on se pose pas de questions.",
        "Un chargeur de plus! Dépense-les, ça se mange pas."
    };
    private string[] repliquesManqueDArgent =
    {
        "Ton portefeuille est plus gelé que Jean-Guy. Reviens avec du cash, mon homme.",
        "J'accepte le comptant, la carte pis les cartes de hockey. Toi, t'as rien de ça.",
        "Pas assez de sous! Va casser du cône, ça paye mieux que la SAAQ."
    };
    private string[] repliquesDejaPossedee =
    {
        "Tu l'as déjà, mon homme! Même moi j'oublie ce qu'y a dans mes poches.",
        "Une deuxième? Tu peux pas tirer avec quatre bras, essaie pas."
    };
    private string[] repliquesReservePleine =
    {
        "Tes poches sont pleines! Je suis pas un St-Hubert, j'ai pas de surplus à te refiler.",
        "T'as déjà assez de munitions pour déclarer une guerre civile. Va les utiliser."
    };
    private string[] repliquesPasDeMunitions =
    {
        "Des munitions pour une arme de mêlée? Frappe, c'est gratuit. Pis ça se recharge tout seul avec le bras."
    };

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        trouverElementsInterface();
        brancherBoutons();
        if (panneauMagasin != null)
        {
            panneauMagasin.SetActive(false);
        }
    }

    private void Update()
    {
        if (magasinOuvert)
        {
            bool jeuEnPause = GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu;
            if (jeuEnPause)
            {
                fermer();
            }
            return;
        }

        bool peutOuvrir = joueurDansLaZone && entreeAutorisee();
        if (peutOuvrir && !aideAffichee)
        {
            if (BoiteDialogue.instance != null)
            {
                BoiteDialogue.instance.afficherAide("[E] Sous-sol à Ti-Guy : armurerie");
            }
            aideAffichee = true;
        }
        else if (!peutOuvrir && aideAffichee)
        {
            masquerAide();
        }

        if (peutOuvrir && Input.GetKeyDown(KeyCode.E))
        {
            ouvrir();
        }
    }

    private bool entreeAutorisee()
    {
        if (GestionnaireJeu.instance == null)
        {
            return true;
        }
        return GestionnaireJeu.instance.etatActuel == EtatJeu.Jeu && !GestionnaireJeu.instance.interfaceOuverte;
    }

    private void OnTriggerEnter(Collider autreCollider)
    {
        if (autreCollider.GetComponentInParent<SystemeArmes>() != null)
        {
            joueurDansLaZone = true;
        }
    }

    private void OnTriggerExit(Collider autreCollider)
    {
        if (autreCollider.GetComponentInParent<SystemeArmes>() != null)
        {
            joueurDansLaZone = false;
            masquerAide();
        }
    }

    private void masquerAide()
    {
        if (aideAffichee && BoiteDialogue.instance != null)
        {
            BoiteDialogue.instance.cacherAide();
        }
        aideAffichee = false;
    }

    public void ouvrir()
    {
        if (magasinOuvert)
        {
            return;
        }
        magasinOuvert = true;
        masquerAide();
        if (panneauMagasin != null)
        {
            panneauMagasin.SetActive(true);
        }
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.ouvrirInterface();
        }
        rafraichirAffichage();
    }

    public void fermer()
    {
        if (!magasinOuvert)
        {
            return;
        }
        magasinOuvert = false;
        if (panneauMagasin != null)
        {
            panneauMagasin.SetActive(false);
        }
        if (GestionnaireJeu.instance != null)
        {
            GestionnaireJeu.instance.fermerInterface();
        }
    }

    public void boutonAcheterBaton()
    {
        acheterArme(TypeArme.BatonHockey);
    }

    public void boutonAcheterPelle()
    {
        acheterArme(TypeArme.PelleANeige);
    }

    public void boutonAcheterPistolet()
    {
        acheterArme(TypeArme.Pistolet);
    }

    public void boutonAcheterFusil()
    {
        acheterArme(TypeArme.FusilAPompe);
    }

    public void boutonAcheterMitraillette()
    {
        acheterArme(TypeArme.Mitraillette);
    }

    public void boutonAcheterLanceCones()
    {
        acheterArme(TypeArme.LanceCones);
    }

    public void boutonAcheterSlush()
    {
        acheterArme(TypeArme.CanonASlush);
    }

    public void boutonFermerMagasin()
    {
        fermer();
    }

    private void acheterArme(TypeArme type)
    {
        if (SystemeArmes.instance == null || Portefeuille.instance == null)
        {
            return;
        }
        if (!SystemeArmes.instance.armeEstEnVente(type))
        {
            return;
        }
        if (SystemeArmes.instance.possedeArme(type))
        {
            direTiGuy(repliquesDejaPossedee);
            return;
        }

        int prix = SystemeArmes.instance.prixArme(type);
        if (!Portefeuille.instance.depenser(prix))
        {
            direTiGuy(repliquesManqueDArgent);
            return;
        }

        SystemeArmes.instance.ajouterArme(type);
        SystemeArmes.instance.equiperArme(type);

        if (type == TypeArme.Pistolet && !premierAchatFait)
        {
            premierAchatFait = true;
            direTiGuy(repliquesPremierPistolet);
        }
        else if (type == TypeArme.BatonHockey)
        {
            direTiGuy(repliquesAchatBaton);
        }
        else if (type == TypeArme.PelleANeige)
        {
            direTiGuy(repliquesAchatPelle);
        }
        else if (type == TypeArme.Pistolet)
        {
            direTiGuy(repliquesAchatPistolet);
        }
        else if (type == TypeArme.Mitraillette)
        {
            direTiGuy(repliquesAchatMitraillette);
        }
        else if (type == TypeArme.LanceCones)
        {
            direTiGuy(repliquesAchatLanceCones);
        }
        else if (type == TypeArme.CanonASlush)
        {
            direTiGuy(repliquesAchatSlush);
        }
        else
        {
            direTiGuy(repliquesAchatFusil);
        }
        rafraichirAffichage();
    }

    // Achète un chargeur pour l'arme équipée
    public void boutonAcheterMunitions()
    {
        if (SystemeArmes.instance == null || Portefeuille.instance == null)
        {
            return;
        }
        TypeArme type = SystemeArmes.instance.armeEquipee;
        if (!SystemeArmes.instance.armeUtiliseDesMunitions(type))
        {
            direTiGuy(repliquesPasDeMunitions);
            return;
        }
        if (SystemeArmes.instance.reserveEstPleine(type))
        {
            direTiGuy(repliquesReservePleine);
            return;
        }
        if (!Portefeuille.instance.depenser(SystemeArmes.instance.prixDuChargeur(type)))
        {
            direTiGuy(repliquesManqueDArgent);
            return;
        }

        SystemeArmes.instance.ajouterMunitions(type, SystemeArmes.instance.tailleDuChargeur(type));
        direTiGuy(repliquesMunitions);
        rafraichirAffichage();
    }

    private void direTiGuy(string[] repliques)
    {
        if (BoiteDialogue.instance == null || repliques.Length == 0)
        {
            return;
        }
        BoiteDialogue.instance.afficherReplique("TI-GUY", repliques[Random.Range(0, repliques.Length)]);
    }

    private void rafraichirAffichage()
    {
        SystemeArmes armes = SystemeArmes.instance;
        if (armes == null)
        {
            return;
        }

        if (texteArgent != null && Portefeuille.instance != null)
        {
            texteArgent.text = Portefeuille.instance.argent + " $";
        }

        for (int index = 2; index < 9; index++)
        {
            TypeArme type = (TypeArme)index;
            bool possedee = armes.possedeArme(type);
            int prix = armes.prixArme(type);

            string etat = prix + " $";
            string libelleBouton = "ACHETER";
            if (possedee)
            {
                etat = "POSSÉDÉE";
                libelleBouton = "POSSÉDÉE";
            }
            else if (prix == 0)
            {
                etat = "OFFERT PAR TI-GUY";
                libelleBouton = "PRENDRE";
            }

            if (index < textesArmes.Length && textesArmes[index] != null)
            {
                textesArmes[index].text = armes.nomArme(type).ToUpper() + "\n" + etat;
            }
            if (index < boutonsAcheter.Length && boutonsAcheter[index] != null)
            {
                boutonsAcheter[index].interactable = !possedee;
                TMP_Text libelle = boutonsAcheter[index].GetComponentInChildren<TMP_Text>();
                if (libelle != null)
                {
                    libelle.text = libelleBouton;
                }
            }
        }

        TypeArme armeEquipee = armes.armeEquipee;
        if (boutonMunitions != null)
        {
            TMP_Text libelleMunitions = boutonMunitions.GetComponentInChildren<TMP_Text>();
            bool utiliseDesMunitions = armes.armeUtiliseDesMunitions(armeEquipee);
            boutonMunitions.interactable = utiliseDesMunitions;
            if (libelleMunitions != null)
            {
                if (utiliseDesMunitions)
                {
                    libelleMunitions.text = "MUNITIONS +" + armes.tailleDuChargeur(armeEquipee) + " (" + armes.prixDuChargeur(armeEquipee) + " $)";
                }
                else
                {
                    libelleMunitions.text = "MUNITIONS";
                }
            }
        }

        if (texteDescription != null)
        {
            string description = armes.nomArme(armeEquipee).ToUpper() + " : " + armes.descriptionArme(armeEquipee);
            if (armes.armeUtiliseDesMunitions(armeEquipee))
            {
                description = description + "\nMunitions : " + armes.munitionsActuelles() + " / " + armes.munitionsMaximum() + "   Réserve : " + armes.munitionsEnReserve(armeEquipee);
            }
            texteDescription.text = description;
        }
    }

    private void trouverElementsInterface()
    {
        if (panneauMagasin == null)
        {
            return;
        }
        Transform racine = panneauMagasin.transform;

        if (texteArgent == null)
        {
            texteArgent = trouverTexte(racine, "TexteArgent");
        }
        if (texteDescription == null)
        {
            texteDescription = trouverTexte(racine, "TexteDescription");
        }
        if (boutonMunitions == null)
        {
            boutonMunitions = trouverBouton(racine, "BoutonMunitions");
        }
        if (boutonFermer == null)
        {
            boutonFermer = trouverBouton(racine, "BoutonFermer");
        }

        if (textesArmes == null || textesArmes.Length < 9)
        {
            textesArmes = new TMP_Text[9];
        }
        if (boutonsAcheter == null || boutonsAcheter.Length < 9)
        {
            boutonsAcheter = new Button[9];
        }
        for (int index = 2; index < 9; index++)
        {
            string nomArme = ((TypeArme)index).ToString();
            if (textesArmes[index] == null)
            {
                textesArmes[index] = trouverTexte(racine, "TexteArme_" + nomArme);
            }
            if (boutonsAcheter[index] == null)
            {
                boutonsAcheter[index] = trouverBouton(racine, "BoutonAcheter_" + nomArme);
            }
        }
    }

    private TMP_Text trouverTexte(Transform racine, string nom)
    {
        Transform enfant = trouverEnfant(racine, nom);
        if (enfant == null)
        {
            return null;
        }
        return enfant.GetComponent<TMP_Text>();
    }

    private Button trouverBouton(Transform racine, string nom)
    {
        Transform enfant = trouverEnfant(racine, nom);
        if (enfant == null)
        {
            return null;
        }
        return enfant.GetComponent<Button>();
    }

    private void brancherBoutons()
    {
        if (boutonsAcheter != null && boutonsAcheter.Length >= 9)
        {
            if (boutonsAcheter[2] != null)
            {
                boutonsAcheter[2].onClick.AddListener(boutonAcheterBaton);
            }
            if (boutonsAcheter[3] != null)
            {
                boutonsAcheter[3].onClick.AddListener(boutonAcheterPelle);
            }
            if (boutonsAcheter[4] != null)
            {
                boutonsAcheter[4].onClick.AddListener(boutonAcheterPistolet);
            }
            if (boutonsAcheter[5] != null)
            {
                boutonsAcheter[5].onClick.AddListener(boutonAcheterFusil);
            }
            if (boutonsAcheter[6] != null)
            {
                boutonsAcheter[6].onClick.AddListener(boutonAcheterMitraillette);
            }
            if (boutonsAcheter[7] != null)
            {
                boutonsAcheter[7].onClick.AddListener(boutonAcheterLanceCones);
            }
            if (boutonsAcheter[8] != null)
            {
                boutonsAcheter[8].onClick.AddListener(boutonAcheterSlush);
            }
        }
        if (boutonMunitions != null)
        {
            boutonMunitions.onClick.AddListener(boutonAcheterMunitions);
        }
        if (boutonFermer != null)
        {
            boutonFermer.onClick.AddListener(boutonFermerMagasin);
        }
    }

    // Cherche un enfant par son nom, même s'il est désactivé
    private Transform trouverEnfant(Transform parent, string nom)
    {
        foreach (Transform enfant in parent)
        {
            if (enfant.name == nom)
            {
                return enfant;
            }
            Transform enfantProfond = trouverEnfant(enfant, nom);
            if (enfantProfond != null)
            {
                return enfantProfond;
            }
        }
        return null;
    }
}
