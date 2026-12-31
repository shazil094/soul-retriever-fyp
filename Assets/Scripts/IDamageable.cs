using UnityEngine;

public enum WeaponSource { Unarmed, Sword, Hammer, Bow }

public struct DamageInfo
{
    public float Amount;
    public float PoiseDamage;
    public Vector3 HitPoint;
    public Vector3 HitDirection;
    public WeaponSource Source;
    public GameObject Attacker;
}

public interface IDamageable
{
    void TakeDamage(DamageInfo info);
}