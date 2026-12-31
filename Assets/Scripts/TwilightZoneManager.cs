using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using StarterAssets;

public class TwilightZoneManager : MonoBehaviour
{
    [Serializable]
    public struct DialogueLine
    {
        public string speakerName;
        [TextArea(2, 4)] public string subtitleText;
        public AudioClip voiceClip;
        [Tooltip("Extra pause (seconds) after this clip finishes before the next line")]
        public float delayAfter;
    }

    [Serializable]
    public class RealmPortalSetup
    {
        public string realmName = "Portal 1";
        [Tooltip("1 for Level 1, 2 for Level 2, 3 for Level 3, 4 for Level 4")]
        public int realmNumber = 1;

        [Tooltip("Portal island, pathway rocks, VFX, and PortalTrigger. Toggles ON when active and OFF once completed.")]
        public GameObject[] objectsToEnable;

        [Tooltip("The Soul Fragment / stone inside the central Soul Nexus that turns ON once this level is completed.")]
        public GameObject nexusShardVisual;

        [Tooltip("Optional: Azel dialogue played the first time this portal unlocks (leave empty for none).")]
        public DialogueLine[] unlockDialogues;
    }

    [Header("Spawn & Hub Disarm")]
    public Transform spawnPoint;
    public bool disarmPlayerInHub = true;
    public MonoBehaviour weaponWheelToDisable;
    public bool hideCombatHUD = false;

    [Header("Azel & Intro Dialogue Sequence (New Game)")]
    public AudioSource dialogueAudioSource;
    public float startDialogueDelay = 1.2f;
    public DialogueLine[] introDialogues;

    [Header("Optional Subtitle UI")]
    public GameObject subtitlePanel;
    public TMP_Text speakerNameText;
    public TMP_Text subtitleBodyText;

    [Header("Realm Portals & Soul Nexus Fragments (1 to 4)")]
    public RealmPortalSetup[] realmPortals;
    public AudioClip portalRevealSFX;
    public AudioClip shardRestoredSFX;

    [Header("All 4 Fragments Restored (Game Finale)")]
    [Tooltip("Final dialogue played once all 4 levels are completed and all 4 fragments are in the Soul Nexus.")]
    public DialogueLine[] allCompletedDialogues;
    [Tooltip("Optional: extra restored Soul Nexus VFX/light to enable once all 4 fragments are in place.")]
    public GameObject fullNexusCompleteVFX;
    public UnityEvent onAllRealmsCompleted;

    [Header("Finale Cutscene & Malzahar Boss Arena")]
    [Tooltip("Drag your .mp4 video cutscene here if the cutscene is a video file.")]
    public VideoClip finaleVideoCutscene;
    [Tooltip("FitOutside fills the whole screen without stretching (crops edges slightly). Stretch forces full width/height. FitInside keeps original shape with black bars.")]
    public VideoAspectRatio videoAspectRatio = VideoAspectRatio.FitOutside;
    [Tooltip("Drag your .mp3 audio clip here if the cutscene is audio-only (used if Finale Video Cutscene is empty).")]
    public AudioClip finaleAudioCutscene;
    [Tooltip("Optional: full-screen black UI panel shown during an MP3 audio cutscene or while loading.")]
    public GameObject blackoutOverlay;
    [Tooltip("Allow pressing Space or Escape to skip the finale cutscene.")]
    public bool allowSkipCutscene = false;
    [Tooltip("Exact scene name of Malzahar's boss arena (must be added to Build Profiles -> Scene List).")]
    public string malzaharArenaSceneName = "FinalBossArena";
    public float delayBeforeArenaLoad = 0.5f;

    private void Awake()
    {
        if (realmPortals != null)
        {
            foreach (RealmPortalSetup realm in realmPortals)
            {
                SetRealmObjectsActive(realm, false);

                if (realm.nexusShardVisual != null)
                    realm.nexusShardVisual.SetActive(false);
            }
        }

        if (fullNexusCompleteVFX != null)
            fullNexusCompleteVFX.SetActive(false);

        if (subtitlePanel != null)
            subtitlePanel.SetActive(false);

        if (blackoutOverlay != null)
            blackoutOverlay.SetActive(false);

        if (dialogueAudioSource == null)
        {
            dialogueAudioSource = gameObject.AddComponent<AudioSource>();
            dialogueAudioSource.playOnAwake = false;
            dialogueAudioSource.spatialBlend = 0f;
        }
    }

    private void Start()
    {
        StartCoroutine(TwilightZoneRoutine());
    }

