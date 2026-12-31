using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;
using Unity.Behavior;
using Unity.Cinemachine;
using RealSpellsDemo;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(BehaviorGraphAgent))]
[RequireComponent(typeof(NavMeshAgent))]
public class Boss : MonoBehaviour, IDamageable
{
    [Header("Boss Stats")]
    [SerializeField] private float maxHealth = 500f;
    [Tooltip("Health at which Phase 2 starts (Attacks 1-4). Set to 1000 for Malzahar.")]
    [SerializeField] private float enrageHealthThreshold = 250f;
    [SerializeField] private float attackRange = 3.0f;
    [SerializeField] private float rotationSpeed = 6f;
    [Range(0f, 1f)]
    [Tooltip("0.65 = Boss resists 65% of knockback distance")]
    public float knockbackResistance = 0.65f;

    [Header("Phase 3 Settings (Final Boss)")]
    [Tooltip("Check this ON for Malzahar to unlock Phase 3 (Attacks 1-6 + Thunder Strike)")]
    [SerializeField] private bool enablePhase3 = false;
    [Tooltip("Health at which Phase 3 starts. Set to 500 for Malzahar.")]
    [SerializeField] private float phase3HealthThreshold = 500f;

    [Header("Phase 3 Special: Thunder Strike")]
    [Tooltip("Drag your Thunder Strike SpellPlayer prefab from RealSpellsDemo here")]
    public SpellPlayer thunderStrikePrefab;
    [Tooltip("Optional: ground warning ring/VFX shown at the locked spot before the bolt lands")]
    public GameObject thunderWarningPrefab;
    public float thunderStrikeCooldown = 7f;
    [Tooltip("Seconds between locking Zareth's spot and the bolt hitting (gives time to move/roll out). Set 0 to use SpellPlayer.Released.")]
    public float thunderStrikeImpactDelay = 0.9f;
    public float thunderStrikeDamage = 45f;
    [Tooltip("Zareth ONLY takes damage if he is still within this radius when the bolt lands")]
    public float thunderStrikeRadius = 2.0f;
    public float thunderStrikeMaxRange = 20f;
    [Tooltip("Optional Animator trigger when casting Thunder Strike (leave empty if none)")]
    public string thunderStrikeAnimTrigger = "";

    public float CurrentHealth { get; private set; }
    public int CurrentPhase { get; private set; } = 1;
    public bool IsDead { get; private set; }
    public bool HasEnraged { get; private set; }
    public bool HasEnteredPhase3 { get; private set; }

    [Header("UI Components")]
    [Tooltip("Name displayed above the boss health bar (e.g., Balrux, Malzahar).")]
    public string bossName = "Balrux";
    [Tooltip("Auto-finds 'BossBar_Panel' if left empty.")]
    public GameObject bossBarPanel;
    [Tooltip("Drag the Boss_Health_Bar slider here. Auto-finds 'Boss_Health_Bar' if left empty.")]
    public Slider healthBarSlider;
    [Tooltip("Auto-finds the text label inside BossBar_Panel if left empty.")]
    public TMP_Text bossNameText;
    public float sliderSmoothSpeed = 8f;

    [Header("Combat Hitbox & Damage")]
    public Transform attackHitbox;
    public float hitboxRadius = 1.8f;
    public LayerMask playerLayer = ~0;

    [Header("Attack Damage Profiles")]
    public float attack1Damage = 15f;
    public float attack2Damage = 25f;
    public float attack3Damage = 40f;
    public float attack4Damage = 55f;
    public float attack5Damage = 65f;
    public float attack6Damage = 80f;

    [Header("Footstep Audio")]
    public AudioSource footstepSource;
    public AudioClip[] footstepSounds;
    [Range(0.7f, 1.3f)] public float minPitch = 0.85f;
    [Range(0.7f, 1.3f)] public float maxPitch = 1.15f;
    [Range(0.5f, 1.0f)] public float minVolume = 0.8f;
    [Range(0.5f, 1.0f)] public float maxVolume = 1.0f;

