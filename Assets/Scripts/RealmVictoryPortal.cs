using System.Collections;
using UnityEngine;

public class RealmVictoryPortal : MonoBehaviour
{
    [Header("Realm & Boss Reference")]
    [Tooltip("1 for Level 1, 2 for Level 2, etc.")]
    public int realmNumber = 1;
    [Tooltip("Drag your Level Boss here (auto-finds if left empty)")]
    public Boss levelBoss;

    [Header("Return Portal Setup")]
    [Tooltip("Drag the Return Portal GameObject here. It will start hidden and appear when the boss dies.")]
    public GameObject returnPortalObject;
    [Tooltip("Seconds to wait after the boss dies before showing the portal (lets the death animation play)")]
    public float portalAppearDelay = 2.0f;

    [Header("Optional Audio")]
    public AudioSource audioSource;
    public AudioClip portalAppearSFX;

    private bool _hasTriggered;

    private void Awake()
    {
        if (levelBoss == null)
        {
            levelBoss = FindAnyObjectByType<Boss>();
        }

        if (returnPortalObject != null)
        {
            returnPortalObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (levelBoss == null) levelBoss = FindAnyObjectByType<Boss>();

        if (levelBoss != null)
        {
            levelBoss.OnDied += HandleBossDefeated;
        }
    }

    private void OnDisable()
    {
        if (levelBoss != null)
        {
            levelBoss.OnDied -= HandleBossDefeated;
        }
    }

    private void HandleBossDefeated()
    {
        if (_hasTriggered) return;
        _hasTriggered = true;

        // Save realm completion immediately so Realm 2 unlocks in the Twilight Zone
        if (GlobalSaveManager.Instance != null)
        {
            GlobalSaveManager.Instance.CompleteRealm(realmNumber);
        }

        StartCoroutine(RevealPortalRoutine());
    }

    private IEnumerator RevealPortalRoutine()
    {
        if (portalAppearDelay > 0f)
        {
            yield return new WaitForSeconds(portalAppearDelay);
        }

        if (returnPortalObject != null)
        {
            returnPortalObject.SetActive(true);
        }

        if (portalAppearSFX != null)
        {
            if (audioSource != null)
                audioSource.PlayOneShot(portalAppearSFX);
            else if (returnPortalObject != null)
                AudioSource.PlayClipAtPoint(portalAppearSFX, returnPortalObject.transform.position);
        }

        Debug.Log($"Realm {realmNumber} cleared! Return portal to TwilightZone is now active.");
    }
}