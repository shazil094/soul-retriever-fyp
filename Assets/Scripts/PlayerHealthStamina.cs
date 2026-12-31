
using UnityEngine;
using UnityEngine.UI;
using StarterAssets;

[RequireComponent(typeof(CharacterController))]
public class PlayerHealthStamina : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("Stamina Settings")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float sprintCostPerSecond = 10f;
    public float jumpCost = 15f;
    public float staminaRegenRate = 15f;
    public float regenDelay = 1.5f;

    [Header("HUD References")]
    public Slider healthSlider;
    public Slider staminaSlider;

    [Header("Player References")]
    public StarterAssetsInputs playerInputs;
    public CharacterController characterController;

    [Header("Movement Detection")]
    public float minimumSprintSpeed = 2.5f;
    public float minimumJumpVelocity = 1.5f;

    [Header("Slider Animation")]
    public float sliderSmoothSpeed = 10f;

    [Header("Player State")]
    public bool isDead;

    private float lastStaminaUseTime;
    private bool wasGrounded;
    private float previousVerticalVelocity;

    private void Awake()
    {
        if (characterController == null)
            characterController =
                GetComponent<CharacterController>();

        if (playerInputs == null)
            playerInputs =
                GetComponent<StarterAssetsInputs>();

        currentHealth = maxHealth;
        currentStamina = maxStamina;
        isDead = false;
    }

    private void Start()
    {
        wasGrounded = characterController.isGrounded;

        InitializeSliders();
    }

    private void LateUpdate()
    {
        if (!isDead)
        {
            HandleSprintStamina();
            HandleJumpStamina();
            RegenerateStamina();
        }

        UpdateHUD();

        wasGrounded = characterController.isGrounded;

        previousVerticalVelocity =
            characterController.velocity.y;
    }

    // =============================
    // HEALTH SYSTEM
    // =============================

    public void TakeDamage(float damage)
    {
        if (isDead || damage <= 0f)
            return;

        currentHealth = Mathf.Clamp(
            currentHealth - damage,
            0f,
            maxHealth
        );

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        currentHealth = Mathf.Clamp(
            currentHealth + amount,
            0f,
            maxHealth
        );
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log("Zareth has been defeated.");

        // Death animation and checkpoint respawn
        // can be connected here later.
    }

    public void ResetFullStats()
    {
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        isDead = false;

        InitializeSliders();
    }

    // =============================
    // STAMINA SYSTEM
    // =============================

    private void HandleSprintStamina()
    {
        if (playerInputs == null)
            return;

        Vector3 velocity = characterController.velocity;

        float horizontalSpeed = new Vector3(
            velocity.x,
            0f,
            velocity.z
        ).magnitude;

        bool isSprinting =
            playerInputs.sprint &&
            playerInputs.move.sqrMagnitude > 0.01f &&
            characterController.isGrounded &&
            horizontalSpeed > minimumSprintSpeed;

        if (isSprinting)
        {
            ConsumeStamina(
                sprintCostPerSecond * Time.deltaTime
            );
        }
    }

    private void HandleJumpStamina()
    {
        if (playerInputs == null)
            return;

        float verticalVelocity =
            characterController.velocity.y;

        bool hasJumped =
            wasGrounded &&
            playerInputs.jump &&
            verticalVelocity > minimumJumpVelocity &&
            previousVerticalVelocity <= minimumJumpVelocity;

        if (hasJumped)
        {
            ConsumeStamina(jumpCost);
        }
    }

    public void ConsumeStamina(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        currentStamina = Mathf.Clamp(
            currentStamina - amount,
            0f,
            maxStamina
        );

        lastStaminaUseTime = Time.time;
    }

    private void RegenerateStamina()
    {
        if (Time.time - lastStaminaUseTime < regenDelay)
            return;

        if (currentStamina < maxStamina)
        {
            currentStamina = Mathf.MoveTowards(
                currentStamina,
                maxStamina,
                staminaRegenRate * Time.deltaTime
            );
        }
    }

    public bool HasEnoughStamina(float amount)
    {
        return currentStamina >= amount;
    }

    // =============================
    // HUD SYSTEM
    // =============================

    private void InitializeSliders()
    {
        if (healthSlider != null)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
            healthSlider.wholeNumbers = false;
            healthSlider.interactable = false;
        }

        if (staminaSlider != null)
        {
            staminaSlider.minValue = 0f;
            staminaSlider.maxValue = maxStamina;
            staminaSlider.value = currentStamina;
            staminaSlider.wholeNumbers = false;
            staminaSlider.interactable = false;
        }
    }

    private void UpdateHUD()
    {
        if (healthSlider != null)
        {
            healthSlider.value = Mathf.Lerp(
                healthSlider.value,
                currentHealth,
                Time.unscaledDeltaTime * sliderSmoothSpeed
            );
        }

        if (staminaSlider != null)
        {
            staminaSlider.value = Mathf.Lerp(
                staminaSlider.value,
                currentStamina,
                Time.unscaledDeltaTime * sliderSmoothSpeed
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
            TakeDamage(20f);
    }

    [ContextMenu("Test Healing")]
    public void TestHealing()
    {
        if (Application.isPlaying)
            Heal(20f);
    }

    [ContextMenu("Test Stamina")]
    public void TestStamina()
    {
        if (Application.isPlaying)
            ConsumeStamina(25f);
    }

    [ContextMenu("Reset Health And Stamina")]
    public void TestResetStats()
    {
        if (Application.isPlaying)
            ResetFullStats();
    }
}
