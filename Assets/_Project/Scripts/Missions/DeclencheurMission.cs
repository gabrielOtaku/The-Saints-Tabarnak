using UnityEngine;

// À mettre sur un objet MissionMarker_* avec un collider en « Is Trigger ».
// Quand le joueur est dans la zone et que la mission est disponible : appuyer sur E la démarre.
public class DeclencheurMission : MonoBehaviour
{
    [Header("Mission")]
    [Range(1, 6)] public int numeroMission = 1;

    private bool joueurDansZone;
    private bool aideAffichee;

    void Reset()
    {
        // Le collider doit être un trigger pour détecter le joueur
        Collider colliderDeLaZone = GetComponent<Collider>();
        if (colliderDeLaZone != null) { colliderDeLaZone.isTrigger = true; }
    }

    void Update()
    {
        // On ignore le clavier et la souris quand on n'est pas en train de jouer (menu, pause, fin)
        if (GestionnaireJeu.instance != null && GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu)
        {
            return;
        }
        GestionnaireMissions gestionnaire = GestionnaireMissions.instance;
        if (gestionnaire == null) { return; }

        // Le joueur doit être dans la zone ET la mission doit pouvoir démarrer
        bool peutCommencer = joueurDansZone && gestionnaire.missionEstDisponible(numeroMission);

        if (peutCommencer)
        {
            if (BoiteDialogue.instance != null)
            {
                BoiteDialogue.instance.afficherAide("[E] Commencer : " + gestionnaire.nomMission(numeroMission));
                aideAffichee = true;
            }

            if (Input.GetKeyDown(KeyCode.E))
            {
                cacherAideSiNecessaire();
                gestionnaire.commencerMission(numeroMission);
            }
        }
        else
        {
            // Plus disponible : on enlève le message (seulement si c'est nous qui l'avions mis)
            cacherAideSiNecessaire();
        }
    }

    void OnTriggerEnter(Collider autreCollider)
    {
        if (autreCollider.CompareTag("Player")) { joueurDansZone = true; }
    }

    void OnTriggerExit(Collider autreCollider)
    {
        if (autreCollider.CompareTag("Player"))
        {
            joueurDansZone = false;
            cacherAideSiNecessaire();
        }
    }

    void OnDisable()
    {
        joueurDansZone = false;
        cacherAideSiNecessaire();
    }

    private void cacherAideSiNecessaire()
    {
        if (aideAffichee && BoiteDialogue.instance != null)
        {
            BoiteDialogue.instance.cacherAide();
        }
        aideAffichee = false;
    }
}
