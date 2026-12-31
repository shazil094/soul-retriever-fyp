using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

[RequireComponent(typeof(NavMeshAgent))]
public class AzelGuide : MonoBehaviour
{
    [Header("Pathing")]
    public Transform[] waypoints;
    public float waypointThreshold = 1.5f;
    public float walkSpeed = 2.8f;

    [Header("Player Tether")]
    public Transform player;
    public float maxPlayerDistance = 12f;
    public float resumeDistance = 8f;

    [Header("Events")]
    public UnityEvent OnReachedBossArena;

    private NavMeshAgent agent;
    private Animator animator;
    private int currentWaypoint = 0;
    private bool isWaitingForPlayer = false;
    private bool hasArrived = false;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        agent.speed = walkSpeed;

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (waypoints.Length > 0)
            agent.SetDestination(waypoints[0].position);
    }

    void Update()
    {
        // Update Walk/Idle animation based on actual NavMesh movement
        if (animator != null)
        {
            bool isMoving = !agent.isStopped && agent.velocity.sqrMagnitude > 0.05f;
            animator.SetBool("IsWalking", isMoving);
        }

        if (hasArrived || waypoints.Length == 0) return;

        if (player != null)
        {
            float dist = Vector3.Distance(transform.position, player.position);

            if (!isWaitingForPlayer && dist > maxPlayerDistance)
            {
                isWaitingForPlayer = true;
                agent.isStopped = true;
            }
            else if (isWaitingForPlayer && dist <= resumeDistance)
            {
                isWaitingForPlayer = false;
                agent.isStopped = false;
            }
        }

        if (isWaitingForPlayer) return;

        if (!agent.pathPending && agent.remainingDistance <= waypointThreshold)
        {
            currentWaypoint++;
            if (currentWaypoint >= waypoints.Length)
            {
                hasArrived = true;
                agent.isStopped = true;
                Debug.Log("Azel reached the Boss Arena!");
                OnReachedBossArena?.Invoke();
            }
            else
            {
                agent.SetDestination(waypoints[currentWaypoint].position);
            }
        }
    }
}