    private IEnumerator TwilightZoneRoutine()
    {
        // Wait 1 frame so PlayerMovement.Start() finishes before teleporting & disarming Zareth
        yield return null;

        SetupPlayerForHub();

        GlobalSaveManager save = GlobalSaveManager.Instance;
        bool playedIntro = save != null && save.HasPlayedHubIntro;

        // 1. NEW GAME FIRST VISIT
        if (!playedIntro)
        {
            if (startDialogueDelay > 0f)
                yield return new WaitForSeconds(startDialogueDelay);

            yield return StartCoroutine(PlayDialogueSequence(introDialogues));

            RealmPortalSetup firstRealm = FindRealmSetup(1);
            if (firstRealm != null)
            {
                RevealRealm(firstRealm, playSound: true);
            }

            if (save != null)
            {
                save.MarkHubIntroCompleted();
            }
            yield break;
        }

        // 2. RETURN VISITS: Restore Soul Nexus fragments & lock completed portals
        int completedCount = 0;
        int totalConfiguredRealms = realmPortals != null ? realmPortals.Length : 0;

        if (realmPortals != null)
        {
            foreach (RealmPortalSetup realm in realmPortals)
            {
                bool isCompleted = save.IsRealmCompleted(realm.realmNumber);

                if (realm.nexusShardVisual != null)
                {
                    realm.nexusShardVisual.SetActive(isCompleted);
                }

                if (isCompleted)
                {
                    completedCount++;
                    SetRealmObjectsActive(realm, false);
                }
            }
        }

        // 3. ALL 4 LEVELS COMPLETED -> FINAL DIALOGUE -> CUTSCENE -> MALZAHAR ARENA
        if (totalConfiguredRealms > 0 && completedCount >= totalConfiguredRealms)
        {
            if (shardRestoredSFX != null && dialogueAudioSource != null)
                dialogueAudioSource.PlayOneShot(shardRestoredSFX);

            if (fullNexusCompleteVFX != null)
                fullNexusCompleteVFX.SetActive(true);

            yield return new WaitForSeconds(0.8f);

            if (allCompletedDialogues != null && allCompletedDialogues.Length > 0)
            {
                yield return StartCoroutine(PlayDialogueSequence(allCompletedDialogues));
            }

            onAllRealmsCompleted?.Invoke();
            Debug.Log("All 4 Soul Fragments restored! Starting finale cutscene...");

            if (finaleVideoCutscene != null)
            {
                yield return StartCoroutine(PlayFinaleVideoCutscene(finaleVideoCutscene));
            }
            else if (finaleAudioCutscene != null)
            {
                yield return StartCoroutine(PlayFinaleAudioCutscene(finaleAudioCutscene));
            }

            if (delayBeforeArenaLoad > 0f)
            {
                yield return new WaitForSeconds(delayBeforeArenaLoad);
            }

            LoadMalzaharArena();
            yield break;
        }

        // 4. SHOW ONLY THE CURRENT ACTIVE PORTAL
        int activeRealmNum = save.HighestUnlockedRealm;
        RealmPortalSetup activeRealm = FindRealmSetup(activeRealmNum);

        if (activeRealm != null && !save.IsRealmCompleted(activeRealmNum))
        {
            bool isNewlyUnlocked = activeRealmNum > save.HighestRevealedRealm;

            if (isNewlyUnlocked)
            {
                if (shardRestoredSFX != null && dialogueAudioSource != null)
                    dialogueAudioSource.PlayOneShot(shardRestoredSFX);

                yield return new WaitForSeconds(0.6f);

                if (activeRealm.unlockDialogues != null && activeRealm.unlockDialogues.Length > 0)
                {
                    yield return StartCoroutine(PlayDialogueSequence(activeRealm.unlockDialogues));
                }

                RevealRealm(activeRealm, playSound: true);
                save.MarkRealmRevealed(activeRealmNum);
            }
            else
            {
                RevealRealm(activeRealm, playSound: false);
            }
        }
    }

