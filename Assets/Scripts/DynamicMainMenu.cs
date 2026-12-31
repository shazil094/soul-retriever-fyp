using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;

public class DynamicMainMenu : MonoBehaviour
{
    [System.Serializable]
    public class PortalShowcaseShot
    {
        public string shotLabel = "Inferno of Wrath";
        [Tooltip("Drag the CinemachineCamera GameObject framed on this portal & boss.")]
        public GameObject cameraObject;
    }

    [Header("Portal Camera Shuffle")]
    public PortalShowcaseShot[] portalShots;
    [Tooltip("How many seconds each portal + boss stays on screen.")]
    public float secondsPerShot = 6f;
    [Tooltip("Randomizes the order without showing the same portal twice in a row.")]
    public bool shuffleOrder = true;
    [Tooltip("Optional: full-screen black UI Panel with a CanvasGroup for smooth fade transitions. Leave empty to let CinemachineBrain blend directly.")]
    public CanvasGroup fadeOverlay;
    public float fadeDuration = 0.6f;

    [Header("Optional Realm Caption")]
    public TMP_Text currentShotLabelText;

    [Header("Menu Buttons")]
    public GameObject newGameButton;
    public GameObject continueGameButton;
    [Tooltip("Checked: hides Continue when no save file exists. Unchecked: keeps Continue visible but greyed out (unclickable).")]
    public bool hideContinueWhenNoSave = false;

    [Header("Opening Cutscene (New Game ONLY)")]
    [Tooltip("Drag your opening .mp4 video here. Plays ONLY when New Game is clicked.")]
    public VideoClip openingVideoCutscene;
    [Tooltip("FitOutside fills the whole screen without stretching. Stretch forces full width/height. FitInside keeps original shape with black bars.")]
    public VideoAspectRatio videoAspectRatio = VideoAspectRatio.FitOutside;
    [Tooltip("Optional: drag your MainMenu Level_Ambience AudioSource here so menu music stops during the cutscene.")]
    public AudioSource menuAmbienceToStop;
    [Tooltip("Allow pressing Space or Escape to skip the opening cutscene.")]
    public bool allowSkipCutscene = true;

    [Header("Scene & Save Settings")]
    [Tooltip("Scene loaded for New Game (e.g., TwilightZone).")]
    public string newGameSceneName = "TwilightZone";
    [Tooltip("Scene loaded for Continue.")]
    public string continueSceneName = "TwilightZone";
    [Tooltip("Must match the file name used by GlobalSaveManager.")]
    public string saveFileName = "savegame.json";

    private int _lastShownIndex = -1;
    private bool _isLoadingScene = false;
    private Coroutine _shuffleCoroutine;

    private string SaveFilePath => Path.Combine(Application.persistentDataPath, saveFileName);

    private void Start()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (fadeOverlay != null)
        {
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
        }

        RefreshMenuButtons();

