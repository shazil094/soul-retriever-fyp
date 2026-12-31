using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using Unity.Behavior;

public class ShadowBossBlink : MonoBehaviour
{
    [Header("Blink Timing")]
    public float timeVisibleMin = 4f;
    public float timeVisibleMax = 6f;
    public float timeInvisible = 1.8f;
    public float telegraphDuration = 0.6f;

    [Header("Ambush Positioning")]
    public float minDistanceFromPlayer = 3.5f;
    public float maxDistanceFromPlayer = 5.5f;
    public GameObject telegraphPrefab;

    private Transform player;
    private NavMeshAgent agent;
    private BehaviorGraphAgent bgAgent;
    private Renderer[] renderers;
    private Collider[] colliders;
    private Light[] childLights;
    private GameObject activeTelegraph;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        bgAgent = GetComponent<BehaviorGraphAgent>();
        renderers = GetComponentsInChildren<Renderer>();
        colliders = GetComponentsInChildren<Collider>();
        childLights = GetComponentsInChildren<Light>();
    }

    void OnEnable()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        StartCoroutine(BlinkLoop());
    }

    void OnDisable()
    {
        StopAllCoroutines();
        if (activeTelegraph != null) Destroy(activeTelegraph);
    }

    IEnumerator BlinkLoop()
    {
        while (true)
        {
            // 1. Fight normally while visible
            yield return new WaitForSeconds(Random.Range(timeVisibleMin, timeVisibleMax));

            if (player == null) continue;

            // 2. Disappear into the darkness
            SetBossActiveState(false);
            yield return new WaitForSeconds(timeInvisible);

            // 3. Pick a NavMesh spot behind or beside Zareth
            Vector3 ambushPos = FindAmbushPosition();

            // 4. Show purple warning telegraph before reappearing
            if (telegraphPrefab != null)
            {
                activeTelegraph = Instantiate(telegraphPrefab, ambushPos + Vector3.up * 0.05f, Quaternion.identity);
            }

            yield return new WaitForSeconds(telegraphDuration);

            if (activeTelegraph != null) Destroy(activeTelegraph);

            // 5. Warp to the ambush spot, face Zareth, and reappear
            if (agent != null && agent.isOnNavMesh)
            {
                agent.Warp(ambushPos);
            }
            else
            {
                transform.position = ambushPos;
            }

            Vector3 lookDir = player.position - transform.position;
            lookDir.y = 0f;
            if (lookDir != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(lookDir);
            }

            SetBossActiveState(true);
        }
    }

    Vector3 FindAmbushPosition()
    {
        Vector3 behindDir = -player.forward;
        float randomAngle = Random.Range(-75f, 75f);
        Vector3 dir = Quaternion.Euler(0f, randomAngle, 0f) * behindDir;
        float dist = Random.Range(minDistanceFromPlayer, maxDistanceFromPlayer);

        Vector3 candidate = player.position + dir * dist;

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            return hit.position;
        }
        return transform.position;
    }

    void SetBossActiveState(bool isVisible)
    {
        foreach (Renderer r in renderers) r.enabled = isVisible;
        foreach (Collider c in colliders) c.enabled = isVisible;
        foreach (Light l in childLights) l.enabled = isVisible;

        if (bgAgent != null) bgAgent.enabled = isVisible;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = !isVisible;
        }
    }

    public void StopBlinking()
    {
        StopAllCoroutines();
        if (activeTelegraph != null) Destroy(activeTelegraph);
        SetBossActiveState(true);
    }
}