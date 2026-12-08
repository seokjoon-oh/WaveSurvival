using UnityEngine;

// Common character bonuses are composed with independent weapon upgrades.
public sealed class EquippedWeapon
{
    public readonly SurvivorClassKind Kind;
    public int Choice { get; private set; }
    public bool Evolved { get; private set; }
    public bool Transcendent { get; private set; }
    public bool BasicMastery { get; private set; }
    public bool IsGenesis => Transcendent && evolutionName == "창세의 원초병기";
    private string evolutionName;
    public string EvolutionName => evolutionName;
    public Sprite DisplaySprite => Kind == SurvivorClassKind.Monk ? ExpeditionArt.HeroFrame(SurvivorClassKind.Monk, 1, false, 0) : Evolved ? (EvolutionCodex.SpriteForEvolution(evolutionName) ?? (Definition != null ? Definition.Sprite : null)) : (Definition != null ? Definition.Sprite : null);
    public void Evolve(string name) { if (Evolved) return; Evolved = true; evolutionName = name; Timer = 0f; }
    public void Transcend(string name) { Evolved = true; Transcendent = true; BasicMastery = false; evolutionName = name; Timer = 0f; }
    public void AwakenBasicMastery() { BasicMastery = true; Timer = 0f; }
    private readonly WeaponUpgradeProfile upgrades = new WeaponUpgradeProfile();
    private readonly WeaponUpgradeProfile common;
    public int Rank => upgrades.Rank;
    public int DamageLevel => upgrades.Damage + common.Damage;
    public int SpeedLevel => upgrades.Speed + common.Speed;
    public int Caliber => upgrades.Caliber + common.Caliber;
    public int Spread => upgrades.Spread + common.Spread;
    public int SizeLevel => upgrades.Size + common.Size;
    public int ThrustLevel => Kind == SurvivorClassKind.Knight && Choice == 3 ? upgrades.Thrust + common.Thrust + 1 : 0;
    public float Timer, ComboTimer;
    public int ComboLeft, Sequence;
    public Vector2 ComboDirection;
    public KnightSustain.HitWindow SustainWindow;
    private readonly int baseDamage;
    private readonly float baseRange, baseSpeed;
    private float interval;
    public WeaponDefinition Definition => WeaponDatabase.Get(Kind, Choice);
    public WeaponAttackType AttackType => Definition != null ? Definition.AttackType : WeaponAttackType.Melee;
    public WeaponBuild Build => WeaponBuild.Get(Kind, Choice);
    public string Name => Evolved ? evolutionName : Build != null ? Build.name : SurvivorClassDefinition.WeaponName(Kind);
    public int SwordStyle => Kind == SurvivorClassKind.Knight && Choice <= 2 ? Choice : 0;
    private float BonusSize => IsGenesis ? .65f : Transcendent ? .50f : BasicMastery ? .45f : Evolved ? .35f : 0f;
    public float Size => (1f + .15f * upgrades.Size + .10f * common.Size + BonusSize) * RiftGamble.SizeScale;
    public float SizeAfterLocal(int stacks) => (1f + .15f * (upgrades.Size + stacks) + .10f * common.Size + BonusSize) * RiftGamble.SizeScale;
    public float SizeAfterCommon(int stacks) => (1f + .15f * upgrades.Size + .10f * (common.Size + stacks) + BonusSize) * RiftGamble.SizeScale;

    private int EvolvedDamageBonus => IsGenesis ? 110 : Transcendent ? 22 : BasicMastery ? 75 : !Evolved ? 0
        : evolutionName == "공허 저격포" ? 15
        : (evolutionName == "천공 관통포" || evolutionName == "성좌 레일건") ? 14
        : evolutionName == "운석 포격" ? 13
        : (evolutionName == "화염 대검" || evolutionName == "기사의 성검" || evolutionName == "용암 전투도끼") ? 12
        : (Kind != SurvivorClassKind.Knight || evolutionName == "마검 아케인") ? 9
        : 6;

