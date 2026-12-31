using UnityEngine;

[RequireComponent(typeof(Collider))]
public class WeaponPickup : MonoBehaviour
{
    [Header("Item Data")]
    [SerializeField] private WeaponItem weaponData;

    [Header("Pickup Settings")]
    [SerializeField] private bool autoPickupOnTrigger = true;

    [Header("Floating Animation")]
    [SerializeField] private float rotationSpeed = 45f;
    [SerializeField] private float bobbingSpeed = 2f;
    [SerializeField] private float bobbingHeight = 0.15f;

    private Vector3 startPosition;

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
        startPosition = transform.position;
    }

    private void Update()
    {
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        float newY = startPosition.y + Mathf.Sin(Time.time * bobbingSpeed) * bobbingHeight;
        transform.position = new Vector3(startPosition.x, newY, startPosition.z);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerInventory inventory = other.GetComponent<PlayerInventory>();
            if (inventory == null)
            {
                inventory = other.GetComponentInParent<PlayerInventory>();
            }

            if (inventory != null && weaponData != null)
            {
                inventory.UnlockWeapon(weaponData);
                Destroy(gameObject);
            }
        }
    }
}