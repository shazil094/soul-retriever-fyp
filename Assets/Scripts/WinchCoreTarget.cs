using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class WinchCoreTarget : MonoBehaviour
{
    [Header("Target Settings")]
    public int hitsRequired = 1;

    [Header("Optional Feedback")]
    [Tooltip("Glowing core sphere/mesh to hide when shattered.")]
    public GameObject coreVisualToDisable;
    [Tooltip("Point Light inside the winch core to turn off when shattered.")]
    public Light coreLight;
    [Tooltip("Sparks/explosion ParticleSystem to play when shattered.")]
    public ParticleSystem breakParticles;

    [Header("Events")]
    public UnityEvent OnCoreBroken;

    public event Action OnBroken;
    public bool IsBroken { get; private set; }

    private int _currentHits;
    private readonly HashSet<ArrowProjectile> _processedArrows = new HashSet<ArrowProjectile>();

    private void OnTriggerEnter(Collider other)
    {
        if (IsBroken) return;

        ArrowProjectile arrow = other.GetComponentInParent<ArrowProjectile>();
        if (arrow == null || _processedArrows.Contains(arrow)) return;

        _processedArrows.Add(arrow);
        _currentHits++;

        if (_currentHits >= hitsRequired)
        {
            BreakCore();
        }
    }

    private void BreakCore()
    {
        IsBroken = true;

        if (coreVisualToDisable != null) coreVisualToDisable.SetActive(false);
        if (coreLight != null) coreLight.enabled = false;
        if (breakParticles != null) breakParticles.Play();

        Debug.Log($"[WinchCoreTarget] {name} shattered!");
        OnBroken?.Invoke();
        OnCoreBroken?.Invoke();
    }
}