    private float EvolvedIntervalScale => IsGenesis ? .34f : Transcendent ? (evolutionName == "파멸의 성검" ? .48f : .50f) : BasicMastery ? .38f : !Evolved ? 1f
        : evolutionName == "공허 저격포" ? 1.22f
        : evolutionName == "천공 관통포" ? 0.88f
        : evolutionName == "성좌 레일건" ? 1.16f
        : evolutionName == "운석 포격" ? 1.15f
        : evolutionName == "용암 전투도끼" ? 1.12f
        : evolutionName == "화염 대검" ? 1.10f
        : evolutionName == "기사의 성검" ? 1.08f
        : evolutionName == "독침 세검" ? .62f
        : evolutionName == "광전사의 도끼" ? .64f
        : evolutionName == "비전 폭풍봉" ? .65f
        : evolutionName == "비전 발도검" ? .66f
        : evolutionName == "쌍권총 난사" ? .68f
        : evolutionName == "뇌전 쌍발총" ? .72f
        : evolutionName == "마검 아케인" ? .78f
        : .74f;

    private int LegacyDamage => (Kind == SurvivorClassKind.Knight ? ((Choice == 4 || Choice == 5) && Build != null ? Mathf.CeilToInt(baseDamage * Build.damage) : baseDamage) + (SwordStyle == 2 ? 4 : 0) :
        Mathf.Max(1, Mathf.CeilToInt(baseDamage * (Build != null ? Build.damage : 1f)))) +
        DamageLevel + EvolvedDamageBonus + (Kind == SurvivorClassKind.Knight || (Kind == SurvivorClassKind.Gunner && Choice != 4) ? Caliber : 0);
    public int UnmodifiedDamage => CombatNumbers.FromLegacy(LegacyDamage);
    public int Damage => DamageAfterUpgrade(0);
            private float ClassAffinityScale
    {
        get
        {
            var inst = PlayerAutoAttack.ActiveInstance;
            if (inst == null) return 1f;
            var cur = inst.CurrentClass;
            if (IsGenesis) return 1.15f;
            if (!Evolved || Transcendent) return Kind == cur ? 1.15f : 1f;
            if (IsPureClassEvolution(evolutionName, out var pureKind))
                return pureKind == cur ? 1.15f : 1f;
            if (CrossEvolutionIncludes(evolutionName, cur))
                return 1.08f;
            return 1f;
        }
    }

    private static bool IsPureClassEvolution(string name, out SurvivorClassKind pureKind)
    {
        switch (name)
        {
            case "쌍권총 난사": pureKind = SurvivorClassKind.Gunner; return true;
            case "맹독 폭우궁": pureKind = SurvivorClassKind.Archer; return true;
            case "성좌 레일건":
            case "비전 폭풍봉": pureKind = SurvivorClassKind.Mage; return true;
            case "영혼 수확자":
            case "광전사의 도끼":
            case "기사의 성검": pureKind = SurvivorClassKind.Knight; return true;
            default: pureKind = SurvivorClassKind.Gunner; return false;
        }
    }

    private static bool CrossEvolutionIncludes(string name, SurvivorClassKind cls)
    {
        switch (name)
        {
            case "운석 포격": return cls == SurvivorClassKind.Gunner || cls == SurvivorClassKind.Mage;
            case "역병 뇌전": return cls == SurvivorClassKind.Archer || cls == SurvivorClassKind.Mage;
            case "폭풍 연발": return cls == SurvivorClassKind.Archer || cls == SurvivorClassKind.Gunner;
            case "천공 관통포": return cls == SurvivorClassKind.Gunner || cls == SurvivorClassKind.Archer;
            case "화염 대검": return cls == SurvivorClassKind.Knight || cls == SurvivorClassKind.Mage;
            case "폭풍 산탄포": return cls == SurvivorClassKind.Gunner || cls == SurvivorClassKind.Archer;
            case "빙결 화염포": return cls == SurvivorClassKind.Gunner || cls == SurvivorClassKind.Archer;
            case "성광의 활": return cls == SurvivorClassKind.Archer || cls == SurvivorClassKind.Mage;
            case "뇌전 산탄포": return cls == SurvivorClassKind.Gunner || cls == SurvivorClassKind.Mage;
            case "빙결 사신낫": return cls == SurvivorClassKind.Knight || cls == SurvivorClassKind.Archer;
            case "공허 저격포": return cls == SurvivorClassKind.Gunner || cls == SurvivorClassKind.Mage;
            case "용암 전투도끼": return cls == SurvivorClassKind.Gunner || cls == SurvivorClassKind.Knight;
            case "독침 세검": return cls == SurvivorClassKind.Archer || cls == SurvivorClassKind.Knight;
            case "비전 발도검": return cls == SurvivorClassKind.Knight || cls == SurvivorClassKind.Mage;
            case "뇌전 쌍발총": return cls == SurvivorClassKind.Gunner || cls == SurvivorClassKind.Mage;
            case "서리 유탄포": return cls == SurvivorClassKind.Gunner || cls == SurvivorClassKind.Archer;
            case "마검 아케인": return cls == SurvivorClassKind.Mage || cls == SurvivorClassKind.Knight;
            default: return false;
        }
    }
    public int DamageAfterUpgrade(int added) => Mathf.Max(CombatNumbers.Scale, Mathf.RoundToInt(CombatNumbers.FromLegacy(LegacyDamage + added) * ClassAffinityScale * RiftGamble.DamageScale * EndlessHazardDirector.ResonanceDamageScale));

