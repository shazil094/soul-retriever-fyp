
using UnityEngine;
using StarterAssets;

[DefaultExecutionOrder(-100)]
public class PlayerCombatStamina : MonoBehaviour
{
    [Header("Player References")]
    public PlayerHealthStamina playerStats;
    public StarterAssetsInputs playerInputs;

    [Header("Attack Stamina Costs")]
    public float unarmedAttackCost = 5f;
    public float swordAttackCost = 10f;
    public float hammerAttackCost = 20f;
    public float bowAttackCost = 12f;

    [Header("Other Stamina Costs")]
    public float rollCost = 15f;
    public float blockCost = 5f;

    [Header("Exhaustion Settings")]
    public float exhaustionThreshold = 20f;
    public float recoveryThreshold = 50f;

    [Header("Player State")]
    public bool isExhausted = false;

    private void Awake()
    {
        if (playerStats == null)
        {
            playerStats =
                GetComponentInParent<PlayerHealthStamina>();
        }

        if (playerInputs == null)
        {
            playerInputs =
                GetComponentInParent<StarterAssetsInputs>();
        }

        if (playerStats == null || playerInputs == null)
        {
            Debug.LogError(
                "Player stamina or input reference is missing!",
                this
            );

            enabled = false;
        }
    }

    private void Update()
    {
        CheckExhaustion();

        if (isExhausted)
        {
            RestrictPlayerActions();
        }
    }

    // =================================
    // EXHAUSTION SYSTEM
    // =================================

    private void CheckExhaustion()
    {
        float stamina = playerStats.currentStamina;

        // Enter exhaustion below 20 stamina
        if (!isExhausted &&
            stamina < exhaustionThreshold)
        {
            isExhausted = true;

            Debug.Log("Zareth is exhausted!");
        }

        // Recover only after reaching 50 stamina
        else if (isExhausted &&
                 stamina >= recoveryThreshold)
        {
            isExhausted = false;

            Debug.Log("Zareth has recovered!");
        }
    }

    private void RestrictPlayerActions()
    {
        // Disable sprinting
        playerInputs.sprint = false;

        // Disable jumping
        playerInputs.jump = false;
    }

    public bool CanPerformAction(float staminaCost)
    {
        if (playerStats == null)
            return false;

        if (playerStats.isDead)
            return false;

        if (isExhausted ||
            playerStats.currentStamina < exhaustionThreshold)
            return false;

        return playerStats.currentStamina >= staminaCost;
    }

    // =================================
    // COMBAT STAMINA SYSTEM
    // =================================

    public void UnarmedAttack()
    {
        SpendStamina(unarmedAttackCost);
    }

    public void SwordAttack()
    {
        SpendStamina(swordAttackCost);
    }

    public void HammerAttack()
    {
        SpendStamina(hammerAttackCost);
    }

    public void BowAttack()
    {
        SpendStamina(bowAttackCost);
    }

    public void Roll()
    {
        SpendStamina(rollCost);
    }

    public void BlockHit()
    {
        SpendStamina(blockCost);
    }

    private void SpendStamina(float amount)
    {
        if (playerStats == null || playerStats.isDead)
            return;

        playerStats.ConsumeStamina(amount);

        CheckExhaustion();

        if (isExhausted)
        {
            RestrictPlayerActions();
        }
    }

    public bool IsExhausted()
    {
        return isExhausted;
    }
}
