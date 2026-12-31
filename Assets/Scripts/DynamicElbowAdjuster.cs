
using UnityEngine;

[DefaultExecutionOrder(150)]
public class DynamicElbowHintAdjuster : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform rightHandHint;
    [SerializeField] private Transform rightHandTarget;

    [SerializeField] private Transform rightUpperArm;
    [SerializeField] private Transform leftUpperArm;

    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform cameraTransform;

    [Header("Elbow Stability")]

    [Range(0.1f, 3f)]
    [SerializeField] private float outwardBias = 1.4f;

    [Range(0f, 2f)]
    [SerializeField] private float downwardBias = 0.35f;

    [Range(-1f, 2f)]
    [SerializeField] private float backwardBias = 0.4f;

    [Range(0.1f, 2f)]
    [SerializeField] private float hintDistance = 0.6f;

    [Header("Dynamic Pitch Adjustment")]

    [SerializeField] private bool invertDirection = false;

    [SerializeField] private float maxDownwardOffset = 0.25f;
    [SerializeField] private float maxUpwardOffset = 0.15f;

    [SerializeField] private float minPitchAngle = -35f;
    [SerializeField] private float maxPitchAngle = 45f;

    [Header("Anti-Jitter Settings")]

    [SerializeField] private float smoothSpeed = 12f;

    [Tooltip("Maximum elbow direction change per second.")]
    [SerializeField] private float maxRotationSpeed = 180f;

    [Tooltip("Preserves elbow direction near unstable angles.")]
    [Range(0.05f, 0.5f)]
    [SerializeField] private float stabilityThreshold = 0.2f;

    [Header("Debugging")]
    [SerializeField] private bool showDebugLines = true;

    private Vector3 previousLocalDirection;
    private Vector3 baseLocalPosition;
    private bool initialized;

    private void Awake()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (rightHandHint != null)
            baseLocalPosition = rightHandHint.localPosition;
    }

    private void Update()
    {
        if (rightHandHint == null ||
            rightHandTarget == null ||
            rightUpperArm == null ||
            leftUpperArm == null ||
            playerTransform == null ||
            cameraTransform == null)
        {
            return;
        }

        // 1. Read actual shoulder and wrist positions.

        Vector3 shoulder = rightUpperArm.position;
        Vector3 wrist = rightHandTarget.position;

        Vector3 armDirection = wrist - shoulder;

        if (armDirection.sqrMagnitude < 0.0001f)
            return;

        armDirection.Normalize();

        // 2. Calculate upper-body orientation from
        // both shoulders instead of the player root.

        Vector3 bodyRight =
            rightUpperArm.position - leftUpperArm.position;

        if (bodyRight.sqrMagnitude < 0.0001f)
            bodyRight = playerTransform.right;

        bodyRight.Normalize();

        Vector3 bodyUp = Vector3.ProjectOnPlane(
            playerTransform.up,
            bodyRight
        );

        if (bodyUp.sqrMagnitude < 0.0001f)
            return;

        bodyUp.Normalize();

        Vector3 bodyForward = Vector3.Cross(
            bodyRight,
            bodyUp
        ).normalized;

        // 3. Calculate camera pitch.
        // Positive = looking upward.

        float pitch = Mathf.Asin(
            Mathf.Clamp(
                Vector3.Dot(
                    cameraTransform.forward,
                    playerTransform.up
                ),
                -1f,
                1f
            )
        ) * Mathf.Rad2Deg;

        if (invertDirection)
            pitch = -pitch;

        float pitchAdjustment = 0f;

        if (pitch > 0f)
        {
            pitchAdjustment =
                -Mathf.Clamp01(
                    pitch / Mathf.Max(maxPitchAngle, 1f)
                ) * maxDownwardOffset;
        }
        else
        {
            pitchAdjustment =
                Mathf.Clamp01(
                    Mathf.Abs(pitch) /
                    Mathf.Max(Mathf.Abs(minPitchAngle), 1f)
                ) * maxUpwardOffset;
        }

        // 4. Determine the preferred elbow direction.

        Vector3 preferredDirection =
            bodyRight * outwardBias +
            bodyUp * (-downwardBias + pitchAdjustment) -
            bodyForward * backwardBias;

        preferredDirection.Normalize();

        // 5. Project onto the elbow bending plane.

        Vector3 desiredDirection = Vector3.ProjectOnPlane(
            preferredDirection,
            armDirection
        );

        // Recover previous direction in world space.

        Vector3 previousDirection = Vector3.zero;

        if (initialized)
        {
            previousDirection =
                playerTransform.TransformDirection(
                    previousLocalDirection
                );

            previousDirection = Vector3.ProjectOnPlane(
                previousDirection,
                armDirection
            );
        }

        // 6. Prevent unstable direction changes.

        if (desiredDirection.magnitude < stabilityThreshold)
        {
            if (previousDirection.sqrMagnitude > 0.0001f)
            {
                desiredDirection = previousDirection;
            }
            else
            {
                desiredDirection = Vector3.ProjectOnPlane(
                    bodyRight,
                    armDirection
                );
            }
        }

        if (desiredDirection.sqrMagnitude < 0.0001f)
        {
            desiredDirection = Vector3.ProjectOnPlane(
                -bodyForward,
                armDirection
            );
        }

        if (desiredDirection.sqrMagnitude < 0.0001f)
        {
            desiredDirection = Vector3.ProjectOnPlane(
                -bodyUp,
                armDirection
            );
        }

        if (desiredDirection.sqrMagnitude < 0.0001f)
            return;

        desiredDirection.Normalize();

        // 7. Smooth angular changes without sudden flips.

        Vector3 finalDirection = desiredDirection;

        if (initialized &&
            previousDirection.sqrMagnitude > 0.0001f)
        {
            previousDirection.Normalize();

            float angle = Vector3.SignedAngle(
                previousDirection,
                desiredDirection,
                armDirection
            );

            float smoothing =
                1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);

            float rotationStep = angle * smoothing;

            float maxStep =
                maxRotationSpeed * Time.deltaTime;

            rotationStep = Mathf.Clamp(
                rotationStep,
                -maxStep,
                maxStep
            );

            finalDirection =
                Quaternion.AngleAxis(
                    rotationStep,
                    armDirection
                ) * previousDirection;
        }

        finalDirection.Normalize();

        // Store direction relative to the player.
        previousLocalDirection =
            playerTransform.InverseTransformDirection(
                finalDirection
            );

        initialized = true;

        // 8. Apply elbow hint without moving the hand.

        Vector3 armCenter = Vector3.Lerp(
            shoulder,
            wrist,
            0.5f
        );

        rightHandHint.position =
            armCenter + finalDirection * hintDistance;

        // 9. Debug visualization.

        if (showDebugLines)
        {
            Debug.DrawLine(
                shoulder,
                wrist,
                Color.green
            );

            Debug.DrawLine(
                armCenter,
                rightHandHint.position,
                Color.yellow
            );

            Debug.DrawRay(
                shoulder,
                bodyRight * 0.5f,
                Color.red
            );

            Debug.DrawRay(
                shoulder,
                bodyForward * 0.5f,
                Color.blue
            );
        }
    }

    private void OnDisable()
    {
        if (rightHandHint != null)
        {
            rightHandHint.localPosition =
                baseLocalPosition;
        }

        initialized = false;
    }
}
