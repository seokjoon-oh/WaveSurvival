using UnityEngine;

// Shared by runtime decisions and the editor regression checks.
public static class CombatFeedbackPolicy
{
    public const float MinimumPickupRadius = 1.8f;
    public static float BossCruiseSpeed(int region)
        => region >= 3 ? 4.35f : region == 2 ? 4.15f : region == 1 ? 3.85f : 3.45f;
    public static float DashReach(char role, int region)
        => (role == 'B' || role == 'M')
            ? (region >= 3 ? 9.2f : region == 2 ? 8.8f : region == 1 ? 8.4f : 7.8f)
            : role == 'D'
                ? (region >= 3 ? 6.8f : region == 2 ? 6.4f : region == 1 ? 5.9f : 5.0f)
                : (region >= 3 ? 4.6f : region == 2 ? 4.3f : region == 1 ? 4.0f : 3.3f);

    public static float StartRange(char role, int region, EncounterPatterns.Kind kind)
    {
        bool boss = role == 'B' || role == 'M';
        if (kind == EncounterPatterns.Kind.Slash) return boss ? 3.2f : 1.35f;
        if (kind == EncounterPatterns.Kind.ReturnDash) return boss ? 8.5f : 6.4f;
        if (kind == EncounterPatterns.Kind.FlankDash) return boss ? 7.8f : 5.5f;
        if (kind == EncounterPatterns.Kind.Dash) return boss ? Mathf.Max(DashReach(role, region) + 1.2f, 8.8f) : DashReach(role, region) - .4f;
        if (kind == EncounterPatterns.Kind.Leap || kind == EncounterPatterns.Kind.FrostLeap) return boss ? 10.0f : 5.2f;
        if (kind == EncounterPatterns.Kind.ShockwaveRing) return boss ? 8.8f : 6.8f;
        if (kind == EncounterPatterns.Kind.CrossBeam || kind == EncounterPatterns.Kind.RotatingCrossBeam) return 11.5f;
        if (kind == EncounterPatterns.Kind.RandomScatter) return 10.5f;
        if (kind == EncounterPatterns.Kind.EmberTempest) return 11.5f;
        if (kind == EncounterPatterns.Kind.MeteorRain) return 11.5f;
        if (kind == EncounterPatterns.Kind.DoubleRing) return boss ? 9.5f : 7.2f;
        if (kind == EncounterPatterns.Kind.FlameZone || kind == EncounterPatterns.Kind.StaggerSlam) return boss ? 10.0f : 5.5f;
        if (role == 'H') return 2.5f;
        return boss ? 10.5f : 6f;
    }

    // Preserved for Phase 13 validation compatibility.
    public static string SeparateFinalBoss(string pattern)
    {
        if (string.IsNullOrEmpty(pattern) || pattern.IndexOf('B') < 0) return pattern;
        return pattern.Replace("B", "") + new string('B', pattern.Length - pattern.Replace("B", "").Length);
    }

    // Separates both Wave 4 midboss ('M') and Wave 8 region boss ('B') into solo phases after normal enemies.
    public static string SeparateCampaignBosses(string pattern)
    {
        if (string.IsNullOrEmpty(pattern)) return pattern;
        string result = pattern;
        if (result.IndexOf('M') >= 0)
            result = result.Replace("M", "") + new string('M', result.Length - result.Replace("M", "").Length);
        if (result.IndexOf('B') >= 0)
            result = result.Replace("B", "") + new string('B', result.Length - result.Replace("B", "").Length);
        return result;
    }

    public static float HeldSpriteAngle(SurvivorClassKind kind, int choice)
    {
        // The bow belly faces upper-left in the atlas; the string faces lower-right.
        if (kind == SurvivorClassKind.Archer && choice != 3) return 145f;
        if (kind == SurvivorClassKind.Gunner) return choice == 0 ? 30f : choice == 3 ? 32f : 42f;
        return 45f;
    }
}

public sealed class UpgradeRerollBudget
{
    public const int PerRun = 2;
    public int Remaining { get; private set; } = PerRun;
    private int lastFrame = -1;
    public void Reset() { Remaining = PerRun; lastFrame = -1; }
    public void AddBonus(int extra) { if (extra > 0) Remaining += extra; }
    public bool TrySpend(int frame)
    {
        if (Remaining <= 0 || lastFrame == frame) return false;
        lastFrame = frame; Remaining--; return true;
    }
}
