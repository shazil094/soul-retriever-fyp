using System.Collections;
using UnityEngine;
using StarterAssets;

public class GameplayCursorLock : MonoBehaviour
{
    [Header("References (Auto-Found if Empty)")]
    [SerializeField] private StarterAssetsInputs playerInputs;
    [SerializeField] private PlayerMovement playerMovement;

    private void Awake()
    {
        if (playerInputs == null) playerInputs = GetComponentInChildren<StarterAssetsInputs>();
        if (playerMovement == null) playerMovement = GetComponentInChildren<PlayerMovement>();
    }

    private void Start()
    {
        LockAndHideCursor();
        // Re-apply 1 frame later in case another script ran on the same frame as scene load
        StartCoroutine(EnsureLockedNextFrame());
    }

    private IEnumerator EnsureLockedNextFrame()
    {
        yield return null;
        if (!IsUiOrCutsceneActive())
        {
            LockAndHideCursor();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        // Re-lock and hide the cursor if the player Alt-Tabs out and returns to the game
        if (hasFocus && !IsUiOrCutsceneActive())
        {
            LockAndHideCursor();
        }
    }

    private bool IsUiOrCutsceneActive()
    {
        if (playerMovement != null && (!playerMovement.enabled || playerMovement.IsWeaponWheelOpen))
            return true;

        return false;
    }

    public void LockAndHideCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (playerInputs != null)
        {
            playerInputs.cursorLocked = true;
            playerInputs.cursorInputForLook = true;
            playerInputs.SetCursorState(true);
        }
    }
}
