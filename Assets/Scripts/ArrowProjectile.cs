using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class ArrowProjectile : MonoBehaviour
{
    [Header("Arrow Stats")]
    public float Damage = 30f;
    public float PoiseDamage = 10f;
    public float Lifetime = 8f;
    public LayerMask DamageLayers;
    [Tooltip("Layers that stop and stick the arrow (e.g., Default, Ground, Walls). Leave Nothing to pass through everything.")]
    public LayerMask StopLayers;

    [HideInInspector] public GameObject OwnerRoot;

    private Rigidbody _rb;
    private Collider _col;
    private bool _hasStopped;
    private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>();

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _col = GetComponent<Collider>();
        _col.isTrigger = true;
        Destroy(gameObject, Lifetime);
    }

    private void FixedUpdate()
    {
        if (!_hasStopped && _rb.linearVelocity.sqrMagnitude > 0.5f)
        {
            transform.rotation = Quaternion.LookRotation(_rb.linearVelocity.normalized);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_hasStopped) return;
        if (OwnerRoot != null && other.transform.IsChildOf(OwnerRoot.transform)) return;

        // Deal damage once per target and keep flying through
        if ((DamageLayers.value & (1 << other.gameObject.layer)) != 0)
        {
            IDamageable target = other.GetComponentInParent<IDamageable>();
            if (target != null && !_hitTargets.Contains(target))
            {
                _hitTargets.Add(target);
                target.TakeDamage(new DamageInfo
                {
                    Amount = Damage,
                    PoiseDamage = PoiseDamage,
                    HitPoint = other.ClosestPoint(transform.position),
                    HitDirection = transform.forward,
                    Source = WeaponSource.Bow,
                    Attacker = OwnerRoot
                });
            }
        }

        // Stop and stick only if it hits an environment/wall layer
        if ((StopLayers.value & (1 << other.gameObject.layer)) != 0)
        {
            _hasStopped = true;
            _rb.linearVelocity = Vector3.zero;
            _rb.isKinematic = true;
            _col.enabled = false;
            transform.SetParent(other.transform, true);
        }
    }
}