using System;
using UnityEngine;
using UnityEngine.UI;
using StarterAssets;

[RequireComponent(typeof(CharacterController))]
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("Health Settings")]
    public float MaxHealth = 100f;
    [field: SerializeField] public float CurrentHealth { get; private set; }
    [field: SerializeField] public bool IsDead { get; private set; }

    [Header("Health Regeneration")]
    public bool EnableHealthRegen = true;
    [Tooltip("Health restored per second once regen starts")]
    public float HealthRegenRate = 5f;
    [Tooltip("Seconds after taking damage before health starts refilling")]
    public float HealthRegenDelay = 6f;

    [Header("Block Settings")]
    [Range(0f, 1f)]
    [Tooltip("0.75 = blocks 75% of incoming damage")]
    public float SwordBlockReduction = 0.75f;
    [Range(0f, 1f)]
    [Tooltip("0.90 = blocks 90% of incoming damage")]
    public float HammerBlockReduction = 0.90f;
    [Tooltip("Frontal cone angle (degrees) in which blocking works")]
    public float BlockAngle = 120f;

    [Header("Stamina Settings")]
    public float MaxStamina = 100f;
    [field: SerializeField] public float CurrentStamina { get; private set; }
    public float StaminaRegenRate = 18f;
    public float RegenDelay = 1.5f;
    [Range(0f, 1f)]
    [Tooltip("Stamina regen multiplier while holding block (0.25 = 25% speed)")]
    public float BlockingRegenMultiplier = 0.25f;
    [Tooltip("Stamina required to sprint again after hitting 0")]
    public float ExhaustionRecoveryThreshold = 20f;
    public bool InfiniteStatsCheat { get; set; }


    [Header("Action Stamina Costs")]
    public float SprintCostPerSecond = 12f;
    public float JumpCost = 15f;
    public float RollCost = 18f;
    public float BlockHitCost = 12f;
    public float UnarmedAttackCost = 8f;
    public float SwordAttackCost = 12f;
    public float HammerAttackCost = 22f;
    public float FinisherExtraCost = 6f;
    public float BowShotCost = 14f;

    [Header("HUD References")]
    public Slider HealthSlider;
    public Slider StaminaSlider;
    public float SliderSmoothSpeed = 10f;

    [Header("Player References")]
    public StarterAssetsInputs playerInputs;
    public CharacterController characterController;
    public PlayerMovement playerMovement;

    [Header("Movement Detection")]
    public float MinimumSprintSpeed = 2.5f;

    // Events
    public event Action<float, float> OnHealthChanged;  // (current, max)
    public event Action<float, float> OnStaminaChanged; // (current, max)
    public event Action<DamageInfo> OnDamaged;
    public event Action<DamageInfo> OnBlocked;
    public event Action OnDied;

    public bool IsExhausted { get; private set; }
    public bool CanSprint => !IsDead && !IsExhausted && CurrentStamina > 0.1f;
    public bool CanPerformStaminaAction => !IsDead && CurrentStamina > 0.1f;

    private float _lastDamageTime = -999f;
    private float _lastStaminaUseTime = -999f;

    private void Awake()
    {
        if (characterController == null)
            characterController = GetComponent<CharacterController>();

        if (playerInputs == null)
            playerInputs = GetComponent<StarterAssetsInputs>();

        if (playerMovement == null)
            playerMovement = GetComponent<PlayerMovement>();

        CurrentHealth = MaxHealth;
        CurrentStamina = MaxStamina;
        IsDead = false;
        IsExhausted = false;
    }

    private void Start()
    {
        InitializeSliders();
    }

    private void LateUpdate()
    {
        if (!IsDead)
        {
            HandleSprintStamina();
            RegenerateStamina();
            RegenerateHealth();
        }

        UpdateHUD();
    }

    // =============================
    // STAT UPGRADE SETTERS
    // =============================

    public void SetMaxHealth(float newMaxHealth, bool refill = true)
    {
        MaxHealth = Mathf.Max(1f, newMaxHealth);
        CurrentHealth = refill ? MaxHealth : Mathf.Clamp(CurrentHealth, 0f, MaxHealth);

        if (HealthSlider != null)
        {
            HealthSlider.minValue = 0f;
            HealthSlider.maxValue = MaxHealth;
            HealthSlider.value = CurrentHealth;
        }

        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    public void SetMaxStamina(float newMaxStamina, bool refill = true)
    {
        MaxStamina = Mathf.Max(1f, newMaxStamina);
        CurrentStamina = refill ? MaxStamina : Mathf.Clamp(CurrentStamina, 0f, MaxStamina);

        if (refill)
        {
            IsExhausted = false;
        }

        if (StaminaSlider != null)
        {
            StaminaSlider.minValue = 0f;
            StaminaSlider.maxValue = MaxStamina;
            StaminaSlider.value = CurrentStamina;
        }

        OnStaminaChanged?.Invoke(CurrentStamina, MaxStamina);
    }

    // =============================
    // HEALTH & COMBAT SYSTEM
    // =============================

    public void TakeDamage(DamageInfo info)
    {
        if (InfiniteStatsCheat) return;
        if (IsDead || info.Amount <= 0f) return;

        // 1. Dodge Roll Invulnerability (i-frames)
        if (playerMovement != null && playerMovement.IsRolling)
        {
            Debug.Log("Player dodged the attack!");
            return;
        }

        float finalDamage = info.Amount;

        // 2. Frontal Block Check (Sword or Hammer)
        if (playerMovement != null && playerMovement.IsBlocking && IsFacingAttacker(info))
        {
            float reduction = (playerMovement.CurrentWeapon == 2) ? HammerBlockReduction : SwordBlockReduction;
            finalDamage *= (1f - reduction);
            ConsumeStamina(BlockHitCost);
            OnBlocked?.Invoke(info);
            Debug.Log($"Player BLOCKED! Reduced damage from {info.Amount} to {finalDamage}");
        }

        _lastDamageTime = Time.time;

        CurrentHealth = Mathf.Clamp(CurrentHealth - finalDamage, 0f, MaxHealth);
        OnDamaged?.Invoke(info);
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);

        Debug.Log($"Player took {finalDamage} damage! HP: {CurrentHealth}/{MaxHealth}");

        if (CurrentHealth <= 0f)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;

        CurrentHealth = Mathf.Clamp(CurrentHealth + amount, 0f, MaxHealth);
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    private void RegenerateHealth()
    {
        if (!EnableHealthRegen || CurrentHealth >= MaxHealth) return;
        if (Time.time - _lastDamageTime < HealthRegenDelay) return;

        CurrentHealth = Mathf.MoveTowards(
            CurrentHealth,
            MaxHealth,
            HealthRegenRate * Time.deltaTime
        );
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    private void Die()
    {
        if (IsDead) return;

        IsDead = true;

        if (playerMovement == null)
            playerMovement = GetComponent<PlayerMovement>();

        if (playerMovement != null)
            playerMovement.HandleDeath();

        OnDied?.Invoke();
        Debug.Log("Zareth has been defeated.");
    }

    public void ResetFullStats()
    {
        CurrentHealth = MaxHealth;
        CurrentStamina = MaxStamina;
        IsDead = false;
        IsExhausted = false;

        if (playerMovement == null)
            playerMovement = GetComponent<PlayerMovement>();

        if (playerMovement != null)
            playerMovement.Revive();

        InitializeSliders();
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        OnStaminaChanged?.Invoke(CurrentStamina, MaxStamina);
    }

    private bool IsFacingAttacker(DamageInfo info)
    {
        Vector3 dirToAttacker = info.Attacker != null
            ? (info.Attacker.transform.position - transform.position)
            : -info.HitDirection;

        dirToAttacker.y = 0f;
        if (dirToAttacker.sqrMagnitude < 0.001f) return true;

        float angle = Vector3.Angle(transform.forward, dirToAttacker.normalized);
        return angle <= (BlockAngle * 0.5f);
    }

    // =============================
    // STAMINA SYSTEM
    // =============================

    private void HandleSprintStamina()
    {
        if (playerInputs == null) return;

        bool isGrounded = playerMovement != null ? playerMovement.Grounded : characterController.isGrounded;
        Vector3 velocity = characterController.velocity;
        float horizontalSpeed = new Vector3(velocity.x, 0f, velocity.z).magnitude;

        bool isSprinting =
            playerInputs.sprint &&
            playerInputs.move.sqrMagnitude > 0.01f &&
            isGrounded &&
            CanSprint &&
            (playerMovement == null || (!playerMovement.IsStrafing && !playerMovement.IsBlocking && !playerMovement.IsRolling)) &&
            horizontalSpeed > MinimumSprintSpeed;

        if (isSprinting)
        {
            ConsumeStamina(SprintCostPerSecond * Time.deltaTime);
        }
    }

    public float GetMeleeAttackCost(int weaponType, bool isFinisher)
    {
        float baseCost = weaponType switch
        {
            1 => SwordAttackCost,
            2 => HammerAttackCost,
            _ => UnarmedAttackCost
        };

        return isFinisher ? baseCost + FinisherExtraCost : baseCost;
    }

    public void ConsumeStamina(float amount)
    {
        if (InfiniteStatsCheat) return;

        if (IsDead || amount <= 0f) return;

        CurrentStamina = Mathf.Clamp(CurrentStamina - amount, 0f, MaxStamina);
        _lastStaminaUseTime = Time.time;

        if (CurrentStamina <= 0.01f)
        {
            CurrentStamina = 0f;
            IsExhausted = true;
        }

        OnStaminaChanged?.Invoke(CurrentStamina, MaxStamina);
    }

    private void RegenerateStamina()
    {
        if (Time.time - _lastStaminaUseTime < RegenDelay) return;

        if (CurrentStamina < MaxStamina)
        {
            float regenMultiplier = (playerMovement != null && playerMovement.IsBlocking)
                ? BlockingRegenMultiplier
                : 1f;

            CurrentStamina = Mathf.MoveTowards(
                CurrentStamina,
                MaxStamina,
                StaminaRegenRate * regenMultiplier * Time.deltaTime
            );

            if (IsExhausted && CurrentStamina >= ExhaustionRecoveryThreshold)
            {
                IsExhausted = false;
            }

            OnStaminaChanged?.Invoke(CurrentStamina, MaxStamina);
        }
    }

    public bool HasEnoughStamina(float amount)
    {
        return CurrentStamina >= amount;
    }

    // =============================
    // HUD SYSTEM
    // =============================

    private void InitializeSliders()
    {
        if (HealthSlider != null)
        {
            HealthSlider.minValue = 0f;
            HealthSlider.maxValue = MaxHealth;
            HealthSlider.value = CurrentHealth;
            HealthSlider.wholeNumbers = false;
            HealthSlider.interactable = false;
        }

        if (StaminaSlider != null)
        {
            StaminaSlider.minValue = 0f;
            StaminaSlider.maxValue = MaxStamina;
            StaminaSlider.value = CurrentStamina;
            StaminaSlider.wholeNumbers = false;
            StaminaSlider.interactable = false;
        }
    }

    private void UpdateHUD()
    {
        if (HealthSlider != null)
        {
            HealthSlider.value = Mathf.Lerp(
                HealthSlider.value,
                CurrentHealth,
                Time.unscaledDeltaTime * SliderSmoothSpeed
            );
        }

        if (StaminaSlider != null)
        {
            StaminaSlider.value = Mathf.Lerp(
                StaminaSlider.value,
                CurrentStamina,
                Time.unscaledDeltaTime * SliderSmoothSpeed
            );
        }
    }

    // =============================
    // TESTING FUNCTIONS
    // =============================

    [ContextMenu("Test Damage")]
    public void TestDamage()
    {
        if (Application.isPlaying)
        {
            TakeDamage(new DamageInfo
            {
                Amount = 20f,
                PoiseDamage = 0f,
                HitPoint = transform.position,
                HitDirection = -transform.forward,
                Source = WeaponSource.Unarmed,
                Attacker = null
            });
        }
    }

    [ContextMenu("Test Healing")]
    public void TestHealing()
    {
        if (Application.isPlaying) Heal(20f);
    }

    [ContextMenu("Test Stamina")]
    public void TestStamina()
    {
        if (Application.isPlaying) ConsumeStamina(25f);
    }

    [ContextMenu("Reset Health And Stamina")]
    public void TestResetStats()
    {
        if (Application.isPlaying) ResetFullStats();
    }
}
