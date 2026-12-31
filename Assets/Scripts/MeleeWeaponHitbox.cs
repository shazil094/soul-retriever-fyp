using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class MeleeWeaponHitbox : MonoBehaviour
{
    [Header("Weapon Stats")]
    public WeaponSource WeaponType = WeaponSource.Sword;
    public float BaseDamage = 25f;
    public float PoiseDamage = 20f;
    public LayerMask TargetLayers;

    [Header("Owner Reference")]
    public GameObject OwnerRoot; // Drag PlayerArmature here

    private Collider _hitboxCollider;
    private readonly HashSet<IDamageable> _hitTargetsThisSwing = new HashSet<IDamageable>();
    private float _currentDamageMultiplier = 1f;

    private void Awake()
    {
        _hitboxCollider = GetComponent<Collider>();
        _hitboxCollider.isTrigger = true;
        _hitboxCollider.enabled = false;

        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    public void EnableHitbox(float damageMultiplier = 1f)
    {
        _currentDamageMultiplier = damageMultiplier;
        _hitTargetsThisSwing.Clear();
        _hitboxCollider.enabled = true;
    }

    public void DisableHitbox()
    {
        _hitboxCollider.enabled = false;
        _hitTargetsThisSwing.Clear();
    }

    private void OnTriggerEnter(Collider other)
    {
        // Ignore layers not in TargetLayers (e.g., Player, Default environment)
        if ((TargetLayers.value & (1 << other.gameObject.layer)) == 0) return;

        // Ignore self
        if (OwnerRoot != null && other.transform.IsChildOf(OwnerRoot.transform)) return;

        IDamageable target = other.GetComponentInParent<IDamageable>();
        if (target == null || _hitTargetsThisSwing.Contains(target)) return;

        _hitTargetsThisSwing.Add(target);

        Vector3 hitPoint = other.ClosestPoint(transform.position);
        Vector3 hitDir = (other.transform.position - (OwnerRoot != null ? OwnerRoot.transform.position : transform.position)).normalized;

        target.TakeDamage(new DamageInfo
        {
            Amount = BaseDamage * _currentDamageMultiplier,
            PoiseDamage = PoiseDamage * _currentDamageMultiplier,
            HitPoint = hitPoint,
            HitDirection = hitDir,
            Source = WeaponType,
            Attacker = OwnerRoot
        });
    }
}