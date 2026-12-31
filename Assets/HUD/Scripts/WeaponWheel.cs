using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TMPro;

public class WeaponWheel : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("The parent container/panel of the radial wheel")]
    public GameObject wheelContainer;
    public TextMeshProUGUI centerWeaponNameText;

    [Tooltip("The 3 clickable weapon icons on the radial wheel.")]
    public RectTransform[] weaponIcons;

    [Tooltip("The highlight glow GameObjects (children of each wheel icon).")]
    public GameObject[] highlightImages;

    [Header("Persistent HUD Frame & Base Container")]
    [Tooltip("The outer circular gothic ring frame (Weapon_Group)")]
    public GameObject hudCrestRing;

    [Tooltip("The base slot GameObject inside the ring (Weapon Containor)")]
    public GameObject hudWeaponSlotBase;

    [Header("HUD Overlay Weapon GameObjects (Children of Weapon Containor)")]
    [Tooltip("The Fist child GameObject under Weapon Containor")]
    public GameObject unarmedOverlay;

    [Tooltip("The weapon child GameObjects in the exact same order as weaponNames (e.g. Sword, Bow, Hammer)")]
    public GameObject[] weaponOverlays;

    [Header("Post Processing")]
    public Volume globalVolume;
    private DepthOfField depthOfField;

    [Header("Player Locomotion Reference")]
    public MonoBehaviour playerInputScript;

    [Header("Wheel Data")]
    public string[] weaponNames = new string[] { "Sword", "Spectral Bow", "Realm Hammer" };
    public float selectionRadius = 80f;

    [Header("Wheel Settings")]
    public bool isWheelOpen = false;
    public int currentWeaponIndex = -1;

    private void Awake()
    {
        if (wheelContainer == null)
        {
            wheelContainer = this.gameObject;
        }
    }

    private void Start()
    {
        // 1. Ensure radial menu is hidden on start
        if (wheelContainer != null) wheelContainer.SetActive(false);
        DisableAllHighlights();

        // 2. Ensure outer crest frame and base container remain permanently active
        if (hudCrestRing != null) hudCrestRing.SetActive(true);
        if (hudWeaponSlotBase != null) hudWeaponSlotBase.SetActive(true);

        // 3. Set default Unarmed state: show Fist, hide other weapon overlays
        ApplyActiveOverlay(-1);

        // 4. Post-processing blur check
        if (globalVolume != null && globalVolume.profile.TryGet(out depthOfField))
        {
            depthOfField.active = false;
        }
    }

    private void Update()
    {
        if (Keyboard.current == null || Mouse.current == null) return;

        // Toggle wheel with [E]
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            ToggleWheel();
        }

        if (isWheelOpen)
        {
            UpdateSelection();

            // Left Click confirms selection and closes wheel
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                ConfirmAndClose();
            }
        }
    }

    public void ToggleWheel()
    {
        if (isWheelOpen) CloseWheelCore();
        else OpenWheel();
    }

    public void OpenWheel()
    {
        isWheelOpen = true;
        if (wheelContainer != null) wheelContainer.SetActive(true);

        Time.timeScale = 0.1f;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (playerInputScript != null) playerInputScript.enabled = false;
        if (depthOfField != null) depthOfField.active = true;

        DisableAllHighlights();
        currentWeaponIndex = -1;
    }

    public void ConfirmAndClose()
    {
        ApplyActiveOverlay(currentWeaponIndex);
        CloseWheelCore();
    }

    private void CloseWheelCore()
    {
        isWheelOpen = false;
        if (wheelContainer != null) wheelContainer.SetActive(false);

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (depthOfField != null) depthOfField.active = false;

        StartCoroutine(WakeUpPlayer());
    }

    /// <summary>
    /// Shows only the selected weapon child GameObject and deactivates all others.
    /// </summary>
    private void ApplyActiveOverlay(int activeIndex)
    {
        // Handle Unarmed (-1)
        if (unarmedOverlay != null)
        {
            unarmedOverlay.SetActive(activeIndex == -1);
        }

        // Handle Weapon overlays (Sword, Bow, Hammer)
        if (weaponOverlays != null)
        {
            for (int i = 0; i < weaponOverlays.Length; i++)
            {
                if (weaponOverlays[i] != null)
                {
                    weaponOverlays[i].SetActive(i == activeIndex);
                }
            }
        }
    }

    private IEnumerator WakeUpPlayer()
    {
        yield return new WaitForSecondsRealtime(0.08f);
        if (playerInputScript != null) playerInputScript.enabled = true;
    }

    private void DisableAllHighlights()
    {
        if (highlightImages == null) return;
        for (int i = 0; i < highlightImages.Length; i++)
        {
            if (highlightImages[i] != null) highlightImages[i].SetActive(false);
        }
    }

    private void UpdateSelection()
    {
        if (weaponIcons == null || weaponIcons.Length == 0) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();
        int closestIndex = -1;
        float closestDistance = float.MaxValue;

        for (int i = 0; i < weaponIcons.Length; i++)
        {
            if (weaponIcons[i] == null) continue;

            Vector2 iconScreenPos = weaponIcons[i].position;
            float dist = Vector2.Distance(mousePos, iconScreenPos);

            if (dist < closestDistance)
            {
                closestDistance = dist;
                closestIndex = i;
            }
        }

        if (closestIndex == -1 || closestDistance > selectionRadius)
        {
            currentWeaponIndex = -1;
            DisableAllHighlights();
            if (centerWeaponNameText != null) centerWeaponNameText.text = "UNARMED";
            return;
        }

        currentWeaponIndex = closestIndex;

        for (int i = 0; i < highlightImages.Length; i++)
        {
            if (highlightImages[i] != null)
            {
                highlightImages[i].SetActive(i == currentWeaponIndex);
            }
        }

        if (centerWeaponNameText != null && weaponNames != null && currentWeaponIndex < weaponNames.Length)
        {
            centerWeaponNameText.text = weaponNames[currentWeaponIndex];
        }
    }
}