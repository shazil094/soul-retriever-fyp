using UnityEngine;

[RequireComponent(typeof(Collider))]
public class LavaKillZone : MonoBehaviour
{
    [Header("Kill Settings")]
    [Tooltip("High enough to kill instantly even through Sword/Hammer block reduction")]
    public float instantKillDamage = 999999f;
    [Tooltip("Check this if enemies or bosses should also die when touching the lava")]
    public bool killEnemiesToo = false;

    [Header("Optional Effects")]
    public AudioClip lavaBurnSFX;
    public GameObject lavaSplashVFX;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            if (col is MeshCollider meshCol)
            {
                meshCol.convex = true;
            }
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        TryKillTarget(other);
    }

    private void OnTriggerStay(Collider other)
    {
        // Ensures instant death even if the player rolled into the lava with dodge i-frames
        TryKillTarget(other);
    }

    private void TryKillTarget(Collider other)
    {
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
        if (playerHealth != null)
        {
            if (playerHealth.IsDead) return;

            playerHealth.TakeDamage(new DamageInfo
            {
                Amount = instantKillDamage,
                PoiseDamage = instantKillDamage,
                HitPoint = other.transform.position,
                HitDirection = Vector3.up,
                Source = WeaponSource.Unarmed,
                Attacker = gameObject
            });

            if (playerHealth.IsDead)
            {
                PlayLavaEffects(other.transform.position);
            }
            return;
        }

        if (!killEnemiesToo) return;

        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null)
        {
            damageable.TakeDamage(new DamageInfo
            {
                Amount = instantKillDamage,
                PoiseDamage = instantKillDamage,
                HitPoint = other.transform.position,
                HitDirection = Vector3.up,
                Source = WeaponSource.Unarmed,
                Attacker = gameObject
            });
        }
    }

    private void PlayLavaEffects(Vector3 position)
    {
        if (lavaBurnSFX != null)
        {
            AudioSource.PlayClipAtPoint(lavaBurnSFX, position);
        }

        if (lavaSplashVFX != null)
        {
            Instantiate(lavaSplashVFX, position, Quaternion.identity);
        }
    }
}