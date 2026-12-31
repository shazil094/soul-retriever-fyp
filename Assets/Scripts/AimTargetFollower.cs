using UnityEngine;

[DefaultExecutionOrder(-50)] // Runs right before Animation Rigging evaluates
public class AimTargetFollower : MonoBehaviour
{
    [Tooltip("Distance in front of the camera to project the aim point")]
    public float AimDistance = 20f;

    private Camera _cam;

    private void Awake()
    {
        _cam = Camera.main;
    }

    private void LateUpdate()
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return;

        // Cast a point directly out from the center of your screen
        Ray ray = _cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        transform.position = ray.GetPoint(AimDistance);
    }
}