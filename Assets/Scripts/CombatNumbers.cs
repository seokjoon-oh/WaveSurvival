using UnityEngine;

// Serialized scenes/prefabs keep their legacy units. Convert once at runtime boundaries.
public static class CombatNumbers
{
    public const int Scale = 100;
    public static int FromLegacy(int value) => (int)System.Math.Min(int.MaxValue, (long)Mathf.Max(0,value)*Scale);
    public static long FromLegacyLong(long value) => value <= 0L ? 0L : (value > long.MaxValue / Scale ? long.MaxValue : value * Scale);
    public static int LegacyCeil(int damage,float multiplier)
        => FromLegacy(Mathf.CeilToInt(damage/(float)Scale*multiplier));
    public static string Format(int value) => value.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
    public static string Format(long value) => value.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
}

public enum DamageVisualKind { Normal, Heavy, Skill, Poison }
