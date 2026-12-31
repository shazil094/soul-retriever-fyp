using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDTargetBars : MonoBehaviour
{
    public static HUDTargetBars Instance { get; private set; }

    [Header("Boss Bar UI")]
    public GameObject bossPanel;
    public TMP_Text bossNameText;
    public Slider bossSlider;

    [Header("Ally (Azel) Bar UI")]
    public GameObject allyPanel;
    public TMP_Text allyNameText;
    public Slider allySlider;

    private void Awake()
    {
        Instance = this;
        if (bossPanel != null) bossPanel.SetActive(false);
        if (allyPanel != null) allyPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void ShowBoss(string bossName, float currentHp, float maxHp)
    {
        if (bossPanel == null) return;
        bossPanel.SetActive(true);
        if (bossNameText != null) bossNameText.text = bossName;
        UpdateSlider(bossSlider, currentHp, maxHp);
    }

    public void UpdateBoss(float currentHp, float maxHp)
    {
        UpdateSlider(bossSlider, currentHp, maxHp);
        if (currentHp <= 0f) HideBoss();
    }

    public void HideBoss()
    {
        if (bossPanel != null) bossPanel.SetActive(false);
    }

    public void ShowAlly(string allyName, float currentHp, float maxHp)
    {
        if (allyPanel == null) return;
        allyPanel.SetActive(true);
        if (allyNameText != null) allyNameText.text = allyName;
        UpdateSlider(allySlider, currentHp, maxHp);
    }

    public void UpdateAlly(float currentHp, float maxHp)
    {
        UpdateSlider(allySlider, currentHp, maxHp);
        if (currentHp <= 0f) HideAlly();
    }

    public void HideAlly()
    {
        if (allyPanel != null) allyPanel.SetActive(false);
    }

    private void UpdateSlider(Slider slider, float current, float max)
    {
        if (slider == null || max <= 0f) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = Mathf.Clamp01(current / max);
    }
}
