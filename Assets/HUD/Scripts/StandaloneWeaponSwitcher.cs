using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class StandaloneWeaponSwitcher : MonoBehaviour
{
    public enum WeaponType
    {
        Unarmed,
        Sword,
        Bow,
        Hammer
    }

    [System.Serializable]
    public class WeaponSlotData
    {
        public WeaponType weaponType;
        [Tooltip("Weapon name for reference/display")]
        public string weaponName;
        [Tooltip("2D sprite shown inside the HUD crest")]
        public Sprite weaponSprite;
        [Tooltip("Optional: Physical 3D weapon model attached to player hand")]
        public GameObject weaponModel;
    }

    [Header("HUD Display References")]
    [Tooltip("The circular crest frame image (Weapon_Group)")]
    [SerializeField] private Image crestFrameImage;
    [Tooltip("The inner icon Image component (Weapon Containor)")]
    [SerializeField] private Image weaponIconImage;

    [Header("Weapon Configurations")]
    [SerializeField] private WeaponSlotData unarmedSlot = new WeaponSlotData { weaponType = WeaponType.Unarmed, weaponName = "Unarmed" };
    [SerializeField] private WeaponSlotData swordSlot = new WeaponSlotData { weaponType = WeaponType.Sword, weaponName = "Sword" };
    [SerializeField] private WeaponSlotData bowSlot = new WeaponSlotData { weaponType = WeaponType.Bow, weaponName = "Bow" };
    [SerializeField] private WeaponSlotData hammerSlot = new WeaponSlotData { weaponType = WeaponType.Hammer, weaponName = "Hammer" };

    [Header("State")]
    [SerializeField] private WeaponType currentWeapon = WeaponType.Unarmed;

    [Header("Visual Colors")]
    [SerializeField] private Color activeColor = new Color(1f, 1f, 1f, 1f);
    [SerializeField] private Color unarmedFadeColor = new Color(1f, 1f, 1f, 0.85f);

    // Event fired whenever the equipped weapon changes (for future radial wheel syncing)
    public static event Action<WeaponType> OnWeaponSwapped;

    private Dictionary<WeaponType, WeaponSlotData> weaponDict;

    private void Awake()
    {
        // Build internal lookup
        weaponDict = new Dictionary<WeaponType, WeaponSlotData>
        {
            { WeaponType.Unarmed, unarmedSlot },
            { WeaponType.Sword, swordSlot },
            { WeaponType.Bow, bowSlot },
            { WeaponType.Hammer, hammerSlot }
        };

        // Ensure circular crest frame and container stay enabled
        if (crestFrameImage != null)
        {
            crestFrameImage.gameObject.SetActive(true);
            crestFrameImage.enabled = true;
        }

        if (weaponIconImage != null)
        {
            weaponIconImage.gameObject.SetActive(true);
            weaponIconImage.enabled = true;
        }
    }

    private void Start()
    {
        // Default to Unarmed state on launch
        EquipWeapon(WeaponType.Unarmed);
    }

    private void Update()
    {
        // Safety check for active keyboard using the New Input System
        if (Keyboard.current == null) return;

        // Quick number row testing keys [1 - 4]
        if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame)
            EquipWeapon(WeaponType.Unarmed);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame)
            EquipWeapon(WeaponType.Sword);
        else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame)
            EquipWeapon(WeaponType.Bow);
        else if (Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.numpad4Key.wasPressedThisFrame)
            EquipWeapon(WeaponType.Hammer);

        // [E] Key listener ready for your inventory wheel implementation
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            ToggleInventoryWheelPrompt();
        }
    }

    /// <summary>
    /// Equips a weapon, updates the HUD sprite, and activates/deactivates 3D models.
    /// </summary>
    public void EquipWeapon(WeaponType newWeapon)
    {
        currentWeapon = newWeapon;

        if (weaponDict != null && weaponDict.TryGetValue(newWeapon, out WeaponSlotData slot))
        {
            // 1. Update HUD Crest Sprite
            if (weaponIconImage != null && slot.weaponSprite != null)
            {
                weaponIconImage.sprite = slot.weaponSprite;
                weaponIconImage.color = (newWeapon == WeaponType.Unarmed) ? unarmedFadeColor : activeColor;
            }

            // 2. Toggle physical 3D hand models if assigned
            Toggle3DModels(newWeapon);
        }

        OnWeaponSwapped?.Invoke(newWeapon);
    }

    private void Toggle3DModels(WeaponType activeType)
    {
        foreach (var kvp in weaponDict)
        {
            if (kvp.Value.weaponModel != null)
            {
                kvp.Value.weaponModel.SetActive(kvp.Key == activeType && activeType != WeaponType.Unarmed);
            }
        }
    }

    private void ToggleInventoryWheelPrompt()
    {
        // Placeholder log: when you build the Radial Menu UI, trigger its opening here
        Debug.Log("<color=yellow>[WeaponSwitcher]</color> 'E' pressed - Trigger Radial Inventory Wheel UI.");
    }

    public WeaponType GetCurrentWeapon() => currentWeapon;
}