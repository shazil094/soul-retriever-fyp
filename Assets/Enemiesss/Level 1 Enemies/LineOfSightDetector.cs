using UnityEngine;

public class LineOfSightDetector : MonoBehaviour
{
    [Header("Vision Cone Settings")]
    [Tooltip("Maximum vision distance")]
    [SerializeField] private float viewDistance = 14f;

    [Tooltip("Horizontal field of view angle (in degrees)")]
    [Range(0f, 360f)]
    [SerializeField] private float viewAngle = 110f;

    [Header("Raycast Offsets")]
    [Tooltip("Offset from enemy base to eye level")]
    [SerializeField] private Vector3 eyeOffset = new Vector3(0f, 1.6f, 0f);
    [Tooltip("Offset from target base to center of mass")]
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.0f, 0f);

    [Header("Obstruction Layer Mask")]
    [Tooltip("Layers that block vision (e.g. Default, Environment). DO NOT include Player or Enemy layers!")]
    [SerializeField] private LayerMask obstacleMask;

    /// 
    /// Checks if a specified target is within the vision cone and unobstructed by walls.
    /// Returns true if visible, false otherwise.
    /// 
    public bool CheckLineOfSight(GameObject target)
    {
        if (target == null)
        {
            return false;
        }

        Vector3 eyePosition = transform.position + eyeOffset;
        Vector3 targetPosition = target.transform.position + targetOffset;
        Vector3 dirToTarget = targetPosition - eyePosition;
        float sqrDistToTarget = dirToTarget.sqrMagnitude;

        // 1. Distance check
        if (sqrDistToTarget > (viewDistance * viewDistance))
        {
            return false;
        }

        // 2. Field of view check (horizontal plane)
        Vector3 horizontalDir = Vector3.ProjectOnPlane(dirToTarget, Vector3.up).normalized;
        float angleToTarget = Vector3.Angle(transform.forward, horizontalDir);
        if (angleToTarget > (viewAngle * 0.5f))
        {
            return false;
        }

        // 3. Environmental obstruction raycast
        float distance = Mathf.Sqrt(sqrDistToTarget);
        if (Physics.Raycast(eyePosition, dirToTarget.normalized, distance, obstacleMask))
        {
            return false; // Obstructed by wall or terrain
        }

        return true;
    }

    public float ViewDistance => viewDistance;
    public float ViewAngle => viewAngle;

    private void OnDrawGizmosSelected()
    {
        Vector3 eyePos = transform.position + eyeOffset;

        Gizmos.color = Color.cyan;
        Vector3 leftBoundary = Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * transform.forward;
        Vector3 rightBoundary = Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * transform.forward;

        Gizmos.DrawRay(eyePos, leftBoundary * viewDistance);
        Gizmos.DrawRay(eyePos, rightBoundary * viewDistance);
        Gizmos.DrawWireSphere(eyePos, 0.2f);
    }
}