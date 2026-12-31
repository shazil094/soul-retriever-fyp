using System;
using UnityEngine;

public class HealthComponent : MonoBehaviour, IDamageable
{
    [Header("Health & Poise")]
    public float MaxHealth = 100f;
    public float MaxPoise = 60f;
    [Range(0f, 0.9f)]
    public float DamageResistance = 0f; // Useful for armored bosses

    public float CurrentHealth { get; private set; }
    public float CurrentPoise { get; private set; }
    public bool IsDead { get; private set; }

    public event Action<DamageInfo> OnDamaged;
    public event Action<float, float> OnHealthChanged; // (current, max)
    public event Action OnStaggered;
    public event Action OnDied;

    private void Awake()
    {
        CurrentHealth = MaxHealth;
        CurrentPoise = MaxPoise;
    }

    public void TakeDamage(DamageInfo info)
    {
        if (IsDead) return;

        float finalDamage = info.Amount * (1f - DamageResistance);
        CurrentHealth = Mathf.Max(0f, CurrentHealth - finalDamage);

        OnDamaged?.Invoke(info);
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);

        // Poise / stagger check
        CurrentPoise -= info.PoiseDamage;
        if (CurrentPoise <= 0f && CurrentHealth > 0f)
        {
            CurrentPoise = MaxPoise;
            OnStaggered?.Invoke();
        }

        if (CurrentHealth <= 0f)
        {
            IsDead = true;
            OnDied?.Invoke();
        }

        Debug.Log($"{name} took {finalDamage} damage from {info.Source}! HP: {CurrentHealth}/{MaxHealth} | Poise: {CurrentPoise}/{MaxPoise}");
    }
}