    // No upgrade ceiling and no fixed cooldown floor. The scheduler carries attack debt.
    private float IntervalWithPower(float power) => interval * (Build != null ? Build.interval : 1f) *
        (SwordStyle == 1 ? .85f : SwordStyle == 2 ? 1.75f : 1f) / (1f + power) * EvolvedIntervalScale / RiftGamble.AttackRateScale;
    public float Interval => IntervalWithPower(upgrades.SpeedPower + common.SpeedPower);
    public float IntervalAfterSpeed(float fraction, int stacks = 1) => IntervalWithPower(upgrades.SpeedPower + common.SpeedPower +
        stacks * Mathf.Clamp(fraction, 0f, .5f) / Mathf.Max(.01f, 1f - Mathf.Clamp(fraction, 0f, .5f)));
    private float RangedTierRangeMult => IsGenesis ? 1.32f : Kind == SurvivorClassKind.Knight ? 1f : Transcendent ? 1.22f : BasicMastery ? 1.18f : Evolved ? 1.12f : 1f;
    public float Range => (IsGenesis ? Mathf.Max(baseRange, 8.2f) : baseRange) * (Build != null ? Build.range : 1f) * RangedTierRangeMult;
    private float EvolvedMeleeReachMult => IsGenesis ? 1.60f : Transcendent && evolutionName == "파멸의 성검" ? 1.45f : BasicMastery ? 1.35f : Evolved && evolutionName == "비전 발도검" ? 1.35f : Evolved && evolutionName == "기사의 성검" ? 1.30f : 1f;
    public float MeleeReach => Range * Size * (SwordStyle == 2 ? 1.25f : 1f) * EvolvedMeleeReachMult;
    public float MeleeReachAfterLocalSize(int stacks) => Range * SizeAfterLocal(stacks) * (SwordStyle == 2 ? 1.25f : 1f) * EvolvedMeleeReachMult;
    public float Speed => baseSpeed * (Build != null ? Build.speed : 1f) * (1f + common.ProjectileSpeedBonus + upgrades.ProjectileSpeedBonus);
    public float SpeedAfterBonus(float addedBonus) => baseSpeed * (Build != null ? Build.speed : 1f) * (1f + common.ProjectileSpeedBonus + upgrades.ProjectileSpeedBonus + addedBonus);
    public int Projectiles => (Build != null ? Build.pellets : 1) + Spread + (IsGenesis ? 6 : Transcendent ? (evolutionName == "공허의 대현자" ? 3 : evolutionName == "별빛 신기전" ? 5 : 4) : BasicMastery ? 2 : Evolved ? (evolutionName == "폭풍 산탄포" ? 3 : (evolutionName == "폭풍 연발" || evolutionName == "쌍권총 난사" || evolutionName == "비전 폭풍봉" || evolutionName == "뇌전 산탄포" || evolutionName == "뇌전 쌍발총" || evolutionName == "맹독 폭우궁" || evolutionName == "마검 아케인") ? 2 : 1) : 0);
    public int Piercing => IsGenesis ? (Build != null ? Build.piercing : 2) + Caliber + 8 : Transcendent ? (evolutionName == "별빛 신기전" ? (Build != null ? Build.piercing : 2) + Caliber + 8 : (Build != null ? Build.piercing : 1) + Caliber + 3) : BasicMastery ? (Build != null ? Build.piercing : 1) + Caliber + 3 : Evolved && evolutionName == "공허 저격포" ? (Build != null ? Build.piercing : 1) + Caliber + 4 : Evolved && evolutionName == "천공 관통포" ? (Build != null ? Build.piercing : 1) + Caliber + 7 : Evolved && evolutionName == "성좌 레일건" ? (Build != null ? Build.piercing : 1) + Caliber + 3 : Evolved && (evolutionName == "빙결 화염포" || evolutionName == "성광의 활" || evolutionName == "서리 유탄포" || evolutionName == "마검 아케인") ? Mathf.Max(3, (Build != null ? Build.piercing : 1) + Caliber + 2) : Kind == SurvivorClassKind.Archer ? (Build != null ? Build.piercing : 2) + 1 + Caliber + (Evolved ? 2 : 0) : (Evolved && Kind != SurvivorClassKind.Knight ? 2 : 1);
    public int ChainTargets => 3 + Spread + Caliber + (BasicMastery ? 2 : Evolved ? 1 : 0);
    public float ChainRange => 3f * Size;
    public int PoisonDamage => Mathf.Max(1, Mathf.RoundToInt(Damage * (.25f + .05f * Caliber)));
    public int PoisonDamageAfterCaliber(int added) => Mathf.Max(1, Mathf.RoundToInt(Damage * (.25f + .05f * (Caliber + added))));
    public float PoisonDuration => 3f + .5f * Caliber;
    public float PoisonDurationAfterCaliber(int added) => 3f + .5f * (Caliber + added);
    private float EvolvedBlastBonus => IsGenesis ? 2.10f : Transcendent ? (evolutionName == "공허의 대현자" ? 1.75f : evolutionName == "종말의 화력포" ? 1.35f : evolutionName == "별빛 신기전" ? 1.75f : 0f) : BasicMastery ? 0.85f
        : Evolved && evolutionName == "운석 포격" ? 0.9f
        : Evolved && evolutionName == "성광의 활" ? 0.95f
        : Evolved && evolutionName == "공허 저격포" ? 0.85f
        : Evolved && (evolutionName == "성좌 레일건" || evolutionName == "빙결 화염포") ? 0.75f
        : Evolved && evolutionName == "서리 유탄포" ? 0.85f
        : Evolved && evolutionName == "마검 아케인" ? 0.60f
        : Evolved && evolutionName == "비전 폭풍봉" ? 0.50f : 0f;
    public float Blast => (Kind == SurvivorClassKind.Mage || AttackType == WeaponAttackType.Rocket ? ((Build != null ? Build.blast : 1.2f) + .35f * Caliber) * Size : 0f) + EvolvedBlastBonus;
    public float BlastAfterCaliber(int added) => (Kind == SurvivorClassKind.Mage || AttackType == WeaponAttackType.Rocket ? ((Build != null ? Build.blast : 1.2f) + .35f * (Caliber + added)) * Size : 0f) + EvolvedBlastBonus;
    public bool IsLance => Kind == SurvivorClassKind.Mage && Choice == 2;