    [Header("Weapon Audio & Camera Shake")]
    public AudioSource weaponSource;
    public AudioClip[] swordSwingSounds;
    public CinemachineImpulseSource stepImpulse;
    public CinemachineImpulseSource attackImpulse;

    [Header("Events")]
    public UnityEvent onBossDefeated;
    public event System.Action OnDied;

    private Animator animator;
    private Collider bossCollider;
    private BehaviorGraphAgent behaviorAgent;
    private NavMeshAgent agent;
    private Transform playerTarget;
    private PlayerHealth playerHealth;

    private int animIDSpeed;
    private int animIDEnrage;
    private int animIDDie;
    private float _thunderStrikeTimer;
    private Vector3 _lastStrikePosition;
    private bool _hasActiveStrikeGizmo;

    private void Awake()
    {
        CurrentHealth = maxHealth;
        CurrentPhase = 1;
        IsDead = false;
        HasEnraged = false;
        HasEnteredPhase3 = false;

        animator = GetComponent<Animator>();
        bossCollider = GetComponent<Collider>();
        behaviorAgent = GetComponent<BehaviorGraphAgent>();
        agent = GetComponent<NavMeshAgent>();

        animIDSpeed = Animator.StringToHash("Speed");
        animIDEnrage = Animator.StringToHash("Enrage");
        animIDDie = Animator.StringToHash("Die");

        if (agent != null)
        {
            agent.stoppingDistance = Mathf.Max(0.5f, attackRange - 0.5f);
        }

        FindPlayer();
    }

    private void OnEnable()
    {
        if (IsDead) return;

        if (playerTarget == null)
        {
            FindPlayer();
        }

        // Ensure NavMeshAgent snaps to the baked surface when activated mid-level
        if (agent != null && !agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }
        }

