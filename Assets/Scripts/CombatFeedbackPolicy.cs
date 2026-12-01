using UnityEngine;

// Shared by runtime decisions and the editor regression checks.
public static class CombatFeedbackPolicy
{
    public const float MinimumPickupRadius = 1.8f;
    public static float BossCruiseSpeed(int region) => region == 0 ? 2.8f : 3.2f;
    public static float DashReach(char role, int region)
        => role == 'B' || role == 'M' ? 8f : role == 'D' ? (region == 1 ? 6f : 5f) : (region == 1 ? 4f : 3.3f);

    public static float StartRange(char role, int region, EncounterPatterns.Kind kind)
    {
        bool boss = role == 'B' || role == 'M';
        if (kind == EncounterPatterns.Kind.Slash) return boss ? 2.6f : 1.35f;
        if (kind == EncounterPatterns.Kind.ReturnDash) return 6.4f;
        if (kind == EncounterPatterns.Kind.FlankDash) return 5.5f;
        if (kind == EncounterPatterns.Kind.Dash) return DashReach(role, region) - .4f;
        if (kind == EncounterPatterns.Kind.Leap) return boss ? 6.5f : 5f;
        if (kind == EncounterPatterns.Kind.ShockwaveRing) return 6.8f;
        if (kind == EncounterPatterns.Kind.CrossBeam || kind == EncounterPatterns.Kind.RotatingCrossBeam) return 9.0f;
        if (kind == EncounterPatterns.Kind.RandomScatter) return 8.5f;
        if (kind == EncounterPatterns.Kind.EmberTempest) return 9.5f;
        if (kind == EncounterPatterns.Kind.MeteorRain) return 9.2f;
        if (kind == EncounterPatterns.Kind.DoubleRing) return 7.2f;
        if (kind == EncounterPatterns.Kind.FlameZone || kind == EncounterPatterns.Kind.StaggerSlam) return boss ? 7.5f : 5.5f;
        if (role == 'H') return 2.5f;
        return boss ? 7.2f : 6f;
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
