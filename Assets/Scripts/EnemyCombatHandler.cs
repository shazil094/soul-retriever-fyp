using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Unity.Behavior;

public class EnemyCombatHandler : MonoBehaviour
{
    [Header("Attack Settings")]
    public float AttackDamage = 10f;
    public float PoiseDamage = 10f;
    public LayerMask PlayerLayer;

    [Header("Strike Zone (World Space)")]
    [Tooltip("How far in front of the enemy the strike sphere sits")]
    public float AttackForwardOffset = 1.2f;
    [Tooltip("Height of the strike sphere from the enemy's feet")]
    public float AttackHeightOffset = 1.0f;
    [Tooltip("Radius of the strike sphere")]
    public float AttackRadius = 1.0f;

    private HealthComponent _health;
    private Animator _animator;
    private NavMeshAgent _navAgent;
    private BehaviorGraphAgent _behaviorAgent;
    private Collider _bodyCollider;

    private void Awake()
    {
        _health = GetComponent<HealthComponent>();
        _animator = GetComponent<Animator>();
        _navAgent = GetComponent<NavMeshAgent>();
        _behaviorAgent = GetComponent<BehaviorGraphAgent>();
        _bodyCollider = GetComponent<Collider>();
    }

    private void OnEnable()
    {
        if (_health != null) _health.OnDied += HandleDeath;
    }

    private void OnDisable()
    {
        if (_health != null) _health.OnDied -= HandleDeath;
    }

    // Add this single Animation Event on the exact impact frame of each enemy's Attack clip
    public void AnimEvent_DealDamage()
    {
        if (_health != null && _health.IsDead) return;

        Vector3 strikeCenter = GetStrikeCenter();
        Collider[] hits = Physics.OverlapSphere(strikeCenter, AttackRadius, PlayerLayer, QueryTriggerInteraction.Ignore);

        HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();

        foreach (Collider col in hits)
        {
            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target == null || damagedTargets.Contains(target)) continue;

            damagedTargets.Add(target);

            Vector3 hitDir = (col.transform.position - transform.position).normalized;
            target.TakeDamage(new DamageInfo
            {
                Amount = AttackDamage,
                PoiseDamage = PoiseDamage,
                HitPoint = col.ClosestPoint(strikeCenter),
                HitDirection = hitDir,
                Source = WeaponSource.Unarmed,
                Attacker = gameObject
            });
        }
    }

    private void HandleDeath()
    {
        if (_behaviorAgent != null) _behaviorAgent.enabled = false;

        if (_navAgent != null)
        {
            _navAgent.isStopped = true;
            _navAgent.enabled = false;
        }

        if (_bodyCollider != null) _bodyCollider.enabled = false;

        if (_animator != null)
        {
            _animator.SetBool("IsDead", true);
            _animator.ResetTrigger("Attack");
            _animator.SetTrigger("Die");
        }
    }

    private Vector3 GetStrikeCenter()
    {
        return transform.position + (transform.forward * AttackForwardOffset) + (Vector3.up * AttackHeightOffset);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(GetStrikeCenter(), AttackRadius);
    }
}