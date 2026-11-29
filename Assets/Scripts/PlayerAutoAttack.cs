using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class PlayerAutoAttack : MonoBehaviour
{
    [SerializeField] private Bullet bulletPrefab;
    [SerializeField] private float attackInterval = 0.6f;
    [SerializeField] private float attackRange = 7f;
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private AudioClip gunShot;
    [Header("Optional class sounds")]
    [SerializeField] private AudioClip bowShot;
    [SerializeField] private AudioClip magicShot;
    [SerializeField] private AudioClip meleeSlash;
    [SerializeField] private AudioClip meleeImpact;
    [SerializeField] private AudioClip explosionBoom;
    [Header("Weapon pacing (seconds; independent of old saved class stats)")]
    [HideInInspector, SerializeField, Min(1)] private int gunnerMagazine = 8;
    [SerializeField, Min(0.1f)] private float gunnerMinimumInterval = 0.3f;
    [HideInInspector, SerializeField, Min(0.1f)] private float gunnerReloadSeconds = 1f;
    [HideInInspector, SerializeField, Min(0.01f)] private float archerNockSeconds = 0.15f;
    [HideInInspector, SerializeField, Min(1)] private int mageCharges = 5;
    [HideInInspector, SerializeField, Min(0.1f)] private float mageRechargeSeconds = 1.2f;
    [Header("Player projectile travel speed (does not change fire rate)")]
    [SerializeField, Range(0.25f, 1.5f)] private float projectileSpeedMultiplier = 0.85f;

    public const int MaxWeapons = 4;
    public const int MaxReplacementsPerRun = 1;
    private WeaponUpgradeProfile sharedUpgrades = new WeaponUpgradeProfile();
    private readonly List<EquippedWeapon> weapons = new List<EquippedWeapon>(MaxWeapons);
    private readonly List<EnemyChase> targets = new List<EnemyChase>(48);
    private readonly long[] slotDamageTotals = new long[MaxWeapons];
    private KnightSustain sustain;
    private PlayerFacing facing;
    private ClassSkillController skills;
    private ClassWeaponVisual weaponVisual;
    private AudioSource audioOut;
    private AudioClip proceduralSlash, proceduralImpact, proceduralBoom;
    private float lastShotSoundAt, lastImpactSoundAt;
    private float projectileSpeed = 9f;
    private bool classConfigured;
    public int ReplacementsRemaining { get; private set; } = MaxReplacementsPerRun;
    public int TotalKills { get; private set; }
    public float RunStartedAt { get; private set; }

    public WeaponUpgradeProfile CommonUpgrades => sharedUpgrades;
    public void AddCommonCriticalChance() { }
    public void AddCommonCriticalDamage() { }
    private int pinnedRepresentativeSlot = 0;
    public bool IsRepresentativeAutomatic => pinnedRepresentativeSlot < 0;
    public void SelectRepresentative(int slot)
    {
        if (slot < -1 || slot >= weapons.Count) return;
        pinnedRepresentativeSlot = slot; RefreshWeaponVisuals();
    }
    public int RepresentativeSlot
    {
        get
        {
            if (pinnedRepresentativeSlot >= 0 && pinnedRepresentativeSlot < weapons.Count) return pinnedRepresentativeSlot;
            int best = 0;
            for (int i = 1; i < weapons.Count; i++)
                if (RepresentativeWeapon.Better(weapons[i], weapons[best])) best = i;
            return weapons.Count > 0 ? best : -1;
        }
    }
    public void AddCommonProjectileSpeed() { sharedUpgrades.ProjectileSpeedBonus += .15f; }
    public int WeaponCount => weapons.Count;
    public EquippedWeapon WeaponAt(int slot) => slot >= 0 && slot < weapons.Count ? weapons[slot] : null;
    private EquippedWeapon First => WeaponAt(0);
    public ClassSkillController Skills => skills;
    public SecondaryWeaponController Secondary => GetComponent<SecondaryWeaponController>(); // Retired scene compatibility.
    public SurvivorClassKind CurrentClass { get; private set; } = SurvivorClassKind.Gunner;
    public bool IsConfigured => classConfigured;
    public bool HasBulletPrefab => bulletPrefab != null;
    public string LoadoutName => string.Join(" + ", weapons.ConvertAll(w => w.Name));
    public string WeaponStatus => string.Join("  ·  ", weapons.ConvertAll(w => w.Name + " " + w.Rank));

    public bool IsOwned(SurvivorClassKind kind, int choice)
    {
        for (int i = 0; i < weapons.Count; i++)
            if (weapons[i].Kind == kind && weapons[i].Choice == choice) return true;
        return false;
    }

    public bool CanAcquire(int choice) => CanAcquire(CurrentClass, choice);
    public bool CanAcquire(SurvivorClassKind kind, int choice)
    {
        if (!classConfigured || WeaponDatabase.Get(kind, choice) == null || weapons.Count >= MaxWeapons) return false;
        return !IsOwned(kind, choice);
    }

    // Option A replacement rules: once per run after reaching 4 slots; starter (slot 0) and evolved weapons cannot be replaced.
    public bool CanReplaceSlot(int slot)
    {
        if (!classConfigured || ReplacementsRemaining <= 0 || weapons.Count < MaxWeapons) return false;
        if (slot < 1 || slot >= weapons.Count) return false;
        return !weapons[slot].Evolved;
    }

    public bool CanOfferReplacement
    {
        get
        {
            if (!classConfigured || ReplacementsRemaining <= 0 || weapons.Count < MaxWeapons) return false;
            for (int i = 1; i < weapons.Count; i++) if (!weapons[i].Evolved) return true;
            return false;
        }
    }

    public bool ReplaceWeapon(int slot, SurvivorClassKind kind, int choice)
    {
        if (!CanReplaceSlot(slot) || WeaponDatabase.Get(kind, choice) == null || IsOwned(kind, choice)) return false;
        if (kind != SurvivorClassKind.Knight && bulletPrefab == null) return false;
        var d = DefinitionDefaults(kind);
        var previous = weapons[slot];
        var next = new EquippedWeapon(kind, d.damage, StartingInterval(kind, d), d.attackRange, d.projectileSpeed, sharedUpgrades);
        next.Specialize(choice);
        next.InheritHalfFrom(previous);
        next.Timer = .18f;
        weapons[slot] = next;
        ReplacementsRemaining--;
        RefreshWeaponVisuals();
        return true;
    }

    private static SurvivorClassDefinition DefinitionDefaults(SurvivorClassKind kind) =>
        kind == SurvivorClassKind.Knight ? SurvivorClassDefinition.KnightDefaults() :
        kind == SurvivorClassKind.Archer ? SurvivorClassDefinition.ArcherDefaults() :
        kind == SurvivorClassKind.Mage ? SurvivorClassDefinition.MageDefaults() : SurvivorClassDefinition.GunnerDefaults();

    public bool AcquireWeapon(int choice) => AcquireWeapon(CurrentClass, choice);
    public bool AcquireWeapon(SurvivorClassKind kind, int choice)
    {
        if (!CanAcquire(kind, choice) || (kind != SurvivorClassKind.Knight && bulletPrefab == null)) return false;
        var d = DefinitionDefaults(kind);
        // Never replace slot zero: its identity and every upgrade survive acquisition.
        var weapon = new EquippedWeapon(kind, d.damage, StartingInterval(kind, d), d.attackRange, d.projectileSpeed, sharedUpgrades);
        weapon.Specialize(choice); weapon.Timer = .18f; weapons.Add(weapon);
        RefreshWeaponVisuals(); return true;
    }

    public int CompatibleWeaponCount
    {
        get { int n = 0; foreach (var w in weapons) if (w.Kind == CurrentClass) n++; return Mathf.Max(1, n); }
    }

    private static string SynergyEvolutionName(EquippedWeapon primary, EquippedWeapon partner)
    {
        if (primary.AttackType == WeaponAttackType.Rocket && partner.Kind == SurvivorClassKind.Mage && partner.Choice == 1) return "운석 포격";
        if (primary.AttackType == WeaponAttackType.PoisonArrow && partner.AttackType == WeaponAttackType.ChainLightning) return "역병 뇌전";
        if (primary.AttackType == WeaponAttackType.ChainLightning && partner.AttackType == WeaponAttackType.PoisonArrow) return "역병 뇌전";
        if (primary.AttackType == WeaponAttackType.Reaper && partner.Kind == SurvivorClassKind.Knight && partner.Choice == 1) return "영혼 수확자";
        if (primary.Kind == SurvivorClassKind.Archer && primary.Choice == 3 && partner.Kind == SurvivorClassKind.Gunner && partner.Choice == 3) return "폭풍 연발";
        if (primary.Kind == SurvivorClassKind.Gunner && primary.Choice == 2 && partner.Kind == SurvivorClassKind.Archer && partner.Choice == 2) return "천공 관통포";
        if (primary.Kind == SurvivorClassKind.Knight && primary.Choice == 2 && partner.Kind == SurvivorClassKind.Mage && partner.Choice == 1) return "화염 대검";
        if ((primary.Kind == SurvivorClassKind.Gunner && primary.Choice == 1 && partner.Kind == SurvivorClassKind.Archer && partner.Choice == 1) ||
            (primary.Kind == SurvivorClassKind.Archer && primary.Choice == 1 && partner.Kind == SurvivorClassKind.Gunner && partner.Choice == 1)) return "폭풍 산탄포";
        if ((primary.Kind == SurvivorClassKind.Mage && primary.Choice == 2 && partner.Kind == SurvivorClassKind.Mage && partner.Choice == 5) ||
            (primary.Kind == SurvivorClassKind.Mage && primary.Choice == 5 && partner.Kind == SurvivorClassKind.Mage && partner.Choice == 2)) return "성좌 레일건";
        if ((primary.Kind == SurvivorClassKind.Gunner && primary.Choice == 5 && partner.Kind == SurvivorClassKind.Archer && partner.Choice == 5) ||
            (primary.Kind == SurvivorClassKind.Archer && primary.Choice == 5 && partner.Kind == SurvivorClassKind.Gunner && partner.Choice == 5)) return "빙결 화염포";
        if ((primary.Kind == SurvivorClassKind.Knight && primary.Choice == 5 && partner.Kind == SurvivorClassKind.Knight && partner.Choice == 3) ||
            (primary.Kind == SurvivorClassKind.Knight && primary.Choice == 3 && partner.Kind == SurvivorClassKind.Knight && partner.Choice == 5)) return "광전사의 도끼";
        return null;
    }

    public bool HasSynergyPartnerFor(SurvivorClassKind candidateKind, int candidateChoice)
    {
        var probe = new EquippedWeapon(candidateKind, 1, 0.5f, 5f, 8f, sharedUpgrades);
        probe.Specialize(candidateChoice);
        for (int i = 0; i < weapons.Count; i++)
        {
            var owned = weapons[i];
            if (owned == null || owned.Evolved) continue;
            if (SynergyEvolutionName(owned, probe) != null || SynergyEvolutionName(probe, owned) != null)
                return true;
        }
        return false;
    }

    public string EvolutionFor(int slot)
    {
        var w = WeaponAt(slot);
        if (w == null || w.Rank < 5 || w.Evolved) return null;
        foreach (var other in weapons)
        {
            if (other == w || other.Rank < 3) continue;
            string synergy = SynergyEvolutionName(w, other);
            if (synergy != null) return synergy;
        }
        foreach (var other in weapons)
            if (other != w && other.Kind != w.Kind && other.Rank >= 3)
                return (w.Kind == SurvivorClassKind.Knight ? "폭풍 " :
                    w.Kind == SurvivorClassKind.Archer ? "성운 " :
                    w.Kind == SurvivorClassKind.Mage ? "잿불 " : "룬 ") + w.Name;
        return null;
    }

    public bool EvolveWeapon(int slot)
    {
        string name = EvolutionFor(slot); if (name == null) return false;
        weapons[slot].Evolve(name); EvolutionCodex.Unlock(name); RefreshWeaponVisuals(); return true;
    }

    public void RefreshWeaponVisuals()
    {
        if (weaponVisual == null) return;
        for (int i = 0; i < weapons.Count; i++)
            weaponVisual.SetSlot(i, weapons[i].Kind, weapons[i].Choice, weapons[i].SwordStyle, weapons[i].Size);
    }

    public long TotalDamageDealt
    {
        get
        {
            long grandTotal = 0;
            for (int i = 0; i < weapons.Count; i++) grandTotal += slotDamageTotals[i];
            return grandTotal;
        }
    }

    public string BuildRunSummaryReport()
    {
        long grandTotal = 0;
        for (int i = 0; i < weapons.Count; i++) grandTotal += slotDamageTotals[i];
        var sb = new StringBuilder();
        float elapsed = Mathf.Max(0f, Time.time - RunStartedAt);
        int mins = Mathf.FloorToInt(elapsed / 60f);
        int secs = Mathf.FloorToInt(elapsed % 60f);
        sb.Append($"직업: {SurvivorClassDefinition.ClassName(CurrentClass)}  ·  생존 {mins:00}:{secs:00}  ·  처치 {TotalKills}마리\n");
        if (grandTotal > 0)
        {
            sb.Append("\n<b>무기별 누적 피해 기여도</b>");
            for (int i = 0; i < weapons.Count; i++)
            {
                float pct = grandTotal > 0 ? slotDamageTotals[i] * 100f / grandTotal : 0f;
                sb.Append($"\n{weapons[i].Name} Lv.{weapons[i].Rank} : {CombatNumbers.Format((int)System.Math.Min(int.MaxValue, slotDamageTotals[i]))} ({pct:0.#}%)");
            }
        }
        return sb.ToString();
    }

    // Upgrade entry points mutate the shared profile once, including future acquisitions.
    public int SwordStyle => First != null ? First.SwordStyle : 0;
    public int ThrustLevel => First != null ? First.ThrustLevel : 0;
    public int BuildChoice => First != null ? First.Choice : 0;
    public WeaponBuild Build => First != null ? First.Build : null;
    public string BuildName => First != null ? First.Name : SurvivorClassDefinition.WeaponName(CurrentClass);
    public int ProjectileCount => First != null ? First.Projectiles : 1;
    public int Caliber => First != null ? First.Caliber : 0;
    public int Spread => First != null ? First.Spread : 0;
    public float AttackSize => First != null ? First.Size : 1f;
    public float MeleeReach => First != null ? First.MeleeReach : attackRange;
    public int AttackDamage => CombatNumbers.FromLegacy(attackDamage + (First != null ? First.DamageLevel : 0));
    public int EffectiveAttackDamage => First != null ? First.Damage : CombatNumbers.FromLegacy(attackDamage);
    public int DamageAfterUpgrade(int added) => First != null ? First.DamageAfterUpgrade(added) : EffectiveAttackDamage + CombatNumbers.FromLegacy(added);
    public float BaseAttackInterval => First != null ? First.Interval : attackInterval;
    public float AttackInterval => BaseAttackInterval * (skills != null ? skills.AttackIntervalScale : 1f);
    public float AttackRange => First != null ? First.Range : attackRange;
    public int PiercingHits => First != null ? First.Piercing : 1;
    public float ExplosionRadius => First != null ? First.Blast : 0f;
    public bool IsMagicLance => First != null && First.IsLance;
    public float ProjectileTravelSpeed => First != null ? TravelSpeed(First) : projectileSpeed;
    public string ProjectileName => CurrentClass == SurvivorClassKind.Knight ? "검" : CurrentClass == SurvivorClassKind.Archer ? "화살" : CurrentClass == SurvivorClassKind.Mage ? "마법탄" : "총알";
    public string CaliberUpgradeName => CurrentClass == SurvivorClassKind.Knight ? "검술 숙련" : CurrentClass == SurvivorClassKind.Archer ? "관통 화살" : CurrentClass == SurvivorClassKind.Mage ? "폭발 범위" : "탄두 강화";
    public string SpreadUpgradeName => CurrentClass == SurvivorClassKind.Knight ? "연속 베기" : CurrentClass == SurvivorClassKind.Archer ? "다중 화살" : CurrentClass == SurvivorClassKind.Mage ? "다중 마법탄" : "분산 사격";
    public string CaliberUpgradeDescription => "모든 무기의 계열별 특성 강화";
    public void ChooseBuild(int choice) { AcquireWeapon(choice); }
    public void ChooseSwordStyle(int style) { if (CurrentClass == SurvivorClassKind.Knight) AcquireWeapon(style); }
    public void ImproveMastery() { First?.UpgradeRank(); First?.AddDamage(1); RefreshAttackTimer(); }
    public void ImproveThrust() { sharedUpgrades.Thrust++; }
    public void ImproveAttackSpeed(float fraction) { sharedUpgrades.Speed++; sharedUpgrades.SpeedPower += Mathf.Clamp(fraction, 0f, .5f) / Mathf.Max(.01f, 1f - Mathf.Clamp(fraction, 0f, .5f)); RefreshAttackTimer(); }
    public void AddCaliber() { sharedUpgrades.Caliber++; }
    public void AddSpread() { sharedUpgrades.Spread++; }
    public void IncreaseAttackDamage(int amount) { sharedUpgrades.Damage += Mathf.Max(0, amount); }
    public void IncreaseAttackSize() { sharedUpgrades.Size++; RefreshWeaponVisuals(); }
    public int Ammo => 0;
    public int Capacity => 0;
    public bool IsReloading => false;
    public float ReloadRemaining => 0f;
    public float ReloadDuration => 0f;
    public float ReloadAfterUpgrade(int added) => 0f;
    public void ImproveReload() { if (skills != null) skills.ImproveChargeRate(); }
    public void BeginReload() { TryActivateSkill(); }
    public bool TryActivateSkill() => skills != null && skills.TryActivate();
    public void RefreshAttackTimer()
    {
        foreach (var weapon in weapons) weapon.Timer = Mathf.Min(weapon.Timer, IntervalFor(weapon));
    }
    public float StartingInterval(SurvivorClassKind kind, SurvivorClassDefinition definition) =>
        kind == SurvivorClassKind.Gunner ? Mathf.Max(definition.attackInterval, gunnerMinimumInterval) * 1.4f :
        kind == SurvivorClassKind.Archer ? definition.attackInterval + .1f :
        kind == SurvivorClassKind.Mage ? definition.attackInterval * 1.15f : definition.attackInterval;
    public string PacingDescription(SurvivorClassKind kind)
    {
        if (kind == SurvivorClassKind.Knight) return "무기별 3타 연계 · 스킬: 정의의 대검 낙하(잃은 체력 처형)";
        if (kind == SurvivorClassKind.Archer) return "적 무리 자동 조준 · 관통 사격 · 스킬: 화살 폭풍";
        if (kind == SurvivorClassKind.Mage) return "경험치와 시간으로 충전 · 스킬: 범위 폭발";
        return "적중으로 충전 · 스킬: 4초간 빠른 연사";
    }

    private void Awake()
    {
        facing = GetComponent<PlayerFacing>(); if (facing == null) facing = gameObject.AddComponent<PlayerFacing>();
        sustain = GetComponent<KnightSustain>();
        if (sustain == null) sustain = gameObject.AddComponent<KnightSustain>();
        skills = GetComponent<ClassSkillController>();
        if (skills == null) skills = gameObject.AddComponent<ClassSkillController>();
        var retired = GetComponent<SecondaryWeaponController>();
        if (retired != null) retired.enabled = false;
        audioOut = gameObject.AddComponent<AudioSource>();
        audioOut.playOnAwake = false; audioOut.spatialBlend = 0f;
        EnsureProceduralAudio();
    }

    private void OnEnable()
    {
        EnemyChase.DamageAttributed += OnDamageAttributed;
        EnemyChase.Killed += OnEnemyKilled;
    }

    private void OnDisable()
    {
        EnemyChase.DamageAttributed -= OnDamageAttributed;
        EnemyChase.Killed -= OnEnemyKilled;
    }

    private void OnDestroy()
    {
        if (proceduralSlash != null) Destroy(proceduralSlash);
        if (proceduralImpact != null) Destroy(proceduralImpact);
        if (proceduralBoom != null) Destroy(proceduralBoom);
    }

    private void OnDamageAttributed(int slot, int dealt)
    {
        if (slot >= 0 && slot < MaxWeapons && dealt > 0) slotDamageTotals[slot] += dealt;
    }

    private void OnEnemyKilled(EnemyChase enemy)
    {
        if (classConfigured) TotalKills++;
    }

    private void EnsureProceduralAudio()
    {
        const int rate = 22050;
        if (meleeSlash == null)
        {
            int count = (int)(rate * 0.11f);
            var samples = new float[count];
            var rng = new System.Random(3101);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Min(1f, t / 0.012f) * Mathf.Exp(-t * 28f);
                float sweep = Mathf.Sin(2f * Mathf.PI * (650f - 2600f * t) * t);
                samples[i] = env * (0.28f * sweep + 0.25f * ((float)rng.NextDouble() * 2f - 1f));
            }
            proceduralSlash = AudioClip.Create("Procedural Slash", count, 1, rate, false);
            proceduralSlash.SetData(samples, 0);
        }
        if (meleeImpact == null)
        {
            int count = (int)(rate * 0.09f);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Exp(-t * 42f);
                samples[i] = env * 0.42f * Mathf.Sin(2f * Mathf.PI * (180f - 600f * t) * t);
            }
            proceduralImpact = AudioClip.Create("Procedural Impact", count, 1, rate, false);
            proceduralImpact.SetData(samples, 0);
        }
        if (explosionBoom == null)
        {
            int count = (int)(rate * 0.18f);
            var samples = new float[count];
            var rng = new System.Random(9017);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Exp(-t * 16f);
                samples[i] = env * (0.35f * Mathf.Sin(2f * Mathf.PI * (95f - 200f * t) * t) + 0.22f * ((float)rng.NextDouble() * 2f - 1f));
            }
            proceduralBoom = AudioClip.Create("Procedural Boom", count, 1, rate, false);
            proceduralBoom.SetData(samples, 0);
        }
    }

    public static void PlayMeleeImpact(Transform owner)
    {
        if (owner == null) return;
        var attack = owner.GetComponent<PlayerAutoAttack>();
        if (attack != null) attack.PlayImpactInternal();
    }

    private void PlayImpactInternal()
    {
        if (audioOut == null || Time.unscaledTime - lastImpactSoundAt < 0.055f) return;
        lastImpactSoundAt = Time.unscaledTime;
        AudioClip clip = meleeImpact != null ? meleeImpact : proceduralImpact;
        if (clip != null)
        {
            audioOut.pitch = Random.Range(0.92f, 1.08f);
            audioOut.PlayOneShot(clip, 0.35f);
        }
    }

    public void ConfigureClass(SurvivorClassKind kind, SurvivorClassDefinition definition)
    {
        definition.Validate(); CurrentClass = kind;
        attackDamage = definition.damage; attackInterval = StartingInterval(kind, definition);
        attackRange = definition.attackRange; projectileSpeed = definition.projectileSpeed;
        sharedUpgrades = new WeaponUpgradeProfile();
        System.Array.Clear(slotDamageTotals, 0, slotDamageTotals.Length);
        TotalKills = 0;
        RunStartedAt = Time.time;
        ReplacementsRemaining = MaxReplacementsPerRun;
        var gamble = GetComponent<RiftGamble>(); if (gamble != null) gamble.ResetForRun();
        pinnedRepresentativeSlot = 0;
        var upgrades = GetComponent<LevelUpController>(); if (upgrades != null) upgrades.ResetForRun();
        weapons.Clear(); weapons.Add(new EquippedWeapon(kind, attackDamage, attackInterval, attackRange, projectileSpeed, sharedUpgrades));
        if (sustain != null) sustain.ResetForRun();
        if (skills != null) skills.ResetForRun();
        classConfigured = true;
        weaponVisual = GetComponent<ClassWeaponVisual>();
        RefreshWeaponVisuals();
    }

    public string CurrentWeaponStats(int slot) { var w = WeaponAt(slot); return w != null ? w.GetDetailedStats(IntervalFor(w), TravelSpeed(w)) : ""; }
    public float TravelSpeed(EquippedWeapon w) => Mathf.Max(.1f, w.Speed * Mathf.Clamp(projectileSpeedMultiplier, .25f, 1.5f));
    public float IntervalFor(EquippedWeapon w) => w.Interval * (skills != null && w.Kind == CurrentClass ? skills.AttackIntervalScale : 1f) * FieldPowerupState.AttackIntervalScale;

    private void SwingSword(EquippedWeapon w, int slot, Vector2 direction, bool finisher = false)
    {
        if (weaponVisual != null) weaponVisual.FireSlot(slot, direction);
        PlayMeleeSlash(w.AttackType == WeaponAttackType.Reaper || finisher);
        var hitRoll = w.RollHit();
        int rolledDamage = hitRoll.Amount;
        float reach = w.MeleeReach * (skills != null && w.Kind == CurrentClass ? skills.KnightMeleeReachScale : 1f);
        if (w.AttackType == WeaponAttackType.Reaper || (w.Evolved && w.EvolutionName == "광전사의 도끼"))
        {
            bool heal = w.Evolved && (w.EvolutionName == "영혼 수확자" || w.EvolutionName == "광전사의 도끼");
            Color c = w.EvolutionName == "광전사의 도끼" ? new Color(1f, 0.58f, 0.22f) : w.Evolved ? new Color(0.75f, 0.45f, 1f) : new Color(0.55f, 1f, 0.72f);
            PlayerMeleeSwing.Spawn(transform, direction, reach, 360f, rolledDamage, w.SustainWindow, 0, slot, c, heal);
            return;
        }
        if (w.Evolved && w.EvolutionName == "화염 대검")
        {
            Vector3 flameCenter = transform.position + (Vector3)direction * (reach * 0.72f);
            float flameRadius = 1.85f * Mathf.Clamp(w.Size, 0.9f, 1.8f);
            int flameDmg = Mathf.Max(100, Mathf.CeilToInt(rolledDamage * 0.65f));
            ClassShotEffect.ShowExplosion(flameCenter, flameRadius, new Color(1f, 0.45f, 0.14f, 0.92f));
            EnemySpatialGrid.QueryCircle(flameCenter, flameRadius, targets);
            for (int i = 0; i < targets.Count; i++)
            {
                var foe = targets[i];
                if (foe != null && foe.IsAlive) foe.TakeDamage(flameDmg, 0, DamageVisualKind.Heavy, slot);
            }
        }
        if (w.Evolved && finisher)
        {
            Vector3 center = transform.position + (Vector3)direction * reach * .6f;
            CombatTelegraph.Sector(center, Vector2.right, 1.35f, 360f, new Color(.45f, .9f, 1f), .22f);
            EnemySpatialGrid.QueryCircle(center, 1.35f, targets);
            for (int i = 0; i < targets.Count; i++)
            {
                var foe = targets[i];
                if (foe != null && foe.IsAlive) foe.TakeDamage(rolledDamage, hitRoll.CriticalTier, DamageVisualKind.Heavy, slot);
            }
        }
        if (finisher && w.Choice == 3 && w.ThrustLevel > 0)
        {
            PlayerMeleeSwing.SpawnThrust(transform, direction, reach * (1.6f + .2f * w.ThrustLevel),
                .35f * w.Size, CombatNumbers.LegacyCeil(rolledDamage, 1.5f + .25f * w.ThrustLevel), w.SustainWindow, hitRoll.CriticalTier, slot);
            return;
        }
        float arc = finisher ? 360f : (w.SwordStyle == 1 ? 90f : 110f) + w.Caliber * 10f;
        PlayerMeleeSwing.Spawn(transform, direction, reach, arc,
            finisher ? CombatNumbers.LegacyCeil(rolledDamage, 1.5f) : rolledDamage, w.SustainWindow, hitRoll.CriticalTier, slot);
    }

    private void PlayMeleeSlash(bool heavy)
    {
        if (audioOut == null || Time.unscaledTime - lastShotSoundAt < 0.045f) return;
        lastShotSoundAt = Time.unscaledTime;
        AudioClip clip = meleeSlash != null ? meleeSlash : proceduralSlash;
        if (clip != null)
        {
            audioOut.pitch = heavy ? Random.Range(0.78f, 0.88f) : Random.Range(0.95f, 1.12f);
            audioOut.PlayOneShot(clip, heavy ? 0.42f : 0.30f);
        }
    }

    private void Update()
    {
        if (!classConfigured ||
            (GameManager.Instance && GameManager.Instance.IsGameplayBlocked)) return;
        for (int slot = 0; slot < weapons.Count; slot++)
        {
            var w = weapons[slot];
            TickWeapon(w, slot, Time.deltaTime);
            // A work budget, not a fire-rate ceiling: remaining debt survives the next frame.
            int budget = 7;
            while (w.Timer <= 0f && w.ComboLeft == 0 && budget-- > 0) TickWeapon(w, slot, 0f);
        }
    }

    private void TickWeapon(EquippedWeapon w, int slot, float delta)
    {
        w.Timer -= delta;
        if (w.ComboLeft > 0)
        {
            w.ComboTimer -= delta;
            int budget = 8;
            while (w.ComboTimer <= 0f && w.ComboLeft > 0 && budget-- > 0)
            {
                CollectTargets(w.MeleeReach);
                Vector2 comboAim = targets.Count > 0 ? DirectionTo(targets[0]) : w.ComboDirection;
                SwingSword(w, slot, comboAim); w.ComboLeft--;
                w.ComboTimer += Mathf.Min(.12f, IntervalFor(w) * .35f / Mathf.Max(1, w.Spread));
            }
            if (w.ComboLeft > 0) return;
        }
        if (w.Timer > 0f) return;
        float range = w.Kind == SurvivorClassKind.Knight ? w.MeleeReach : w.Range;
        if (w.Kind == SurvivorClassKind.Knight && w.Choice == 3 && w.ThrustLevel > 0 && (w.Sequence + 1) % 3 == 0)
            range *= 1.6f + .2f * w.ThrustLevel;
        CollectTargets(range);
        if (targets.Count == 0) { w.Timer = .06f; return; }
        Vector2 direction = w.Kind == SurvivorClassKind.Archer
            ? ArcherTargeting.Choose(transform.position, targets, w) : DirectionTo(targets[0]);
        if (w.Kind == SurvivorClassKind.Knight)
        {
            w.ComboDirection = direction; w.Sequence++;
            w.SustainWindow = sustain != null && CurrentClass == SurvivorClassKind.Knight ? sustain.NewAttack() : null;
            SwingSword(w, slot, direction, w.Sequence % 3 == 0);
            w.ComboLeft = w.Spread; w.ComboTimer = Mathf.Min(.12f, IntervalFor(w) * .35f / Mathf.Max(1, w.Spread));
        }
        else if (w.AttackType == WeaponAttackType.ChainLightning)
        {
            if (weaponVisual != null) weaponVisual.FireSlot(slot, direction);
            var charge = skills != null && w.Kind == CurrentClass ? skills.NewRangedAttack(w.Interval, w.ChainTargets) : null;
            ClassShotEffect.ShowMuzzleFlash(transform.position, direction, w.Kind, w.AttackType);
            WeaponSpecialAttacks.Lightning(transform.position, targets[0], w, charge, slot);
            PlayShot(.28f, w.Kind, w.AttackType);
        }
        else
        {
            if (weaponVisual != null) weaponVisual.FireSlot(slot, direction);
            bool overcharged = skills != null && skills.IsGunnerOvercharged && w.Kind == SurvivorClassKind.Gunner;
            int shotCount = w.Projectiles + (overcharged ? 1 : 0);
            int pierceHits = overcharged ? Mathf.Max(2, w.Piercing) : w.Piercing;
            var window = skills != null && w.Kind == CurrentClass ? skills.NewRangedAttack(w.Interval, shotCount) : null;
            bool closeSpread = (w.Kind == SurvivorClassKind.Gunner && w.Choice == 1) || (w.Kind == SurvivorClassKind.Archer && w.Choice == 1);
            VolleyHitTracker tracker = shotCount > 1 ? VolleyHitTracker.Rent(closeSpread, shotCount) : null;
            for (int i = 0; i < shotCount; i++)
            {
                var roll = w.RollHit();
                SpawnProjectile(w, slot, Quaternion.Euler(0, 0, ArcherTargeting.FanOffset(i, shotCount)) * (Vector3)direction,
                    roll, pierceHits, window, tracker, overcharged);
            }
            ClassShotEffect.ShowMuzzleFlash(transform.position, direction, w.Kind, w.AttackType);
            PlayShot(.32f, w.Kind, w.AttackType);
        }
        w.Timer += IntervalFor(w);
    }

    private Vector2 DirectionTo(EnemyChase target)
    {
        Vector2 offset = target.transform.position - transform.position;
        return offset.sqrMagnitude > .0001f ? offset.normalized : facing.Direction;
    }

    private void CollectTargets(float range)
    {
        EnemySpatialGrid.QueryCircle(transform.position, range, targets);
        if (targets.Count <= 1) return;
        Vector3 origin = transform.position;
        // Partial selection: move nearest to index 0 for non-Archer weapons; full sort only when Archer needs fan scoring.
        if (CurrentClass != SurvivorClassKind.Archer && targets.Count > 12)
        {
            int best = 0;
            float bestDist = (targets[0].transform.position - origin).sqrMagnitude;
            for (int i = 1; i < targets.Count; i++)
            {
                float d = (targets[i].transform.position - origin).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = i; }
            }
            if (best != 0) { var tmp = targets[0]; targets[0] = targets[best]; targets[best] = tmp; }
            return;
        }
        targets.Sort((a, b) => (a.transform.position - origin).sqrMagnitude.CompareTo(
            (b.transform.position - origin).sqrMagnitude));
    }

    private void SpawnProjectile(EquippedWeapon w, int slot, Vector2 direction, DamageRoll roll, int hits,
        ClassSkillController.HitWindow window, VolleyHitTracker tracker = null, bool skillShot = false)
    {
        if (bulletPrefab == null) return;
        var bullet = ObjectPool.RentBullet(bulletPrefab, transform.position);
        float speed = TravelSpeed(w);
        if (w.AttackType == WeaponAttackType.PoisonArrow && !skillShot) bullet.SetPoison(w.PoisonDamage, w.PoisonDuration);
        bullet.SetDamageVisual(skillShot ? DamageVisualKind.Skill : w.AttackType == WeaponAttackType.Rocket || w.Choice == 2 ? DamageVisualKind.Heavy : DamageVisualKind.Normal);
        bullet.SetWeaponSlot(slot);
        bullet.SetEvolution(w.Evolved ? w.EvolutionName : null);
        bullet.SetVolleyTracker(tracker);
        bullet.SetDamage(roll.Amount); bullet.SetCriticalTier(roll.CriticalTier);
        bullet.ConfigureClass(w.Kind, speed, w.Blast, (w.Range + .5f) / speed);
        bullet.SetMaxTravelDistance(w.Range + .5f);
        if (w.Kind == SurvivorClassKind.Gunner)
        {
            bullet.transform.localScale *= (1f + .35f * w.Caliber) * w.Size;
            bullet.SetHitRadius((.22f + .09f * w.Caliber) * w.Size);
        }
        else
        {
            bullet.transform.localScale *= w.Size;
            bullet.SetHitRadius((w.Kind == SurvivorClassKind.Archer ? .24f : .30f) * w.Size);
        }
        bullet.SetChargeWindow(window); bullet.Launch(direction, hits);
        if (skillShot && w.Kind == SurvivorClassKind.Gunner)
        {
            bullet.transform.localScale *= 1.18f;
            bullet.SetBuildTint(new Color(1f, 0.86f, 0.28f), false);
        }
        else if (skillShot && w.Kind == SurvivorClassKind.Archer)
        {
            bullet.SetBuildTint(new Color(0.45f, 1f, 0.86f), false);
        }
        else if (w.Evolved) bullet.SetBuildTint(new Color(.5f, .95f, 1f), w.IsLance);
        else if (w.Build != null) bullet.SetBuildTint(w.Build.color, w.IsLance);
    }

    private void PlayShot(float volume, SurvivorClassKind? weaponKind = null, WeaponAttackType attackType = WeaponAttackType.Projectile)
    {
        if (audioOut == null || Time.unscaledTime - lastShotSoundAt < 0.045f) return;
        lastShotSoundAt = Time.unscaledTime;
        var kind = weaponKind ?? CurrentClass;
        AudioClip clip = attackType == WeaponAttackType.Rocket
            ? (explosionBoom != null ? explosionBoom : proceduralBoom)
            : kind == SurvivorClassKind.Archer ? bowShot : kind == SurvivorClassKind.Mage ? magicShot : gunShot;
        if (clip != null)
        {
            audioOut.pitch = attackType == WeaponAttackType.Rocket ? Random.Range(0.82f, 0.94f)
                : attackType == WeaponAttackType.ChainLightning ? Random.Range(1.22f, 1.38f)
                : Random.Range(0.95f, 1.06f);
            audioOut.PlayOneShot(clip, volume);
        }
    }

    // One class skill activation uses the highest-damage equipped weapon, not two copies of the skill.
    private EquippedWeapon SkillWeapon
    {
        get { var best = First; foreach (var w in weapons) if (w.Kind == CurrentClass && (best == null || w.Damage > best.Damage)) best = w; return best; }
    }

    public EnemyChase FindNearestTarget()
    {
        var w = SkillWeapon; if (w == null) return null;
        CollectTargets(w.Range); return targets.Count > 0 ? targets[0] : null;
    }

    public void FireArcherSkillVolley(bool finalVolley = false)
    {
        if (!classConfigured || CurrentClass != SurvivorClassKind.Archer ||
            (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        var w = SkillWeapon; var target = FindNearestTarget(); if (target == null) return;
        int slot = weapons.IndexOf(w);
        Vector2 direction = DirectionTo(target);
        if (weaponVisual != null) weaponVisual.FireSlot(slot, direction);
        ClassShotEffect.ShowExplosion(transform.position, 1.65f, new Color(0.35f, 1f, 0.72f, 0.82f));
        ClassShotEffect.ShowMuzzleFlash(transform.position, direction, SurvivorClassKind.Archer, WeaponAttackType.Projectile);
        for (int i = -2; i <= 2; i++)
            SpawnProjectile(w, slot, Quaternion.Euler(0, 0, i * 12f) * (Vector3)direction, w.RollHit(), Mathf.Max(3, w.Piercing), null, null, true);
        if (finalVolley && bulletPrefab != null)
        {
            // Giant piercing emerald-cyan Light Arrow finisher (Ashe/Varus ultimate feel!)
            var giant = ObjectPool.RentBullet(bulletPrefab, transform.position);
            float spd = TravelSpeed(w) * 1.25f;
            var roll = w.RollHit();
            giant.SetDamageVisual(DamageVisualKind.Skill);
            giant.SetWeaponSlot(slot);
            giant.SetEvolution(w.Evolved ? w.EvolutionName : null);
            giant.SetDamage(CombatNumbers.LegacyCeil(roll.Amount, 2.2f));
            giant.SetCriticalTier(roll.CriticalTier);
            giant.ConfigureClass(SurvivorClassKind.Archer, spd, 0f, (w.Range + 3.5f) / spd);
            giant.SetMaxTravelDistance(w.Range + 3.5f);
            giant.transform.localScale *= 2.15f;
            giant.SetHitRadius(0.58f);
            giant.Launch(direction, Mathf.Max(6, w.Piercing + 3));
            giant.SetBuildTint(new Color(0.42f, 1f, 0.90f), true);
            CameraFollow2D.Shake(0.11f, 0.10f);
        }
        PlayShot(finalVolley ? .48f : .32f, SurvivorClassKind.Archer, WeaponAttackType.Projectile);
    }

    // Garen-R style Demacian Justice: giant golden sword slams down on the highest-threat enemy (Boss priority) with execute bonus!
    public void CastKnightJudgement()
    {
        if (!classConfigured || CurrentClass != SurvivorClassKind.Knight ||
            (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        var w = SkillWeapon;
        int slot = Mathf.Max(0, weapons.IndexOf(w));
        EnemySpatialGrid.QueryCircle(transform.position, 9.5f, targets);
        EnemyChase bestTarget = null;
        float bestScore = -1f;
        for (int i = 0; i < targets.Count; i++)
        {
            var e = targets[i];
            if (e == null || !e.IsAlive) continue;
            float score = (e.IsBoss ? 100000f : 0f) + e.CurrentHealth * 0.01f - Vector2.Distance(transform.position, e.transform.position) * 2f;
            if (score > bestScore) { bestScore = score; bestTarget = e; }
        }
        Vector3 impact = bestTarget != null ? bestTarget.transform.position : transform.position + (Vector3)(facing.Direction * 2.4f);
        float radius = 3.2f * Mathf.Clamp(w.Size, 0.9f, 1.6f);
        var roll = w.RollHit();
        int baseDmg = CombatNumbers.LegacyCeil(roll.Amount, 4f);

        ClassShotEffect.ShowJudgementSword(impact, radius);
        EnemySpatialGrid.QueryCircle(impact, radius, targets);
        for (int i = 0; i < targets.Count; i++)
        {
            var foe = targets[i];
            if (foe == null || !foe.IsAlive) continue;
            float missingRatio = Mathf.Clamp01(1f - foe.HealthRatio);
            int finalDmg = Mathf.CeilToInt(baseDmg * (1f + 0.8f * missingRatio));
            foe.TakeDamage(finalDmg, roll.CriticalTier, DamageVisualKind.Skill, slot);
            Vector2 away = (Vector2)(foe.transform.position - impact);
            if (away.sqrMagnitude < 0.001f) away = Vector2.up;
            foe.ApplyKnockback(away.normalized, 5.5f, 0.14f);
        }
        CameraFollow2D.Shake(0.22f, 0.20f);
        PlayShot(.65f, SurvivorClassKind.Knight, WeaponAttackType.Rocket);
    }

    public void TriggerGunnerOverchargePulse()
    {
        float radius = 3.4f;
        EnemySpatialGrid.QueryCircle(transform.position, radius, targets);
        int pulseDamage = First != null ? Mathf.Max(150, First.Damage) : 200;
        for (int i = 0; i < targets.Count; i++)
        {
            var foe = targets[i];
            if (foe == null || !foe.IsAlive) continue;
            Vector2 away = (Vector2)(foe.transform.position - transform.position);
            if (away.sqrMagnitude < 0.001f) away = Vector2.right;
            foe.ApplyKnockback(away.normalized, 6.8f, 0.14f);
            foe.TakeDamage(pulseDamage, 0, DamageVisualKind.Skill, 0);
        }
        ClassShotEffect.ShowExplosion(transform.position, radius, new Color(1f, 0.82f, 0.28f, 0.95f));
        CameraFollow2D.Shake(0.11f, 0.11f);
        PlayShot(.55f, SurvivorClassKind.Gunner, WeaponAttackType.Rocket);
    }

    public void CastMageSkill()
    {
        if (!classConfigured || CurrentClass != SurvivorClassKind.Mage ||
            (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        var w = SkillWeapon;
        float beamLen = 12.5f;
        float halfWidth = 1.15f * Mathf.Clamp(w.Size, 0.85f, 1.8f);
        EnemySpatialGrid.QueryCircle(transform.position, beamLen, targets);
        if (targets.Count == 0) return;

        // Pick beam direction hitting the densest cluster (prioritizing bosses).
        Vector2 origin = transform.position;
        Vector2 bestDir = DirectionTo(targets[0]);
        float bestScore = -1f;
        int sampleCap = Mathf.Min(targets.Count, 24);
        for (int i = 0; i < sampleCap; i++)
        {
            var cand = targets[i];
            if (cand == null || !cand.IsAlive) continue;
            Vector2 d = (Vector2)cand.transform.position - origin;
            if (d.sqrMagnitude < 0.01f) continue;
            d.Normalize();
            float score = 0f;
            for (int j = 0; j < targets.Count; j++)
            {
                var other = targets[j];
                if (other == null || !other.IsAlive) continue;
                Vector2 rel = (Vector2)other.transform.position - origin;
                float proj = Vector2.Dot(rel, d);
                if (proj < 0f || proj > beamLen) continue;
                float perp = Mathf.Abs(rel.x * d.y - rel.y * d.x);
                if (perp <= halfWidth + other.CrowdRadius)
                    score += other.IsBoss ? 6f : 1f;
            }
            if (score > bestScore) { bestScore = score; bestDir = d; }
        }

        int slot = weapons.IndexOf(w);
        var roll = w.RollHit();
        int damage = CombatNumbers.LegacyCeil(roll.Amount, 3f);
        ClassShotEffect.ShowArcaneBeam(transform.position, bestDir, beamLen, halfWidth * 1.4f);
        for (int i = 0; i < targets.Count; i++)
        {
            var enemy = targets[i];
            if (enemy == null || !enemy.IsAlive) continue;
            Vector2 rel = (Vector2)enemy.transform.position - origin;
            float proj = Vector2.Dot(rel, bestDir);
            if (proj < -0.5f || proj > beamLen + 0.5f) continue;
            float perp = Mathf.Abs(rel.x * bestDir.y - rel.y * bestDir.x);
            if (perp <= halfWidth + enemy.CrowdRadius)
            {
                enemy.TakeDamage(damage, roll.CriticalTier, DamageVisualKind.Skill, slot);
                ClassShotEffect.ShowHitSpark(enemy.transform.position, new Color(0.65f, 0.88f, 1f, 0.95f), 0.65f);
            }
        }
        CameraFollow2D.Shake(0.16f, 0.14f);
        PlayShot(.55f, SurvivorClassKind.Mage, WeaponAttackType.Rocket);
    }
}
