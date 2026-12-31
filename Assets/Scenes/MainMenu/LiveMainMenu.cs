
using System.Collections;
using UnityEngine;

public class LiveMainMenu : MonoBehaviour
{
    [System.Serializable]
    public class PortalView
    {
        public string portalName;
        public Transform zarethPosition;
        public Transform cameraPosition;
    }

    [Header("References")]
    public Transform zareth;
    public Camera menuCamera;
    public CanvasGroup fadePanel;

    [Header("Portal Views")]
    public PortalView[] portalViews;

    [Header("Timing")]
    public float displayDuration = 5f;
    public float fadeDuration = 0.5f;

    private int currentIndex;
    private const string PortalKey = "MenuLastPortal";

    private void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (portalViews == null ||
            portalViews.Length == 0 ||
            zareth == null ||
            menuCamera == null ||
            fadePanel == null)
        {
            Debug.LogError("Main menu references are missing.");
            return;
        }

        foreach (PortalView view in portalViews)
        {
            if (view == null ||
                view.zarethPosition == null ||
                view.cameraPosition == null)
            {
                Debug.LogError("A portal view is incomplete.");
                return;
            }
        }

        fadePanel.alpha = 1f;
        fadePanel.blocksRaycasts = false;
        fadePanel.interactable = false;

        // Select a different portal from the previous launch.
        int lastIndex = PlayerPrefs.GetInt(PortalKey, -1);

        currentIndex = (lastIndex + 1) % portalViews.Length;

        SetPortalView(currentIndex);

        StartCoroutine(PortalCycle());
    }

    private IEnumerator PortalCycle()
    {
        yield return StartCoroutine(Fade(0f));

        while (true)
        {
            yield return new WaitForSecondsRealtime(
                displayDuration
            );

            // Fade the background to black.
            yield return StartCoroutine(Fade(1f));

            // Select the next portal.
            currentIndex =
                (currentIndex + 1) % portalViews.Length;

            SetPortalView(currentIndex);

            // Reveal the new background.
            yield return StartCoroutine(Fade(0f));
        }
    }

    private void SetPortalView(int index)
    {
        PortalView view = portalViews[index];

        zareth.SetPositionAndRotation(
            view.zarethPosition.position,
            view.zarethPosition.rotation
        );

        menuCamera.transform.SetPositionAndRotation(
            view.cameraPosition.position,
            view.cameraPosition.rotation
        );

        PlayerPrefs.SetInt(PortalKey, index);
        PlayerPrefs.Save();
    }

    private IEnumerator Fade(float targetAlpha)
    {
        float startAlpha = fadePanel.alpha;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / fadeDuration
            );

            fadePanel.alpha = Mathf.Lerp(
                startAlpha, targetAlpha,
                Mathf.SmoothStep(0f, 1f, t)
            );

            yield return null;
        }

        fadePanel.alpha = targetAlpha;
    }
}