    public EquippedWeapon(SurvivorClassKind kind, int damage, float interval, float range, float speed, WeaponUpgradeProfile sharedUpgrades = null)
    { common = sharedUpgrades ?? new WeaponUpgradeProfile(); Kind = kind; baseDamage = damage; this.interval = interval; baseRange = range; baseSpeed = speed; }

    public void Specialize(int choice)
    {
        if (Choice != 0 || choice < 1 || WeaponDatabase.Get(Kind, choice) == null) return;
        Choice = choice;
    }

    // Option A weapon replacement policy: inherit 50% of the replaced weapon's individual upgrades.
    public void InheritHalfFrom(EquippedWeapon previous)
    {
        if (previous == null) return;
        upgrades.Rank = Mathf.Max(1, 1 + (previous.upgrades.Rank - 1) / 2);
        upgrades.Damage = previous.upgrades.Damage / 2;
        upgrades.Speed = previous.upgrades.Speed / 2;
        upgrades.SpeedPower = previous.upgrades.SpeedPower * 0.5f;
        upgrades.Size = WeaponUpgradeRule.Allows(this, WeaponUpgradeRule.StatKind.Size) ? previous.upgrades.Size / 2 : 0;
        upgrades.Spread = WeaponUpgradeRule.Allows(this, WeaponUpgradeRule.StatKind.Spread) ? previous.upgrades.Spread / 2 : 0;
        upgrades.Caliber = WeaponUpgradeRule.Allows(this, WeaponUpgradeRule.StatKind.Caliber) ? previous.upgrades.Caliber / 2 : 0;
        upgrades.ProjectileSpeedBonus = WeaponUpgradeRule.Allows(this, WeaponUpgradeRule.StatKind.ProjectileSpeed) ? previous.upgrades.ProjectileSpeedBonus * 0.5f : 0f;
        upgrades.Thrust = WeaponUpgradeRule.Allows(this, WeaponUpgradeRule.StatKind.Thrust) ? previous.upgrades.Thrust / 2 : 0;
        Timer = Mathf.Min(Timer, Interval);
    }

