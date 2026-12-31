using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class PlayerHUDController : MonoBehaviour
{
    [Header("Scene Visibility Settings")]
    [Tooltip("The exact scene name of the safe hub where the HUD should be hidden")]
    [SerializeField] private string hubSceneName = "TwilightZone";
    [Tooltip("The root Canvas GameObject or UI panel to hide/show (leave null to use this GameObject)")]
    [SerializeField] private GameObject hudCanvasRoot;

    [Header("Weapon Container Group")]
    [Tooltip("Drag the parent Weapon_Group GameObject here")]
    [SerializeField] private GameObject weaponContainerGroup;

    [Header("Optional Rage Slider & Value Text (TextMeshPro)")]
    [SerializeField] private Slider rageModeSlider;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text staminaText;
    [SerializeField] private TMP_Text rageModeText;

    [Header("Lerp Settings for Rage Bar")]
    [SerializeField] private float fillSpeed = 6f;

    private PlayerHealth _playerHealth;
    private float _targetRageValue = 0f;

    private void Awake()
    {
        if (hudCanvasRoot == null)
        {
            hudCanvasRoot = this.gameObject;
        }

        EvaluateSceneHUDVisibility(SceneManager.GetActiveScene());
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        BindPlayerHealth();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        UnbindPlayerHealth();
    }

    private void Start()
    {
        if (weaponContainerGroup != null)
        {
            weaponContainerGroup.SetActive(true);
        }

        BindPlayerHealth();

        if (_playerHealth != null)
        {
            UpdateHealthText(_playerHealth.CurrentHealth, _playerHealth.MaxHealth);
            UpdateStaminaText(_playerHealth.CurrentStamina, _playerHealth.MaxStamina);
        }
    }

    private void Update()
    {
        if (rageModeSlider != null)
        {
            rageModeSlider.value = Mathf.Lerp(rageModeSlider.value, _targetRageValue, fillSpeed * Time.unscaledDeltaTime);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EvaluateSceneHUDVisibility(scene);
        BindPlayerHealth();
    }

    private void BindPlayerHealth()
    {
        if (_playerHealth != null) return;

        _playerHealth = FindAnyObjectByType<PlayerHealth>();
        if (_playerHealth != null)
        {
            _playerHealth.OnHealthChanged += UpdateHealthText;
            _playerHealth.OnStaminaChanged += UpdateStaminaText;
        }
    }

    private void UnbindPlayerHealth()
    {
        if (_playerHealth == null) return;

        _playerHealth.OnHealthChanged -= UpdateHealthText;
        _playerHealth.OnStaminaChanged -= UpdateStaminaText;
        _playerHealth = null;
    }

    /// <summary>
    /// Automatically hides the entire HUD in the Twilight Zone and enables it in playable levels.
    /// </summary>
    private void EvaluateSceneHUDVisibility(Scene scene)
    {
        bool isInHub = scene.name.Equals(hubSceneName, System.StringComparison.OrdinalIgnoreCase);

        if (hudCanvasRoot != null)
        {
            hudCanvasRoot.SetActive(!isInHub);
        }

        if (!isInHub && weaponContainerGroup != null)
        {
            weaponContainerGroup.SetActive(true);
        }
    }

    public void UpdateHealthText(float current, float max)
    {
        if (healthText != null)
        {
            healthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }
    }

    public void UpdateStaminaText(float current, float max)
    {
        if (staminaText != null)
        {
            staminaText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }
    }

    public void UpdateRageBar(float current, float max)
    {
        if (rageModeSlider != null)
        {
            rageModeSlider.maxValue = max;
        }

        _targetRageValue = Mathf.Clamp(current, 0f, max);

        if (rageModeText != null)
        {
            rageModeText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }
    }
}