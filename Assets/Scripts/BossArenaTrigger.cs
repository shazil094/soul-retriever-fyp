using UnityEngine;
using UnityEngine.Events;

public class BossArenaTrigger : MonoBehaviour
{
    [Tooltip("Tag on Zareth's main collider object (usually Player).")]
    public string playerTag = "Player";

    public UnityEvent OnPlayerEnteredArena;

    private bool hasTriggered = false;

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;

        if (other.CompareTag(playerTag))
        {
            hasTriggered = true;
            Debug.Log("Player entered Boss Arena — locking barrier and spawning boss.");
            OnPlayerEnteredArena?.Invoke();
        }
    }
}