    public void AbsorbBestUpgradesFrom(EquippedWeapon other)
    {
        if (other == null) return;
        upgrades.Rank = Mathf.Max(upgrades.Rank, other.upgrades.Rank);
        upgrades.Damage = Mathf.Max(upgrades.Damage, other.upgrades.Damage);
        upgrades.Speed = Mathf.Max(upgrades.Speed, other.upgrades.Speed);
        upgrades.SpeedPower = Mathf.Max(upgrades.SpeedPower, other.upgrades.SpeedPower);
        if (WeaponUpgradeRule.Allows(this, WeaponUpgradeRule.StatKind.Size)) upgrades.Size = Mathf.Max(upgrades.Size, other.upgrades.Size);
        if (WeaponUpgradeRule.Allows(this, WeaponUpgradeRule.StatKind.Spread)) upgrades.Spread = Mathf.Max(upgrades.Spread, other.upgrades.Spread);
        if (WeaponUpgradeRule.Allows(this, WeaponUpgradeRule.StatKind.Caliber)) upgrades.Caliber = Mathf.Max(upgrades.Caliber, other.upgrades.Caliber);
        if (WeaponUpgradeRule.Allows(this, WeaponUpgradeRule.StatKind.ProjectileSpeed)) upgrades.ProjectileSpeedBonus = Mathf.Max(upgrades.ProjectileSpeedBonus, other.upgrades.ProjectileSpeedBonus);
        if (WeaponUpgradeRule.Allows(this, WeaponUpgradeRule.StatKind.Thrust)) upgrades.Thrust = Mathf.Max(upgrades.Thrust, other.upgrades.Thrust);
        Timer = Mathf.Min(Timer, Interval);
    }

    public void UpgradeRank() { upgrades.Rank++; Timer = Mathf.Min(Timer, Interval); }
    public void AddDamage(int amount) { upgrades.Damage += Mathf.Max(0, amount); }
    public void ImproveSpeed(float fraction) { upgrades.SpeedPower += Mathf.Clamp(fraction, 0f, .5f) / Mathf.Max(.01f, 1f - Mathf.Clamp(fraction, 0f, .5f)); upgrades.Speed++; Timer = Mathf.Min(Timer, Interval); }
    public void AddCaliber() { upgrades.Caliber++; }
    public void AddSpread() { upgrades.Spread++; }
    public void AddProjectileSpeed(float bonus) { upgrades.ProjectileSpeedBonus += Mathf.Max(0f, bonus); }
    public void AddSize() { upgrades.Size++; }
    public void AddThrust() { upgrades.Thrust++; }

    // Compatibility accessors: this game no longer has critical hits.
    public float CriticalChance => 0f;
    public float CriticalMultiplier => 1f;
    public float BaseCriticalChance => 0f;
    public void AddCriticalChance() { }
    public void AddCriticalDamage() { }
    public static float CriticalTierWeight(int tiers) => 0f;
    public static int ResolveDamage(int damage, float chance, float multiplier, float roll) => Mathf.Max(1, damage);
    public DamageRoll RollHit() => new DamageRoll(Damage, 0);
    public int RollDamage() => RollHit().Amount;
    public string DetailedStats => GetDetailedStats(Interval, Speed);
    public string GetDetailedStats(float effectiveInterval, float effectiveSpeed)
        => Name + " Lv." + Rank + "\n" + WeaponStatsGrid.Stats(this, effectiveInterval, effectiveSpeed);
    public string Summary => Name + " Lv." + Rank + " · 피해 " + Damage + " · " + Interval.ToString("0.00") + "초";
}
