using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;
using StarterAssets;

[RequireComponent(typeof(CanvasGroup))]
public class WeaponWheelManager : MonoBehaviour
{
    public enum WeaponType
    {
        Unarmed = -1,
        Sword = 0,
        Bow = 1,
        Hammer = 2
    }

    [System.Serializable]
    public class WeaponSlotConfig
    {
        public string weaponName = "Weapon";
        public WeaponType weaponType;
        public RectTransform wheelIconRect;
        public GameObject wheelHighlight;
        public GameObject silverIconObject;
        public GameObject blackIconObject;
        public GameObject lockIconObject;
        public GameObject hudOverlayObject;
    }

    [Header("Root Wheel GameObject")]
    [SerializeField] private GameObject wheelContainerObject;

    [Header("Radial Inventory Wheel UI")]
    [SerializeField] private RectTransform centerInfoHubRect;
    [SerializeField] private TextMeshProUGUI centerWeaponNameText;

    [Header("Center Fist Icons")]
    [SerializeField] private GameObject silverFistIcon;
    [SerializeField] private GameObject blackFistIcon;

    [Header("Radial Weapon Slices")]
    [SerializeField] private List<WeaponSlotConfig> weaponSlots = new List<WeaponSlotConfig>();

    [Header("Level Progression Weapon Locks")]
    [Tooltip("When enabled, weapons unlock based on completed levels in GlobalSaveManager.")]
    [SerializeField] private bool useLevelProgressionLocks = true;
    [Tooltip("0 = unlocked from the start.")]
    [SerializeField] private int swordUnlockAfterLevel = 0;
    [Tooltip("2 = Bow stays locked until Level 2 is completed.")]
    [SerializeField] private int bowUnlockAfterLevel = 2;
    [Tooltip("4 = Hammer stays locked until Level 4 is completed.")]
    [SerializeField] private int hammerUnlockAfterLevel = 4;
    [Tooltip("For Editor testing only: set 0-4 to simulate completed levels. Leave at -1 to use GlobalSaveManager.")]
    [Range(-1, 4)]
    [SerializeField] private int debugSimulatedCompletedLevel = -1;

    [Header("Locked Visual Settings")]
    [Range(0.05f, 1f)]
    [SerializeField] private float lockedOpacity = 0.5f;

    [Header("Audio Feedback Clips")]
    [SerializeField] private AudioSource uiAudioSource;
    [SerializeField] private AudioClip wheelOpenClip;
    [SerializeField] private AudioClip equipSelectedClip;
    [SerializeField] private AudioClip lockedErrorClip;

    [Header("Persistent Top HUD Elements")]
    [SerializeField] private GameObject hudCrestRing;
    [SerializeField] private GameObject hudWeaponSlotBase;
    [SerializeField] private GameObject unarmedHudOverlay;

    [Header("Post Processing Blur (URP)")]
    [SerializeField] private Volume globalVolume;
    private DepthOfField depthOfField;

    [Header("Player References")]
    [SerializeField] private StarterAssetsInputs playerInputs;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private UnityEvent<int> onEquipWeapon = new UnityEvent<int>();
    [SerializeField] private PlayerInventory playerInventory;

    [Header("Wheel Settings")]
    [SerializeField] private float sliceSelectionRadius = 90f;
    [SerializeField] private float centerUnarmedRadius = 75f;
    [SerializeField] private float slowMotionTimeScale = 0.15f;

    [Header("State Tracking")]
    [SerializeField] private bool isWheelOpen = false;
    [SerializeField] private WeaponType currentEquippedWeapon = WeaponType.Unarmed;
    private const int NoSelection = -2;
    private int highlightedIndex = -1;

    private CanvasGroup canvasGroup;
    private float nextToggleTime = 0f;
    private const float ToggleDebounceDelay = 0.25f;

    public static event Action<WeaponType> OnWeaponEquipped;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        if (wheelContainerObject == null) wheelContainerObject = this.gameObject;

