using UnityEngine;

// Common character bonuses are composed with independent weapon upgrades.
public sealed class EquippedWeapon
{
    public readonly SurvivorClassKind Kind;
    public int Choice { get; private set; }
    public bool Evolved { get; private set; }
    private string evolutionName;
    public void Evolve(string name) { if (Evolved) return; Evolved = true; evolutionName = name; Timer = 0f; }
    private readonly WeaponUpgradeProfile upgrades = new WeaponUpgradeProfile();
    private readonly WeaponUpgradeProfile common;
    public int Rank => upgrades.Rank;
    public int DamageLevel => upgrades.Damage + common.Damage;
    public int SpeedLevel => upgrades.Speed + common.Speed;
    public int Caliber => upgrades.Caliber + common.Caliber;
    public int Spread => upgrades.Spread + common.Spread;
    public int SizeLevel => upgrades.Size + common.Size;
    public int ThrustLevel => Kind == SurvivorClassKind.Knight ? upgrades.Thrust + common.Thrust + (Choice == 3 ? 1 : 0) : 0;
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
        DamageLevel + (Evolved ? 3 : 0) + (Kind == SurvivorClassKind.Knight || Kind == SurvivorClassKind.Gunner ? Caliber : 0);
    // No upgrade ceiling and no fixed cooldown floor. The scheduler carries attack debt.
    private float IntervalWithPower(float power) => interval * (Build != null ? Build.interval : 1f) *
        (SwordStyle == 1 ? .85f : SwordStyle == 2 ? 1.2f : 1f) / (1f + power) * (Evolved ? .82f : 1f);
    public float Interval => IntervalWithPower(upgrades.SpeedPower + common.SpeedPower);
    public float IntervalAfterSpeed(float fraction,int stacks = 1) => IntervalWithPower(upgrades.SpeedPower + common.SpeedPower +
        stacks*Mathf.Clamp(fraction,0f,.5f)/Mathf.Max(.01f,1f-Mathf.Clamp(fraction,0f,.5f)));
    public float Range => baseRange * (Build != null ? Build.range : 1f);
    public float MeleeReach => Range * Size * (SwordStyle == 2 ? 1.25f : 1f);
    public float Speed => baseSpeed * (Build != null ? Build.speed : 1f) * (1f + common.ProjectileSpeedBonus + upgrades.ProjectileSpeedBonus);
    public int Projectiles => (Build != null ? Build.pellets : 1) + Spread + (Evolved ? 1 : 0);
    public int Piercing => Kind == SurvivorClassKind.Archer ? (Build != null ? Build.piercing : 2) + Caliber + (Evolved ? 2 : 0) : 1;
    public float Blast => Kind == SurvivorClassKind.Mage ? ((Build != null ? Build.blast : 1.2f) + .35f * Caliber) * Size : 0f;
    public bool IsLance => Kind == SurvivorClassKind.Mage && Choice == 2;
    public EquippedWeapon(SurvivorClassKind kind, int damage, float interval, float range, float speed, WeaponUpgradeProfile sharedUpgrades = null)
    { common = sharedUpgrades ?? new WeaponUpgradeProfile(); Kind = kind; baseDamage = damage; this.interval = interval; baseRange = range; baseSpeed = speed; }
    public void Specialize(int choice)
    {
        if (Choice != 0 || choice < 1 || choice > 3) return;
        Choice = choice;
    }
    public void UpgradeRank() { upgrades.Rank++; Timer = Mathf.Min(Timer, Interval); }
    public void AddDamage(int amount) { upgrades.Damage += Mathf.Max(0, amount); }
    public void ImproveSpeed(float fraction) { upgrades.SpeedPower += Mathf.Clamp(fraction, 0f, .5f) / Mathf.Max(.01f, 1f - Mathf.Clamp(fraction, 0f, .5f)); upgrades.Speed++; Timer = Mathf.Min(Timer, Interval); }
    public void AddCaliber() { upgrades.Caliber++; }
    public void AddSpread() { upgrades.Spread++; }
    public void AddProjectileSpeed(float bonus) { upgrades.ProjectileSpeedBonus += Mathf.Max(0f,bonus); }
    public void AddSize() { upgrades.Size++; }
    public void AddThrust() { upgrades.Thrust++; }
    public float CriticalChance => BaseCriticalChance + .15f * upgrades.CriticalChance + .10f * common.CriticalChance;
    public float CriticalMultiplier => 1.5f + .15f * (upgrades.CriticalDamage + common.CriticalDamage);
    public float BaseCriticalChance => Kind == SurvivorClassKind.Gunner ? (Choice == 2 ? .20f : .05f) :
        Kind == SurvivorClassKind.Archer ? (Choice == 2 ? .20f : .10f) :
        Kind == SurvivorClassKind.Knight ? (Choice == 3 ? .15f : .05f) : .05f;
    public void AddCriticalChance() { upgrades.CriticalChance++; }
    public void AddCriticalDamage() { upgrades.CriticalDamage++; }
    // Each full 100% grants one guaranteed critical tier; excess rolls the next tier.
    // Upgrades remain useful above 100% without introducing a level cap.
    public static int ResolveDamage(int damage, float chance, float multiplier, float roll)
    {
        chance = Mathf.Max(0f, chance);
        int tiers = Mathf.FloorToInt(chance) + (roll < chance - Mathf.Floor(chance) ? 1 : 0);
        return Mathf.Max(1, Mathf.RoundToInt(damage * (1f + tiers * (Mathf.Max(1f,multiplier) - 1f))));
    }
    public DamageRoll RollHit() => DamageRoll.Resolve(Damage,CriticalChance,CriticalMultiplier,Random.value);
    public int RollDamage() => RollHit().Amount;
    public string DetailedStats => GetDetailedStats(Interval,Speed);
    public string GetDetailedStats(float effectiveInterval,float effectiveSpeed) => Name + " Lv." + Rank + " · 피해 " + Damage + " · " + effectiveInterval.ToString("0.00") + "초" + "\n치명타 " + (CriticalChance*100f).ToString("0") + "% · 배율 " + CriticalMultiplier.ToString("0.00") +
        "배 · 사거리 " + Range.ToString("0.0") + "\n" +
        (Kind == SurvivorClassKind.Knight ? "연속 베기 " + (1+Spread) + "회 · 도달 " + MeleeReach.ToString("0.0") :
        "발사 " + Projectiles + "발 · 탄속 " + effectiveSpeed.ToString("0.0") + (Kind == SurvivorClassKind.Archer ? " · 관통 " + Piercing :
        Kind == SurvivorClassKind.Mage ? " · 폭발 " + Blast.ToString("0.0") : ""));
    public string Summary => Name + " Lv." + Rank + " · 피해 " + Damage + " · " + Interval.ToString("0.00") + "초";
}
