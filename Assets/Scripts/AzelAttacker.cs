using UnityEngine;
using UnityEngine.AI;
using Unity.Behavior;

public class AzelAttacker : MonoBehaviour
{
    [HideInInspector] public Transform azelTarget;
    [HideInInspector] public DarknessEnemySpawner spawner;

    [Header("Attack Settings")]
    public float attackRange = 2.2f;
    public float attackDamage = 10f;
    public float attackCooldown = 1.5f;

    private AzelHealth azelHealth;
    private NavMeshAgent agent;
    private bool hasBehaviorGraph;
    private float attackTimer;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        hasBehaviorGraph = GetComponent<BehaviorGraphAgent>() != null;

        if (azelTarget != null)
        {
            azelHealth = azelTarget.GetComponent<AzelHealth>();
        }
    }

    void Update()
    {
        if (azelTarget == null || azelHealth == null) return;

        // Fallback movement if testing on a simple prefab without a Behavior Graph
        if (!hasBehaviorGraph && agent != null && agent.isOnNavMesh)
        {
            agent.SetDestination(azelTarget.position);
        }

        float dist = Vector3.Distance(transform.position, azelTarget.position);
        if (dist <= attackRange)
        {
            attackTimer += Time.deltaTime;
            if (attackTimer >= attackCooldown)
            {
                attackTimer = 0f;
                azelHealth.TakeDamage(attackDamage);
            }
        }
    }

    void OnDestroy()
    {
        if (spawner != null)
        {
            spawner.NotifyEnemyDied();
        }
    }
}