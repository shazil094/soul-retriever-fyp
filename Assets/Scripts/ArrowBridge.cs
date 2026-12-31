using UnityEngine;

[DefaultExecutionOrder(1000)] // Ensures this evaluates strictly after Animation Rigging solvers
public class ArrowBridge : MonoBehaviour
{
    [Header("Aim Targets")]
    [Tooltip("The socket/point on the bow rest where the arrowhead should stay pinned")]
    public Transform BowRestTarget;

    [Tooltip("Optional: Up reference to prevent the arrow from rolling or flipping upside down (leave empty to use Vector3.up)")]
    public Transform UpReference;

    [Header("Model Alignment Offsets")]
    [Tooltip("Use this to correct the arrow mesh alignment (e.g. Y = 90, -90 or X = 90 if imported sideways/backwards)")]
    public Vector3 RotationOffset = Vector3.zero;

    private void LateUpdate()
    {
        if (BowRestTarget == null || !gameObject.activeInHierarchy) return;

        // Calculate direction from string notch (Right Hand) to bow rest (Left Hand)
        Vector3 aimDirection = BowRestTarget.position - transform.position;

        if (aimDirection.sqrMagnitude > 0.0001f)
        {
            Vector3 upDir = UpReference != null ? UpReference.up : Vector3.up;

            // Align rotation towards the bow rest while maintaining roll stability
            Quaternion baseLook = Quaternion.LookRotation(aimDirection.normalized, upDir);
            transform.rotation = baseLook * Quaternion.Euler(RotationOffset);
        }
    }
}