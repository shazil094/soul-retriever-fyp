using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PlayerStatUpgrades : MonoBehaviour
{
    [Header("Base Stats (Before Level 1)")]
    public float baseMaxHealth = 100f;
    public float baseMaxStamina = 100f;
    public float baseMaxRage = 100f;

    [Header("Bonus After Completing Level 1")]
    public float level1HealthBonus = 35f;
    public float level1StaminaBonus = 25f;
    public float level1RageBonus = 25f;

    [Header("Bonus After Completing Level 3")]
    public float level3HealthBonus = 45f;
    public float level3StaminaBonus = 35f;
    public float level3RageBonus = 35f;

    [Header("HUD Sliders (Inside HUDFinal -> Slider_Group)")]
    public Slider healthSlider;
    public Slider staminaSlider;
    public Slider rageSlider;

    [Header("HUD Bar Width Scaling (Pixels)")]
    public float baseBarWidth = 140f;
    public float level1WidthBonus = 45f;
    public float level3WidthBonus = 45f;

    [Header("Player References (Auto-Found if Empty)")]
    public PlayerHealth playerHealth;
    public PlayerAbilities playerAbilities;

    [Header("Editor Preview (Optional)")]
    [Tooltip("Set to 0, 1, or 2 in Play Mode to preview bar lengths. Leave at -1 for real save data.")]
    [Range(-1, 2)] public int debugOverrideTier = -1;

    private void Start()
    {
        StartCoroutine(ApplyUpgradesNextFrame());
    }

    private IEnumerator ApplyUpgradesNextFrame()
    {
        // Wait 1 frame so PlayerHealth, PlayerAbilities, and PlayerHUDController finish Start()
        yield return null;
        ApplyUpgrades();
    }

    public void ApplyUpgrades()
    {
        bool level1Done = false;
        bool level3Done = false;

        if (debugOverrideTier >= 0)
        {
            level1Done = debugOverrideTier >= 1;
            level3Done = debugOverrideTier >= 2;
        }
        else if (GlobalSaveManager.Instance != null)
        {
            level1Done = GlobalSaveManager.Instance.IsRealmCompleted(1);
            level3Done = GlobalSaveManager.Instance.IsRealmCompleted(3);
        }

        float finalMaxHealth = baseMaxHealth
            + (level1Done ? level1HealthBonus : 0f)
            + (level3Done ? level3HealthBonus : 0f);

        float finalMaxStamina = baseMaxStamina
            + (level1Done ? level1StaminaBonus : 0f)
            + (level3Done ? level3StaminaBonus : 0f);

        float finalMaxRage = baseMaxRage
            + (level1Done ? level1RageBonus : 0f)
            + (level3Done ? level3RageBonus : 0f);

        float targetWidth = baseBarWidth
            + (level1Done ? level1WidthBonus : 0f)
            + (level3Done ? level3WidthBonus : 0f);

        if (playerHealth == null) playerHealth = GetComponentInChildren<PlayerHealth>();
        if (playerAbilities == null) playerAbilities = GetComponentInChildren<PlayerAbilities>();

        if (playerHealth != null)
        {
            playerHealth.SetMaxHealth(finalMaxHealth, refill: true);
            playerHealth.SetMaxStamina(finalMaxStamina, refill: true);
        }

        if (playerAbilities != null)
        {
            playerAbilities.SetMaxRage(finalMaxRage, refill: playerAbilities.StartWithFullRage);
        }

        SyncAndResizeSlider(healthSlider, finalMaxHealth, playerHealth != null ? playerHealth.CurrentHealth : finalMaxHealth, targetWidth);
        SyncAndResizeSlider(staminaSlider, finalMaxStamina, playerHealth != null ? playerHealth.CurrentStamina : finalMaxStamina, targetWidth);
        SyncAndResizeSlider(rageSlider, finalMaxRage, playerAbilities != null ? playerAbilities.CurrentRage : finalMaxRage, targetWidth);

        Debug.Log($"[PlayerStatUpgrades] L1={level1Done}, L3={level3Done} | HP={finalMaxHealth}, Stamina={finalMaxStamina}, Rage={finalMaxRage}, BarWidth={targetWidth}px");
    }

    private void SyncAndResizeSlider(Slider slider, float maxVal, float currentVal, float newWidth)
    {
        if (slider == null) return;

        slider.minValue = 0f;
        slider.maxValue = maxVal;
        slider.value = currentVal;

        RectTransform rt = slider.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.sizeDelta = new Vector2(newWidth, rt.sizeDelta.y);
        }
    }
}
