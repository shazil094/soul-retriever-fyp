
using UnityEngine;

[DefaultExecutionOrder(100)]
public class DynamicBowAimDirection : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform aimTarget;
    [SerializeField] private Transform leftHandIKTarget;
    [SerializeField] private Transform leftUpperArm;
    [SerializeField] private Transform cameraTransform;

    [Header("Aiming Angle")]
    [Range(-30f, 30f)]
    [SerializeField] private float horizontalAngle = 12f;

    [Range(-20f, 20f)]
    [SerializeField] private float verticalAngle = 0f;

    [Header("Smoothing")]
    [SerializeField] private float smoothSpeed = 15f;

    private float currentHorizontalAngle;
    private float currentVerticalAngle;

    private void Update()
    {
        if (aimTarget == null ||
            leftHandIKTarget == null ||
            leftUpperArm == null ||
            cameraTransform == null)
            return;

        // Smooth the angular adjustments
        float t = 1f - Mathf.Exp(
            -smoothSpeed * Time.deltaTime
        );

        currentHorizontalAngle = Mathf.Lerp(
            currentHorizontalAngle,
            horizontalAngle,
            t
        );

        currentVerticalAngle = Mathf.Lerp(
            currentVerticalAngle,
            verticalAngle,
            t
        );

        // Original direction from shoulder to aim target
        Vector3 originalDirection =
            aimTarget.position - leftUpperArm.position;

        // Rotate aiming direction horizontally
        Quaternion horizontalRotation =
            Quaternion.AngleAxis(
                currentHorizontalAngle,
                cameraTransform.up
            );

        // Optional vertical correction
        Quaternion verticalRotation =
            Quaternion.AngleAxis(
                -currentVerticalAngle,
                cameraTransform.right
            );

        // Calculate adjusted direction
        Vector3 adjustedDirection =
            horizontalRotation *
            verticalRotation *
            originalDirection;

        // Position IK target without changing its rotation
        leftHandIKTarget.position =
            leftUpperArm.position + adjustedDirection;
    }
}
