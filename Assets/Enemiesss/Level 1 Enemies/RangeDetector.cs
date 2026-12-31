using UnityEngine;

public class RangeDetector : MonoBehaviour
{
    [Header("Detection Settings")]
    [SerializeField] private float detectionRadius = 12f;
    [SerializeField] private string targetTag = "Player";
    [SerializeField] private Vector3 eyeOffset = new Vector3(0f, 1.5f, 0f);

    private Transform m_CachedTargetTransform;

    /// 
    /// Checks if the target is within detection radius. Returns the GameObject if in range, null otherwise.
    /// 
    public GameObject UpdateDetector()
    {
        if (m_CachedTargetTransform == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag(targetTag);
            if (player != null)
            {
                m_CachedTargetTransform = player.transform;
            }
            else
            {
                return null;
            }
        }

        Vector3 origin = transform.position + eyeOffset;
        Vector3 targetPos = m_CachedTargetTransform.position + eyeOffset;
        float sqrDist = (targetPos - origin).sqrMagnitude;

        if (sqrDist <= (detectionRadius * detectionRadius))
        {
            return m_CachedTargetTransform.gameObject;
        }

        return null;
    }

    public float DetectionRadius
    {
        get => detectionRadius;
        set => detectionRadius = value;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position + eyeOffset, detectionRadius);
    }
}