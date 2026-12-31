using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using StarterAssets;
using RealSpellsDemo;

public class PlayerAbilities : MonoBehaviour
{
    [Header("Rage Settings")]
    public float MaxRage = 100f;
    [field: SerializeField] public float CurrentRage { get; private set; }
    [Tooltip("Start at full Rage for testing (uncheck if you want Rage to start at 0)")]
    public bool StartWithFullRage = true;
    [Tooltip("Rage gained automatically when taking a hit")]
    public float RageGainOnDamaged = 10f;
    [Tooltip("Rage gained automatically when blocking a hit")]
    public float RageGainOnBlocked = 8f;
    [Tooltip("Optional slow passive Rage gain per second (0 = combat only)")]
    public float PassiveRageRegen = 0f;

    [Header("Level Progression Ability Locks")]
    [Tooltip("When enabled, abilities unlock based on completed levels in GlobalSaveManager.")]
    public bool UseLevelProgressionLocks = true;
    [Tooltip("2 = Soul Burst stays locked until Level 2 is completed.")]
    public int SoulBurstUnlockAfterLevel = 2;
    [Tooltip("3 = Aether Override stays locked until Level 3 is completed.")]
    public int AetherOverrideUnlockAfterLevel = 3;
    [Tooltip("Optional sound played if the player presses R or T while that ability is still locked.")]
    public AudioSource AbilityAudioSource;
    public AudioClip LockedAbilitySFX;
    [Tooltip("For Editor testing only: set 0-4 to simulate completed levels. Leave at -1 to use GlobalSaveManager.")]
    [Range(-1, 4)]
    public int DebugSimulatedCompletedLevel = -1;

    [Header("Ability 1: Soul Burst")]
    public Key SoulBurstKey = Key.R;
    [Tooltip("Drag the frost_nova prefab from your Project folder here")]
    public SpellPlayer SoulBurstPrefab;
    public float SoulBurstRageCost = 50f;
    public float SoulBurstCooldown = 4f;
    public float SoulBurstDamage = 35f;
    public float SoulBurstPoiseDamage = 50f;
    public float BurstRadius = 6f;

    [Header("Soul Burst Knockback")]
    public float KnockbackDistance = 4.5f;
    public float KnockbackDuration = 0.25f;
    public LayerMask EnemyLayers = ~0;

    [Header("Ability 2: Aether Override")]
    public Key AetherOverrideKey = Key.T;
    public float AetherOverrideRageCost = 60f;
    public float AetherOverrideDuration = 10f;
    public float AetherOverrideCooldown = 15f;
    [Tooltip("1.75 = +75% attack damage, 2.0 = double damage")]
    public float AetherDamageMultiplier = 1.75f;
    [Tooltip("If checked, Soul Burst also deals boosted damage while Aether Override is active")]
    public bool BoostSoulBurstDamage = true;
    [Tooltip("Optional: child transform on Zareth's chest/torso to attach the lightning VFX (defaults to PlayerArmature)")]
    public Transform AetherVFXAnchor;
    [Tooltip("Option A: Standard blue lightning ParticleSystem/VFX prefab OR a disabled child GameObject on Zareth")]
    public GameObject AetherBodyVFX;
    [Tooltip("Option B: RealSpellsDemo looping lightning aura SpellPlayer prefab")]
    public SpellPlayer AetherSpellPrefab;

    [Header("Optional Animations")]
    public string SoulBurstAnimTrigger = "";
    public string AetherOverrideAnimTrigger = "";

    [Header("References (Auto-Found if Empty)")]
    public PlayerHealth playerHealth;
    public PlayerMovement playerMovement;
    public PlayerHUDController hudController;
    public Animator animator;

    // Live Buff & Unlock State
    public bool IsAetherOverrideActive { get; private set; }
    public bool InfiniteStatsCheat { get; set; }
    public float CurrentDamageMultiplier => IsAetherOverrideActive ? AetherDamageMultiplier : 1f;
    public bool IsSoulBurstUnlocked => IsAbilityUnlocked(SoulBurstUnlockAfterLevel);
    public bool IsAetherOverrideUnlocked => IsAbilityUnlocked(AetherOverrideUnlockAfterLevel);