        if (portalShots != null && portalShots.Length > 0)
        {
            _shuffleCoroutine = StartCoroutine(ShufflePortalCamerasRoutine());
        }
    }

    private void RefreshMenuButtons()
    {
        bool hasSave = File.Exists(SaveFilePath);

        if (newGameButton != null)
            newGameButton.SetActive(true);

        if (continueGameButton != null)
        {
            if (hideContinueWhenNoSave)
            {
                continueGameButton.SetActive(hasSave);
            }
            else
            {
                continueGameButton.SetActive(true);
                Button btn = continueGameButton.GetComponent<Button>();
                if (btn != null) btn.interactable = hasSave;
            }
        }
    }

    private IEnumerator ShufflePortalCamerasRoutine()
    {
        List<int> queue = new List<int>();

        while (true)
        {
            RefillQueue(queue);

            foreach (int index in queue)
            {
                if (fadeOverlay != null && _lastShownIndex != -1)
                {
                    yield return StartCoroutine(FadeCanvas(0f, 1f, fadeDuration));
                }

                ActivateOnlyCamera(index);
                _lastShownIndex = index;

                if (fadeOverlay != null && fadeOverlay.alpha > 0f)
                {
                    yield return StartCoroutine(FadeCanvas(1f, 0f, fadeDuration));
                }

                yield return new WaitForSecondsRealtime(secondsPerShot);
            }
        }
    }

    private void RefillQueue(List<int> queue)
    {
        queue.Clear();
        for (int i = 0; i < portalShots.Length; i++)
        {
            queue.Add(i);
        }

        if (!shuffleOrder || queue.Count <= 1) return;

        for (int i = queue.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (queue[i], queue[j]) = (queue[j], queue[i]);
        }

        if (queue[0] == _lastShownIndex)
        {
            int swapIndex = Random.Range(1, queue.Count);
            (queue[0], queue[swapIndex]) = (queue[swapIndex], queue[0]);
        }
    }

    private void ActivateOnlyCamera(int activeIndex)
    {
        for (int i = 0; i < portalShots.Length; i++)
        {
            if (portalShots[i].cameraObject != null)
            {
                portalShots[i].cameraObject.SetActive(i == activeIndex);
            }
        }

        if (currentShotLabelText != null && activeIndex >= 0 && activeIndex < portalShots.Length)
        {
            currentShotLabelText.text = portalShots[activeIndex].shotLabel;
        }
    }

    private IEnumerator FadeCanvas(float from, float to, float duration)
    {
        if (fadeOverlay == null) yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeOverlay.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        fadeOverlay.alpha = to;
    }

    // =============================
    // BUTTON ONCLICK HANDLERS
    // =============================

    // PLAYS opening cutscene, resets save, loads TwilightZone
    public void OnNewGameClicked()
    {
        if (_isLoadingScene) return;
        StartCoroutine(TransitionAndLoadScene(newGameSceneName, wipeSave: true, playOpeningCutscene: true));
    }

    // SKIPS opening cutscene, keeps save, loads TwilightZone
    public void OnContinueGameClicked()
    {
        if (_isLoadingScene) return;
        StartCoroutine(TransitionAndLoadScene(continueSceneName, wipeSave: false, playOpeningCutscene: false));
    }

    public void OnQuitGameClicked()
    {
        Debug.Log("Quitting game...");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // Keeps existing Quit/Exit Inspector bindings working without re-wiring
    public void OnExitGameClicked() => OnQuitGameClicked();

    private IEnumerator TransitionAndLoadScene(string targetScene, bool wipeSave, bool playOpeningCutscene)
    {
        if (!Application.CanStreamedLevelBeLoaded(targetScene))
        {
            Debug.LogError($"DynamicMainMenu: Scene '{targetScene}' is not in Build Profiles -> Scene List!");
            yield break;
        }

        _isLoadingScene = true;

        if (_shuffleCoroutine != null)
        {
            StopCoroutine(_shuffleCoroutine);
        }

        if (fadeOverlay != null)
        {
            fadeOverlay.blocksRaycasts = true;
            yield return StartCoroutine(FadeCanvas(fadeOverlay.alpha, 1f, fadeDuration));
        }

        if (wipeSave)
        {
            DeleteSaveData();
        }

        if (playOpeningCutscene && openingVideoCutscene != null)
        {
            yield return StartCoroutine(PlayOpeningVideoCutscene(openingVideoCutscene));
        }

        SceneManager.LoadScene(targetScene);
    }

    private IEnumerator PlayOpeningVideoCutscene(VideoClip clip)
    {
        if (menuAmbienceToStop != null)
        {
            menuAmbienceToStop.Stop();
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        int width = clip.width > 0 ? (int)clip.width : 1920;
        int height = clip.height > 0 ? (int)clip.height : 1080;

        RenderTexture rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
        rt.Create();

        GameObject cutsceneCanvasObj = new GameObject("OpeningCutsceneCanvas");
        Canvas canvas = cutsceneCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        CanvasScaler scaler = cutsceneCanvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        cutsceneCanvasObj.AddComponent<GraphicRaycaster>();

        GameObject bgObj = new GameObject("BlackBackground");
        bgObj.transform.SetParent(cutsceneCanvasObj.transform, false);
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = Color.black;
        RectTransform bgRect = bgImage.rectTransform;
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        GameObject videoObj = new GameObject("CutsceneVideoDisplay");
        videoObj.transform.SetParent(cutsceneCanvasObj.transform, false);
        RawImage rawImage = videoObj.AddComponent<RawImage>();
        rawImage.texture = rt;
        rawImage.color = Color.white;
        rawImage.raycastTarget = false;
        RectTransform videoRect = rawImage.rectTransform;
        videoRect.anchorMin = Vector2.zero;
        videoRect.anchorMax = Vector2.one;
        videoRect.offsetMin = Vector2.zero;
        videoRect.offsetMax = Vector2.zero;

        if (videoAspectRatio != VideoAspectRatio.Stretch)
        {
            AspectRatioFitter fitter = videoObj.AddComponent<AspectRatioFitter>();
            fitter.aspectRatio = (float)width / height;
            fitter.aspectMode = videoAspectRatio == VideoAspectRatio.FitOutside
                ? AspectRatioFitter.AspectMode.EnvelopeParent
                : AspectRatioFitter.AspectMode.FitInParent;
        }

        VideoPlayer vp = gameObject.AddComponent<VideoPlayer>();
        vp.playOnAwake = false;
        vp.clip = clip;
        vp.renderMode = VideoRenderMode.RenderTexture;
        vp.targetTexture = rt;
        vp.audioOutputMode = VideoAudioOutputMode.Direct;

        bool videoDone = false;
        vp.loopPointReached += (_) => videoDone = true;

        if (allowSkipCutscene)
        {
            CreateSkipButton(cutsceneCanvasObj.transform, () =>
            {
                vp.Stop();
                videoDone = true;
            });
        }

        vp.Prepare();
        while (!vp.isPrepared)
        {
            yield return null;
        }

        vp.Play();
        bool startedPlaying = false;

        while (!videoDone)
        {
            if (vp.isPlaying) startedPlaying = true;
            else if (startedPlaying) videoDone = true;

            if (allowSkipCutscene && Keyboard.current != null &&
                (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
            {
                vp.Stop();
                videoDone = true;
            }

            yield return null;
        }

        videoObj.SetActive(false);
        Destroy(vp);
        rt.Release();
        Destroy(rt);
    }
    private void CreateSkipButton(Transform canvasParent, System.Action onSkip)
    {
        GameObject btnObj = new GameObject("SkipCutsceneButton");
        btnObj.transform.SetParent(canvasParent, false);

        Image btnImage = btnObj.AddComponent<Image>();
        btnImage.color = new Color(0f, 0f, 0f, 0.45f);

        RectTransform btnRect = btnObj.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(1f, 1f);
        btnRect.anchorMax = new Vector2(1f, 1f);
        btnRect.pivot = new Vector2(1f, 1f);
        btnRect.anchoredPosition = new Vector2(-28f, -28f);
        btnRect.sizeDelta = new Vector2(46f, 46f);

        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(() => onSkip?.Invoke());

        GameObject textObj = new GameObject("Label");
        textObj.transform.SetParent(btnObj.transform, false);
        TextMeshProUGUI label = textObj.AddComponent<TextMeshProUGUI>();
        label.text = "X";
        label.fontSize = 24f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.85f, 0.85f, 0.85f, 0.85f);
        label.raycastTarget = false;

        RectTransform textRect = label.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }

    private void DeleteSaveData()
    {
        if (File.Exists(SaveFilePath))
        {
            File.Delete(SaveFilePath);
        }

        if (GlobalSaveManager.Instance != null)
        {
            GlobalSaveManager.Instance.SendMessage("ResetSaveData", SendMessageOptions.DontRequireReceiver);
        }
    }
}