        if (uiAudioSource == null)
        {
            uiAudioSource = GetComponent<AudioSource>();
            if (uiAudioSource == null) uiAudioSource = gameObject.AddComponent<AudioSource>();
        }

        uiAudioSource.playOnAwake = false;
        uiAudioSource.ignoreListenerPause = true;

        FindPlayerReferences();
    }

    private void OnEnable()
    {
        PlayerInventory.OnInventoryChanged += RefreshWheelLockStates;
        FindPlayerReferences();

        if (playerInputs != null)
        {
            playerInputs.OnInventoryPressed -= RequestToggle;
            playerInputs.OnInventoryPressed += RequestToggle;
        }
    }

    private void OnDisable()
    {
        PlayerInventory.OnInventoryChanged -= RefreshWheelLockStates;

        if (playerInputs != null)
        {
            playerInputs.OnInventoryPressed -= RequestToggle;
        }
    }

    private void FindPlayerReferences()
    {
        if (playerInputs == null)
            playerInputs = FindAnyObjectByType<StarterAssetsInputs>();

        if (playerMovement == null)
            playerMovement = FindAnyObjectByType<PlayerMovement>();

        if (playerInventory == null)
            playerInventory = FindAnyObjectByType<PlayerInventory>();
    }

    private void Start()
    {
        SetWheelVisibility(false);

        if (hudCrestRing != null) hudCrestRing.SetActive(true);
        if (hudWeaponSlotBase != null) hudWeaponSlotBase.SetActive(true);

        if (globalVolume != null && globalVolume.profile.TryGet(out depthOfField))
        {
            depthOfField.active = false;
        }

        if (silverFistIcon != null) silverFistIcon.SetActive(true);
        if (blackFistIcon != null) blackFistIcon.SetActive(false);

        if (currentEquippedWeapon != WeaponType.Unarmed && !IsWeaponUnlocked(currentEquippedWeapon))
        {
            currentEquippedWeapon = WeaponType.Unarmed;
        }

        RefreshWheelLockStates();
        UpdateEquippedHud(currentEquippedWeapon);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            RequestToggle();
        }

        if (isWheelOpen)
        {
            UpdateMouseWheelSelection();

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                ConfirmSelectionAndClose();
            }
        }
    }

    public bool IsWeaponUnlocked(WeaponType weapon)
    {
        if (weapon == WeaponType.Unarmed) return true;

        if (useLevelProgressionLocks)
        {
            int requiredLevel = GetRequiredCompletedLevel(weapon);
            if (requiredLevel <= 0) return true;

            if (debugSimulatedCompletedLevel >= 0)
            {
                return debugSimulatedCompletedLevel >= requiredLevel;
            }

            if (GlobalSaveManager.Instance != null)
            {
                return GlobalSaveManager.Instance.IsRealmCompleted(requiredLevel);
            }

            return false;
        }

        return playerInventory == null || playerInventory.HasWeapon(weapon);
    }

    private int GetRequiredCompletedLevel(WeaponType weapon)
    {
        return weapon switch
        {
            WeaponType.Sword => swordUnlockAfterLevel,
            WeaponType.Bow => bowUnlockAfterLevel,
            WeaponType.Hammer => hammerUnlockAfterLevel,
            _ => 0
        };
    }

    public void RequestToggle()
    {
        if (Time.unscaledTime < nextToggleTime) return;
        nextToggleTime = Time.unscaledTime + ToggleDebounceDelay;

        ToggleWheel();
    }

    public void ToggleWheel()
    {
        if (isWheelOpen) CloseWheelCore();
        else OpenWheel();
    }

    public void OpenWheel()
    {
        isWheelOpen = true;
        SetWheelVisibility(true);
        PlayAudio(wheelOpenClip);

        if (playerMovement != null)
            playerMovement.SetWeaponWheelOpen(true);

        Time.timeScale = slowMotionTimeScale;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (playerInputs != null)
        {
            playerInputs.cursorLocked = false;
            playerInputs.cursorInputForLook = false;
            playerInputs.move = Vector2.zero;
            playerInputs.look = Vector2.zero;
            playerInputs.inventory = false;
        }

        if (depthOfField != null) depthOfField.active = true;

        RefreshWheelLockStates();
        highlightedIndex = currentEquippedWeapon == WeaponType.Unarmed
            ? -1
            : weaponSlots.FindIndex(slot => slot.weaponType == currentEquippedWeapon);
        if (currentEquippedWeapon != WeaponType.Unarmed && highlightedIndex < 0)
            highlightedIndex = NoSelection;
        HighlightActiveSlot(highlightedIndex);
    }

    public void CloseWheelCore()
    {
        isWheelOpen = false;
        SetWheelVisibility(false);

        if (playerMovement != null)
            playerMovement.SetWeaponWheelOpen(false);

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (playerInputs != null)
        {
            playerInputs.cursorLocked = true;
            playerInputs.cursorInputForLook = true;
            playerInputs.SetCursorState(true);
            playerInputs.look = Vector2.zero;
            playerInputs.inventory = false;
        }

        if (depthOfField != null) depthOfField.active = false;
    }

    public void ConfirmSelectionAndClose()
    {
        if (!isWheelOpen || highlightedIndex == NoSelection) return;

        WeaponType selectedWeapon;
        if (highlightedIndex == -1)
            selectedWeapon = WeaponType.Unarmed;
        else if (highlightedIndex >= 0 && highlightedIndex < weaponSlots.Count)
            selectedWeapon = weaponSlots[highlightedIndex].weaponType;
        else
            return;

        if (!IsWeaponUnlocked(selectedWeapon))
        {
            PlayAudio(lockedErrorClip);
            return;
        }

        PlayAudio(equipSelectedClip);
        EquipWeapon(selectedWeapon);
        CloseWheelCore();
    }

    public void EquipWeapon(WeaponType weapon)
    {
        if (!IsWeaponUnlocked(weapon))
        {
            PlayAudio(lockedErrorClip);
            return;
        }

        int controllerIndex;
        switch (weapon)
        {
            case WeaponType.Unarmed: controllerIndex = 0; break;
            case WeaponType.Sword: controllerIndex = 1; break;
            case WeaponType.Hammer: controllerIndex = 2; break;
            case WeaponType.Bow: controllerIndex = 3; break;
            default: return;
        }

        onEquipWeapon.Invoke(controllerIndex);
        UpdateEquippedHud(weapon);
        OnWeaponEquipped?.Invoke(weapon);
    }

    private void UpdateEquippedHud(WeaponType weapon)
    {
        currentEquippedWeapon = weapon;

        if (unarmedHudOverlay != null)
            unarmedHudOverlay.SetActive(weapon == WeaponType.Unarmed);

        foreach (WeaponSlotConfig slot in weaponSlots)
        {
            if (slot.hudOverlayObject != null)
                slot.hudOverlayObject.SetActive(slot.weaponType == weapon);
        }

        if (silverFistIcon != null) silverFistIcon.SetActive(true);
        if (blackFistIcon != null) blackFistIcon.SetActive(false);

        RefreshWheelLockStates();
    }

    private void UpdateMouseWheelSelection()
    {
        if (Mouse.current == null) return;
        Vector2 mousePos = Mouse.current.position.ReadValue();

        Vector2 centerScreenPos = centerInfoHubRect != null
            ? (Vector2)centerInfoHubRect.position
            : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        float distToCenter = Vector2.Distance(mousePos, centerScreenPos);

        if (distToCenter <= centerUnarmedRadius)
        {
            highlightedIndex = -1;
            HighlightActiveSlot(-1);
            return;
        }

        int closestIndex = -1;
        float closestDistance = float.MaxValue;

        for (int i = 0; i < weaponSlots.Count; i++)
        {
            if (weaponSlots[i].wheelIconRect == null) continue;

            float dist = Vector2.Distance(mousePos, weaponSlots[i].wheelIconRect.position);
            if (dist < closestDistance)
            {
                closestDistance = dist;
                closestIndex = i;
            }
        }

        if (closestIndex == -1 || closestDistance > sliceSelectionRadius)
        {
            highlightedIndex = NoSelection;
            HighlightActiveSlot(NoSelection);
            return;
        }

        highlightedIndex = closestIndex;
        HighlightActiveSlot(closestIndex);
    }

    private void HighlightActiveSlot(int index)
    {
        if (silverFistIcon != null) silverFistIcon.SetActive(true);
        if (blackFistIcon != null) blackFistIcon.SetActive(index == -1);

        for (int i = 0; i < weaponSlots.Count; i++)
        {
            bool isHovered = (i == index);
            bool isUnlocked = IsWeaponUnlocked(weaponSlots[i].weaponType);

            if (weaponSlots[i].wheelHighlight != null)
                weaponSlots[i].wheelHighlight.SetActive(isHovered && isUnlocked);

            if (weaponSlots[i].silverIconObject != null)
                weaponSlots[i].silverIconObject.SetActive(!isHovered || !isUnlocked);

            if (weaponSlots[i].blackIconObject != null)
                weaponSlots[i].blackIconObject.SetActive(isHovered && isUnlocked);
        }

        if (centerWeaponNameText != null)
        {
            if (index >= 0 && index < weaponSlots.Count)
            {
                bool isUnlocked = IsWeaponUnlocked(weaponSlots[index].weaponType);
                centerWeaponNameText.text = isUnlocked
                    ? weaponSlots[index].weaponName
                    : $"<color=#888888>{weaponSlots[index].weaponName} (LOCKED)</color>";
            }
            else
            {
                centerWeaponNameText.text = index == -1
                    ? "<color=#C0C0C0>UNARMED</color>"
                    : string.Empty;
            }
        }
    }

    public void RefreshWheelLockStates()
    {
        for (int i = 0; i < weaponSlots.Count; i++)
        {
            bool isUnlocked = IsWeaponUnlocked(weaponSlots[i].weaponType);

            if (weaponSlots[i].lockIconObject != null)
            {
                weaponSlots[i].lockIconObject.SetActive(!isUnlocked);
                Image lockImg = weaponSlots[i].lockIconObject.GetComponent<Image>();
                if (lockImg != null) lockImg.color = Color.white;
            }

            if (weaponSlots[i].wheelIconRect != null)
            {
                Image sliceBgImg = weaponSlots[i].wheelIconRect.GetComponent<Image>();
                if (sliceBgImg != null)
                    sliceBgImg.color = isUnlocked ? Color.white : new Color(1f, 1f, 1f, lockedOpacity);
            }

            if (weaponSlots[i].silverIconObject != null)
            {
                Image silverImg = weaponSlots[i].silverIconObject.GetComponent<Image>();
                if (silverImg != null)
                    silverImg.color = isUnlocked ? Color.white : new Color(1f, 1f, 1f, lockedOpacity);
            }
        }
    }

    private void SetWheelVisibility(bool isVisible)
    {
        if (wheelContainerObject != null && wheelContainerObject != this.gameObject)
        {
            wheelContainerObject.SetActive(isVisible);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = isVisible;
            }
        }
        else if (canvasGroup != null)
        {
            canvasGroup.alpha = isVisible ? 1f : 0f;
            canvasGroup.interactable = isVisible;
            canvasGroup.blocksRaycasts = isVisible;
        }
    }

    private void PlayAudio(AudioClip clip)
    {
        if (uiAudioSource != null && clip != null)
        {
            uiAudioSource.PlayOneShot(clip);
        }
    }
}
