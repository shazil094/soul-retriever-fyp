using System;
using UnityEngine;
using UnityEngine.AI;
using Unity.Behavior;

[DisallowMultipleComponent]
[RequireComponent(typeof(CapsuleCollider))]
[RequireComponent(typeof(NavMeshAgent))]
public class MasterEnemy : MonoBehaviour
{
    public enum EnemyArchetype
    {
        Light,
        Medium,
        Heavy
    }

    [Header("Archetype & Identity")]
    [SerializeField] private EnemyArchetype archetype = EnemyArchetype.Light;
    [SerializeField] private string enemyName = "Cinder-kin";

    [Header("Health & Combat Stats")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private bool isInvulnerable = false;
    [SerializeField] private float despawnDelay = 5f;

    [Header("Audio Feedback")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip deathSound;
    [SerializeField] private AudioClip attackSound;

    [Header("VFX & Sockets")]
    [SerializeField] private GameObject hitVFXPrefab;
    [SerializeField] private Transform hitVFXSocket;
    [SerializeField] private GameObject deathVFXPrefab;

    // Generic type parameter added to allow Invoke(this)
    public static event System.Action<MasterEnemy> OnEnemySlain;

    // Cached Components
    private BehaviorGraphAgent m_BehaviorAgent;
    private NavMeshAgent m_NavMeshAgent;
    private Animator m_Animator;
    private CapsuleCollider m_CapsuleCollider;

    private float m_CurrentHealth;
    private bool m_IsDead = false;

    // Cached Animator Parameter Hashes
    private static readonly int AnimDieTrigger = Animator.StringToHash("Die");

    public bool IsDead => m_IsDead;
    public float CurrentHealth => m_CurrentHealth;
    public float MaxHealth => maxHealth;
    public EnemyArchetype Archetype => archetype;

    private void Awake()
    {
        // Concrete generic types specified to resolve CS0411
        m_BehaviorAgent = GetComponent<BehaviorGraphAgent>();
        m_NavMeshAgent = GetComponent<NavMeshAgent>();
        m_Animator = GetComponent<Animator>();
        m_CapsuleCollider = GetComponent<CapsuleCollider>();

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        m_CurrentHealth = maxHealth;
    }

    /// 
    /// Basic overload for non-directional or environmental damage.
    /// 
    public void TakeDamage(float amount)
    {
        TakeDamage(amount, Vector3.zero, transform.position + Vector3.up);
    }

    /// 
    /// Master damage entry point called by player weapon hitboxes.
    /// 
    public void TakeDamage(float amount, Vector3 hitForce, Vector3 hitPoint, bool isHeavyBlow = false)
    {
        if (m_IsDead || isInvulnerable)
        {
            return;
        }

        m_CurrentHealth = Mathf.Clamp(m_CurrentHealth - amount, 0f, maxHealth);

        SpawnHitVFX(hitPoint);
        PlayAudio(hitSound);

        Debug.Log($"[DAMAGE] {enemyName} ({archetype}) received {amount} DMG. Health: {m_CurrentHealth}/{maxHealth}");

        if (m_CurrentHealth <= 0f)
        {
            Die();
        }
    }

    /// 
    /// Terminates AI routines, disables collision/navigation, and plays the death sequence.
    /// 
    private void Die()
    {
        m_IsDead = true;

        PlayAudio(deathSound);
        SpawnDeathVFX();

        // 1. Disable Behavior Graph AI logic
        if (m_BehaviorAgent != null)
        {
            m_BehaviorAgent.enabled = false;
        }

        // 2. Stop and disable NavMesh pathfinding
        if (m_NavMeshAgent != null)
        {
            if (m_NavMeshAgent.isActiveAndEnabled)
            {
                m_NavMeshAgent.isStopped = true;
                m_NavMeshAgent.velocity = Vector3.zero;
                m_NavMeshAgent.ResetPath();
            }
            m_NavMeshAgent.enabled = false;
        }

        // 3. Disable root collider to prevent blocking player movement and weapon raycasts
        if (m_CapsuleCollider != null)
        {
            m_CapsuleCollider.enabled = false;
        }

        // 4. Fire the Animator death trigger
        if (m_Animator != null)
        {
            m_Animator.ResetTrigger(AnimDieTrigger);
            m_Animator.SetTrigger(AnimDieTrigger);
        }

        // 5. Broadcast death event
        OnEnemySlain?.Invoke(this);

        // 6. Disable this component and clean up GameObject after despawnDelay
        this.enabled = false;
        Destroy(gameObject, despawnDelay);
    }

    /// 
    /// Helper method callable by Animation Events or Behavior Graph Action Nodes during attack frames.
    /// 
    public void PlayAttackAudio()
    {
        PlayAudio(attackSound);
    }

    private void SpawnHitVFX(Vector3 point)
    {
        if (hitVFXPrefab == null) return;
        Vector3 spawnPos = hitVFXSocket != null ? hitVFXSocket.position : point;
        GameObject fx = Instantiate(hitVFXPrefab, spawnPos, Quaternion.identity);
        Destroy(fx, 2f);
    }

    private void SpawnDeathVFX()
    {
        if (deathVFXPrefab == null) return;
        GameObject fx = Instantiate(deathVFXPrefab, transform.position + Vector3.up, Quaternion.identity);
        Destroy(fx, 3f);
    }

    private void PlayAudio(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
            audioSource.PlayOneShot(clip);
        }
    }
#if UNITY_EDITOR
    [ContextMenu("Debug: Kill Enemy (Set HP to 0)")]
    public void DebugKillEnemy()
    {
        TakeDamage(maxHealth);
    }

    [ContextMenu("Debug: Deal 25 Damage")]
    public void DebugDealQuarterDamage()
    {
        TakeDamage(25f);
    }
#endif
}