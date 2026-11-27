using UnityEngine;

// One independent weapon slot; no shared mutable upgrade or cooldown state.
public sealed class EquippedWeapon
{
    public readonly SurvivorClassKind Kind;
    public int Choice { get; private set; }
    public bool Evolved { get; private set; }
    private string evolutionName;
    public void Evolve(string name) { if (Evolved) return; Evolved = true; evolutionName = name; Timer = 0f; }
    public int Rank { get; private set; } = 1;
    public int DamageLevel { get; private set; }
    public int SpeedLevel { get; private set; }
    public int Caliber { get; private set; }
    public int Spread { get; private set; }
    public int SizeLevel { get; private set; }
    public int ThrustLevel { get; private set; }
    public float Timer, ComboTimer;
    public int ComboLeft, Sequence;
    public Vector2 ComboDirection;
    public KnightSustain.HitWindow SustainWindow;
    private readonly int baseDamage;
    private readonly float baseRange, baseSpeed;
    private float interval;
    public WeaponBuild Build => WeaponBuild.Get(Kind, Choice);
    public string Name => Evolved ? evolutionName : Build != null ? Build.name : SurvivorClassDefinition.WeaponName(Kind);
    public int SwordStyle => Kind == SurvivorClassKind.Knight && Choice <= 2 ? Choice : 0;
    public float Size => 1f + .15f * SizeLevel + (Evolved ? .3f : 0f);
    public int Damage => (Kind == SurvivorClassKind.Knight ? baseDamage + (SwordStyle == 2 ? 1 : 0) :
        Mathf.Max(1, Mathf.CeilToInt(baseDamage * (Build != null ? Build.damage : 1f)))) +
        DamageLevel + Rank - 1 + (Evolved ? 3 : 0) + (Kind == SurvivorClassKind.Knight || Kind == SurvivorClassKind.Gunner ? Caliber : 0);
    public float Interval => Mathf.Max(.1f, interval * (Build != null ? Build.interval : 1f) *
        (SwordStyle == 1 ? .85f : SwordStyle == 2 ? 1.2f : 1f) * Mathf.Pow(.96f, Rank - 1) * (Evolved ? .82f : 1f));
    public float Range => baseRange * (Build != null ? Build.range : 1f);
    public float MeleeReach => Range * Size * (SwordStyle == 2 ? 1.25f : 1f);
    public float Speed => baseSpeed * (Build != null ? Build.speed : 1f);
    public int Projectiles => (Build != null ? Build.pellets : 1) + Spread + (Evolved ? 1 : 0);
    public int Piercing => Kind == SurvivorClassKind.Archer ? (Build != null ? Build.piercing : 2) + Caliber + (Evolved ? 2 : 0) : 1;
    public float Blast => Kind == SurvivorClassKind.Mage ? ((Build != null ? Build.blast : 1.2f) + .35f * Caliber) * Size : 0f;
    public bool IsLance => Kind == SurvivorClassKind.Mage && Choice == 2;
    public EquippedWeapon(SurvivorClassKind kind, int damage, float interval, float range, float speed)
    { Kind = kind; baseDamage = damage; this.interval = interval; baseRange = range; baseSpeed = speed; }
    public void Specialize(int choice)
    {
        if (Choice != 0 || choice < 1 || choice > 3) return;
        Choice = choice;
        if (Kind == SurvivorClassKind.Knight && choice == 3) ThrustLevel = 1;
    }
    public void UpgradeRank() { Rank = Mathf.Min(5, Rank + 1); Timer = Mathf.Min(Timer, Interval); }
    public void AddDamage(int amount) { DamageLevel += Mathf.Max(0, amount); }
    public void ImproveSpeed(float fraction) { interval *= 1f - Mathf.Clamp(fraction, 0f, .5f); SpeedLevel++; Timer = Mathf.Min(Timer, Interval); }
    public void AddCaliber() { Caliber++; }
    public void AddSpread() { Spread++; }
    public void AddSize() { SizeLevel++; }
    public void AddThrust() { if (Kind == SurvivorClassKind.Knight) ThrustLevel = Mathf.Min(3, ThrustLevel + 1); }
    public string Summary => Name + " Lv." + Rank + (Rank >= 5 ? " MAX" : "") + " · 피해 " + Damage + " · " + Interval.ToString("0.00") + "초";
}