    private float _soulBurstCooldownTimer = 0f;
    private float _aetherCooldownTimer = 0f;
    private Coroutine _aetherCoroutine;
    private GameObject _spawnedAetherVFX;
    private SpellPlayer _activeAetherSpell;

    private void Awake()
    {
        if (playerHealth == null) playerHealth = GetComponent<PlayerHealth>();
        if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();
        if (animator == null) animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();

        CurrentRage = StartWithFullRage ? MaxRage : 0f;

        // If AetherBodyVFX is a scene child object, make sure it starts turned off
        if (AetherBodyVFX != null && AetherBodyVFX.scene.IsValid())
        {
            AetherBodyVFX.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (playerHealth == null) playerHealth = GetComponent<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.OnDamaged += HandlePlayerDamaged;
            playerHealth.OnBlocked += HandlePlayerBlocked;
            playerHealth.OnDied += HandlePlayerDied;
        }
    }

    private void OnDisable()
    {
        if (playerHealth != null)
        {
            playerHealth.OnDamaged -= HandlePlayerDamaged;
            playerHealth.OnBlocked -= HandlePlayerBlocked;
            playerHealth.OnDied -= HandlePlayerDied;
        }
    }

    private void Start()
    {
        if (hudController == null)
            hudController = FindAnyObjectByType<PlayerHUDController>();

        UpdateRageHUD();
    }

    private void Update()
    {
        if (_soulBurstCooldownTimer > 0f)
            _soulBurstCooldownTimer -= Time.deltaTime;

        if (_aetherCooldownTimer > 0f)
            _aetherCooldownTimer -= Time.deltaTime;

        if (playerHealth != null && playerHealth.IsDead) return;

        if (PassiveRageRegen > 0f && CurrentRage < MaxRage)
        {
            AddRage(PassiveRageRegen * Time.deltaTime);
        }

        if (playerMovement != null && playerMovement.IsWeaponWheelOpen) return;

        if (Keyboard.current != null)
        {
            if (Keyboard.current[SoulBurstKey].wasPressedThisFrame)
                TryCastSoulBurst();

            if (Keyboard.current[AetherOverrideKey].wasPressedThisFrame)
                TryCastAetherOverride();
        }
    }

    // =============================
    // ABILITY UNLOCK CHECK
    // =============================

    private bool IsAbilityUnlocked(int requiredCompletedLevel)
    {
        if (!UseLevelProgressionLocks || requiredCompletedLevel <= 0)
            return true;

        if (DebugSimulatedCompletedLevel >= 0)
            return DebugSimulatedCompletedLevel >= requiredCompletedLevel;

        if (GlobalSaveManager.Instance != null)
            return GlobalSaveManager.Instance.IsRealmCompleted(requiredCompletedLevel);

        return false;
    }

    private void PlayLockedFeedback(string abilityName, int requiredLevel)
    {
        if (AbilityAudioSource != null && LockedAbilitySFX != null)
        {
            AbilityAudioSource.PlayOneShot(LockedAbilitySFX);
        }

        Debug.Log($"{abilityName} is LOCKED! Complete Level {requiredLevel} to unlock.");
    }

    // =============================
    // RAGE MANAGEMENT
    // =============================

    public void SetMaxRage(float newMaxRage, bool refill = true)
    {
        MaxRage = Mathf.Max(1f, newMaxRage);
        CurrentRage = refill ? MaxRage : Mathf.Clamp(CurrentRage, 0f, MaxRage);

        if (hudController == null)
            hudController = FindAnyObjectByType<PlayerHUDController>();

        UpdateRageHUD();
    }

    public void AddRage(float amount)
    {
        if (amount <= 0f || (playerHealth != null && playerHealth.IsDead)) return;

        CurrentRage = Mathf.Clamp(CurrentRage + amount, 0f, MaxRage);
        UpdateRageHUD();
    }

    public bool TrySpendRage(float cost)
    {
        if (InfiniteStatsCheat) return true;
        if (CurrentRage < cost) return false;

        CurrentRage = Mathf.Clamp(CurrentRage - cost, 0f, MaxRage);
        UpdateRageHUD();
        return true;
    }

    private void UpdateRageHUD()
    {
        if (hudController != null)
        {
            hudController.UpdateRageBar(CurrentRage, MaxRage);
        }
    }

