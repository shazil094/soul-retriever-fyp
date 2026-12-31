using UnityEngine;

public class PitRespawnTrigger : MonoBehaviour
{
    [Header("Spawn Settings")]
    [Tooltip("The transform where the player should reappear.")]
    [SerializeField] private Transform spawnPoint;

    [Tooltip("Tag used to identify the player.")]
    [SerializeField] private string playerTag = "Player";

    [Header("Optional Penalties")]
    [Tooltip("Whether falling deals damage to the player.")]
    [SerializeField] private bool applyDamage = false;
    [SerializeField] private float fallDamage = 20f;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        RespawnPlayer(other.gameObject);
    }

    private void RespawnPlayer(GameObject player)
    {
        if (spawnPoint == null)
        {
            Debug.LogWarning("PitRespawnTrigger: No spawn point assigned!", this);
            return;
        }

        // 1. Temporarily disable CharacterController (if in use) to allow instant position changes
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null)
        {
            cc.enabled = false;
        }

        // 2. Teleport player and match the spawn point rotation
        player.transform.position = spawnPoint.position;
        player.transform.rotation = spawnPoint.rotation;

        // 3. Reset physics velocity so the player doesn't hit the ground with terminal velocity
        Rigidbody rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero; // For Unity 6 (use rb.velocity in older versions)
            rb.angularVelocity = Vector3.zero;
        }

        // 4. Re-enable CharacterController
        if (cc != null)
        {
            cc.enabled = true;
        }

        // 5. Optional: apply damage or trigger death event if configured
        if (applyDamage)
        {
            // Example: player.GetComponent<PlayerHealth>()?.TakeDamage(fallDamage);
        }
    }
}