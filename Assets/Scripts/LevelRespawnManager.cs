using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelRespawnManager : MonoBehaviour
{
    [Header("Spawn / Respawn Location")]
    [Tooltip("Leave empty to use THIS GameObject's position and rotation as the level spawn point.")]
    public Transform spawnPoint;

    [Header("Respawn Timing & Optional UI")]
    [Tooltip("Seconds to wait after Zareth dies before respawning (lets the death animation play).")]
    public float respawnDelay = 2.5f;
    [Tooltip("Optional: 'YOU DIED' UI panel/text to show during the respawn delay.")]
    public GameObject deathScreenUI;

    private PlayerHealth _playerHealth;
    private bool _isRespawning;

    private void Awake()
    {
        if (spawnPoint == null)
        {
            spawnPoint = transform;
        }

        if (deathScreenUI != null)
        {
            deathScreenUI.SetActive(false);
        }
    }

    private void Start()
    {
        StartCoroutine(InitializePlayerAtSpawn());
    }

    private IEnumerator InitializePlayerAtSpawn()
    {
        // Wait 1 frame so CharacterController and PlayerMovement finish initializing
        yield return null;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null)
        {
            Debug.LogWarning("LevelRespawnManager: Could not find a GameObject tagged 'Player' in this scene!");
            yield break;
        }

        // Move Zareth to the level's starting spawn point
        CharacterController cc = playerObj.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        playerObj.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);

        if (cc != null) cc.enabled = true;

        // Subscribe to Zareth's death event
        _playerHealth = playerObj.GetComponent<PlayerHealth>();
        if (_playerHealth != null)
        {
            _playerHealth.OnDied -= HandlePlayerDied;
            _playerHealth.OnDied += HandlePlayerDied;
        }
    }

    private void OnDestroy()
    {
        if (_playerHealth != null)
        {
            _playerHealth.OnDied -= HandlePlayerDied;
        }
    }

    private void HandlePlayerDied()
    {
        if (_isRespawning) return;
        _isRespawning = true;

        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        if (deathScreenUI != null)
        {
            deathScreenUI.SetActive(true);
        }

        // Uses realtime so the respawn timer still completes even if Time.timeScale is slowed
        yield return new WaitForSecondsRealtime(respawnDelay);

        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnDrawGizmos()
    {
        Transform point = spawnPoint != null ? spawnPoint : transform;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(point.position, 0.6f);
        Gizmos.DrawRay(point.position + Vector3.up * 0.5f, point.forward * 1.5f);
    }
}