    private IEnumerator PlayFinaleVideoCutscene(VideoClip clip)
    {
        PlayerHUDController hud = FindAnyObjectByType<PlayerHUDController>();
        if (hud != null) hud.gameObject.SetActive(false);

        int width = clip.width > 0 ? (int)clip.width : 1920;
        int height = clip.height > 0 ? (int)clip.height : 1080;

        RenderTexture rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
        rt.Create();

        // Build a top-most fullscreen UI Canvas so nothing in the 3D scene or HUD covers the video
        GameObject cutsceneCanvasObj = new GameObject("FinaleCutsceneCanvas");
        Canvas canvas = cutsceneCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        cutsceneCanvasObj.AddComponent<CanvasScaler>();

        // Solid black backdrop behind the video
        GameObject bgObj = new GameObject("BlackBackground");
        bgObj.transform.SetParent(cutsceneCanvasObj.transform, false);
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = Color.black;
        RectTransform bgRect = bgImage.rectTransform;
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // RawImage displaying the RenderTexture
        GameObject videoObj = new GameObject("CutsceneVideoDisplay");
        videoObj.transform.SetParent(cutsceneCanvasObj.transform, false);
        RawImage rawImage = videoObj.AddComponent<RawImage>();
        rawImage.texture = rt;
        rawImage.color = Color.white;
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

            if (allowSkipCutscene && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space)))
            {
                vp.Stop();
                videoDone = true;
            }

            yield return null;
        }

        // Keep blackoutOverlay on for the brief transition into Malzahar's arena
        if (blackoutOverlay != null) blackoutOverlay.SetActive(true);

        Destroy(vp);
        Destroy(cutsceneCanvasObj);
        rt.Release();
        Destroy(rt);
    }

    private IEnumerator PlayFinaleAudioCutscene(AudioClip audioClip)
    {
        PlayerHUDController hud = FindAnyObjectByType<PlayerHUDController>();
        if (hud != null) hud.gameObject.SetActive(false);

        if (blackoutOverlay != null) blackoutOverlay.SetActive(true);

        if (dialogueAudioSource != null)
        {
            dialogueAudioSource.clip = audioClip;
            dialogueAudioSource.Play();

            float elapsed = 0f;
            while (elapsed < audioClip.length && dialogueAudioSource.isPlaying)
            {
                if (allowSkipCutscene && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space)))
                {
                    dialogueAudioSource.Stop();
                    break;
                }

                elapsed += Time.deltaTime;
                yield return null;
            }
        }
    }

    private void LoadMalzaharArena()
    {
        if (string.IsNullOrWhiteSpace(malzaharArenaSceneName))
        {
            Debug.LogWarning("TwilightZoneManager: Malzahar Arena Scene Name is empty!");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(malzaharArenaSceneName))
        {
            Debug.LogError($"TwilightZoneManager: Scene '{malzaharArenaSceneName}' cannot be loaded. Add it to File -> Build Profiles -> Scene List!");
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(malzaharArenaSceneName);
    }

    private RealmPortalSetup FindRealmSetup(int realmNumber)
    {
        if (realmPortals == null) return null;
        foreach (RealmPortalSetup realm in realmPortals)
        {
            if (realm.realmNumber == realmNumber) return realm;
        }
        return null;
    }

    private void RevealRealm(RealmPortalSetup realm, bool playSound)
    {
        if (playSound && portalRevealSFX != null && dialogueAudioSource != null)
        {
            dialogueAudioSource.PlayOneShot(portalRevealSFX);
        }

        SetRealmObjectsActive(realm, true);
        Debug.Log($"{realm.realmName} is now active.");
    }

    private void SetRealmObjectsActive(RealmPortalSetup realm, bool isActive)
    {
        if (realm == null || realm.objectsToEnable == null) return;

        for (int i = 0; i < realm.objectsToEnable.Length; i++)
        {
            if (realm.objectsToEnable[i] != null)
            {
                realm.objectsToEnable[i].SetActive(isActive);
            }
        }
    }

    private void SetupPlayerForHub()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null) return;

        if (spawnPoint != null)
        {
            CharacterController cc = playerObj.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            playerObj.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);

            if (cc != null) cc.enabled = true;
        }

        if (!disarmPlayerInHub) return;

        PlayerMovement movement = playerObj.GetComponent<PlayerMovement>();
        if (movement != null)
        {
            movement.ApplyWeaponChange(0);

            if (movement.SwordHandMesh != null) movement.SwordHandMesh.SetActive(false);
            if (movement.SwordHolsteredMesh != null) movement.SwordHolsteredMesh.SetActive(false);
            if (movement.HammerHandMesh != null) movement.HammerHandMesh.SetActive(false);
            if (movement.HammerHolsteredMesh != null) movement.HammerHolsteredMesh.SetActive(false);
            if (movement.BowHandMesh != null) movement.BowHandMesh.SetActive(false);
            if (movement.BowHolsteredMesh != null) movement.BowHolsteredMesh.SetActive(false);
            if (movement.NockedArrowMesh != null) movement.NockedArrowMesh.SetActive(false);
            if (movement.CrosshairUI != null) movement.CrosshairUI.SetActive(false);
        }

        PlayerAbilities abilities = playerObj.GetComponent<PlayerAbilities>();
        if (abilities != null) abilities.enabled = false;

        if (weaponWheelToDisable != null) weaponWheelToDisable.enabled = false;

        if (hideCombatHUD)
        {
            PlayerHUDController hud = FindAnyObjectByType<PlayerHUDController>();
            if (hud != null) hud.gameObject.SetActive(false);
        }
    }

    private IEnumerator PlayDialogueSequence(DialogueLine[] lines)
    {
        if (lines == null || lines.Length == 0) yield break;

        if (subtitlePanel != null)
            subtitlePanel.SetActive(true);

        foreach (DialogueLine line in lines)
        {
            if (speakerNameText != null) speakerNameText.text = line.speakerName;
            if (subtitleBodyText != null) subtitleBodyText.text = line.subtitleText;

            if (line.voiceClip != null && dialogueAudioSource != null)
            {
                dialogueAudioSource.clip = line.voiceClip;
                dialogueAudioSource.Play();
                yield return new WaitForSeconds(line.voiceClip.length);
            }
            else
            {
                yield return new WaitForSeconds(2.5f);
            }

            if (line.delayAfter > 0f)
                yield return new WaitForSeconds(line.delayAfter);
        }

        if (subtitlePanel != null)
            subtitlePanel.SetActive(false);
    }
}
