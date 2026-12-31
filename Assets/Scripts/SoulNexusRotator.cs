using UnityEngine;

public class SoulNexusRotator : MonoBehaviour
{
    [Header("Rotation")]
    [Tooltip("Degrees per second around X, Y, Z. (0, 35, 0) gives a smooth horizontal spin.")]
    public Vector3 rotationSpeed = new Vector3(0f, 35f, 0f);

    [Header("Optional Gentle Hover")]
    public bool enableHover = true;
    public float hoverSpeed = 1.5f;
    public float hoverHeight = 0.15f;

    private Vector3 _startLocalPos;

    private void Start()
    {
        _startLocalPos = transform.localPosition;
    }

    private void Update()
    {
        transform.Rotate(rotationSpeed * Time.deltaTime, Space.Self);

        if (enableHover)
        {
            float yOffset = Mathf.Sin(Time.time * hoverSpeed) * hoverHeight;
            transform.localPosition = _startLocalPos + new Vector3(0f, yOffset, 0f);
        }
    }
}
