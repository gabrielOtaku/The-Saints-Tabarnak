using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(500)]
public class RalentissementSlush : MonoBehaviour
{
    private NavMeshAgent agent;
    private float facteur = 0.4f;
    private float tempsFin;
    private float vitesseOrigine;
    private float derniereVitesseAppliquee;

    public static void appliquer(GameObject ennemi, float facteurDeVitesse, float duree)
    {
        if (ennemi == null)
        {
            return;
        }
        NavMeshAgent agentTrouve = ennemi.GetComponent<NavMeshAgent>();
        if (agentTrouve == null)
        {
            agentTrouve = ennemi.GetComponentInParent<NavMeshAgent>();
        }
        if (agentTrouve == null)
        {
            return;
        }

        RalentissementSlush effet = agentTrouve.GetComponent<RalentissementSlush>();
        if (effet == null)
        {
            effet = agentTrouve.gameObject.AddComponent<RalentissementSlush>();
            effet.agent = agentTrouve;
            effet.vitesseOrigine = agentTrouve.speed;
            effet.derniereVitesseAppliquee = agentTrouve.speed;
        }
        effet.facteur = facteurDeVitesse;
        effet.tempsFin = Time.time + duree;
    }

    private void Update()
    {
        if (agent == null || Time.time >= tempsFin)
        {
            Destroy(this);
            return;
        }

        if (Mathf.Abs(agent.speed - derniereVitesseAppliquee) > 0.001f)
        {
            vitesseOrigine = agent.speed;
        }
        agent.speed = vitesseOrigine * facteur;
        derniereVitesseAppliquee = agent.speed;
    }

    private void OnDestroy()
    {
        if (agent != null)
        {
            agent.speed = vitesseOrigine;
        }
    }
}