        InitializeHealthBar();
    }

    private void Start()
    {
        InitializeBlackboard();
        InitializeHealthBar();
    }

    private void FindPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTarget = playerObj.transform;
            playerHealth = playerObj.GetComponent<PlayerHealth>();
        }
    }

    private void InitializeBlackboard()
    {
        if (behaviorAgent == null) return;

        behaviorAgent.SetVariableValue("Health", CurrentHealth);
        behaviorAgent.SetVariableValue("MaxHealth", maxHealth);
        behaviorAgent.SetVariableValue("HasEnraged", false);
        behaviorAgent.SetVariableValue("Phase", CurrentPhase);
        behaviorAgent.SetVariableValue("AttackRange", attackRange);

        if (playerTarget != null)
        {
            behaviorAgent.SetVariableValue("Target", playerTarget.gameObject);
        }
    }

    private void InitializeHealthBar()
    {
        if (bossBarPanel == null)
        {
            Transform[] allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Transform t in allTransforms)
            {
                if (t.name == "BossBar_Panel")
                {
                    bossBarPanel = t.gameObject;
                    break;
                }
            }
        }

        if (healthBarSlider == null)
        {
            if (bossBarPanel != null)
            {
                healthBarSlider = bossBarPanel.GetComponentInChildren<Slider>(true);
            }

            if (healthBarSlider == null)
            {
                Slider[] allSliders = FindObjectsByType<Slider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (Slider s in allSliders)
                {
                    if (s.gameObject.name == "Boss_Health_Bar" ||
                        (s.transform.parent != null && s.transform.parent.name == "Boss_Health_Bar"))
                    {
                        healthBarSlider = s;
                        break;
                    }
                }
            }
        }

        if (bossBarPanel != null)
        {
            bossBarPanel.SetActive(true);

            if (bossNameText == null)
            {
                bossNameText = bossBarPanel.GetComponentInChildren<TMP_Text>(true);
            }

            if (bossNameText != null && !string.IsNullOrEmpty(bossName))
            {
                bossNameText.text = bossName;
            }
            else if (!string.IsNullOrEmpty(bossName))
            {
                Text legacyText = bossBarPanel.GetComponentInChildren<Text>(true);
                if (legacyText != null) legacyText.text = bossName;
            }
        }

        if (healthBarSlider != null)
        {
            healthBarSlider.gameObject.SetActive(true);
            healthBarSlider.minValue = 0f;
            healthBarSlider.maxValue = maxHealth;
            healthBarSlider.value = CurrentHealth;
            healthBarSlider.interactable = false;
        }
        else
        {
            Debug.LogWarning("Boss: Could not find 'Boss_Health_Bar' Slider in this scene!");
        }
    }

    private void Update()
    {
        if (healthBarSlider != null)
        {
            healthBarSlider.value = Mathf.Lerp(
                healthBarSlider.value,
                CurrentHealth,
                Time.deltaTime * sliderSmoothSpeed
            );
        }

        if (IsDead) return;

        if (animator != null && agent != null)
        {
            float normalizedSpeed = agent.speed > 0.01f ? agent.velocity.magnitude / agent.speed : 0f;
            animator.SetFloat(animIDSpeed, normalizedSpeed, 0.1f, Time.deltaTime);
        }

        if (enablePhase3 && HasEnteredPhase3 && thunderStrikePrefab != null && playerTarget != null)
        {
            if (playerHealth != null && playerHealth.IsDead) return;

            _thunderStrikeTimer -= Time.deltaTime;
            if (_thunderStrikeTimer <= 0f)
            {
                float dist = Vector3.Distance(transform.position, playerTarget.position);
                if (dist <= thunderStrikeMaxRange)
                {
                    CastThunderStrike();
                    _thunderStrikeTimer = thunderStrikeCooldown;
                }
            }
        }
    }

    private void LateUpdate()
    {
        if (IsDead || playerTarget == null || agent == null) return;

        if (playerHealth != null && playerHealth.IsDead)
        {
            if (agent.isOnNavMesh) agent.isStopped = true;
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, playerTarget.position);

        if (distanceToPlayer > agent.stoppingDistance)
        {
            if (agent.isOnNavMesh && !agent.hasPath && !agent.pathPending && !agent.isStopped)
            {
                agent.SetDestination(playerTarget.position);
            }

            Vector3 direction = playerTarget.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    Quaternion.LookRotation(direction.normalized),
                    Time.deltaTime * rotationSpeed
                );
            }
        }
    }

    // =============================
    // IDAMAGEABLE IMPLEMENTATION
    // =============================

    public void TakeDamage(DamageInfo info)
    {
        if (IsDead || info.Amount <= 0f) return;

        CurrentHealth = Mathf.Clamp(CurrentHealth - info.Amount, 0f, maxHealth);

        if (behaviorAgent != null)
        {
            behaviorAgent.SetVariableValue("Health", CurrentHealth);
        }

        if (healthBarSlider == null || (bossBarPanel != null && !bossBarPanel.activeSelf))
        {
            InitializeHealthBar();
        }

        Debug.Log($"Boss took {info.Amount} damage! HP: {CurrentHealth}/{maxHealth}");

        if (CurrentHealth <= 0f)
        {
            Die();
            return;
        }

        if (enablePhase3 && !HasEnteredPhase3 && CurrentHealth <= phase3HealthThreshold)
        {
            TriggerPhase3();
        }
        else if (!HasEnraged && CurrentHealth <= enrageHealthThreshold)
        {
            TriggerEnrage();
        }
    }

    private void TriggerEnrage()
    {
        HasEnraged = true;
        CurrentPhase = 2;

        if (behaviorAgent != null)
        {
            behaviorAgent.SetVariableValue("HasEnraged", true);
            behaviorAgent.SetVariableValue("Phase", CurrentPhase);
        }

        if (animator != null)
        {
            animator.ResetTrigger(animIDEnrage);
            animator.SetTrigger(animIDEnrage);
        }

        Debug.Log("Boss entered Phase 2 (Attacks 1-4 unlocked)!");
    }

    private void TriggerPhase3()
    {
        HasEnraged = true;
        HasEnteredPhase3 = true;
        CurrentPhase = 3;
        _thunderStrikeTimer = 2.0f;

        if (behaviorAgent != null)
        {
            behaviorAgent.SetVariableValue("HasEnraged", true);
            behaviorAgent.SetVariableValue("Phase", CurrentPhase);
        }

        if (animator != null)
        {
            animator.ResetTrigger(animIDEnrage);
            animator.SetTrigger(animIDEnrage);
        }

        Debug.Log("Boss entered Phase 3 (All 6 attacks + Thunder Strike unlocked)!");
    }

    // =============================
    // PHASE 3: THUNDER STRIKE
    // =============================

    private void CastThunderStrike()
    {
        if (IsDead || thunderStrikePrefab == null || playerTarget == null) return;

        Vector3 strikePosition = playerTarget.position;
        _lastStrikePosition = strikePosition;
        _hasActiveStrikeGizmo = true;

        if (animator != null && !string.IsNullOrEmpty(thunderStrikeAnimTrigger))
        {
            animator.ResetTrigger(thunderStrikeAnimTrigger);
            animator.SetTrigger(thunderStrikeAnimTrigger);
        }

        if (thunderStrikeImpactDelay > 0f)
        {
            StartCoroutine(ThunderStrikeDelayedRoutine(strikePosition));
        }
        else
        {
            SpellPlayer spell = Instantiate(thunderStrikePrefab, strikePosition, Quaternion.identity);
            spell.ignoreRoot = transform.root;
            spell.Released += (s) => ApplyThunderStrikeDamage(strikePosition);
            spell.Finished += HandleSpellFinished;
            spell.Cast(transform.position, strikePosition, transform, transform, null);
        }
    }

    private IEnumerator ThunderStrikeDelayedRoutine(Vector3 strikeCenter)
    {
        GameObject warning = null;
        if (thunderWarningPrefab != null)
        {
            warning = Instantiate(thunderWarningPrefab, strikeCenter, Quaternion.identity);
        }

        yield return new WaitForSeconds(thunderStrikeImpactDelay);

        if (warning != null) Destroy(warning);
        if (IsDead) yield break;

        SpellPlayer spell = Instantiate(thunderStrikePrefab, strikeCenter, Quaternion.identity);
        spell.ignoreRoot = transform.root;
        spell.Finished += HandleSpellFinished;
        spell.Cast(transform.position, strikeCenter, transform, transform, null);

        ApplyThunderStrikeDamage(strikeCenter);
    }

    private void ApplyThunderStrikeDamage(Vector3 strikeCenter)
    {
        if (IsDead || playerTarget == null) return;
        if (playerHealth != null && playerHealth.IsDead) return;

        if (attackImpulse != null) attackImpulse.GenerateImpulseWithForce(0.8f);

        Vector3 strikeFlat = new Vector3(strikeCenter.x, 0f, strikeCenter.z);
        Vector3 playerFlat = new Vector3(playerTarget.position.x, 0f, playerTarget.position.z);
        float distanceToStrike = Vector3.Distance(strikeFlat, playerFlat);

        if (distanceToStrike > thunderStrikeRadius)
        {
            Debug.Log($"Player dodged Thunder Strike! (Distance: {distanceToStrike:F2}m > Radius: {thunderStrikeRadius:F2}m)");
            return;
        }

        Vector3 hitDir = playerFlat - strikeFlat;
        hitDir = hitDir.sqrMagnitude > 0.001f ? hitDir.normalized : transform.forward;

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(new DamageInfo
            {
                Amount = thunderStrikeDamage,
                PoiseDamage = thunderStrikeDamage,
                HitPoint = playerTarget.position,
                HitDirection = hitDir,
                Source = WeaponSource.Unarmed,
                Attacker = gameObject
            });

            Debug.Log($"Thunder Strike HIT player! (Distance: {distanceToStrike:F2}m <= Radius: {thunderStrikeRadius:F2}m)");
        }
    }

    private void HandleSpellFinished(SpellPlayer spell)
    {
        spell.Finished -= HandleSpellFinished;
        if (spell != null) Destroy(spell.gameObject);
    }

    private void Die()
    {
        if (IsDead) return;
        IsDead = true;

        if (bossCollider != null) bossCollider.enabled = false;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        if (behaviorAgent != null)
        {
            behaviorAgent.SetVariableValue("Health", 0f);
            behaviorAgent.enabled = false;
        }

        if (animator != null)
        {
            animator.SetFloat(animIDSpeed, 0f);
            animator.ResetTrigger(animIDEnrage);
            animator.ResetTrigger(animIDDie);
            animator.SetTrigger(animIDDie);
        }

        if (bossBarPanel != null)
        {
            bossBarPanel.SetActive(false);
        }
        else if (healthBarSlider != null)
        {
            healthBarSlider.gameObject.SetActive(false);
        }

        OnDied?.Invoke();
        onBossDefeated?.Invoke();
        Debug.Log("Boss defeated!");
    }

    // =============================
    // ANIMATION EVENTS
    // =============================

    public void FacePlayerImmediately()
    {
        if (IsDead || playerTarget == null) return;

        Vector3 direction = playerTarget.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direction.normalized);
        }
    }

    public void PlayFootstep()
    {
        if (IsDead) return;

        if (animator != null && animator.layerCount > 1)
        {
            AnimatorStateInfo attackLayerInfo = animator.GetCurrentAnimatorStateInfo(1);
            if (!attackLayerInfo.IsName("Empty") && !attackLayerInfo.IsName("Resting")) return;
        }

        if (footstepSource != null && footstepSounds != null && footstepSounds.Length > 0)
        {
            int randomIndex = Random.Range(0, footstepSounds.Length);
            footstepSource.pitch = Random.Range(minPitch, maxPitch);
            footstepSource.volume = Random.Range(minVolume, maxVolume);
            footstepSource.PlayOneShot(footstepSounds[randomIndex]);
        }

        if (stepImpulse != null) stepImpulse.GenerateImpulseWithForce(0.15f);
    }

    public void PlayWeaponSwing(int attackType)
    {
        if (IsDead) return;

        float activeDamage = attackType switch
        {
            1 => attack1Damage,
            2 => attack2Damage,
            3 => attack3Damage,
            4 => attack4Damage,
            5 => attack5Damage,
            6 => attack6Damage,
            _ => attack1Damage
        };

        if (weaponSource != null && swordSwingSounds != null && swordSwingSounds.Length > 0)
        {
            int randomIndex = Random.Range(0, swordSwingSounds.Length);
            weaponSource.pitch = Random.Range(minPitch, maxPitch);
            weaponSource.volume = Random.Range(minVolume, maxVolume);
            weaponSource.PlayOneShot(swordSwingSounds[randomIndex]);
        }

        if (attackImpulse != null) attackImpulse.GenerateImpulseWithForce(0.6f);

        if (attackHitbox == null) return;

        Collider[] hits = Physics.OverlapSphere(attackHitbox.position, hitboxRadius, playerLayer, QueryTriggerInteraction.Ignore);
        HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();

        foreach (Collider col in hits)
        {
            if (col.transform.IsChildOf(transform)) continue;

            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target == null || !damagedTargets.Add(target)) continue;

            Vector3 hitDir = col.transform.position - transform.position;
            hitDir.y = 0f;
            hitDir = hitDir.sqrMagnitude > 0.001f ? hitDir.normalized : transform.forward;

            target.TakeDamage(new DamageInfo
            {
                Amount = activeDamage,
                PoiseDamage = activeDamage,
                HitPoint = col.ClosestPoint(attackHitbox.position),
                HitDirection = hitDir,
                Source = WeaponSource.Unarmed,
                Attacker = gameObject
            });
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (attackHitbox != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackHitbox.position, hitboxRadius);
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        if (_hasActiveStrikeGizmo)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(_lastStrikePosition, thunderStrikeRadius);
        }
    }
}
