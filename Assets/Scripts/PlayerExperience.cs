using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerExperience : MonoBehaviour
{
    public static PlayerExperience Active { get; private set; }
    [SerializeField, Min(1)] private int firstLevelExperience = 6;
    [SerializeField, Min(1)] private int experienceIncreasePerLevel = 3;
    [SerializeField, Min(0.3f)] private float pickupRadius = 2f;
    // Keep serialized scene radii; apply the Phase 2 adjustment once, not on every enable.
    [SerializeField, Range(.3f, 1f)] private float basePickupRadiusScale = .7f;
    private float pickupRadiusBonus;
    // Fixed-point hundredths: +10% on a 1 XP gem adds exactly 110 units.
    private long experienceHundredths;
    private int bonusPercent;
    public int Level { get; private set; } = 1;
    public int CurrentExperience => (int)(experienceHundredths / 100L);
    public double CurrentExperienceExact => experienceHundredths / 100.0;
    public int ExperienceBonusPercent => Mathf.RoundToInt((100+bonusPercent)*RiftGamble.ExperienceScale*RiftPathChoice.ExperienceScale)-100;
    private readonly Queue<UpgradeReward> rewards=new Queue<UpgradeReward>();
    public int PendingUpgrades => rewards.Count;
    public UpgradeReward CurrentReward => rewards.Count>0?rewards.Peek():new UpgradeReward("레벨업",1);
    public void GrantReward(string source,int strength=1)
    {
        if(GameManager.Instance!=null && GameManager.Instance.IsGameOver)return;
        rewards.Enqueue(new UpgradeReward(source,strength));Changed?.Invoke();
    }
    public bool IsCollectingWaveExperience { get; private set; }
    public void SetWaveCollection(bool active) { IsCollectingWaveExperience = active; Changed?.Invoke(); }
    public float PickupRadius => Mathf.Max(CombatFeedbackPolicy.MinimumPickupRadius, pickupRadius * Mathf.Clamp(basePickupRadiusScale, .3f, 1f))
        + pickupRadiusBonus;
    public int RequiredExperience => (int)Math.Min(int.MaxValue,
        (long)Mathf.Max(1, firstLevelExperience) + (long)(Level - 1) * Mathf.Max(1, experienceIncreasePerLevel));
    public event Action Changed;
    public event Action<float> ExperienceCollected;
    private void OnEnable()
    {
        if (Active != null && Active != this) { Debug.LogError("PlayerExperience: Player에는 하나만 연결하세요.", this); enabled = false; return; }
        Active = this;
    }
    private void OnDisable() { if (Active == this) Active = null; }
    public void AddExperience(int amount)
    {
        if (amount <= 0 || (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        long awarded = (long)amount * (100L + ExperienceBonusPercent);
        // Notify before Changed can open the level-up modal and block gameplay.
        ExperienceCollected?.Invoke(awarded / 100f);
        GrantHundredths(awarded);
    }
    private void GrantHundredths(long amount)
    {
        experienceHundredths += Math.Max(0L, amount);
        while (experienceHundredths >= (long)RequiredExperience * 100L)
        {
            experienceHundredths -= (long)RequiredExperience * 100L;
            Level++; if (Level >= 50) AchievementSystem.Unlock("level_50"); rewards.Enqueue(new UpgradeReward("레벨업",1));
            CombatFeedbackFX.ShowLightPillar(transform.position, new Color(1f, 0.90f, 0.35f, 0.92f), true);
        }
        Changed?.Invoke();
    }
    public bool ConsumeUpgrade() { if (rewards.Count == 0) return false; rewards.Dequeue(); return true; }
    public void IncreasePickupRadius(float amount) { pickupRadiusBonus += Mathf.Max(0f, amount); }
    public void IncreaseExperienceBonus(int percent) { bonusPercent += Mathf.Max(0, percent); Changed?.Invoke(); }
#if UNITY_EDITOR
    [ContextMenu("Test/Collect Base 1 XP (Play Mode)")]
    private void TestOneGem() { if (Application.isPlaying) AddExperience(1); }

    [ContextMenu("Test/Level Up Once (Play Mode)")]
    private void TestLevelUpOnce()
    {
        if (Application.isPlaying && (GameManager.Instance == null || !GameManager.Instance.IsGameplayBlocked))
            GrantHundredths((long)RequiredExperience * 100L - experienceHundredths);
    }
    [ContextMenu("Test/Level Up Three Times (Play Mode)")]
    private void TestLevelUpThreeTimes()
    {
        if (!Application.isPlaying || (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        long amount = 0;
        for (int i = 0; i < 3; i++) amount += Math.Min(int.MaxValue,
            (long)Mathf.Max(1, firstLevelExperience) + (long)(Level + i - 1) * Mathf.Max(1, experienceIncreasePerLevel)) * 100L;
        GrantHundredths(amount - experienceHundredths);
    }
#endif
}

