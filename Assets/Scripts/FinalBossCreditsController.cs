using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using StarterAssets;

public class FinalBossCreditsController : MonoBehaviour
{
    [Header("Final Boss Reference")]
    [Tooltip("Drag Malzahar (the GameObject with Boss.cs) here. Auto-finds if left empty.")]
    public Boss finalBoss;

    [Header("Transition Timing")]
    [Tooltip("Seconds to wait after Malzahar dies so his death animation finishes before fading out.")]
    public float delayAfterBossDeath = 3.5f;
    [Tooltip("Seconds to smoothly fade the screen to black before the credits video begins.")]
    public float fadeToBlackDuration = 1.2f;

    [Header("Credits Video Cutscene")]
    [Tooltip("Drag your transcoded H.264 credits .mp4 clip here.")]
    public VideoClip creditsVideoCutscene;
    [Tooltip("FitOutside fills the screen without stretching. FitInside keeps original aspect with black bars. Stretch fills edge-to-edge.")]
    public VideoAspectRatio videoAspectRatio = VideoAspectRatio.FitInside;
    [Tooltip("Shows the top-right X button and allows pressing Space or Esc to skip.")]
    public bool allowSkipCutscene = true;

    [Header("Audio Cleanup")]
    [Tooltip("Optional: drag your FinalBossArena Level_Ambience or boss music AudioSources here so they stop when credits start.")]
    public AudioSource[] arenaAudioToStop;

    [Header("After Credits")]
    [Tooltip("Exact scene name of your Main Menu (must be in Build Profiles -> Scene List).")]
    public string mainMenuSceneName = "MainMenu";
    [Tooltip("Optional: check ON if beating Malzahar should wipe savegame.json for a fresh playthrough.")]
    public bool resetSaveAfterCompletion = false;

    private bool _hasTriggered = false;

    private void Start()
    {
        if (finalBoss == null)
        {
            finalBoss = FindAnyObjectByType<Boss>();
        }
    }

    private void Update()
    {
        if (!_hasTriggered && finalBoss != null && finalBoss.IsDead)
        {
            TriggerCreditsSequence();
        }
    }

    // Can also be wired directly to Boss -> onBossDefeated in the Inspector
    public void TriggerCreditsSequence()
    {
        if (_hasTriggered) return;
        _hasTriggered = true;
        StartCoroutine(CreditsSequenceRoutine());
    }

    private IEnumerator CreditsSequenceRoutine()
    {
        if (delayAfterBossDeath > 0f)
        {
            yield return new WaitForSecondsRealtime(delayAfterBossDeath);
        }

        // Restore normal time scale in case the weapon wheel was open
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        // Build top-most fullscreen Canvas
        GameObject cutsceneCanvasObj = new GameObject("CreditsCutsceneCanvas");
        Canvas canvas = cutsceneCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        CanvasScaler scaler = cutsceneCanvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        cutsceneCanvasObj.AddComponent<GraphicRaycaster>();

        // Solid black fade-in backdrop
        GameObject bgObj = new GameObject("BlackBackground");
        bgObj.transform.SetParent(cutsceneCanvasObj.transform, false);
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = new Color(0f, 0f, 0f, 0f);
        RectTransform bgRect = bgImage.rectTransform;
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Smooth fade to black
        if (fadeToBlackDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < fadeToBlackDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = Mathf.Clamp01(elapsed / fadeToBlackDuration);
                bgImage.color = new Color(0f, 0f, 0f, alpha);
                yield return null;
            }
        }
        bgImage.color = Color.black;

        // Silence arena audio and disable HUD / combat controls so stray inputs don't trigger during credits
        StopArenaAudioAndControls();

        if (allowSkipCutscene)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // Play the credits video if assigned
        if (creditsVideoCutscene != null)
        {
            yield return StartCoroutine(PlayCreditsVideo(cutsceneCanvasObj.transform, creditsVideoCutscene));
        }
        else
        {
            Debug.LogWarning("FinalBossCreditsController: Credits Video Cutscene is not assigned!");
            yield return new WaitForSecondsRealtime(1.5f);
        }

        if (resetSaveAfterCompletion && GlobalSaveManager.Instance != null)
        {
            GlobalSaveManager.Instance.SendMessage("ResetSaveData", SendMessageOptions.DontRequireReceiver);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (!string.IsNullOrWhiteSpace(mainMenuSceneName) && Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
        else
        {
            Debug.LogError($"FinalBossCreditsController: Scene '{mainMenuSceneName}' cannot be loaded. Add it to Build Profiles -> Scene List!");
        }
    }

    private IEnumerator PlayCreditsVideo(Transform canvasParent, VideoClip clip)
    {
        int width = clip.width > 0 ? (int)clip.width : 1920;
        int height = clip.height > 0 ? (int)clip.height : 1080;

        RenderTexture rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
        rt.Create();

        GameObject videoObj = new GameObject("CreditsVideoDisplay");
        videoObj.transform.SetParent(canvasParent, false);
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
            CreateSkipButton(canvasParent, () =>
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

    private void StopArenaAudioAndControls()
    {
        if (arenaAudioToStop != null)
        {
            foreach (AudioSource source in arenaAudioToStop)
            {
                if (source != null) source.Stop();
            }
        }

        PlayerHUDController hud = FindAnyObjectByType<PlayerHUDController>();
        if (hud != null) hud.gameObject.SetActive(false);

        WeaponWheelManager wheel = FindAnyObjectByType<WeaponWheelManager>();
        if (wheel != null) wheel.enabled = false;

        PlayerAbilities abilities = FindAnyObjectByType<PlayerAbilities>();
        if (abilities != null) abilities.enabled = false;

        PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null) movement.enabled = false;
    }

    private void CreateSkipButton(Transform canvasParent, Action onSkip)
    {
        GameObject btnObj = new GameObject("SkipCreditsButton");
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
}