    private void HandlePlayerDamaged(DamageInfo info) => AddRage(RageGainOnDamaged);
    private void HandlePlayerBlocked(DamageInfo info) => AddRage(RageGainOnBlocked);
    private void HandlePlayerDied() => EndAetherOverrideImmediate();

    // =============================
    // ABILITY 1: SOUL BURST
    // =============================

    public void TryCastSoulBurst()
    {
        if (!IsSoulBurstUnlocked)
        {
            PlayLockedFeedback("Soul Burst", SoulBurstUnlockAfterLevel);
            return;
        }

        if (_soulBurstCooldownTimer > 0f) return;
        if (SoulBurstPrefab == null)
        {
            Debug.LogWarning("PlayerAbilities: Assign the frost_nova prefab to SoulBurstPrefab!");
            return;
        }

        if (!TrySpendRage(SoulBurstRageCost))
        {
            Debug.Log("Not enough Rage for Soul Burst!");
            return;
        }

        _soulBurstCooldownTimer = SoulBurstCooldown;

        if (animator != null && !string.IsNullOrEmpty(SoulBurstAnimTrigger))
        {
            animator.ResetTrigger(SoulBurstAnimTrigger);
            animator.SetTrigger(SoulBurstAnimTrigger);
        }

        SpellPlayer spell = Instantiate(SoulBurstPrefab, transform.position, transform.rotation);
        spell.ignoreRoot = transform.root;

        spell.Released += HandleSoulBurstRelease;
        spell.Finished += HandleSpellFinished;

        Vector3 origin = transform.position;
        Vector3 forwardPoint = origin + transform.forward * BurstRadius;
        spell.Cast(origin, forwardPoint, transform, transform, null);
    }

    private void HandleSoulBurstRelease(SpellPlayer spell)
    {
        spell.Released -= HandleSoulBurstRelease;
        ApplySoulBurstImpact(transform.position);
    }

    private void HandleSpellFinished(SpellPlayer spell)
    {
        spell.Finished -= HandleSpellFinished;
        if (spell != null) Destroy(spell.gameObject);
    }

