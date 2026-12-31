using System.Collections;
using UnityEngine;

public class ControlsImagePopup : MonoBehaviour
{
    [Header("Controls UI")]
    [Tooltip("Drag the UI Image or Panel showing your player controls here.")]
    public GameObject controlsImage;
    [Tooltip("How many seconds the image stays visible before disabling itself.")]
    public float displayDuration = 4f;

    private Coroutine _hideCoroutine;

    private void Start()
    {
        if (controlsImage != null)
        {
            controlsImage.SetActive(false);
        }
    }

    // Wire this method to your Player Controls Button's OnClick() event
    public void ShowControlsImage()
    {
        if (controlsImage == null)
        {
            Debug.LogWarning("ControlsImagePopup: Assign Controls Image in the Inspector!");
            return;
        }

        // If clicked again while already visible, reset the 4-second timer
        if (_hideCoroutine != null)
        {
            StopCoroutine(_hideCoroutine);
        }

        _hideCoroutine = StartCoroutine(ShowAndAutoHideRoutine());
    }

    private IEnumerator ShowAndAutoHideRoutine()
    {
        controlsImage.SetActive(true);
        yield return new WaitForSecondsRealtime(displayDuration);
        controlsImage.SetActive(false);
        _hideCoroutine = null;
    }
}
