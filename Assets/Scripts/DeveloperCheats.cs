using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class DeveloperCheats : MonoBehaviour
{
    [Header("Cheat Code Settings")]
    [Tooltip("Type this code anywhere during gameplay to toggle Infinite Health, Stamina, and Rage (case-insensitive).")]
    [SerializeField] private string cheatCode = "SHIMINION";
    [Tooltip("Keep the cheat active when transitioning between Twilight Zone, Levels 1-4, and Final Boss Arena.")]
    [SerializeField] private bool persistAcrossScenes = true;

    [Header("On-Screen Feedback")]
    [SerializeField] private bool showToggleNotification = true;
    [SerializeField] private bool showCornerBadgeWhileActive = true;
    [SerializeField] private AudioClip cheatToggleSFX;

    [Header("Player References (Auto-Found if Empty)")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerAbilities playerAbilities;

    // Static flag so the cheat stays active across scene loads in a build
    public static bool IsGodModeActive { get; private set; }

    private string _typedBuffer = string.Empty;
    private Keyboard _hookedKeyboard;
    private float _bannerTimer = 0f;
    private string _bannerMessage = string.Empty;
    private GUIStyle _bannerStyle;
    private GUIStyle _badgeStyle;

    private void Awake()
    {
        if (playerHealth == null) playerHealth = GetComponent<PlayerHealth>();
        if (playerAbilities == null) playerAbilities = GetComponent<PlayerAbilities>();
    }

    private void OnEnable()
    {
        HookKeyboard();
        SyncCheatStateToPlayer(refillStats: false);
    }

    private void OnDisable()
    {
        UnhookKeyboard();
    }

    private void Start()
    {
        // Re-apply after PlayerHealth/PlayerAbilities finish Start()
        SyncCheatStateToPlayer(refillStats: IsGodModeActive);
    }

    private void Update()
    {
        // Re-hook if keyboard device was initialized after OnEnable
        if (_hookedKeyboard != Keyboard.current)
        {
            UnhookKeyboard();
            HookKeyboard();
        }

        if (_bannerTimer > 0f)
        {
            _bannerTimer -= Time.unscaledDeltaTime;
        }

        if (IsGodModeActive)
        {
            SyncCheatStateToPlayer(refillStats: true);
        }
    }

    private void HookKeyboard()
    {
        if (Keyboard.current != null)
        {
            _hookedKeyboard = Keyboard.current;
            _hookedKeyboard.onTextInput += HandleTextInput;
        }
    }

    private void UnhookKeyboard()
    {
        if (_hookedKeyboard != null)
        {
            _hookedKeyboard.onTextInput -= HandleTextInput;
            _hookedKeyboard = null;
        }
    }

    private void HandleTextInput(char c)
    {
        if (string.IsNullOrWhiteSpace(cheatCode) || char.IsControl(c)) return;

        _typedBuffer += c;

        if (_typedBuffer.Length > cheatCode.Length)
        {
            _typedBuffer = _typedBuffer.Substring(_typedBuffer.Length - cheatCode.Length);
        }

        if (_typedBuffer.Equals(cheatCode, StringComparison.OrdinalIgnoreCase))
        {
            _typedBuffer = string.Empty;
            ToggleGodMode();
        }
    }

    public void ToggleGodMode()
    {
        IsGodModeActive = !IsGodModeActive;
        SyncCheatStateToPlayer(refillStats: IsGodModeActive);

        if (cheatToggleSFX != null)
        {
            AudioSource.PlayClipAtPoint(cheatToggleSFX, transform.position, 0.8f);
        }

        if (showToggleNotification)
        {
            _bannerMessage = IsGodModeActive
                ? "DEV CHEAT ON: INFINITE HEALTH, STAMINA & RAGE"
                : "DEV CHEAT OFF: NORMAL STATS RESTORED";
            _bannerTimer = 2.5f;
        }

        Debug.Log($"[DeveloperCheats] Infinite Health/Stamina/Rage = {IsGodModeActive}");
    }

    private void SyncCheatStateToPlayer(bool refillStats)
    {
        if (!persistAcrossScenes && !IsGodModeActive) return;

        if (playerHealth == null) playerHealth = GetComponent<PlayerHealth>();
        if (playerAbilities == null) playerAbilities = GetComponent<PlayerAbilities>();

        if (playerHealth != null)
        {
            playerHealth.InfiniteStatsCheat = IsGodModeActive;

            if (refillStats && !playerHealth.IsDead)
            {
                if (playerHealth.CurrentHealth < playerHealth.MaxHealth)
                    playerHealth.Heal(playerHealth.MaxHealth);

                if (playerHealth.CurrentStamina < playerHealth.MaxStamina || playerHealth.IsExhausted)
                    playerHealth.SetMaxStamina(playerHealth.MaxStamina, refill: true);
            }
        }

        if (playerAbilities != null)
        {
            playerAbilities.InfiniteStatsCheat = IsGodModeActive;

            if (refillStats && playerAbilities.CurrentRage < playerAbilities.MaxRage)
            {
                playerAbilities.AddRage(playerAbilities.MaxRage);
            }
        }
    }

    private void OnGUI()
    {
        if (_bannerTimer > 0f && !string.IsNullOrEmpty(_bannerMessage))
        {
            if (_bannerStyle == null)
            {
                _bannerStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _bannerStyle.normal.textColor = new Color(0.35f, 0.95f, 1f, 1f);
            }

            float width = 460f;
            float height = 36f;
            Rect rect = new Rect((Screen.width - width) * 0.5f, 24f, width, height);
            GUI.Box(rect, _bannerMessage, _bannerStyle);
        }

        if (IsGodModeActive && showCornerBadgeWhileActive)
        {
            if (_badgeStyle == null)
            {
                _badgeStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.LowerRight
                };
                _badgeStyle.normal.textColor = new Color(0.35f, 0.95f, 1f, 0.75f);
            }

            Rect badgeRect = new Rect(Screen.width - 210f, Screen.height - 28f, 198f, 20f);
            GUI.Label(badgeRect, "INFINITE STATS [ACTIVE]", _badgeStyle);
        }
    }
}
