using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Unity.Behavior;

public class DarknessEnemySpawner : MonoBehaviour
{
    [Header("References")]
    public GameObject[] enemyPrefabs;
    public Transform azelTarget;

    [Header("Spawn Ring (Outside Azel's Light)")]
    public float minSpawnRadius = 15f;
    public float maxSpawnRadius = 22f;
    public float spawnInterval = 5f;
    public int maxActiveEnemies = 5;

    private float timer;
    private bool spawningActive = true;
    private int activeEnemies = 0;
    private List<GameObject> spawnedEnemies = new List<GameObject>();

    public void StopSpawning()
    {
        spawningActive = false;

        foreach (GameObject enemy in spawnedEnemies)
        {
            if (enemy != null) Destroy(enemy);
        }
        spawnedEnemies.Clear();
        activeEnemies = 0;

        Debug.Log("Darkness spawner stopped and remaining enemies cleared.");
    }

    void Update()
    {
        if (!spawningActive || azelTarget == null || enemyPrefabs.Length == 0) return;
        if (activeEnemies >= maxActiveEnemies) return;

        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            timer = 0f;
            TrySpawnEnemy();
        }
    }

    void TrySpawnEnemy()
    {
        Vector2 randomDir = Random.insideUnitCircle.normalized;
        float dist = Random.Range(minSpawnRadius, maxSpawnRadius);
        Vector3 candidatePos = azelTarget.position + new Vector3(randomDir.x, 0f, randomDir.y) * dist;

        if (NavMesh.SamplePosition(candidatePos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
            GameObject enemy = Instantiate(prefab, hit.position, Quaternion.identity);
            spawnedEnemies.Add(enemy);
            activeEnemies++;

            if (enemy.TryGetComponent(out BehaviorGraphAgent bgAgent))
            {
                List<GameObject> azelPatrolList = new List<GameObject> { azelTarget.gameObject };
                bgAgent.SetVariableValue("PatrolPoints", azelPatrolList);
                bgAgent.SetVariableValue("PlayerTarget", azelTarget.gameObject);
                bgAgent.SetVariableValue("TargetDetected", true);
            }

            if (enemy.TryGetComponent(out AzelAttacker attacker))
            {
                attacker.azelTarget = azelTarget;
                attacker.spawner = this;
            }
        }
    }

    public void NotifyEnemyDied()
    {
        activeEnemies = Mathf.Max(0, activeEnemies - 1);
    }
}