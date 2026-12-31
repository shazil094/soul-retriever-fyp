using UnityEngine;
using UnityEngine.Events;

public class WinchLockGroup : MonoBehaviour
{
    [Tooltip("Drag all WinchCoreTargets that must be shot to unlock this bridge or boss.")]
    public WinchCoreTarget[] cores;

    public UnityEvent OnAllCoresBroken;

    private int _brokenCount;
    private bool _unlocked;

    private void Start()
    {
        foreach (WinchCoreTarget core in cores)
        {
            if (core != null)
            {
                core.OnBroken += HandleCoreBroken;
            }
        }
    }

    private void HandleCoreBroken()
    {
        if (_unlocked) return;

        _brokenCount++;
        Debug.Log($"[WinchLockGroup] {name}: {_brokenCount}/{cores.Length} cores shattered.");

        if (_brokenCount >= cores.Length)
        {
            _unlocked = true;
            OnAllCoresBroken?.Invoke();
        }
    }
}