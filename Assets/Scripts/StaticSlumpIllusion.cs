using UnityEngine;

public class StaticSlumpIllusion : MonoBehaviour
{
    [Header("Slump Settings")]
    [Tooltip("How fast he weakly rocks forward and back.")]
    public float slumpSpeed = 1.5f;

    [Tooltip("How far forward he tilts. Keep this VERY tiny (e.g., 0.5 degrees).")]
    public float slumpAngle = 1f;

    private Quaternion originalRotation;

    void Start()
    {
        // Remember his exact resting angle against the cart
        originalRotation = transform.localRotation;
    }

    void Update()
    {
        // Create a slow, weak wave
        float slumpWave = Mathf.Sin(Time.time * slumpSpeed) * slumpAngle;

        // Apply the rotation only to the X axis (leaning forward/backward)
        transform.localRotation = originalRotation * Quaternion.Euler(slumpWave, 0, 0);
    }
}