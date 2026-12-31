using UnityEngine;
using System.Collections.Generic;

public class StarterAssetMovingPlatform : MonoBehaviour
{
    [Header("Movement Configuration")]
    [SerializeField] private Vector3 movementAxis = Vector3.forward;
    [SerializeField] private float amplitude = 4f;
    [SerializeField] private float frequency = 1f;
    [SerializeField] private float timeOffset = 0f;

    private Vector3 startPosition;

    // Using a HashSet to keep track of any character controllers on the platform
    private HashSet<CharacterController> activeRiders = new HashSet<CharacterController>();

    void Start()
    {
        startPosition = transform.position;
    }

    // CRITICAL FIX: LateUpdate runs AFTER the Starter Asset controller finishes its frame movement
    // Change this specific block inside your script's LateUpdate loop:
    void LateUpdate()
    {
        float rawSin = Mathf.Sin((Time.time * frequency) + timeOffset);

        // FIX: Multiply by transform.TransformDirection to convert local axis to absolute world space
        Vector3 localDirection = transform.TransformDirection(movementAxis.normalized);
        Vector3 targetPosition = startPosition + (localDirection * rawSin * amplitude);

        Vector3 deltaMovement = targetPosition - transform.position;
        transform.position = targetPosition;

        foreach (CharacterController controller in activeRiders)
        {
            if (controller != null && controller.enabled)
            {
                controller.Move(deltaMovement);
            }
        }
    }

    // --- BULLETPROOF TRIGGER DETECTION ---
    private void OnTriggerEnter(Collider other)
    {
        // Starter Assets place the collider on children sometimes; this scans up to the root parent
        CharacterController cc = other.GetComponentInParent<CharacterController>();
        if (cc != null)
        {
            activeRiders.Add(cc);
            Debug.Log($"🔥 [PLATFORM LOG]: Player '{other.transform.root.name}' landed on the platform!");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        CharacterController cc = other.GetComponentInParent<CharacterController>();
        if (cc != null)
        {
            activeRiders.Remove(cc);
            Debug.Log($"❄️ [PLATFORM LOG]: Player '{other.transform.root.name}' left the platform!");
        }
    }
}