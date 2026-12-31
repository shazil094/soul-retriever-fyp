using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "Soul Retriever/Weapon Item")]
public class WeaponItem : ScriptableObject
{
    public string weaponName;
    public WeaponWheelManager.WeaponType weaponType;

    [Header("Visual Prefab")]
    [Tooltip("3D weapon model/primitive to spawn in the world or hand")]
    public GameObject weaponPrefab;

    [Header("Combat Stats")]
    public float baseDamage = 20f;
    public float staminaCost = 10f;
}