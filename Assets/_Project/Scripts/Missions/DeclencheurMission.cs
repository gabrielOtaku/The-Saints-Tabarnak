using UnityEngine;

// Sur un objet MissionMarker_* avec un collider « Is Trigger » : E dans la zone démarre la mission.
public class DeclencheurMission : MonoBehaviour
{
    [Header("Mission")]
    [Range(1, 6)] public int numeroMission = 1;

    private bool joueurDansZone;
    private bool aideAffichee;

    void Reset()
    {
        Collider colliderDeLaZone = GetComponent<Collider>();
        if (colliderDeLaZone != null) { colliderDeLaZone.isTrigger = true; }
    }

    void Update()
    {
        if (GestionnaireJeu.instance != null && (GestionnaireJeu.instance.etatActuel != EtatJeu.Jeu || GestionnaireJeu.instance.interfaceOuverte))
        {
            cacherAideSiNecessaire();
            return;
        }
        GestionnaireMissions gestionnaire = GestionnaireMissions.instance;
        if (gestionnaire == null) { return; }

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