    private void ApplySoulBurstImpact(Vector3 center)
    {
        Collider[] hits = Physics.OverlapSphere(center, BurstRadius, EnemyLayers, QueryTriggerInteraction.Ignore);
        HashSet<Transform> processedRoots = new HashSet<Transform>();

        float finalDamage = BoostSoulBurstDamage ? SoulBurstDamage * CurrentDamageMultiplier : SoulBurstDamage;

        foreach (Collider col in hits)
        {
            if (col.transform.root == transform.root) continue;

            IDamageable damageable = col.GetComponentInParent<IDamageable>();
            if (damageable == null || damageable is PlayerHealth) continue;

            if (damageable is not Component damageableComp) continue;
            Transform enemyRoot = damageableComp.transform;

            if (enemyRoot.CompareTag("Player")) continue;

            if (!processedRoots.Add(enemyRoot)) continue;

            Vector3 pushDir = enemyRoot.position - center;
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.001f) pushDir = transform.forward;
            pushDir.Normalize();

            damageable.TakeDamage(new DamageInfo
            {
                Amount = finalDamage,
                PoiseDamage = SoulBurstPoiseDamage,
                HitPoint = col.ClosestPoint(center),
                HitDirection = pushDir,
                Source = WeaponSource.Unarmed,
                Attacker = gameObject
            });

            StartCoroutine(PushEnemyBack(enemyRoot, pushDir));
        }
    }

    private IEnumerator PushEnemyBack(Transform enemyRoot, Vector3 pushDir)
    {
        if (enemyRoot == null) yield break;

        Rigidbody rb = enemyRoot.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic)
        {
            rb.AddForce(pushDir * (KnockbackDistance / Mathf.Max(0.05f, KnockbackDuration)), ForceMode.VelocityChange);
            yield break;
        }

        NavMeshAgent agent = enemyRoot.GetComponent<NavMeshAgent>();
        CharacterController cc = enemyRoot.GetComponent<CharacterController>();

        Boss boss = enemyRoot.GetComponent<Boss>();
        float distance = boss != null
            ? KnockbackDistance * (1f - boss.knockbackResistance)
            : KnockbackDistance;

        if (distance <= 0.05f) yield break;

        float elapsed = 0f;
        float speed = distance / Mathf.Max(0.05f, KnockbackDuration);

        while (elapsed < KnockbackDuration && enemyRoot != null)
        {
            if (boss != null && boss.IsDead) yield break;

            float t = elapsed / KnockbackDuration;
            float easeOut = 1f - t;
            Vector3 step = pushDir * (speed * easeOut * 2f * Time.deltaTime);

            if (agent != null && agent.enabled && agent.isOnNavMesh)
                agent.Move(step);
            else if (cc != null && cc.enabled)
                cc.Move(step);

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh && (boss == null || !boss.IsDead))
        {
            agent.isStopped = false;
            agent.ResetPath();
            agent.SetDestination(transform.position);
        }
    }

    // =============================
    // ABILITY 2: AETHER OVERRIDE
    // =============================

    public void TryCastAetherOverride()
    {
        if (!IsAetherOverrideUnlocked)
        {
            PlayLockedFeedback("Aether Override", AetherOverrideUnlockAfterLevel);
            return;
        }

        if (IsAetherOverrideActive || _aetherCooldownTimer > 0f) return;

        if (!TrySpendRage(AetherOverrideRageCost))
        {
            Debug.Log("Not enough Rage for Aether Override!");
            return;
        }

        _aetherCooldownTimer = AetherOverrideCooldown;

        if (animator != null && !string.IsNullOrEmpty(AetherOverrideAnimTrigger))
        {
            animator.ResetTrigger(AetherOverrideAnimTrigger);
            animator.SetTrigger(AetherOverrideAnimTrigger);
        }

        if (_aetherCoroutine != null) StopCoroutine(_aetherCoroutine);
        _aetherCoroutine = StartCoroutine(AetherOverrideRoutine());
    }

    private IEnumerator AetherOverrideRoutine()
    {
        IsAetherOverrideActive = true;
        StartAetherVFX();
        Debug.Log($"Aether Override ACTIVE! Attack damage x{AetherDamageMultiplier} for {AetherOverrideDuration}s.");

        yield return new WaitForSeconds(AetherOverrideDuration);

        StopAetherVFX();
        IsAetherOverrideActive = false;
        _aetherCoroutine = null;
        Debug.Log("Aether Override ended.");
    }

    private void StartAetherVFX()
    {
        Transform anchor = AetherVFXAnchor != null ? AetherVFXAnchor : transform;

        if (AetherBodyVFX != null)
        {
            if (AetherBodyVFX.scene.IsValid())
            {
                AetherBodyVFX.SetActive(true);
            }
            else
            {
                _spawnedAetherVFX = Instantiate(AetherBodyVFX, anchor.position, anchor.rotation, anchor);
            }
        }

        if (AetherSpellPrefab != null)
        {
            _activeAetherSpell = Instantiate(AetherSpellPrefab, anchor.position, anchor.rotation);
            _activeAetherSpell.ignoreRoot = transform.root;
            _activeAetherSpell.casterBody = anchor;
            _activeAetherSpell.Finished += HandleSpellFinished;
            _activeAetherSpell.Cast(anchor.position, anchor.position + transform.forward, transform, anchor, null);
        }
    }

    private void StopAetherVFX()
    {
        if (AetherBodyVFX != null && AetherBodyVFX.scene.IsValid())
        {
            AetherBodyVFX.SetActive(false);
        }

        if (_spawnedAetherVFX != null)
        {
            Destroy(_spawnedAetherVFX);
            _spawnedAetherVFX = null;
        }

        if (_activeAetherSpell != null)
        {
            _activeAetherSpell.StopLoop();
            _activeAetherSpell = null;
        }
    }

    private void EndAetherOverrideImmediate()
    {
        if (_aetherCoroutine != null)
        {
            StopCoroutine(_aetherCoroutine);
            _aetherCoroutine = null;
        }

        StopAetherVFX();
        IsAetherOverrideActive = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, BurstRadius);
    }

    [ContextMenu("Refill Full Rage")]
    public void RefillFullRage()
    {
        if (Application.isPlaying) AddRage(MaxRage);
    }
}
