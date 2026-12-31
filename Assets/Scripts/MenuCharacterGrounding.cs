
using UnityEngine;

[DefaultExecutionOrder(100)]
public class MenuCharacterGrounding : MonoBehaviour
{
    [Header("Foot References")]
    public Transform leftFootGround;
    public Transform rightFootGround;

    [Header("Ground Detection")]
    public LayerMask groundLayer;
    public float rayStartHeight = 2f;
    public float rayDistance = 5f;

    [Header("Ground Adjustment")]
    public float groundOffset = 0.005f;

    private void LateUpdate()
    {
        if (leftFootGround == null ||
            rightFootGround == null)
            return;

        // Update moving platform colliders.
        Physics.SyncTransforms();

        bool leftHit = CheckGround(
            leftFootGround, out float leftCorrection);

        bool rightHit = CheckGround(
            rightFootGround, out float rightCorrection);

        float correction;

        if (leftHit && rightHit)
        {
            correction = Mathf.Max(
                leftCorrection, rightCorrection);
        }
        else if (leftHit)
        {
            correction = leftCorrection;
        }
        else if (rightHit)
        {
            correction = rightCorrection;
        }
        else
        {
            return;
        }

        transform.position +=
            Vector3.up * correction;
    }

    private bool CheckGround(
        Transform foot, out float correction)
    {
        Vector3 origin = foot.position +
                         Vector3.up * rayStartHeight;

        bool hitGround = Physics.Raycast(
            origin,
            Vector3.down,
            out RaycastHit hit,
            rayDistance,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );

        Debug.DrawRay(
            origin,
            Vector3.down * rayDistance,
            hitGround ? Color.green : Color.red
        );

        correction = hitGround
            ? hit.point.y - foot.position.y + groundOffset
            : 0f;

        return hitGround;
    }
}
