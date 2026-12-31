using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class DrawbridgeDropper : MonoBehaviour
{
    [Header("Bridge Angle Offset (Local Euler)")]
    [Tooltip("How far to swing upward from its flat Edit Mode rotation (e.g., 0, 0, 90 or 0, 0, -90).")]
    public Vector3 raisedOffsetEuler = new Vector3(0f, 0f, 90f);

    [Header("Timing")]
    public float dropDuration = 1.4f;
    public bool startRaised = true;

    [Header("Optional Feedback")]
    public UnityEvent OnBridgeLanded;

    private Quaternion _loweredRot;
    private bool _hasDropped;

    private void Start()
    {
        // Remember the exact flat position/direction you placed in Edit Mode
        _loweredRot = transform.localRotation;

        if (startRaised)
        {
            transform.localRotation = _loweredRot * Quaternion.Euler(raisedOffsetEuler);
        }
    }

    public void DropBridge()
    {
        if (_hasDropped) return;
        _hasDropped = true;
        StartCoroutine(LowerRoutine());
    }

    private IEnumerator LowerRoutine()
    {
        Quaternion startRot = transform.localRotation;
        float elapsed = 0f;

        while (elapsed < dropDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dropDuration);
            float easedT = t * t;
            transform.localRotation = Quaternion.Slerp(startRot, _loweredRot, easedT);
            yield return null;
        }

        transform.localRotation = _loweredRot;
        OnBridgeLanded?.Invoke();
    }
}