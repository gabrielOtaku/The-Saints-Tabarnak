using UnityEngine;

// PNJ humanoïde posé dans le monde (Ginette, Ti-Guy...). Pas de Rigidbody, pas de NavMesh.
public class PersonnageMission : MonoBehaviour
{
    [Header("Personnage")]
    public string nomPersonnage = "GINETTE";
    [TextArea(1, 3)] public string[] repliquesSalutation;

    [Header("Réactions")]
    [SerializeField][Range(2.0f, 15.0f)] private float distanceDeReaction = 6.0f;
    [SerializeField][Range(1.0f, 10.0f)] private float vitesseDeRotation = 3.0f;
    [SerializeField][Range(10.0f, 180.0f)] private float delaiEntreSalutations = 60.0f;
    [SerializeField][Range(1.0f, 8.0f)] private float dureeDeParole = 3.0f;

    private Animator animateur;
    private bool animateurAParler;
    private GameObject joueur;
    private float prochaineSalutation;
    private float finDeParole;

    void Awake()
    {
        PersonnageParlant personnageParlant = GetComponent<PersonnageParlant>();
        if (personnageParlant == null)
        {
            personnageParlant = gameObject.AddComponent<PersonnageParlant>();
        }
        personnageParlant.nomPersonnage = nomPersonnage;

        if (repliquesSalutation == null || repliquesSalutation.Length == 0)
        {
            remplirSalutationsParDefaut();
        }
    }

    void Start()
    {
        animateur = GetComponentInChildren<Animator>();
        if (animateur != null)
        {
            foreach (AnimatorControllerParameter parametre in animateur.parameters)
            {
                if (parametre.name == "Parler" && parametre.type == AnimatorControllerParameterType.Bool)
                {
                    animateurAParler = true;
                }
            }
        }
    }

    void Update()
    {
        if (GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu) { return; }

        if (joueur == null) { joueur = GameObject.FindGameObjectWithTag("Player"); }
        if (joueur == null) { return; }

        Vector3 versLeJoueur = joueur.transform.position - transform.position;
        versLeJoueur.y = 0.0f;
        bool joueurProche = versLeJoueur.magnitude <= distanceDeReaction;

        if (joueurProche)
        {
            seTournerVers(versLeJoueur);
            if (Time.time >= prochaineSalutation) { saluer(); }
        }

        if (animateur != null && animateurAParler)
        {
            animateur.SetBool("Parler", Time.time < finDeParole);
        }
    }

    private void seTournerVers(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.01f) { return; }
        Quaternion rotationVoulue = Quaternion.LookRotation(direction.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotationVoulue, vitesseDeRotation * Time.deltaTime);
    }

    // BoiteDialogue n'indique pas si une réplique est en cours : on garde la bouche ouverte quelques secondes
    private void saluer()
    {
        prochaineSalutation = Time.time + delaiEntreSalutations;
        if (repliquesSalutation == null || repliquesSalutation.Length == 0) { return; }

        string replique = repliquesSalutation[Random.Range(0, repliquesSalutation.Length)];
        if (BoiteDialogue.instance != null)
        {
            BoiteDialogue.instance.afficherReplique(nomPersonnage, replique);
        }
        finDeParole = Time.time + dureeDeParole;
    }

    private void remplirSalutationsParDefaut()
    {
        if (nomPersonnage.ToUpper().Contains("TI-GUY"))
        {
            repliquesSalutation = new string[]
            {
                "Président! Entre, entre, mais essuie tes pieds. Pis touche pas à mes cartes de hockey.",
                "Météo : frette. Demain : encore plus frette. Après-demain : on sait pas, le météorologue est gelé.",
                "Petite annonce : ma tante cherche son chat. Y'é bleu pis y bouge pus. Si tu le vois, dégèle-le."
            };
        }
        else
        {
            repliquesSalutation = new string[]
            {
                "Fais attention à mon divan!",
                "Mon divan vaut plus cher que ton char, fais attention!",
                "Mon doux, t'as fini un chantier au Québec? Appelle les journaux! Appelle ta mère!"
            };
        }
    }
}
