using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class AzelHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    public float currentHealth;
    public bool reloadSceneOnDeath = true;
    public bool isInvulnerable = false;

    public UnityEvent OnAzelDamaged;
    public UnityEvent OnAzelDied;

    private bool isDead = false;

    void Start()
    {
        currentHealth = maxHealth;
    }

    public void SetInvulnerable(bool state)
    {
        isInvulnerable = state;
    }

    public void TakeDamage(float amount)
    {
        if (isDead || isInvulnerable) return;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        Debug.Log($"Azel took {amount} damage! HP: {currentHealth}/{maxHealth}");
        OnAzelDamaged?.Invoke();

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        isDead = true;
        Debug.Log("Azel died! Escort failed.");
        OnAzelDied?.Invoke();

        if (reloadSceneOnDeath)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}