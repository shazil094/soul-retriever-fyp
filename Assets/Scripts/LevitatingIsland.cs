using UnityEngine;

public class LevitatingIsland : MonoBehaviour
{
    [Header("Levitation Parameters")]
    [Tooltip("How fast the island moves up and down.")]
    [SerializeField] private float bobSpeed = 0.5f;

    [Tooltip("The maximum distance the island moves up and down from its starting point.")]
    [SerializeField] private float bobAmount = 0.3f;

    [Tooltip("Desynchronizes this island from others so they don't move in perfect unison.")]
    [SerializeField] private bool randomizeStartingOffset = true;

    private Vector3 _startPosition;
    private float _timeOffset;

    void Start()
    {
        // Capture the exact location placed in the Unity Scene editor
        _startPosition = transform.position;

        // Generate a random seed value so islands bob out-of-phase
        if (randomizeStartingOffset)
        {
            _timeOffset = Random.Range(0f, 200f);
        }
    }

    void Update()
    {
        // Calculate the smooth vertical displacement using a classic sine wave
        float newY = _startPosition.y + Mathf.Sin((Time.time * bobSpeed) + _timeOffset) * bobAmount;

        // Apply the calculation while locking the original X and Z positions
        transform.position = new Vector3(_startPosition.x, newY, _startPosition.z);
    }
}