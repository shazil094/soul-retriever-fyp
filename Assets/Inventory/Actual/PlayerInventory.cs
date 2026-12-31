using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [Header("Starting Unlocks")]
    [Tooltip("Add Sword_Data here so Sword starts unlocked")]
    public List<WeaponItem> unlockedWeapons = new List<WeaponItem>();

    [Header("Spawn Position Settings")]
    [SerializeField] private Vector3 spawnOffset = new Vector3(0.5f, 1f, 0.5f);

    public static event Action OnInventoryChanged;
    private GameObject currentActiveWorldWeapon;

    public bool HasWeapon(WeaponWheelManager.WeaponType type)
    {
        // Only unarmed is free by default
        if (type == WeaponWheelManager.WeaponType.Unarmed) return true;

        for (int i = 0; i < unlockedWeapons.Count; i++)
        {
            if (unlockedWeapons[i] != null && unlockedWeapons[i].weaponType == type)
                return true;
        }
        return false;
    }

    public void UnlockWeapon(WeaponItem newItem)
    {
        if (newItem == null) return;

        bool exists = false;
        for (int i = 0; i < unlockedWeapons.Count; i++)
        {
            if (unlockedWeapons[i] != null && unlockedWeapons[i].weaponType == newItem.weaponType)
            {
                exists = true;
                break;
            }
        }

        if (!exists)
        {
            unlockedWeapons.Add(newItem);
            Debug.Log($"<color=cyan>[Inventory]</color> Unlocked weapon: {newItem.weaponName}");
            OnInventoryChanged?.Invoke();
        }
    }

    public void SpawnWeaponNearPlayer(WeaponWheelManager.WeaponType type)
    {
        if (currentActiveWorldWeapon != null)
        {
            Destroy(currentActiveWorldWeapon);
        }

        if (type == WeaponWheelManager.WeaponType.Unarmed) return;

        WeaponItem itemToSpawn = unlockedWeapons.Find(w => w != null && w.weaponType == type);
        if (itemToSpawn != null && itemToSpawn.weaponPrefab != null)
        {
            Vector3 spawnPosition = transform.position + (transform.rotation * spawnOffset);
            currentActiveWorldWeapon = Instantiate(itemToSpawn.weaponPrefab, spawnPosition, transform.rotation);
            currentActiveWorldWeapon.transform.SetParent(transform);
        }
    }
}