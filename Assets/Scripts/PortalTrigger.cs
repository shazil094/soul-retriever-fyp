using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class PortalTrigger : MonoBehaviour
{
    [Header("Destination")]
    [Tooltip("Exact scene name as listed in File -> Build Profiles")]
    public string targetSceneName = "Level1";
    [Tooltip("Short delay before loading so an optional portal SFX/VFX can play")]
    public float loadDelay = 0.4f;

    [Header("Optional Audio")]
    public AudioSource portalAudioSource;
    public AudioClip enterPortalSFX;

    private bool _isLoading;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_isLoading) return;
        if (!other.CompareTag("Player")) return;

        _isLoading = true;
        StartCoroutine(LoadDestinationScene());
    }

    private IEnumerator LoadDestinationScene()
    {
        if (enterPortalSFX != null)
        {
            if (portalAudioSource != null)
                portalAudioSource.PlayOneShot(enterPortalSFX);
            else
                AudioSource.PlayClipAtPoint(enterPortalSFX, transform.position);
        }

        if (loadDelay > 0f)
            yield return new WaitForSeconds(loadDelay);

        if (!string.IsNullOrEmpty(targetSceneName))
        {
            SceneManager.LoadScene(targetSceneName);
        }
        else
        {
            Debug.LogWarning("PortalTrigger: targetSceneName is empty!");
            _isLoading = false;
        }
    }
}