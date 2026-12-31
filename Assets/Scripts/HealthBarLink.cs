using System;
using System.Reflection;
using UnityEngine;

public class HealthBarLink : MonoBehaviour
{
    public enum BarType { Boss, Ally }

    [Header("Display Settings")]
    public BarType barType = BarType.Boss;
    public string displayName = "Boss Name";

    [Header("Health Script Reference")]
    [Tooltip("Drag the Boss or Azel's health component here (e.g., vHealthController, BossHealth, EnemyHealth).")]
    public MonoBehaviour healthScript;

    [Header("Optional Activation Control")]
    [Tooltip("Keep checked if the bar should appear automatically when this GameObject becomes active. Uncheck if you want to trigger ShowBar() from BossArenaTrigger.")]
    public bool showOnEnable = true;

    private MemberInfo _currentHpMember;
    private MemberInfo _maxHpMember;
    private bool _isShowing;
    private bool _isDead;

    private static readonly string[] CurrentNames =
        { "currentHealth", "CurrentHealth", "health", "Health", "hp", "HP", "_currentHealth" };

    private static readonly string[] MaxNames =
        { "maxHealth", "MaxHealth", "maxHP", "MaxHP", "_maxHealth" };

    private void Awake()
    {
        CacheHealthMembers();
    }

    private void OnEnable()
    {
        _isDead = false;
        if (showOnEnable) ShowBar();
    }

    private void OnDisable()
    {
        HideBar();
    }

    public void ShowBar()
    {
        if (_isDead || HUDTargetBars.Instance == null) return;

        float cur = ReadFloat(_currentHpMember, 1f);
        float max = ReadFloat(_maxHpMember, 1f);

        if (cur <= 0f)
        {
            _isDead = true;
            return;
        }

        _isShowing = true;

        if (barType == BarType.Boss)
            HUDTargetBars.Instance.ShowBoss(displayName, cur, max);
        else
            HUDTargetBars.Instance.ShowAlly(displayName, cur, max);
    }

    public void HideBar()
    {
        if (!_isShowing || HUDTargetBars.Instance == null) return;
        _isShowing = false;

        if (barType == BarType.Boss)
            HUDTargetBars.Instance.HideBoss();
        else
            HUDTargetBars.Instance.HideAlly();
    }

    private void Update()
    {
        if (_isDead || HUDTargetBars.Instance == null) return;

        // Retry once if HUDFinal initialized a frame later
        if (showOnEnable && !_isShowing)
        {
            ShowBar();
            return;
        }

        if (!_isShowing) return;

        float cur = ReadFloat(_currentHpMember, 0f);
        float max = ReadFloat(_maxHpMember, 1f);

        if (barType == BarType.Boss)
            HUDTargetBars.Instance.UpdateBoss(cur, max);
        else
            HUDTargetBars.Instance.UpdateAlly(cur, max);

        if (cur <= 0f)
        {
            _isDead = true;
            _isShowing = false;
        }
    }

    private void CacheHealthMembers()
    {
        if (healthScript == null) return;
        Type t = healthScript.GetType();
        BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        foreach (string n in CurrentNames)
        {
            _currentHpMember = (MemberInfo)t.GetProperty(n, flags) ?? t.GetField(n, flags);
            if (_currentHpMember != null) break;
        }

        foreach (string n in MaxNames)
        {
            _maxHpMember = (MemberInfo)t.GetProperty(n, flags) ?? t.GetField(n, flags);
            if (_maxHpMember != null) break;
        }

        if (_currentHpMember == null || _maxHpMember == null)
            Debug.LogWarning($"[HealthBarLink] Could not find health fields on {t.Name} ({gameObject.name}).");
    }

    private float ReadFloat(MemberInfo member, float fallback)
    {
        if (member == null || healthScript == null) return fallback;
        object val = member is PropertyInfo p
            ? p.GetValue(healthScript)
            : ((FieldInfo)member).GetValue(healthScript);
        return val != null ? Convert.ToSingle(val) : fallback;
    }
}
