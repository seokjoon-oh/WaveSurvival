using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class PlayerAutoAttack : MonoBehaviour
{
    public static PlayerAutoAttack ActiveInstance { get; private set; }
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
    private AudioClip proceduralSlash, proceduralImpact, proceduralBoom, proceduralBow, proceduralMagic, proceduralPunch, proceduralKick, proceduralChi;
    private float lastShotSoundAt, lastImpactSoundAt;
    private float projectileSpeed = 9f;
    private bool classConfigured;
    public int ReplacementsRemaining { get; private set; } = MaxReplacementsPerRun;
    public int TotalKills { get; private set; }
    public float RunStartedAt { get; private set; }
    public float CombatElapsedSeconds { get; private set; }

    public WeaponUpgradeProfile CommonUpgrades => sharedUpgrades;
    public void AddCommonCriticalChance() { }
    public void AddCommonCriticalDamage() { }
    private int pinnedRepresentativeSlot = -1;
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
    public long SlotDamage(int slot) => slot >= 0 && slot < slotDamageTotals.Length ? slotDamageTotals[slot] : 0L;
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
            if (!weapons[i].Transcendent && weapons[i].Kind == kind && weapons[i].Choice == choice) return true;
        return false;
    }

    public bool CanAcquire(int choice) => CanAcquire(CurrentClass, choice);
    public int EvolvedWeaponCount
    {
        get { int n = 0; for (int i = 0; i < weapons.Count; i++) if (weapons[i].Evolved) n++; return n; }
    }
    public const string GenesisWeaponName = "창세의 원초병기";
    public bool HasAnyTranscendent
    {
        get { for (int i = 0; i < weapons.Count; i++) if (weapons[i].Transcendent) return true; return false; }
    }
    public bool HasGenesisWeapon
    {
        get { for (int i = 0; i < weapons.Count; i++) if (weapons[i].IsGenesis) return true; return false; }
    }
    public bool IsBasicMasteryAwakened { get; private set; }
    public bool CanAwakenBasicMastery
    {
        get
        {
            // Phase 175: Paused to simplify growth paths (4-starter hidden Genesis weapon takes the spotlight; easy to restore later).
            return false;
        }
    }
    public bool AwakenBasicMastery()
    {
        if (!CanAwakenBasicMastery) return false;
        IsBasicMasteryAwakened = true;
        for (int i = 0; i < weapons.Count; i++) weapons[i].AwakenBasicMastery();
        CombatFeedbackFX.PlayEvolutionFanfare();
        CombatFeedbackFX.ShowLightPillar(transform.position, new Color(1f, 0.86f, 0.24f, 1f), false);
        AchievementSystem.Unlock("basic_mastery");
        RefreshWeaponVisuals();
        return true;
    }
    public bool IsPassiveSlotReady => classConfigured && EvolvedWeaponCount >= 3 && weapons.Count == 3 &&
        (PassiveWeaponSystem.Active == null || !PassiveWeaponSystem.Active.HasPassive);
    public int OccupiedSlotCount => weapons.Count + (PassiveWeaponSystem.Active != null && PassiveWeaponSystem.Active.HasPassive ? 1 : 0);

    public bool CanAcquire(SurvivorClassKind kind, int choice)
    {
        if (!classConfigured || WeaponDatabase.Get(kind, choice) == null || OccupiedSlotCount >= MaxWeapons || IsPassiveSlotReady) return false;
        return !IsOwned(kind, choice);
    }

    // Option A replacement rules: once per run after reaching 4 slots; starter (slot 0) and evolved weapons cannot be replaced.
    public bool CanReplaceSlot(int slot)
    {
        if (!classConfigured || IsBasicMasteryAwakened || ReplacementsRemaining <= 0 || weapons.Count < MaxWeapons) return false;
        if (slot < 0 || slot >= weapons.Count) return false;
        return !weapons[slot].Evolved;
    }

    public bool CanOfferReplacement
    {
        get
        {
            if (!classConfigured || CurrentClass == SurvivorClassKind.Monk || ReplacementsRemaining <= 0 || weapons.Count < MaxWeapons) return false;
            for (int i = 0; i < weapons.Count; i++) if (!weapons[i].Evolved) return true;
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

    private struct TranscendRecipe
    {
        public string Name;
        public SurvivorClassKind Kind;
        public int[] Choices;
        public int BaseChoice;
    }

    private static readonly TranscendRecipe[] TranscendRecipes =
    {
        new TranscendRecipe { Name = "종말의 화력포", Kind = SurvivorClassKind.Gunner, Choices = new[] { 0, 3, 4, 5 }, BaseChoice = 4 },
        new TranscendRecipe { Name = "별빛 신기전", Kind = SurvivorClassKind.Archer, Choices = new[] { 0, 2, 3, 5 }, BaseChoice = 5 },
        new TranscendRecipe { Name = "공허의 대현자", Kind = SurvivorClassKind.Mage, Choices = new[] { 0, 2, 4, 5 }, BaseChoice = 5 },
        new TranscendRecipe { Name = "파멸의 성검", Kind = SurvivorClassKind.Knight, Choices = new[] { 0, 2, 4, 5 }, BaseChoice = 4 },
    };

    public string AvailableTranscendenceName() => TryGetTranscendence(out string n, out _, out _, out _) ? n : null;

    public bool HasAllTranscendentComponents()
    {
        if (!classConfigured || HasAnyTranscendent) return false;
        for (int r = 0; r < TranscendRecipes.Length; r++)
        {
            var rec = TranscendRecipes[r];
            if (rec.Kind != CurrentClass) continue;
            bool all = true;
            for (int c = 0; c < rec.Choices.Length; c++)
            {
                bool found = false;
                for (int i = 0; i < weapons.Count; i++)
                {
                    var w = weapons[i];
                    if (w != null && !w.Evolved && w.Kind == rec.Kind && w.Choice == rec.Choices[c]) { found = true; break; }
                }
                if (!found) { all = false; break; }
            }
            if (all) return true;
        }
        return false;
    }

    private bool TryGetGenesisAscension(out int keepSlot, out int[] matchedSlots)
    {
        keepSlot = -1; matchedSlots = null;
        if (CurrentClass == SurvivorClassKind.Monk || HasGenesisWeapon || HasAnyTranscendent || weapons.Count < 4)
            return false;

        SurvivorClassKind[] required = { SurvivorClassKind.Gunner, SurvivorClassKind.Archer, SurvivorClassKind.Mage, SurvivorClassKind.Knight };
        int[] found = new int[4];
        for (int r = 0; r < 4; r++)
        {
            int slotIdx = -1;
            for (int i = 0; i < weapons.Count; i++)
            {
                var w = weapons[i];
                if (w != null && !w.Evolved && !w.Transcendent && w.Kind == required[r] && w.Choice == 0 && w.Rank >= 12)
                {
                    slotIdx = i;
                    break;
                }
            }
            if (slotIdx < 0) return false;
            found[r] = slotIdx;
            if (required[r] == CurrentClass) keepSlot = slotIdx;
        }
        if (keepSlot < 0) keepSlot = found[0];
        matchedSlots = found;
        return true;
    }

    private bool TryGetTranscendence(out string name, out int keepSlot, out int[] matchedSlots, out TranscendRecipe matchedRecipe)
    {
        name = null; keepSlot = -1; matchedSlots = null; matchedRecipe = default;
        if (TryGetGenesisAscension(out keepSlot, out matchedSlots))
        {
            name = GenesisWeaponName;
            matchedRecipe = new TranscendRecipe { Name = GenesisWeaponName, Kind = CurrentClass, Choices = new[] { 0, 0, 0, 0 }, BaseChoice = 0 };
            return true;
        }
        if (IsBasicMasteryAwakened || weapons.Count < 4) return false;
        for (int r = 0; r < TranscendRecipes.Length; r++)
        {
            var rec = TranscendRecipes[r];
            bool alreadyForged = false;
            for (int k = 0; k < weapons.Count; k++)
                if (weapons[k].Transcendent && weapons[k].EvolutionName == rec.Name) { alreadyForged = true; break; }
            if (alreadyForged) continue;

            int[] found = new int[4];
            bool allFound = true;
            int rank5Count = 0;
            int baseIdx = -1;
            for (int c = 0; c < 4; c++)
            {
                int slotIdx = -1;
                for (int i = 0; i < weapons.Count; i++)
                {
                    if (!weapons[i].Evolved && weapons[i].Kind == rec.Kind && weapons[i].Choice == rec.Choices[c])
                    { slotIdx = i; break; }
                }
                if (slotIdx < 0) { allFound = false; break; }
                found[c] = slotIdx;
                if (weapons[slotIdx].Rank >= 6) rank5Count++;
                if (rec.Choices[c] == rec.BaseChoice) baseIdx = slotIdx;
            }
            if (allFound && rank5Count >= 4 && baseIdx >= 0)
            {
                name = rec.Name; keepSlot = baseIdx; matchedSlots = found; matchedRecipe = rec;
                return true;
            }
        }
        return false;
    }

    public bool TranscendWeapon()
    {
        if (!TryGetTranscendence(out string name, out int keepSlot, out int[] slots, out TranscendRecipe rec)) return false;
        var keeper = weapons[keepSlot];
        long totalDmg = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            int s = slots[i];
            totalDmg += slotDamageTotals[s];
            if (s != keepSlot) keeper.AbsorbBestUpgradesFrom(weapons[s]);
        }
        bool isGenesis = name == GenesisWeaponName;
        keeper.UpgradeRank();
        keeper.UpgradeRank();
        if (isGenesis) { keeper.UpgradeRank(); IsBasicMasteryAwakened = false; }
        keeper.Transcend(name);
        EvolutionCodex.Unlock(name);
        if (isGenesis) AchievementSystem.Unlock("genesis_weapon");

        // Remove the other 3 slots in descending index order
        var toRemove = new List<int>(3);
        for (int i = 0; i < slots.Length; i++) if (slots[i] != keepSlot) toRemove.Add(slots[i]);
        toRemove.Sort();
        for (int i = toRemove.Count - 1; i >= 0; i--) weapons.RemoveAt(toRemove[i]);
        System.Array.Clear(slotDamageTotals, 0, slotDamageTotals.Length);
        slotDamageTotals[0] = totalDmg;
        pinnedRepresentativeSlot = -1;

        CombatFeedbackFX.PlayEvolutionFanfare();
        CombatFeedbackFX.ShowLightPillar(transform.position, isGenesis ? new Color(1f, 0.94f, 0.68f, 1f) : new Color(1f, 0.85f, 0.25f, 1f), false);
        if (isGenesis) ClassShotEffect.ShowGenesisCrossBurst(transform.position, 4.4f);
        KnightRecoveryEffect.Show(transform, isGenesis ? 5 : 3, isGenesis ? $"★★★ 창세 각성: {name}!" : $"★★★ 초월 무기 탄생: {name}!");
        RefreshWeaponVisuals();
        return true;
    }

    private static SurvivorClassDefinition DefinitionDefaults(SurvivorClassKind kind) =>
        kind == SurvivorClassKind.Monk ? SurvivorClassDefinition.MonkDefaults() :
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

    public bool HasOwnClassWeapon
    {
        get { foreach (var w in weapons) if (w.Kind == CurrentClass) return true; return false; }
    }

    private static string SynergyEvolutionName(EquippedWeapon primary, EquippedWeapon partner)
    {
        if ((primary.AttackType == WeaponAttackType.Rocket && partner.Kind == SurvivorClassKind.Mage && partner.Choice == 1) ||
            (primary.Kind == SurvivorClassKind.Mage && primary.Choice == 1 && partner.AttackType == WeaponAttackType.Rocket)) return "운석 포격";
        if ((primary.AttackType == WeaponAttackType.PoisonArrow && partner.AttackType == WeaponAttackType.ChainLightning) ||
            (primary.AttackType == WeaponAttackType.ChainLightning && partner.AttackType == WeaponAttackType.PoisonArrow)) return "역병 뇌전";
        if ((primary.AttackType == WeaponAttackType.Reaper && partner.Kind == SurvivorClassKind.Knight && partner.Choice == 1) ||
            (primary.Kind == SurvivorClassKind.Knight && primary.Choice == 1 && partner.AttackType == WeaponAttackType.Reaper)) return "영혼 수확자";
        if ((primary.Kind == SurvivorClassKind.Archer && primary.Choice == 3 && partner.Kind == SurvivorClassKind.Gunner && partner.Choice == 3) ||
            (primary.Kind == SurvivorClassKind.Gunner && primary.Choice == 3 && partner.Kind == SurvivorClassKind.Archer && partner.Choice == 3)) return "폭풍 연발";
        if ((primary.Kind == SurvivorClassKind.Gunner && primary.Choice == 2 && partner.Kind == SurvivorClassKind.Archer && partner.Choice == 2) ||
            (primary.Kind == SurvivorClassKind.Archer && primary.Choice == 2 && partner.Kind == SurvivorClassKind.Gunner && partner.Choice == 2)) return "천공 관통포";
        if ((primary.Kind == SurvivorClassKind.Knight && primary.Choice == 2 && partner.Kind == SurvivorClassKind.Mage && partner.Choice == 1) ||
            (primary.Kind == SurvivorClassKind.Mage && primary.Choice == 1 && partner.Kind == SurvivorClassKind.Knight && partner.Choice == 2)) return "화염 대검";
        if ((primary.Kind == SurvivorClassKind.Gunner && primary.Choice == 1 && partner.Kind == SurvivorClassKind.Archer && partner.Choice == 1) ||
            (primary.Kind == SurvivorClassKind.Archer && primary.Choice == 1 && partner.Kind == SurvivorClassKind.Gunner && partner.Choice == 1)) return "폭풍 산탄포";
        if ((primary.Kind == SurvivorClassKind.Mage && primary.Choice == 2 && partner.Kind == SurvivorClassKind.Mage && partner.Choice == 5) ||
            (primary.Kind == SurvivorClassKind.Mage && primary.Choice == 5 && partner.Kind == SurvivorClassKind.Mage && partner.Choice == 2)) return "성좌 레일건";
        if ((primary.Kind == SurvivorClassKind.Gunner && primary.Choice == 5 && partner.Kind == SurvivorClassKind.Archer && partner.Choice == 5) ||
            (primary.Kind == SurvivorClassKind.Archer && primary.Choice == 5 && partner.Kind == SurvivorClassKind.Gunner && partner.Choice == 5)) return "빙결 화염포";
        if ((primary.Kind == SurvivorClassKind.Knight && primary.Choice == 5 && partner.Kind == SurvivorClassKind.Knight && partner.Choice == 3) ||
            (primary.Kind == SurvivorClassKind.Knight && primary.Choice == 3 && partner.Kind == SurvivorClassKind.Knight && partner.Choice == 5)) return "광전사의 도끼";
        if ((primary.Kind == SurvivorClassKind.Gunner && primary.Choice == 0 && partner.Kind == SurvivorClassKind.Gunner && partner.Choice == 3) ||
            (primary.Kind == SurvivorClassKind.Gunner && primary.Choice == 3 && partner.Kind == SurvivorClassKind.Gunner && partner.Choice == 0)) return "쌍권총 난사";
        if ((primary.Kind == SurvivorClassKind.Archer && primary.Choice == 0 && partner.Kind == SurvivorClassKind.Mage && partner.Choice == 2) ||
            (primary.Kind == SurvivorClassKind.Mage && primary.Choice == 2 && partner.Kind == SurvivorClassKind.Archer && partner.Choice == 0)) return "성광의 활";
        if ((primary.Kind == SurvivorClassKind.Mage && primary.Choice == 0 && partner.Kind == SurvivorClassKind.Mage && partner.Choice == 3) ||
            (primary.Kind == SurvivorClassKind.Mage && primary.Choice == 3 && partner.Kind == SurvivorClassKind.Mage && partner.Choice == 0)) return "비전 폭풍봉";
        if ((primary.Kind == SurvivorClassKind.Knight && primary.Choice == 0 && partner.Kind == SurvivorClassKind.Knight && partner.Choice == 2) ||
            (primary.Kind == SurvivorClassKind.Knight && primary.Choice == 2 && partner.Kind == SurvivorClassKind.Knight && partner.Choice == 0)) return "기사의 성검";
        if ((primary.Kind == SurvivorClassKind.Gunner && primary.Choice == 1 && partner.AttackType == WeaponAttackType.ChainLightning) ||
            (primary.AttackType == WeaponAttackType.ChainLightning && partner.Kind == SurvivorClassKind.Gunner && partner.Choice == 1)) return "뇌전 산탄포";
        if ((primary.AttackType == WeaponAttackType.Reaper && partner.Kind == SurvivorClassKind.Archer && partner.Choice == 5) ||
            (primary.Kind == SurvivorClassKind.Archer && primary.Choice == 5 && partner.AttackType == WeaponAttackType.Reaper)) return "빙결 사신낫";
        if ((primary.Kind == SurvivorClassKind.Gunner && primary.Choice == 2 && partner.Kind == SurvivorClassKind.Mage && partner.Choice == 5) ||
            (primary.Kind == SurvivorClassKind.Mage && primary.Choice == 5 && partner.Kind == SurvivorClassKind.Gunner && partner.Choice == 2)) return "공허 저격포";
        if ((primary.Kind == SurvivorClassKind.Gunner && primary.Choice == 5 && partner.Kind == SurvivorClassKind.Knight && partner.Choice == 5) ||
            (primary.Kind == SurvivorClassKind.Knight && primary.Choice == 5 && partner.Kind == SurvivorClassKind.Gunner && partner.Choice == 5)) return "용암 전투도끼";
        if ((primary.AttackType == WeaponAttackType.PoisonArrow && partner.Kind == SurvivorClassKind.Knight && partner.Choice == 3) ||
            (primary.Kind == SurvivorClassKind.Knight && primary.Choice == 3 && partner.AttackType == WeaponAttackType.PoisonArrow)) return "독침 세검";
        if ((primary.Kind == SurvivorClassKind.Knight && primary.Choice == 1 && partner.Kind == SurvivorClassKind.Mage && partner.Choice == 3) ||
            (primary.Kind == SurvivorClassKind.Mage && primary.Choice == 3 && partner.Kind == SurvivorClassKind.Knight && partner.Choice == 1)) return "비전 발도검";
        if ((primary.Kind == SurvivorClassKind.Gunner && primary.Choice == 0 && partner.AttackType == WeaponAttackType.ChainLightning) ||
            (primary.AttackType == WeaponAttackType.ChainLightning && partner.Kind == SurvivorClassKind.Gunner && partner.Choice == 0)) return "뇌전 쌍발총";
        if ((primary.Kind == SurvivorClassKind.Gunner && primary.Choice == 4 && partner.Kind == SurvivorClassKind.Archer && partner.Choice == 5) ||
            (primary.Kind == SurvivorClassKind.Archer && primary.Choice == 5 && partner.Kind == SurvivorClassKind.Gunner && partner.Choice == 4)) return "서리 유탄포";
        if ((primary.AttackType == WeaponAttackType.PoisonArrow && partner.Kind == SurvivorClassKind.Archer && partner.Choice == 1) ||
            (primary.Kind == SurvivorClassKind.Archer && primary.Choice == 1 && partner.AttackType == WeaponAttackType.PoisonArrow)) return "맹독 폭우궁";
        if ((primary.Kind == SurvivorClassKind.Mage && primary.Choice == 0 && partner.Kind == SurvivorClassKind.Knight && partner.Choice == 0) ||
            (primary.Kind == SurvivorClassKind.Knight && primary.Choice == 0 && partner.Kind == SurvivorClassKind.Mage && partner.Choice == 0)) return "마검 아케인";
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
            if (SynergyEvolutionName(owned, probe) != null)
                return true;
        }
        return false;
    }

    public bool TryGetEvolution(int slot, out string evolutionName, out int partnerSlot)
    {
        evolutionName = null;
        partnerSlot = -1;
        var w = WeaponAt(slot);
        if (IsBasicMasteryAwakened || w == null || w.Rank < 5 || w.Evolved) return false;
        for (int i = 0; i < weapons.Count; i++)
        {
            if (i == slot) continue;
            var other = weapons[i];
            if (other == null || other.Evolved || other.Rank < 3) continue;
            string synergy = SynergyEvolutionName(w, other);
            if (synergy == null) continue;
            bool alreadyForged = false;
            for (int k = 0; k < weapons.Count; k++)
                if (weapons[k].Evolved && weapons[k].EvolutionName == synergy) { alreadyForged = true; break; }
            if (!alreadyForged)
            {
                evolutionName = synergy;
                partnerSlot = i;
                return true;
            }
        }
        return false;
    }

    public string EvolutionFor(int slot) => TryGetEvolution(slot, out string name, out _) ? name : null;

    public string EvolutionPartnerName(int slot) =>
        TryGetEvolution(slot, out _, out int partnerSlot) && partnerSlot >= 0 && partnerSlot < weapons.Count
            ? weapons[partnerSlot].Name : null;

    private static bool IsCanonicalFusionBase(string evolutionName, EquippedWeapon w)
    {
        if (w == null || string.IsNullOrEmpty(evolutionName)) return false;
        switch (evolutionName)
        {
            case "운석 포격": return w.AttackType == WeaponAttackType.Rocket;
            case "영혼 수확자": return w.AttackType == WeaponAttackType.Reaper;
            case "빙결 사신낫": return w.AttackType == WeaponAttackType.Reaper;
            case "화염 대검": return w.Kind == SurvivorClassKind.Knight && w.Choice == 2;
            case "기사의 성검": return w.Kind == SurvivorClassKind.Knight && w.Choice == 2;
            case "광전사의 도끼": return w.Kind == SurvivorClassKind.Knight && w.Choice == 5;
            case "천공 관통포": return w.Kind == SurvivorClassKind.Gunner && w.Choice == 2;
            case "뇌전 산탄포": return w.Kind == SurvivorClassKind.Gunner && w.Choice == 1;
            case "폭풍 산탄포": return w.Kind == SurvivorClassKind.Gunner && w.Choice == 1;
            case "빙결 화염포": return w.Kind == SurvivorClassKind.Gunner && w.Choice == 5;
            case "성광의 활": return w.Kind == SurvivorClassKind.Archer && w.Choice == 0;
            case "성좌 레일건": return w.Kind == SurvivorClassKind.Mage && w.Choice == 5;
            case "쌍권총 난사": return w.Kind == SurvivorClassKind.Gunner && w.Choice == 0;
            case "비전 폭풍봉": return w.Kind == SurvivorClassKind.Mage && w.Choice == 0;
            case "공허 저격포": return w.Kind == SurvivorClassKind.Gunner && w.Choice == 2;
            case "용암 전투도끼": return w.Kind == SurvivorClassKind.Knight && w.Choice == 5;
            case "독침 세검": return w.Kind == SurvivorClassKind.Knight && w.Choice == 3;
            case "비전 발도검": return w.Kind == SurvivorClassKind.Knight && w.Choice == 1;
            case "뇌전 쌍발총": return w.Kind == SurvivorClassKind.Gunner && w.Choice == 0;
            case "서리 유탄포": return w.Kind == SurvivorClassKind.Gunner && w.Choice == 4;
            case "맹독 폭우궁": return w.AttackType == WeaponAttackType.PoisonArrow;
            case "마검 아케인": return w.Kind == SurvivorClassKind.Mage && w.Choice == 0;
            default: return false;
        }
    }

    public bool EvolveWeapon(int slot)
    {
        if (!TryGetEvolution(slot, out string name, out int partnerSlot)) return false;
        int keepSlot = slot;
        int consumeSlot = partnerSlot;
        if (partnerSlot >= 0 && partnerSlot < weapons.Count && partnerSlot != slot &&
            !IsCanonicalFusionBase(name, weapons[slot]) && IsCanonicalFusionBase(name, weapons[partnerSlot]))
        {
            keepSlot = partnerSlot;
            consumeSlot = slot;
        }
        if (consumeSlot >= 0 && consumeSlot < weapons.Count && consumeSlot != keepSlot)
            weapons[keepSlot].AbsorbBestUpgradesFrom(weapons[consumeSlot]);
        weapons[keepSlot].Evolve(name);
        EvolutionCodex.Unlock(name);
        CombatFeedbackFX.PlayEvolutionFanfare();
        if (consumeSlot >= 0 && consumeSlot < weapons.Count && consumeSlot != keepSlot)
        {
            slotDamageTotals[keepSlot] += slotDamageTotals[consumeSlot];
            weapons.RemoveAt(consumeSlot);
            for (int i = consumeSlot; i < MaxWeapons - 1; i++)
                slotDamageTotals[i] = slotDamageTotals[i + 1];
            slotDamageTotals[MaxWeapons - 1] = 0;
            int evolvedSlot = consumeSlot < keepSlot ? keepSlot - 1 : keepSlot;
            if (pinnedRepresentativeSlot == consumeSlot) pinnedRepresentativeSlot = evolvedSlot;
            else if (pinnedRepresentativeSlot > consumeSlot) pinnedRepresentativeSlot--;
            if (pinnedRepresentativeSlot >= weapons.Count) pinnedRepresentativeSlot = Mathf.Max(0, weapons.Count - 1);
        }
        RefreshWeaponVisuals();
        return true;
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
            if (PassiveWeaponSystem.Active != null && PassiveWeaponSystem.Active.HasPassive)
                grandTotal += PassiveWeaponSystem.Active.TotalDamageDealt;
            return grandTotal;
        }
    }

    public string BuildRunSummaryReport()
    {
        long grandTotal = TotalDamageDealt;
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
            if (PassiveWeaponSystem.Active != null && PassiveWeaponSystem.Active.HasPassive)
            {
                var pas = PassiveWeaponSystem.Active;
                long pDmg = pas.TotalDamageDealt;
                string pName = PassiveWeaponSystem.NameOf(pas.CurrentKind);
                if (pDmg > 0)
                {
                    float pct = grandTotal > 0 ? pDmg * 100f / grandTotal : 0f;
                    sb.Append($"\n[패시브] {pName} Lv.{pas.Level} : {CombatNumbers.Format((int)System.Math.Min(int.MaxValue, pDmg))} ({pct:0.#}%)");
                }
                else
                {
                    sb.Append($"\n[패시브] {pName} Lv.{pas.Level} : 보조 효과");
                }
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
        kind == SurvivorClassKind.Gunner ? Mathf.Max(definition.attackInterval, gunnerMinimumInterval) * 1.22f :
        kind == SurvivorClassKind.Archer ? definition.attackInterval + .1f :
        kind == SurvivorClassKind.Mage ? definition.attackInterval * 1.06f : definition.attackInterval;
    public string PacingDescription(SurvivorClassKind kind)
    {
        if (kind == SurvivorClassKind.Monk) return "무기 드롭 없음 · 4종 무술 강화 · Lv.12 극의 개방";
        if (kind == SurvivorClassKind.Knight) return "무기별 3타 연계 · 스킬: 정의의 대검 낙하(잃은 체력 처형)";
        if (kind == SurvivorClassKind.Archer) return "자동 조준 · 관통 사격 · 스킬: 월영 분신 (환영 합동 사격)";
        if (kind == SurvivorClassKind.Mage) return "경험치·시간 충전 · 스킬: 관통 마력 광선";
        return "고유 화기 충전 · R: 과충전(연사·화염·보스 폭딜)";
    }

    private void Awake()
    {
        ActiveInstance = this;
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
        if (proceduralBow != null) Destroy(proceduralBow);
        if (proceduralMagic != null) Destroy(proceduralMagic);
        if (proceduralPunch != null) Destroy(proceduralPunch);
        if (proceduralKick != null) Destroy(proceduralKick);
        if (proceduralChi != null) Destroy(proceduralChi);
    }

    public void RecordSlotDamage(int slot, int dealt)
    {
        if (slot >= 0 && slot < MaxWeapons && dealt > 0) slotDamageTotals[slot] += dealt;
    }

    private void OnDamageAttributed(int slot, int dealt)
    {
        RecordSlotDamage(slot, dealt);
    }

    private void OnEnemyKilled(EnemyChase enemy)
    {
        if (classConfigured) { TotalKills++; if (TotalKills >= 1000) AchievementSystem.Unlock("kills_1000"); }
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
        if (bowShot == null && proceduralBow == null)
        {
            int count = (int)(rate * 0.11f);
            var samples = new float[count];
            var rng = new System.Random(4219);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float twang = Mathf.Exp(-t * 36f) * Mathf.Sin(2f * Mathf.PI * (340f - 1100f * t) * t);
                float air = Mathf.Exp(-t * 24f) * ((float)rng.NextDouble() * 2f - 1f) * Mathf.Min(1f, t / 0.015f);
                samples[i] = 0.28f * twang + 0.16f * air;
            }
            proceduralBow = AudioClip.Create("Procedural Bow", count, 1, rate, false);
            proceduralBow.SetData(samples, 0);
        }
        if (magicShot == null && proceduralMagic == null)
        {
            // Phase 156b: Dark-fantasy arcane cast (downward low-mid resonance + crackling energy whoosh, no cartoon chirp).
            int count = (int)(rate * 0.17f);
            var samples = new float[count];
            var rng = new System.Random(7331);
            float lp = 0f, ph1 = 0f, ph2 = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float f1 = Mathf.Lerp(265f, 105f, Mathf.Min(1f, t / 0.14f));
                ph1 += 2f * Mathf.PI * f1 / rate;
                ph2 += 2f * Mathf.PI * (f1 * 1.498f) / rate; // dark fifth harmonic
                float sub = (Mathf.Sin(ph1) * 0.72f + Mathf.Sin(ph2) * 0.28f) * Mathf.Exp(-t * 17f);
                float raw = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.62f + raw * 0.38f;
                float crackle = (raw - lp) * Mathf.Min(1f, t / 0.008f) * Mathf.Exp(-t * 28f) * 0.34f;
                float whoosh = lp * Mathf.Min(1f, t / 0.018f) * Mathf.Exp(-t * 16f) * 0.32f;
                samples[i] = (float)System.Math.Tanh((sub * 0.42f + crackle + whoosh) * 1.35f) * 0.55f;
            }
            proceduralMagic = AudioClip.Create("Procedural Magic", count, 1, rate, false);
            proceduralMagic.SetData(samples, 0);
        }
        if (proceduralPunch == null)
        {
            int count = (int)(rate * 0.085f);
            var samples = new float[count];
            var rng = new System.Random(5513);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float thump = Mathf.Exp(-t * 48f) * Mathf.Sin(2f * Mathf.PI * (165f - 780f * t) * t);
                float snap = Mathf.Exp(-t * 75f) * ((float)rng.NextDouble() * 2f - 1f);
                samples[i] = 0.44f * thump + 0.20f * snap;
            }
            proceduralPunch = AudioClip.Create("Procedural Punch", count, 1, rate, false);
            proceduralPunch.SetData(samples, 0);
        }
        if (proceduralKick == null)
        {
            int count = (int)(rate * 0.16f);
            var samples = new float[count];
            var rng = new System.Random(6637);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Min(1f, t / 0.02f) * Mathf.Exp(-t * 18f);
                float whoosh = ((float)rng.NextDouble() * 2f - 1f) * 0.26f;
                float thud = Mathf.Exp(-t * 32f) * Mathf.Sin(2f * Mathf.PI * (210f - 620f * t) * t) * 0.36f;
                samples[i] = env * whoosh + thud;
            }
            proceduralKick = AudioClip.Create("Procedural Kick", count, 1, rate, false);
            proceduralKick.SetData(samples, 0);
        }
        if (proceduralChi == null)
        {
            // Phase 156b: Heavy martial-arts shockwave (downward bass air-cannon + wind rush, no cartoon chirp).
            int count = (int)(rate * 0.17f);
            var samples = new float[count];
            var rng = new System.Random(8419);
            float lp = 0f, ph = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float freq = Mathf.Lerp(185f, 58f, Mathf.Min(1f, t / 0.13f));
                ph += 2f * Mathf.PI * freq / rate;
                float boom = Mathf.Sin(ph) * Mathf.Exp(-t * 19f) * 0.52f;
                float raw = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.70f + raw * 0.30f;
                float wind = lp * Mathf.Min(1f, t / 0.025f) * Mathf.Exp(-t * 15f) * 0.45f;
                samples[i] = (float)System.Math.Tanh((boom + wind) * 1.4f) * 0.56f;
            }
            proceduralChi = AudioClip.Create("Procedural Chi", count, 1, rate, false);
            proceduralChi.SetData(samples, 0);
        }
    }

    public void PlayMonkSound(int kind)
    {
        if (audioOut == null) return;
        AudioClip clip = kind == 0 ? proceduralPunch : kind == 1 ? proceduralKick : kind == 2 ? proceduralChi : (explosionBoom != null ? explosionBoom : proceduralBoom);
        if (clip == null) return;
        audioOut.pitch = kind == 0 ? Random.Range(0.92f, 1.12f) : kind == 1 ? Random.Range(0.90f, 1.04f) : Random.Range(0.96f, 1.08f);
        audioOut.PlayOneShot(clip, kind == 0 ? 0.42f : kind == 3 ? 0.56f : 0.46f);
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
        CombatElapsedSeconds = 0f;
        ReplacementsRemaining = MaxReplacementsPerRun;
        IsBasicMasteryAwakened = false;
        RiftRelicSystem.ResetForRun();
        ElementalResonance.ResetForRun();
        var pas = GetComponent<PassiveWeaponSystem>();
        if (pas == null) pas = gameObject.AddComponent<PassiveWeaponSystem>();
        pas.ResetForRun();
        var monk = GetComponent<MonkMartialArts>();
        if (monk == null) monk = gameObject.AddComponent<MonkMartialArts>();
        monk.ResetForRun();
        if (GetComponent<CombatJuiceFX>() == null) gameObject.AddComponent<CombatJuiceFX>();
        var gamble = GetComponent<RiftGamble>(); if (gamble != null) gamble.ResetForRun();
        pinnedRepresentativeSlot = -1;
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
    public float TravelSpeedAfterBonus(EquippedWeapon w, float addedBonus) => Mathf.Max(.1f, w.SpeedAfterBonus(addedBonus) * Mathf.Clamp(projectileSpeedMultiplier, .25f, 1.5f));
    public float IntervalFor(EquippedWeapon w) => w.Interval * (skills != null && w.Kind == CurrentClass ? skills.AttackIntervalScale : 1f) * FieldPowerupState.AttackIntervalScale * PassiveWeaponSystem.AttackIntervalScale * PlayerFrostStatus.AttackIntervalScale * EndlessHazardDirector.PlayerAttackIntervalScale;

    private void SwingSword(EquippedWeapon w, int slot, Vector2 direction, bool finisher = false)
    {
        if (weaponVisual != null) weaponVisual.FireSlot(slot, direction);
        PlayMeleeSlash(w.AttackType == WeaponAttackType.Reaper || finisher);
        var hitRoll = w.RollHit();
        int rolledDamage = hitRoll.Amount;
        float reach = w.MeleeReach * (w.Kind == SurvivorClassKind.Knight ? 1.15f : 1f) * (skills != null && w.Kind == CurrentClass ? skills.KnightMeleeReachScale : 1f);
        if (w.AttackType == WeaponAttackType.Reaper || (w.Evolved && (w.EvolutionName == "광전사의 도끼" || w.EvolutionName == "빙결 사신낫" || w.EvolutionName == "파멸의 성검" || w.EvolutionName == "용암 전투도끼" || w.EvolutionName == "독침 세검")))
        {
            bool ruinSword = w.Transcendent && w.EvolutionName == "파멸의 성검";
            bool frostScythe = w.Evolved && w.EvolutionName == "빙결 사신낫";
            bool lavaAxe = w.Evolved && w.EvolutionName == "용암 전투도끼";
            bool venomRapier = w.Evolved && w.EvolutionName == "독침 세검";
            bool heal = w.Evolved && (w.EvolutionName == "영혼 수확자" || w.EvolutionName == "광전사의 도끼" || frostScythe || ruinSword || venomRapier);
            Color c = ruinSword ? new Color(1f, 0.34f, 0.22f)
                : frostScythe ? new Color(0.45f, 0.92f, 1f)
                : lavaAxe ? new Color(1f, 0.34f, 0.08f)
                : venomRapier ? new Color(0.32f, 1f, 0.42f)
                : w.EvolutionName == "광전사의 도끼" ? new Color(1f, 0.58f, 0.22f)
                : w.BasicMastery ? new Color(1f, 0.86f, 0.24f)
                : w.Evolved ? new Color(0.75f, 0.45f, 1f) : new Color(0.55f, 1f, 0.72f);
            PlayerMeleeSwing.Spawn(transform, direction, reach, 360f, rolledDamage, w.SustainWindow, 0, slot, c, heal);
            if ((w.Evolved || w.BasicMastery) && !ruinSword)
            {
                ClassShotEffect.ShowSlashHit(transform.position + (Vector3)(direction * (reach * 0.55f)), c, 0.85f);
                string meleeRingRes = frostScythe ? "EvolvedFrostScythe"
                    : lavaAxe ? "EvolvedLavaAxe"
                    : venomRapier ? "EvolvedVenomRapier"
                    : w.EvolutionName == "광전사의 도끼" ? "EvolvedBerserkerAxe"
                    : w.EvolutionName == "영혼 수확자" ? "EvolvedSoulReaper"
                    : null;
                if (!string.IsNullOrEmpty(meleeRingRes))
                    ClassShotEffect.ShowEvolvedMeleeRing(transform.position, reach * 1.12f, meleeRingRes);
            }
            if (ruinSword)
            {
                ClassShotEffect.ShowRuinSlashRing(transform.position, reach * 1.18f);
                ClassShotEffect.ShowExplosion(transform.position, reach * 1.10f, new Color(1f, 0.82f, 0.24f, 0.42f));
                int blastDmg = Mathf.Max(200, Mathf.CeilToInt(rolledDamage * 0.75f));
                float blastRad = 2.15f * Mathf.Clamp(w.Size, 1f, 2f);
                Vector2[] dirs = { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
                for (int d = 0; d < 4; d++)
                {
                    Vector3 bp = transform.position + (Vector3)(dirs[d] * (reach * 0.65f));
                    ClassShotEffect.ShowSlashHit(bp, new Color(1f, 0.82f, 0.25f), 1.15f);
                    ClassShotEffect.ShowExplosion(bp, blastRad * 0.85f, new Color(1f, 0.72f, 0.20f, 0.82f));
                    EnemySpatialGrid.QueryCircle(bp, blastRad, targets);
                    for (int i = 0; i < targets.Count; i++)
                    {
                        var foe = targets[i];
                        if (foe != null && foe.IsAlive) foe.TakeDamage(blastDmg, 0, DamageVisualKind.Heavy, slot);
                    }
                }
            }
            if (frostScythe)
            {
                EnemySpatialGrid.QueryCircle(transform.position, reach * 1.05f, targets);
                for (int i = 0; i < targets.Count; i++)
                {
                    var foe = targets[i];
                    if (foe != null && foe.IsAlive)
                        foe.ApplyKnockback((Vector2)(foe.transform.position - transform.position), 4.6f, 0.08f);
                }
            }
            if (lavaAxe)
            {
                float lavaRad = 2.0f * Mathf.Clamp(w.Size, 0.9f, 1.9f);
                int lavaDmg = Mathf.Max(100, Mathf.CeilToInt(rolledDamage * 0.65f));
                Vector3 lp = transform.position + (Vector3)(direction * (reach * 0.60f));
                ClassShotEffect.ShowExplosion(lp, lavaRad, new Color(1f, 0.38f, 0.10f, 0.88f));
                EnemySpatialGrid.QueryCircle(lp, lavaRad, targets);
                for (int i = 0; i < targets.Count; i++)
                {
                    var foe = targets[i];
                    if (foe != null && foe.IsAlive) foe.TakeDamage(lavaDmg, 0, DamageVisualKind.Heavy, slot);
                }
            }
            if (venomRapier)
            {
                float venomRad = reach * 1.05f;
                int venomDmg = Mathf.Max(80, Mathf.CeilToInt(rolledDamage * 0.42f));
                EnemySpatialGrid.QueryCircle(transform.position, venomRad, targets);
                for (int i = 0; i < targets.Count; i++)
                {
                    var foe = targets[i];
                    if (foe != null && foe.IsAlive) foe.TakeDamage(venomDmg, 0, DamageVisualKind.Normal, slot);
                }
            }
            return;
        }
        if (w.Evolved && (w.EvolutionName == "화염 대검" || w.EvolutionName == "기사의 성검" || w.EvolutionName == "비전 발도검"))
        {
            bool holy = w.EvolutionName == "기사의 성검";
            bool arcaneKatana = w.EvolutionName == "비전 발도검";
            Vector3 flameCenter = transform.position + (Vector3)direction * (reach * 0.72f);
            float flameRadius = (holy ? 2.15f : 1.85f) * Mathf.Clamp(w.Size, 0.9f, 1.8f);
            int flameDmg = Mathf.Max(100, Mathf.CeilToInt(rolledDamage * (holy ? 0.72f : 0.65f)));
            ClassShotEffect.ShowEvolvedMeleeArc(transform.position, direction, reach * 1.18f, holy ? "EvolvedHolySword" : arcaneKatana ? "EvolvedArcaneKatana" : "EvolvedFlameGreatsword");
            ClassShotEffect.ShowExplosion(flameCenter, flameRadius, holy ? new Color(1f, 0.92f, 0.42f, 0.92f) : arcaneKatana ? new Color(0.72f, 0.44f, 1f, 0.92f) : new Color(1f, 0.45f, 0.14f, 0.92f));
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
        Color? slashTint = w.BasicMastery ? new Color(1f, 0.86f, 0.24f) : (Color?)null;
        PlayerMeleeSwing.Spawn(transform, direction, reach, arc,
            finisher ? CombatNumbers.LegacyCeil(rolledDamage, 1.5f) : rolledDamage, w.SustainWindow, hitRoll.CriticalTier, slot, slashTint);
        if (w.BasicMastery)
            ClassShotEffect.ShowSlashHit(transform.position + (Vector3)(direction * (reach * 0.55f)), new Color(1f, 0.86f, 0.24f), 0.85f);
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
        if (WaveSpawner.Active == null || WaveSpawner.Active.IsCombatActive)
            CombatElapsedSeconds += Time.deltaTime;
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
        float range = w.IsGenesis ? w.Range
            : w.Kind == SurvivorClassKind.Monk ? (MonkMartialArts.Active != null ? MonkMartialArts.Active.CurrentFistReach : w.Range)
            : w.Kind == SurvivorClassKind.Knight ? w.MeleeReach : w.Range;
        if (w.Kind == SurvivorClassKind.Knight && w.Choice == 3 && w.ThrustLevel > 0 && (w.Sequence + 1) % 3 == 0)
            range *= 1.6f + .2f * w.ThrustLevel;
        CollectTargets(range);
        if (targets.Count == 0) { w.Timer = .06f; return; }
        Vector2 direction = w.Kind == SurvivorClassKind.Archer
            ? ArcherTargeting.Choose(transform.position, targets, w) : DirectionTo(targets[0]);
        if (w.IsGenesis)
        {
            FireGenesisWeapon(w, slot, direction);
        }
        else if (w.Kind == SurvivorClassKind.Monk)
        {
            if (MonkMartialArts.Active != null) MonkMartialArts.Active.PerformFistAttack(direction);
            PlayMonkSound(0);
        }
        else if (w.Kind == SurvivorClassKind.Knight)
        {
            w.ComboDirection = direction; w.Sequence++;
            w.SustainWindow = sustain != null && CurrentClass == SurvivorClassKind.Knight ? sustain.NewAttack() : null;
            SwingSword(w, slot, direction, w.Sequence % 3 == 0);
            w.ComboLeft = w.Spread; w.ComboTimer = Mathf.Min(.12f, IntervalFor(w) * .35f / Mathf.Max(1, w.Spread));
        }
        else if (w.AttackType == WeaponAttackType.ChainLightning)
        {
            if (weaponVisual != null) weaponVisual.FireSlot(slot, direction);
            var charge = skills != null && (w.Kind == CurrentClass || !HasOwnClassWeapon) ? skills.NewRangedAttack(w.Interval, w.ChainTargets) : null;
            ClassShotEffect.ShowMuzzleFlash(transform.position, direction, w.Kind, w.AttackType);
            WeaponSpecialAttacks.Lightning(transform.position, targets[0], w, charge, slot);
            PlayShot(.28f, w.Kind, w.AttackType);
        }
        else if (w.Transcendent && (w.EvolutionName == "종말의 화력포" || w.EvolutionName == "별빛 신기전" || w.EvolutionName == "공허의 대현자"))
        {
            FireTranscendentRanged(w, slot, direction);
        }
        else
        {
            if (weaponVisual != null) weaponVisual.FireSlot(slot, direction);
            bool overcharged = skills != null && skills.IsGunnerOvercharged && w.Kind == SurvivorClassKind.Gunner;
            int shotCount = w.Projectiles + (overcharged ? 1 : 0);
            int pierceHits = overcharged ? Mathf.Max(2, w.Piercing) : w.Piercing;
            var window = skills != null && (w.Kind == CurrentClass || !HasOwnClassWeapon) ? skills.NewRangedAttack(w.Interval, shotCount) : null;
            bool closeSpread = (w.Kind == SurvivorClassKind.Gunner && w.Choice == 1) || (w.Kind == SurvivorClassKind.Archer && w.Choice == 1);
            VolleyHitTracker tracker = shotCount > 1 ? VolleyHitTracker.Rent(closeSpread, shotCount) : null;
            for (int i = 0; i < shotCount; i++)
            {
                var roll = w.RollHit();
                SpawnProjectile(w, slot, Quaternion.Euler(0, 0, ArcherTargeting.FanOffset(i, shotCount, w)) * (Vector3)direction,
                    roll, pierceHits, window, tracker, overcharged);
            }
            ClassShotEffect.ShowMuzzleFlash(transform.position, direction, w.Kind, w.AttackType);
            PlayShot(.32f, w.Kind, w.AttackType);
        }
        RiftRelicSystem.OnWeaponAttack(transform, direction, w, slot);
        w.Timer += IntervalFor(w);
    }

    private void FireTranscendentRanged(EquippedWeapon w, int slot, Vector2 direction)
    {
        if (weaponVisual != null) weaponVisual.FireSlot(slot, direction);
        Vector2 forward = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        Vector2 perp = new Vector2(-forward.y, forward.x);

        if (w.EvolutionName == "종말의 화력포")
        {
            // Apocalypse Homing Missile Pod: lateral pod-eject curving into distinct targets (all converge on solo boss).
            bool overcharged = skills != null && skills.IsGunnerOvercharged;
            int shotCount = w.Projectiles + (overcharged ? 1 : 0);
            int pierceHits = overcharged ? Mathf.Max(2, w.Piercing) : w.Piercing;
            var window = skills != null && (w.Kind == CurrentClass || !HasOwnClassWeapon) ? skills.NewRangedAttack(w.Interval, shotCount) : null;
            VolleyHitTracker tracker = shotCount > 1 ? VolleyHitTracker.Rent(true, shotCount) : null;
            for (int i = 0; i < shotCount; i++)
            {
                float side = (i % 2 == 0) ? 1f : -1f;
                int tier = i / 2;
                float ejectDeg = side * Mathf.Min(82f, 28f + tier * 18f);
                Vector2 ejectDir = (Vector2)(Quaternion.Euler(0f, 0f, ejectDeg) * (Vector3)forward);
                Vector3 spawnPos = transform.position + (Vector3)(perp * (side * Mathf.Min(0.46f, 0.16f + tier * 0.10f)));
                EnemyChase assigned = targets.Count > 0 ? targets[i % targets.Count] : null;
                var roll = w.RollHit();
                var bullet = SpawnProjectile(w, slot, ejectDir, roll, pierceHits, window, tracker, overcharged, spawnPos);
                if (bullet != null) bullet.ConfigureHomingMissile(assigned, 440f);
            }
            ClassShotEffect.ShowMuzzleFlash(transform.position, forward, w.Kind, WeaponAttackType.Rocket);
            PlayShot(.34f, w.Kind, WeaponAttackType.Rocket);
            return;
        }

        if (w.EvolutionName == "별빛 신기전")
        {
            // Starlight Hwacha Parallel Wall: zero-fan parallel chevron wall with supersonic rail acceleration.
            int shotCount = w.Projectiles;
            int pierceHits = w.Piercing;
            var window = skills != null && (w.Kind == CurrentClass || !HasOwnClassWeapon) ? skills.NewRangedAttack(w.Interval, shotCount) : null;
            VolleyHitTracker tracker = shotCount > 1 ? VolleyHitTracker.Rent(true, shotCount) : null;
            float spacing = shotCount <= 1 ? 0f : Mathf.Clamp(3.4f / (shotCount - 1), 0.34f, 0.50f);
            float halfSpan = spacing * (shotCount - 1) * 0.5f;
            for (int i = 0; i < shotCount; i++)
            {
                float lateral = -halfSpan + i * spacing;
                Vector3 spawnPos = transform.position + (Vector3)(perp * lateral + forward * (-Mathf.Abs(lateral) * 0.18f));
                var roll = w.RollHit();
                var bullet = SpawnProjectile(w, slot, forward, roll, pierceHits, window, tracker, false, spawnPos);
                if (bullet != null) bullet.ConfigureAcceleratingRail();
            }
            ClassShotEffect.ShowMuzzleFlash(transform.position, forward, w.Kind, w.AttackType);
            PlayShot(.32f, w.Kind, w.AttackType);
            return;
        }

        // 공허의 대현자: 360° rotating curved spiral galaxy orbs + 2 boss-focusing curved orbs when a boss is in range.
        w.Sequence++;
        int orbCount = w.Projectiles;
        int orbPierce = w.Piercing;
        var orbWindow = skills != null && (w.Kind == CurrentClass || !HasOwnClassWeapon) ? skills.NewRangedAttack(w.Interval, orbCount) : null;
        VolleyHitTracker orbTracker = orbCount > 1 ? VolleyHitTracker.Rent(true, orbCount) : null;
        EnemyChase bossTarget = null;
        for (int k = 0; k < targets.Count; k++)
            if (targets[k] != null && targets[k].IsAlive && targets[k].IsBoss) { bossTarget = targets[k]; break; }
        int bossLockCount = (bossTarget != null && orbCount >= 4) ? 2 : 0;
        int spiralCount = Mathf.Max(1, orbCount - bossLockCount);
        float baseAngle = (w.Sequence * 24f) % 360f;
        for (int i = 0; i < spiralCount; i++)
        {
            float deg = baseAngle + (360f * i / spiralCount);
            Vector2 orbDir = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
            Vector3 spawnPos = transform.position + (Vector3)(orbDir * 0.36f);
            var roll = w.RollHit();
            var bullet = SpawnProjectile(w, slot, orbDir, roll, orbPierce, orbWindow, orbTracker, false, spawnPos);
            if (bullet != null) bullet.ConfigureSpiralOrbit(34f);
        }
        if (bossLockCount > 0 && bossTarget != null)
        {
            Vector2 toBoss = DirectionTo(bossTarget);
            for (int b = 0; b < bossLockCount; b++)
            {
                float flankDeg = b == 0 ? 18f : -18f;
                Vector2 flankDir = (Vector2)(Quaternion.Euler(0f, 0f, flankDeg) * (Vector3)toBoss);
                var roll = w.RollHit();
                var bullet = SpawnProjectile(w, slot, flankDir, roll, orbPierce, orbWindow, orbTracker, false, transform.position + (Vector3)(flankDir * 0.30f));
                if (bullet != null) bullet.ConfigureHomingMissile(bossTarget, 340f);
            }
        }
        ClassShotEffect.ShowMuzzleFlash(transform.position, forward, w.Kind, w.AttackType);
        PlayShot(.32f, w.Kind, w.AttackType);
    }

    private void FireGenesisWeapon(EquippedWeapon w, int slot, Vector2 direction)
    {
        w.Sequence++;
        if (weaponVisual != null) weaponVisual.FireSlot(slot, direction);

        // 1) Main ranged fan (Gunner + Archer fusion): crisp platinum-gold piercing Genesis lances
        bool overcharged = skills != null && skills.IsGunnerOvercharged;
        int shotCount = Mathf.Min(11, w.Projectiles + (overcharged ? 1 : 0));
        int pierceHits = w.Piercing;
        var window = skills != null ? skills.NewRangedAttack(w.Interval, shotCount) : null;
        VolleyHitTracker tracker = shotCount > 1 ? VolleyHitTracker.Rent(false, shotCount) : null;
        for (int i = 0; i < shotCount; i++)
        {
            var roll = w.RollHit();
            SpawnProjectile(w, slot, Quaternion.Euler(0, 0, ArcherTargeting.FanOffset(i, shotCount, w)) * (Vector3)direction,
                roll, pierceHits, window, tracker, overcharged);
        }
        PlayShot(.30f, SurvivorClassKind.Archer, WeaponAttackType.Projectile);

        // 2) Alternating class essences so VFX stay ultra-crisp and never stack into visual soup:
        // Odd beats: Knight 360° platinum-gold crescent sweep (+ heal on kill)
        if ((w.Sequence & 1) == 1)
        {
            var slashRoll = w.RollHit();
            float reach = Mathf.Max(3.6f, w.MeleeReach * 0.92f);
            w.SustainWindow = sustain != null && CurrentClass == SurvivorClassKind.Knight ? sustain.NewAttack() : null;
            PlayerMeleeSwing.Spawn(transform, direction, reach, 360f, slashRoll.Amount, w.SustainWindow, slashRoll.CriticalTier, slot, new Color(0.72f, 0.94f, 1f), true);
            PlayMeleeSlash(true);
        }
        else
        {
            // Even beats: Mage homing astral strike + clean 4-target chain lightning
            EnemyChase focus = targets.Count > 0 ? targets[0] : null;
            if (focus != null && focus.IsAlive)
            {
                var arcRoll = w.RollHit();
                int arcDmg = Mathf.Max(150, Mathf.CeilToInt(arcRoll.Amount * 0.78f));
                WeaponSpecialAttacks.MiniArc(focus.transform.position, focus, arcDmg, slot, 4, 4.8f);
            }
        }

        // 3) Every 4th beat: Signature "Genesis Resonance" (4-color starburst cross + single thin ring)
        if (w.Sequence % 4 == 0 && targets.Count > 0 && targets[0] != null)
        {
            Vector3 center = targets[0].transform.position;
            float rad = 3.6f * Mathf.Clamp(w.Size * 0.72f, 0.95f, 1.55f);
            ClassShotEffect.ShowGenesisCrossBurst(center, rad);
            var burstRoll = w.RollHit();
            int baseBurst = Mathf.Max(300, Mathf.CeilToInt(burstRoll.Amount * 2.20f));
            EnemySpatialGrid.QueryCircle(center, rad, targets);
            for (int i = 0; i < targets.Count; i++)
            {
                var foe = targets[i];
                if (foe == null || !foe.IsAlive) continue;
                int dmg = foe.IsBoss ? Mathf.CeilToInt(baseBurst * 1.75f) : baseBurst;
                foe.TakeDamage(dmg, burstRoll.CriticalTier, DamageVisualKind.Heavy, slot);
            }
        }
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

    private Bullet SpawnProjectile(EquippedWeapon w, int slot, Vector2 direction, DamageRoll roll, int hits,
        ClassSkillController.HitWindow window, VolleyHitTracker tracker = null, bool skillShot = false, Vector3? customOrigin = null)
    {
        if (bulletPrefab == null) return null;
        var bullet = ObjectPool.RentBullet(bulletPrefab, customOrigin ?? transform.position);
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
            // Keep full hit-radius growth, but cap visual sprite scale so late-game Caliber + Size never obscures boss telegraphs.
            float visScale = Mathf.Min((1f + .16f * w.Caliber) * Mathf.Min(w.Size, 1.55f), 2.15f);
            bullet.transform.localScale *= visScale;
            bullet.SetHitRadius((.22f + .09f * w.Caliber) * w.Size);
        }
        else
        {
            bullet.transform.localScale *= Mathf.Min(w.Size, 1.65f);
            bullet.SetHitRadius((w.Kind == SurvivorClassKind.Archer ? .24f : .30f) * w.Size);
        }
        bullet.SetChargeWindow(window); bullet.Launch(direction, hits);
        if (skillShot && w.Kind == SurvivorClassKind.Gunner)
        {
            int ocTier = skills != null ? skills.UltimateTier : 1;
            bullet.SetOverchargeTier(ocTier);
            if (!w.Transcendent) bullet.transform.localScale *= 1.08f;
        }
        if (w.Evolved)
        {
            Color evCol;
            int col = -1, row = -1;
            float sz = 1.18f;
            bool spin = false;
            string resSprite = null;
            Bullet.CustomProjectileShape fallbackShape = Bullet.CustomProjectileShape.SkyPiercer;
            switch (w.EvolutionName)
            {
                case "운석 포격": evCol = new Color(1f, 0.46f, 0.12f); resSprite = "EvolvedMeteorRock"; sz = 1.48f; spin = true; break;
                case "역병 뇌전": evCol = new Color(0.48f, 1f, 0.42f); resSprite = "EvolvedVenomThunder"; sz = 1.46f; break;
                case "폭풍 연발": evCol = new Color(0.28f, 0.94f, 1f); resSprite = "EvolvedStormVolley"; sz = 1.38f; break;
                case "천공 관통포": evCol = new Color(0.55f, 0.88f, 1f); resSprite = "EvolvedSkyPiercer"; sz = 1.50f; break;
                case "폭풍 산탄포": evCol = new Color(0.36f, 0.72f, 1f); resSprite = "EvolvedStormShotgun"; sz = 1.26f; break;
                case "성좌 레일건": evCol = new Color(0.76f, 0.45f, 1f); resSprite = "EvolvedStarRailgun"; sz = 1.52f; break;
                case "공허 저격포": evCol = new Color(0.68f, 0.36f, 1f); resSprite = "EvolvedVoidSniper"; sz = 1.50f; break;
                case "빙결 화염포": evCol = new Color(0.48f, 0.88f, 1f); resSprite = "EvolvedFrostFireOrb"; sz = 1.44f; spin = true; break;
                case "쌍권총 난사": evCol = new Color(1f, 0.86f, 0.28f); resSprite = "EvolvedTwinPistols"; sz = 1.24f; break;
                case "성광의 활": evCol = new Color(1f, 0.94f, 0.52f); resSprite = "EvolvedHolyArrow"; sz = 1.42f; break;
                case "비전 폭풍봉": evCol = new Color(0.84f, 0.50f, 1f); resSprite = "EvolvedArcaneStormWave"; sz = 1.38f; break;
                case "뇌전 산탄포": evCol = new Color(1f, 0.94f, 0.30f); resSprite = "EvolvedLightningShotgun"; sz = 1.26f; break;
                case "뇌전 쌍발총": evCol = new Color(1f, 0.94f, 0.34f); resSprite = "EvolvedLightningTwin"; sz = 1.26f; break;
                case "서리 유탄포": evCol = new Color(0.42f, 0.92f, 1f); resSprite = "EvolvedFrostGrenade"; sz = 1.42f; break;
                case "맹독 폭우궁": evCol = new Color(0.36f, 1f, 0.44f); resSprite = "EvolvedVenomRainArrow"; sz = 1.38f; break;
                case "마검 아케인": evCol = new Color(0.84f, 0.46f, 1f); resSprite = "EvolvedArcaneBlade"; sz = 1.46f; break;
                case "종말의 화력포":
                    evCol = new Color(1f, 0.34f, 0.12f); resSprite = "TranscendApocalypseMissile"; sz = 1.62f;
                    if (skillShot && w.Kind == SurvivorClassKind.Gunner)
                        bullet.SetOverchargeTier(skills != null ? skills.UltimateTier : 1);
                    break;
                case "별빛 신기전": evCol = new Color(0.38f, 1f, 0.84f); resSprite = "TranscendStarlightArrow"; sz = 1.56f; break;
                case "공허의 대현자": evCol = new Color(0.86f, 0.40f, 1f); resSprite = "TranscendVoidOrb"; sz = 1.52f; spin = true; break;
                case "창세의 원초병기":
                    evCol = new Color(0.62f, 0.94f, 1f); col = -2; sz = 1.68f;
                    if (skillShot && w.Kind == SurvivorClassKind.Gunner)
                        bullet.SetOverchargeTier(skills != null ? skills.UltimateTier : 1);
                    break;
                default: evCol = new Color(0.5f, 0.95f, 1f); col = 2; row = 0; sz = 1.22f; break;
            }
            if (col == -2) bullet.SetGenesisLanceSprite(sz);
            else if (!string.IsNullOrEmpty(resSprite)) bullet.SetResourceSprite(resSprite, sz, Color.white, spin);
            else if (col >= 0) bullet.SetAtlasSprite(col, row, sz, Color.Lerp(Color.white, evCol, 0.22f), spin);
            else bullet.SetCustomShape(fallbackShape, Color.white, spin);
            bullet.SetVisualTier(w.Transcendent ? 2 : 1, evCol, w.Transcendent && string.IsNullOrEmpty(resSprite));
        }
        else
        {
            if (skillShot && w.Kind == SurvivorClassKind.Gunner)
            {
                int ocTier = skills != null ? skills.UltimateTier : 1;
                bullet.SetAtlasSprite(0, 0, 1.08f, ocTier >= 2 ? new Color(1f, 0.90f, 0.48f, 0.85f) : new Color(1f, 0.72f, 0.38f, 0.85f));
            }
            else if (skillShot && w.Kind == SurvivorClassKind.Archer)
            {
                bullet.SetAtlasSprite(3, 1, 1.18f, new Color(0.65f, 1f, 0.92f));
            }
            else
            {
                ApplyBaseProjectileArt(bullet, w);
            }
            if (w.BasicMastery)
                bullet.SetVisualTier(1, new Color(1f, 0.86f, 0.24f), false);
        }
        return bullet;
    }

    public static void SpawnRelicSubBolt(Vector3 origin, Vector2 dir, int damage, int weaponSlot, Color tint, int atlasCol, int atlasRow, float size, int pierce, float range, float speed)
    {
        var inst = ActiveInstance;
        if (inst == null || inst.bulletPrefab == null) return;
        var bullet = ObjectPool.RentBullet(inst.bulletPrefab, origin);
        bullet.SetRelicSubShot(true);
        bullet.SetDamageVisual(DamageVisualKind.Normal);
        bullet.SetWeaponSlot(weaponSlot);
        bullet.SetDamage(Mathf.Max(1, damage));
        bullet.ConfigureClass(SurvivorClassKind.Archer, speed, 0f, range / Mathf.Max(0.1f, speed));
        bullet.SetMaxTravelDistance(range);
        bullet.SetHitRadius(0.30f);
        bullet.Launch(dir, Mathf.Max(1, pierce));
        bullet.SetAtlasSprite(atlasCol, atlasRow, size, tint);
    }

    private static void ApplyBaseProjectileArt(Bullet bullet, EquippedWeapon w)
    {
        if (w.Kind == SurvivorClassKind.Gunner)
        {
            switch (w.Choice)
            {
                case 1: bullet.SetAtlasSprite(1, 0, 0.92f, Color.white); break; // 샷건: 각진 산탄 파편
                case 2: bullet.SetAtlasSprite(2, 0, 1.32f, Color.white); break; // 저격총: 레일 창
                case 4: bullet.SetAtlasSprite(3, 0, 1.26f, Color.white); break; // 로켓 발사기: 미사일
                case 5: bullet.SetResourceSprite("BaseGunnerFlameShell", 1.30f, Color.white); break; // 화염탄 발사기: 전용 기계식 소이 포탄
                default: bullet.SetAtlasSprite(0, 0, 0.94f, Color.white); break; // 권총/기관총: 황금 탄두
            }
        }
        else if (w.Kind == SurvivorClassKind.Archer)
        {
            switch (w.Choice)
            {
                case 2: bullet.SetAtlasSprite(1, 1, 1.24f, Color.white); break; // 장궁: 묵직한 강철 장화살
                case 4: bullet.SetAtlasSprite(2, 1, 1.06f, Color.white); break; // 맹독궁: 독침 화살
                case 5: bullet.SetAtlasSprite(3, 1, 1.10f, Color.white); break; // 빙결궁: 얼음 화살
                default: bullet.SetAtlasSprite(0, 1, 1.00f, Color.white); break; // 활/산탄궁/속사궁: 깃털 화살
            }
        }
        else if (w.Kind == SurvivorClassKind.Mage)
        {
            switch (w.Choice)
            {
                case 1: bullet.SetAtlasSprite(0, 2, 1.18f, Color.white); break; // 폭렬 마법: 화염구 혜성
                case 2: bullet.SetAtlasSprite(1, 2, 1.24f, Color.white); break; // 집중 마력탄: 푸른 마력 창
                case 5: bullet.SetAtlasSprite(3, 2, 1.26f, Color.white, true); break; // 성좌 구체: 별빛 섬광체
                default: bullet.SetAtlasSprite(2, 2, 1.00f, Color.white); break; // 지팡이/마력 연사: 초승달 마력파
            }
        }
        else if (w.Build != null)
        {
            bullet.SetBuildTint(w.Build.color, w.IsLance);
        }
    }

    private void PlayShot(float volume, SurvivorClassKind? weaponKind = null, WeaponAttackType attackType = WeaponAttackType.Projectile)
    {
        if (audioOut == null || Time.unscaledTime - lastShotSoundAt < 0.045f) return;
        lastShotSoundAt = Time.unscaledTime;
        var kind = weaponKind ?? CurrentClass;
        AudioClip clip = attackType == WeaponAttackType.Rocket
            ? (explosionBoom != null ? explosionBoom : proceduralBoom)
            : kind == SurvivorClassKind.Archer ? (bowShot != null ? bowShot : proceduralBow)
            : kind == SurvivorClassKind.Mage ? (magicShot != null ? magicShot : proceduralMagic) : gunShot;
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
        var w = SkillWeapon;
        float searchRange = w != null ? Mathf.Max(w.Range, 14f) : 14f;
        CollectTargets(searchRange); return targets.Count > 0 ? targets[0] : null;
    }

    public void CastArcherArrowStorm()
    {
        if (!classConfigured || CurrentClass != SurvivorClassKind.Archer ||
            (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        var w = SkillWeapon;
        if (w == null) return;
        int slot = Mathf.Max(0, weapons.IndexOf(w));
        int tier = skills != null ? skills.UltimateTier : 1;

        EnemySpatialGrid.QueryCircle(transform.position, 11.5f, targets);
        Vector3 impact = transform.position + (Vector3)(facing != null ? facing.Direction : Vector2.right) * 4.0f;
        float bestScore = -1f;
        int cap = Mathf.Min(targets.Count, 24);
        for (int i = 0; i < cap; i++)
        {
            var cand = targets[i];
            if (cand == null || !cand.IsAlive) continue;
            float score = cand.IsBoss ? 6f : 1f;
            for (int j = 0; j < targets.Count; j++)
            {
                var other = targets[j];
                if (other == null || other == cand || !other.IsAlive) continue;
                if (Vector2.Distance(cand.transform.position, other.transform.position) <= 4.0f)
                    score += other.IsBoss ? 4f : 1f;
            }
            if (score > bestScore) { bestScore = score; impact = cand.transform.position; }
        }

        Vector2 dir = ((Vector2)(impact - transform.position));
        if (dir.sqrMagnitude < 0.04f) dir = facing != null ? facing.Direction : Vector2.right;
        else dir.Normalize();
        if (weaponVisual != null) weaponVisual.FireSlot(slot, dir);
        float dur = skills != null ? skills.EffectiveArcherDuration : 5.0f;
        ClassShotEffect.ShowExplosion(transform.position, 2.0f, new Color(0.40f, 1f, 0.84f, 0.72f));
        PlayShot(.55f, SurvivorClassKind.Archer, WeaponAttackType.Projectile);
        ArcherMoonPhantoms.Activate(this, tier, dur);
    }

    public void FireMoonPhantomArrow(Vector3 origin, int tier, bool isFinisher)
    {
        if (!classConfigured || CurrentClass != SurvivorClassKind.Archer || bulletPrefab == null ||
            (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        var w = SkillWeapon;
        if (w == null) return;
        int slot = Mathf.Max(0, weapons.IndexOf(w));

        EnemySpatialGrid.QueryCircle(origin, Mathf.Max(10.5f, w.Range + 2.5f), targets);
        EnemyChase best = null;
        float bestScore = float.NegativeInfinity;
        for (int i = 0; i < targets.Count; i++)
        {
            var e = targets[i];
            if (e == null || !e.IsAlive) continue;
            float d = Vector2.Distance(origin, e.transform.position);
            float score = (e.IsBoss ? 60f : 0f) - d * 3f;
            if (score > bestScore) { bestScore = score; best = e; }
        }
        if (best == null) return;

        Vector2 dir = ((Vector2)(best.transform.position - origin));
        if (dir.sqrMagnitude < 0.001f) dir = facing != null ? facing.Direction : Vector2.right;
        else dir.Normalize();

        float spd = TravelSpeed(w) * (isFinisher ? 1.38f : 1.18f);
        float mult = isFinisher ? 2.2f : (tier >= 3 ? 0.52f : tier == 2 ? 0.55f : 0.42f);
        int pierce = isFinisher ? Mathf.Max(7, w.Piercing + 3) : Mathf.Max(2 + tier, w.Piercing);
        int volleyCount = isFinisher ? 1 : Mathf.Clamp((w.Projectiles + 1) / 2, 1, 4);
        float spreadStep = volleyCount >= 4 ? 7.5f : volleyCount == 3 ? 8.5f : 7.0f;
        Color tintCol = w.Transcendent || tier >= 3 ? new Color(0.72f, 1f, 0.74f) : new Color(0.36f, 1f, 0.88f);

        for (int i = 0; i < volleyCount; i++)
        {
            float angle = volleyCount == 1 ? 0f : (i - (volleyCount - 1) * 0.5f) * spreadStep;
            Vector2 shotDir = (Vector2)(Quaternion.Euler(0f, 0f, angle) * (Vector3)dir);
            var roll = w.RollHit();
            int dmg = CombatNumbers.LegacyCeil(roll.Amount, mult);
            var arrow = ObjectPool.RentBullet(bulletPrefab, origin);
            arrow.SetDamageVisual(DamageVisualKind.Skill);
            arrow.SetWeaponSlot(slot);
            arrow.SetEvolution(w.Evolved ? w.EvolutionName : null);
            arrow.SetDamage(dmg);
            arrow.SetCriticalTier(roll.CriticalTier);
            arrow.ConfigureClass(SurvivorClassKind.Archer, spd, 0f, (w.Range + (isFinisher ? 4.5f : 2.0f)) / spd);
            arrow.SetMaxTravelDistance(w.Range + (isFinisher ? 4.5f : 2.0f));
            float ultGrow = Mathf.Lerp(1f, skills != null ? skills.UltimateScale : 1f, 0.45f);
                arrow.transform.localScale *= (isFinisher ? 1.95f : (w.Transcendent ? 1.28f : 1.18f)) * ultGrow;
            arrow.SetHitRadius(isFinisher ? 0.48f : 0.28f);
            arrow.Launch(shotDir, pierce);
            arrow.SetBuildTint(tintCol, true);
        }
        ClassShotEffect.ShowMuzzleFlash(origin, dir, SurvivorClassKind.Archer, WeaponAttackType.Projectile);
        if (isFinisher) PlayShot(.38f, SurvivorClassKind.Archer, WeaponAttackType.Projectile);
    }

    public float PhantomFireInterval(int tier)
    {
        var w = SkillWeapon;
        float baseIv = w != null ? IntervalFor(w) : 0.45f;
        float scale = tier >= 3 ? 0.90f : tier == 2 ? 1.00f : 1.15f;
        float minCap = (w != null && w.Transcendent) ? 0.18f : 0.24f;
        return Mathf.Clamp(baseIv * scale, minCap, 0.58f);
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
        int tier = skills != null ? skills.UltimateTier : 1;
        int halfFan = tier >= 3 ? 4 : tier == 2 ? 3 : 2;
        float stepDeg = tier >= 3 ? 9f : tier == 2 ? 10.5f : 12f;
        for (int i = -halfFan; i <= halfFan; i++)
            SpawnProjectile(w, slot, Quaternion.Euler(0, 0, i * stepDeg) * (Vector3)direction, w.RollHit(), Mathf.Max(3 + tier - 1, w.Piercing), null, null, true);
        if (finalVolley && bulletPrefab != null)
        {
            // Giant piercing emerald-cyan Light Arrow finisher (Ashe/Varus ultimate feel!)
            var giant = ObjectPool.RentBullet(bulletPrefab, transform.position);
            float spd = TravelSpeed(w) * (tier >= 2 ? 1.35f : 1.25f);
            var roll = w.RollHit();
            float giantMult = tier >= 3 ? 5.5f : tier == 2 ? 3.8f : 2.2f;
            giant.SetDamageVisual(DamageVisualKind.Skill);
            giant.SetWeaponSlot(slot);
            giant.SetEvolution(w.Evolved ? w.EvolutionName : null);
            giant.SetDamage(CombatNumbers.LegacyCeil(roll.Amount, giantMult));
            giant.SetCriticalTier(roll.CriticalTier);
            giant.ConfigureClass(SurvivorClassKind.Archer, spd, 0f, (w.Range + 4.5f) / spd);
            giant.SetMaxTravelDistance(w.Range + 4.5f);
            giant.transform.localScale *= (tier >= 3 ? 2.55f : tier == 2 ? 2.35f : 2.15f);
            giant.SetHitRadius(0.58f + (tier - 1) * 0.10f);
            giant.Launch(direction, Mathf.Max(6 + tier * 2, w.Piercing + 3 + tier));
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
        int tier = skills != null ? skills.UltimateTier : 1;
        float ultScale = skills != null ? skills.UltimateScale : 1f;
        float baseRad = (tier >= 3 ? 5.2f : tier == 2 ? 4.3f : 3.5f) * ultScale;
        float radius = baseRad * Mathf.Clamp(w.Size, 0.9f, 1.6f);
        float radSqr = radius * radius;
        EnemySpatialGrid.QueryCircle(transform.position, 9.5f, targets);
        EnemyChase bestTarget = null;
        float bestScore = float.NegativeInfinity;
        Vector3 bestImpact = transform.position + (Vector3)(facing.Direction * 2.4f);
        for (int i = 0; i < targets.Count; i++)
        {
            var e = targets[i];
            if (e == null || !e.IsAlive) continue;
            Vector2 pos = e.transform.position;
            int cluster = 0;
            Vector2 sum = Vector2.zero;
            for (int j = 0; j < targets.Count; j++)
            {
                var other = targets[j];
                if (other == null || !other.IsAlive) continue;
                Vector2 opos = other.transform.position;
                if ((opos - pos).sqrMagnitude <= radSqr) { cluster++; sum += opos; }
            }
            float score = (e.IsBoss ? 100000f : 0f) + cluster * 120f + Mathf.Min(e.CurrentHealth * 0.002f, 40f) - Vector2.Distance(transform.position, pos) * 1.5f;
            if (score > bestScore)
            {
                bestScore = score;
                bestTarget = e;
                bestImpact = e.IsBoss || cluster <= 1 ? (Vector3)pos : (Vector3)(sum / cluster);
            }
        }
        Vector3 impact = bestTarget != null ? bestImpact : transform.position + (Vector3)(facing.Direction * 2.4f);
        var roll = w.RollHit();
        float dmgMult = tier >= 3 ? 9.5f : tier == 2 ? 6.5f : 4f;
        float execBonus = tier >= 3 ? 1.4f : tier == 2 ? 1.1f : 0.8f;
        int baseDmg = CombatNumbers.LegacyCeil(roll.Amount, dmgMult);

        ClassShotEffect.ShowJudgementSword(impact, radius);
        EnemySpatialGrid.QueryCircle(impact, radius, targets);
        for (int i = 0; i < targets.Count; i++)
        {
            var foe = targets[i];
            if (foe == null || !foe.IsAlive) continue;
            float missingRatio = Mathf.Clamp01(1f - foe.HealthRatio);
            int finalDmg = Mathf.CeilToInt(baseDmg * (1f + execBonus * missingRatio));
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
        int tier = skills != null ? skills.UltimateTier : 1;
        float radius = tier >= 3 ? 5.0f : tier == 2 ? 4.2f : 3.4f;
        EnemySpatialGrid.QueryCircle(transform.position, radius, targets);
        float pulseMult = tier >= 3 ? 3.5f : tier == 2 ? 2.0f : 1.0f;
        int pulseDamage = Mathf.CeilToInt((First != null ? Mathf.Max(150, First.Damage) : 200) * pulseMult);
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
        int tier = skills != null ? skills.UltimateTier : 1;
        float ultScale = skills != null ? skills.UltimateScale : 1f;
        float beamLen = (tier >= 3 ? 18.0f : tier == 2 ? 15.8f : 13.5f) * Mathf.Lerp(1f, ultScale, 0.45f);
        float halfWidth = (tier >= 3 ? 2.20f : tier == 2 ? 1.75f : 1.35f) * Mathf.Clamp(w.Size, 0.85f, 1.8f) * ultScale;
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
        float beamMult = tier >= 3 ? 9.0f : tier == 2 ? 6.0f : 3.0f;
        int damage = CombatNumbers.LegacyCeil(roll.Amount, beamMult);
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
                if (tier >= 3) ClassShotEffect.ShowExplosion(enemy.transform.position, 1.35f, new Color(0.55f, 0.85f, 1f, 0.72f));
            }
        }
        CameraFollow2D.Shake(0.16f, 0.14f);
        PlayShot(.55f, SurvivorClassKind.Mage, WeaponAttackType.Rocket);
    }
}

// Celestial Arrow Storm (Archer Ultimate): rotating emerald-gold sigil with descending light arrows + Lv.50 finale lance.
public sealed class ArcherArrowStormZone : MonoBehaviour
{
    private static Sprite softDiscSprite;
    private static Sprite ringSprite;
    private static Sprite arrowStreakSprite;
    private static readonly List<EnemyChase> scratch = new List<EnemyChase>(48);

    private int tier, baseWeaponDamage, weaponSlot, ticksLeft;
    private float radius, tickInterval, tickTimer, arrowSpawnTimer, elapsed, totalDuration;
    private Transform outerRing, innerRing;
    private SpriteRenderer discSr, outerSr, innerSr;
    private bool finaleDone;

    private static Sprite SoftDisc
    {
        get
        {
            if (softDiscSprite != null) return softDiscSprite;
            const int sz = 48;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half, dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = r > 1f ? 0f : Mathf.Clamp01((1f - r * r) * 0.55f + (r > 0.82f ? (1f - r) * 3.5f : 0f));
                    px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px); tex.Apply(false, false);
            softDiscSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz * 0.5f);
            return softDiscSprite;
        }
    }

    private static Sprite RingSprite
    {
        get
        {
            if (ringSprite != null) return ringSprite;
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half, dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    bool rim = r >= 0.88f && r <= 0.99f;
                    bool runeDash = rim && Mathf.Sin(ang * 12f) > -0.25f;
                    bool star = r <= 0.88f && r >= 0.45f && Mathf.Abs(Mathf.Sin(ang * 3f)) < 0.06f;
                    float a = runeDash ? 0.92f : star ? 0.45f : 0f;
                    px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px); tex.Apply(false, false);
            ringSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz * 0.5f);
            return ringSprite;
        }
    }

    private static Sprite ArrowStreak
    {
        get
        {
            if (arrowStreakSprite != null) return arrowStreakSprite;
            const int w = 8, h = 28;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float t = (float)y / (h - 1); // 0 = tip, 1 = tail
                float halfW = t < 0.22f ? Mathf.Lerp(0.6f, 3.2f, t / 0.22f) : Mathf.Lerp(1.6f, 0.5f, (t - 0.22f) / 0.78f);
                float alpha = Mathf.Lerp(1f, 0.15f, t);
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - 3.5f);
                    byte a = dx <= halfW ? (byte)Mathf.RoundToInt(alpha * 255f) : (byte)0;
                    px[y * w + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px); tex.Apply(false, false);
            arrowStreakSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.15f), 20f);
            return arrowStreakSprite;
        }
    }

    public static void Spawn(Vector3 position, int tier, int weaponDamage, int slot)
    {
        var go = new GameObject("Archer Arrow Storm Zone");
        go.transform.position = position;
        var zone = go.AddComponent<ArcherArrowStormZone>();
        zone.tier = tier;
        zone.baseWeaponDamage = Mathf.Max(100, weaponDamage);
        zone.weaponSlot = slot;
        zone.radius = tier >= 3 ? 5.4f : tier == 2 ? 4.5f : 3.6f;
        zone.ticksLeft = tier >= 3 ? 12 : tier == 2 ? 9 : 6;
        zone.tickInterval = tier >= 3 ? 0.30f : tier == 2 ? 0.33f : 0.40f;
        zone.totalDuration = zone.ticksLeft * zone.tickInterval + 0.25f;
        zone.tickTimer = 0.08f;

        var discGo = new GameObject("Sigil Disc");
        discGo.transform.SetParent(go.transform, false);
        discGo.transform.localScale = Vector3.one * zone.radius;
        zone.discSr = discGo.AddComponent<SpriteRenderer>();
        zone.discSr.sprite = SoftDisc;
        zone.discSr.color = new Color(0.24f, 0.96f, 0.78f, 0.30f);
        zone.discSr.sortingOrder = 5;

        var outerGo = new GameObject("Sigil Outer");
        outerGo.transform.SetParent(go.transform, false);
        outerGo.transform.localScale = Vector3.one * zone.radius;
        zone.outerRing = outerGo.transform;
        zone.outerSr = outerGo.AddComponent<SpriteRenderer>();
        zone.outerSr.sprite = RingSprite;
        zone.outerSr.color = new Color(0.50f, 1f, 0.85f, 0.82f);
        zone.outerSr.sortingOrder = 6;

        var innerGo = new GameObject("Sigil Inner");
        innerGo.transform.SetParent(go.transform, false);
        innerGo.transform.localScale = Vector3.one * (zone.radius * 0.62f);
        zone.innerRing = innerGo.transform;
        zone.innerSr = innerGo.AddComponent<SpriteRenderer>();
        zone.innerSr.sprite = RingSprite;
        zone.innerSr.color = new Color(1f, 0.92f, 0.45f, 0.65f);
        zone.innerSr.sortingOrder = 6;
    }

    private void SpawnFallingArrow()
    {
        Vector2 offset = Random.insideUnitCircle * (radius * 0.92f);
        Vector3 land = transform.position + (Vector3)offset;
        var go = new GameObject("Falling Light Arrow");
        var fall = go.AddComponent<FallingStormArrow>();
        Color c = Random.value < 0.35f ? new Color(1f, 0.94f, 0.48f, 0.96f) : new Color(0.38f, 1f, 0.86f, 0.96f);
        fall.Init(land, ArrowStreak, c, tier >= 2 ? 1.15f : 0.95f);
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameOver) { Destroy(gameObject); return; }
        if (gm != null && gm.IsGameplayBlocked) return;

        float dt = Time.deltaTime;
        elapsed += dt;
        if (outerRing != null) outerRing.Rotate(0f, 0f, 38f * dt);
        if (innerRing != null) innerRing.Rotate(0f, 0f, -62f * dt);

        if (ticksLeft > 0)
        {
            arrowSpawnTimer -= dt;
            if (arrowSpawnTimer <= 0f)
            {
                arrowSpawnTimer = tier >= 3 ? 0.045f : tier == 2 ? 0.055f : 0.07f;
                SpawnFallingArrow();
                if (tier >= 2) SpawnFallingArrow();
            }

            tickTimer -= dt;
            if (tickTimer <= 0f)
            {
                tickTimer += tickInterval;
                ticksLeft--;
                float mult = tier >= 3 ? 1.15f : tier == 2 ? 1.00f : 0.85f;
                int dmg = CombatNumbers.LegacyCeil(baseWeaponDamage, mult);
                EnemySpatialGrid.QueryCircle(transform.position, radius, scratch);
                for (int i = 0; i < scratch.Count; i++)
                {
                    var foe = scratch[i];
                    if (foe == null || !foe.IsAlive) continue;
                    foe.TakeDamage(dmg, 0, DamageVisualKind.Skill, weaponSlot);
                    // Gentle inward pull keeps clustered mobs inside the arrow storm
                    Vector2 toCenter = (Vector2)(transform.position - foe.transform.position);
                    if (toCenter.sqrMagnitude > 0.16f)
                        foe.ApplyKnockback(toCenter.normalized, foe.IsBoss ? 0.35f : 1.15f, 0.05f);
                }
                ClassShotEffect.ShowHitSpark(transform.position + (Vector3)(Random.insideUnitCircle * radius * 0.6f), new Color(0.42f, 1f, 0.86f, 0.9f), 0.55f);
            }
        }
        else if (!finaleDone)
        {
            finaleDone = true;
            if (tier >= 3)
            {
                // Lv.50 Transcendence finale: giant celestial spear slam in center!
                int finDmg = CombatNumbers.LegacyCeil(baseWeaponDamage, 4.5f);
                ClassShotEffect.ShowExplosion(transform.position, radius * 0.85f, new Color(0.45f, 1f, 0.88f, 0.95f));
                ClassShotEffect.ShowJudgementSword(transform.position, radius * 0.72f);
                EnemySpatialGrid.QueryCircle(transform.position, radius * 0.92f, scratch);
                for (int i = 0; i < scratch.Count; i++)
                {
                    var foe = scratch[i];
                    if (foe != null && foe.IsAlive) foe.TakeDamage(finDmg, 0, DamageVisualKind.Skill, weaponSlot);
                }
                CameraFollow2D.Shake(0.18f, 0.16f);
            }
        }

        float fade = elapsed > totalDuration - 0.28f ? Mathf.Clamp01((totalDuration - elapsed) / 0.28f) : 1f;
        if (discSr != null) discSr.color = new Color(0.24f, 0.96f, 0.78f, 0.30f * fade);
        if (outerSr != null) outerSr.color = new Color(0.50f, 1f, 0.85f, 0.82f * fade);
        if (innerSr != null) innerSr.color = new Color(1f, 0.92f, 0.45f, 0.65f * fade);
        if (elapsed >= totalDuration) Destroy(gameObject);
    }
}

public sealed class FallingStormArrow : MonoBehaviour
{
    private Vector3 startPos, endPos;
    private float elapsed, duration = 0.17f;
    private Color tint;

    public void Init(Vector3 landing, Sprite sprite, Color color, float scale)
    {
        endPos = landing;
        startPos = landing + new Vector3(-1.35f, 5.8f, 0f);
        tint = color;
        transform.position = startPos;
        Vector3 dir = (endPos - startPos).normalized;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        transform.localScale = Vector3.one * scale;
        var sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 28;
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameplayBlocked) return;
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        transform.position = Vector3.Lerp(startPos, endPos, t * t);
        if (t >= 1f)
        {
            ClassShotEffect.ShowHitSpark(endPos, tint, 0.42f);
            Destroy(gameObject);
        }
    }
}

// Phase 107: Archer Hanzo-style Dragonstrike ultimate (piercing twin-dragon flame wave + burning ground DoT trail).
// Single lightweight MonoBehaviour manages both the sweeping dragons and up to 9 pooled fire patches for smooth mobile WebGL FPS.
public sealed class ArcherDragonStrike : MonoBehaviour
{
    private const int MaxPatches = 9;
    private static Sprite softOrbSprite;
    private static readonly List<EnemyChase> scratch = new List<EnemyChase>(48);
    private static readonly HashSet<EntityId> tickHitSet = new HashSet<EntityId>();

    private readonly HashSet<EntityId> sweepHitIds = new HashSet<EntityId>();
    private readonly Vector3[] patchPos = new Vector3[MaxPatches];
    private readonly float[] patchExpire = new float[MaxPatches];
    private readonly SpriteRenderer[] patchSr = new SpriteRenderer[MaxPatches];
    private int patchCount;

    private Vector3 origin;
    private Vector2 dir, perp;
    private int tier, baseWeaponDamage, weaponSlot;
    private float halfWidth, maxDist, speed, traveled, nextPatchAt, dotDuration, dotTimer, elapsed;
    private bool flightDone;
    private Transform headRoot, dragonA, dragonB;
    private SpriteRenderer coreSr, dragonASr, dragonBSr;

    private static Sprite SoftOrb
    {
        get
        {
            if (softOrbSprite != null) return softOrbSprite;
            const int sz = 48;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half, dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = r > 1f ? 0f : Mathf.Pow(1f - r, 1.55f);
                px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
            }
            tex.SetPixels32(px); tex.Apply(false, false);
            softOrbSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz * 0.5f);
            return softOrbSprite;
        }
    }

    public static void Spawn(Vector3 start, Vector2 direction, int tier, int weaponDamage, int slot)
    {
        var go = new GameObject("Archer Dragon Strike");
        go.transform.position = start;
        var s = go.AddComponent<ArcherDragonStrike>();
        s.origin = start;
        s.dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        s.perp = new Vector2(-s.dir.y, s.dir.x);
        s.tier = tier;
        s.baseWeaponDamage = Mathf.Max(100, weaponDamage);
        s.weaponSlot = slot;
        s.halfWidth = tier >= 3 ? 1.80f : tier == 2 ? 1.50f : 1.25f;
        s.maxDist = tier >= 3 ? 21f : tier == 2 ? 18f : 15f;
        s.speed = tier >= 3 ? 13.0f : tier == 2 ? 12.2f : 11.4f;
        s.dotDuration = tier >= 3 ? 4.6f : tier == 2 ? 3.8f : 3.0f;
        s.nextPatchAt = 0.6f;
        s.dotTimer = 0.25f;

        var headGo = new GameObject("Dragon Head");
        headGo.transform.SetParent(go.transform, false);
        s.headRoot = headGo.transform;

        var coreGo = new GameObject("Dragon Core");
        coreGo.transform.SetParent(headGo.transform, false);
        coreGo.transform.localScale = new Vector3(s.halfWidth * 1.85f, s.halfWidth * 1.15f, 1f);
        coreGo.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(s.dir.y, s.dir.x) * Mathf.Rad2Deg);
        s.coreSr = coreGo.AddComponent<SpriteRenderer>();
        s.coreSr.sprite = SoftOrb;
        s.coreSr.sortingOrder = 16;

        s.dragonA = MakeDragonOrb(headGo.transform, "Twin Dragon A", s.halfWidth * 0.95f, out s.dragonASr);
        s.dragonB = MakeDragonOrb(headGo.transform, "Twin Dragon B", s.halfWidth * 0.95f, out s.dragonBSr);
        CameraFollow2D.Shake(0.14f, 0.14f);
    }

    private static Transform MakeDragonOrb(Transform parent, string name, float scale, out SpriteRenderer sr)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * scale;
        sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SoftOrb;
        sr.sortingOrder = 17;
        return go.transform;
    }

    private void DropFirePatch(Vector3 pos)
    {
        if (patchCount >= MaxPatches) return;
        int idx = patchCount++;
        patchPos[idx] = pos;
        patchExpire[idx] = elapsed + dotDuration;
        var go = new GameObject("Dragon Fire Trail " + idx);
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * (halfWidth * 1.35f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SoftOrb;
        sr.sortingOrder = 4;
        patchSr[idx] = sr;
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameOver) { Destroy(gameObject); return; }
        if (gm != null && gm.IsGameplayBlocked) return;

        float dt = Time.deltaTime;
        elapsed += dt;
        float alphaScale = CombatFeedbackFX.EffectAlpha;

        if (!flightDone)
        {
            traveled += speed * dt;
            Vector3 headPos = origin + (Vector3)(dir * Mathf.Min(traveled, maxDist));
            if (headRoot != null)
            {
                headRoot.position = headPos;
                float wave = Mathf.Sin(elapsed * 15f) * (halfWidth * 0.52f);
                if (dragonA != null) dragonA.localPosition = (Vector3)(perp * wave);
                if (dragonB != null) dragonB.localPosition = (Vector3)(-perp * wave);
                if (coreSr != null) coreSr.color = new Color(1f, 0.42f, 0.10f, 0.62f * alphaScale);
                if (dragonASr != null) dragonASr.color = new Color(1f, 0.78f, 0.22f, 0.88f * alphaScale);
                if (dragonBSr != null) dragonBSr.color = new Color(1f, 0.28f, 0.08f, 0.88f * alphaScale);
            }

            // Sweep burst hit along dragon wave
            int sweepDmg = CombatNumbers.LegacyCeil(baseWeaponDamage, tier >= 3 ? 4.6f : tier == 2 ? 3.5f : 2.6f);
            EnemySpatialGrid.QueryCircle(headPos, halfWidth * 1.05f, scratch);
            for (int i = 0; i < scratch.Count; i++)
            {
                var foe = scratch[i];
                if (foe == null || !foe.IsAlive) continue;
                EntityId id = foe.GetEntityId();
                if (!sweepHitIds.Add(id)) continue;
                foe.TakeDamage(sweepDmg, 0, DamageVisualKind.Skill, weaponSlot);
                foe.ApplyKnockback(dir, foe.IsBoss ? 0.55f : 2.2f, 0.08f);
            }

            while (traveled >= nextPatchAt && patchCount < MaxPatches)
            {
                DropFirePatch(origin + (Vector3)(dir * nextPatchAt));
                nextPatchAt += maxDist / MaxPatches;
            }

            if (traveled >= maxDist)
            {
                flightDone = true;
                if (headRoot != null) headRoot.gameObject.SetActive(false);
                if (tier >= 3)
                {
                    int finDmg = CombatNumbers.LegacyCeil(baseWeaponDamage, 3.2f);
                    ClassShotEffect.ShowExplosion(headPos, halfWidth * 1.45f, new Color(1f, 0.48f, 0.14f, 0.90f));
                    EnemySpatialGrid.QueryCircle(headPos, halfWidth * 1.45f, scratch);
                    for (int i = 0; i < scratch.Count; i++)
                    {
                        var foe = scratch[i];
                        if (foe != null && foe.IsAlive) foe.TakeDamage(finDmg, 0, DamageVisualKind.Skill, weaponSlot);
                    }
                    CameraFollow2D.Shake(0.16f, 0.14f);
                }
            }
        }

        // Update burning trail visuals & DoT ticks
        bool anyAlive = !flightDone;
        float patchRadius = halfWidth * 0.95f;
        dotTimer -= dt;
        bool doTick = dotTimer <= 0f;
        if (doTick)
        {
            dotTimer = 0.42f;
            tickHitSet.Clear();
        }
        int dotDmg = doTick ? CombatNumbers.LegacyCeil(baseWeaponDamage, tier >= 3 ? 1.05f : tier == 2 ? 0.80f : 0.60f) : 0;

        for (int i = 0; i < patchCount; i++)
        {
            float rem = patchExpire[i] - elapsed;
            if (rem <= 0f)
            {
                if (patchSr[i] != null && patchSr[i].gameObject.activeSelf) patchSr[i].gameObject.SetActive(false);
                continue;
            }
            anyAlive = true;
            if (patchSr[i] != null)
            {
                float fade = rem < 0.6f ? Mathf.Clamp01(rem / 0.6f) : 1f;
                float flicker = 0.85f + 0.15f * Mathf.Sin(elapsed * 11f + i * 1.7f);
                patchSr[i].color = new Color(1f, 0.34f + 0.12f * flicker, 0.06f, 0.44f * fade * flicker * alphaScale);
            }
            if (doTick)
            {
                EnemySpatialGrid.QueryCircle(patchPos[i], patchRadius, scratch);
                for (int j = 0; j < scratch.Count; j++)
                {
                    var foe = scratch[j];
                    if (foe == null || !foe.IsAlive) continue;
                    EntityId id = foe.GetEntityId();
                    if (!tickHitSet.Add(id)) continue;
                    foe.TakeDamage(dotDmg, 0, DamageVisualKind.Skill, weaponSlot);
                }
            }
        }

        if (!anyAlive) Destroy(gameObject);
    }
}

// Phase 166: Original Archer Ultimate — Constellation Trail (성좌의 궤적).
// High-speed starlight ricochet engraving a crisp constellation + simultaneous resonance detonation.
// Includes diminishing return on repeated hits to the same target (40% after 1st hit) and solo-boss pentagram routing.
public sealed class ArcherConstellationTrail : MonoBehaviour
{
    private static Sprite starSprite;
    private static Sprite beamSprite;
    private static readonly List<EnemyChase> scratch = new List<EnemyChase>(48);
    private static readonly HashSet<EntityId> finaleHitIds = new HashSet<EntityId>();
    private static readonly HashSet<EntityId> lineHitIds = new HashSet<EntityId>();

    private readonly Dictionary<EntityId, int> bounceHitCounts = new Dictionary<EntityId, int>(16);
    private readonly List<Vector3> nodes = new List<Vector3>(10);
    private readonly List<SpriteRenderer> lineRenderers = new List<SpriteRenderer>(10);
    private readonly List<SpriteRenderer> starRenderers = new List<SpriteRenderer>(10);

    private Vector3 currentPos;
    private Vector3 lastAnchorPos;
    private Vector2 fallbackDir;
    private EnemyChase lastTarget;
    private int tier, baseWeaponDamage, critTier, weaponSlot;
    private int totalBounces, bounceIndex;
    private float stepTimer, holdTimer, fadeTimer, baseStarAngle;
    private int phase; // 0 = ricocheting, 1 = hold pulse, 2 = fade out

    private static Sprite StarSprite
    {
        get
        {
            if (starSprite != null) return starSprite;
            const int sz = 48;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = Mathf.Abs((x - half) / half);
                float dy = Mathf.Abs((y - half) / half);
                float core = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 2.2f);
                float hRay = Mathf.Clamp01(1f - dy * 7.5f) * Mathf.Clamp01(1f - dx);
                float vRay = Mathf.Clamp01(1f - dx * 7.5f) * Mathf.Clamp01(1f - dy);
                float diag = Mathf.Clamp01(1f - (dx + dy) * 1.45f) * 0.55f;
                float a = Mathf.Clamp01(Mathf.Max(core, Mathf.Max(hRay, vRay), diag));
                px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            starSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz * 0.5f);
            return starSprite;
        }
    }

    private static Sprite BeamSprite
    {
        get
        {
            if (beamSprite != null) return beamSprite;
            const int w = 32, h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            float halfH = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float dy = Mathf.Abs((y - halfH) / halfH);
                float edge = Mathf.Pow(Mathf.Clamp01(1f - dy), 1.6f);
                byte a = (byte)Mathf.RoundToInt(edge * 255f);
                for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            beamSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w);
            return beamSprite;
        }
    }

    public static void Spawn(Vector3 start, Vector2 direction, int tier, int weaponDamage, int criticalTier, int slot)
    {
        var go = new GameObject("Archer Constellation Trail");
        go.transform.position = start;
        var s = go.AddComponent<ArcherConstellationTrail>();
        s.currentPos = start;
        s.lastAnchorPos = start + (Vector3)((direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right) * 3.5f);
        s.fallbackDir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        s.tier = tier;
        s.baseWeaponDamage = Mathf.Max(100, weaponDamage);
        s.critTier = criticalTier;
        s.weaponSlot = slot;
        s.totalBounces = tier >= 3 ? 9 : tier == 2 ? 7 : 5;
        s.baseStarAngle = Mathf.Atan2(s.fallbackDir.y, s.fallbackDir.x);
        s.stepTimer = 0f;
        s.holdTimer = 0.22f;
        s.fadeTimer = 0.30f;
        s.phase = 0;
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameOver) { Destroy(gameObject); return; }
        if (gm != null && gm.IsGameplayBlocked) return;

        float dt = Time.deltaTime;
        float alphaScale = CombatFeedbackFX.EffectAlpha;

        // Subtle rotation on engraved star nodes
        for (int i = 0; i < starRenderers.Count; i++)
            if (starRenderers[i] != null) starRenderers[i].transform.Rotate(0f, 0f, 110f * dt);

        if (phase == 0)
        {
            stepTimer -= dt;
            if (stepTimer <= 0f)
            {
                ExecuteBounceStep();
                bounceIndex++;
                if (bounceIndex >= totalBounces) phase = 1;
                else stepTimer = 0.055f;
            }
        }
        else if (phase == 1)
        {
            holdTimer -= dt;
            float pulse = 0.75f + 0.25f * Mathf.Sin(holdTimer * 42f);
            Color lineCol = tier >= 3 ? new Color(0.95f, 1f, 0.72f, 0.84f * pulse * alphaScale) : new Color(0.62f, 1f, 0.88f, 0.82f * pulse * alphaScale);
            Color starCol = new Color(1f, 0.96f, 0.76f, 0.92f * pulse * alphaScale);
            for (int i = 0; i < lineRenderers.Count; i++) if (lineRenderers[i] != null) lineRenderers[i].color = lineCol;
            for (int i = 0; i < starRenderers.Count; i++) if (starRenderers[i] != null) starRenderers[i].color = starCol;

            if (holdTimer <= 0f)
            {
                TriggerConstellationFinale();
                phase = 2;
            }
        }
        else
        {
            fadeTimer -= dt;
            float f = Mathf.Clamp01(fadeTimer / 0.30f);
            Color lineCol = tier >= 3 ? new Color(1f, 0.94f, 0.58f, 0.75f * f * alphaScale) : new Color(0.45f, 1f, 0.82f, 0.72f * f * alphaScale);
            Color starCol = new Color(1f, 0.98f, 0.80f, 0.85f * f * alphaScale);
            for (int i = 0; i < lineRenderers.Count; i++) if (lineRenderers[i] != null) lineRenderers[i].color = lineCol;
            for (int i = 0; i < starRenderers.Count; i++)
            {
                if (starRenderers[i] == null) continue;
                starRenderers[i].color = starCol;
                starRenderers[i].transform.localScale = Vector3.one * (0.95f + (1f - f) * 0.45f);
            }
            if (fadeTimer <= 0f) Destroy(gameObject);
        }
    }

    private void ExecuteBounceStep()
    {
        EnemySpatialGrid.QueryCircle(currentPos, 12.5f, scratch);
        EnemyChase chosen = null;
        float bestScore = float.NegativeInfinity;

        for (int i = 0; i < scratch.Count; i++)
        {
            var e = scratch[i];
            if (e == null || !e.IsAlive) continue;
            EntityId id = e.GetEntityId();
            bounceHitCounts.TryGetValue(id, out int hits);
            float dist = Vector2.Distance(currentPos, e.transform.position);
            // Prioritize unvisited targets (with slight boss preference), then revisits with lower priority.
            float score = (hits == 0 ? 1000f : -hits * 200f) + (e.IsBoss ? 120f : 0f) - dist * 12f;
            if (e == lastTarget) score -= 500f;
            if (score > bestScore) { bestScore = score; chosen = e; }
        }

        Vector3 nextPos;
        if (chosen != null)
        {
            EntityId id = chosen.GetEntityId();
            bounceHitCounts.TryGetValue(id, out int priorHits);
            bounceHitCounts[id] = priorHits + 1;

            // Solo-target / revisit pentagram routing so lines carve a crisp star across the target instead of jittering.
            if (chosen == lastTarget || priorHits > 0)
            {
                float ang = baseStarAngle + bounceIndex * 2.51327f; // 144 deg golden pentagram step
                Vector3 offset = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * 2.45f;
                nextPos = chosen.transform.position + offset;
            }
            else
            {
                nextPos = chosen.transform.position;
            }

            lastAnchorPos = chosen.transform.position;
            lastTarget = chosen;

            float bounceMult = tier >= 3 ? 2.0f : tier == 2 ? 1.7f : 1.4f;
            float diminish = priorHits == 0 ? 1.0f : 0.40f;
            int dmg = CombatNumbers.LegacyCeil(baseWeaponDamage, bounceMult * diminish);
            chosen.TakeDamage(dmg, critTier, DamageVisualKind.Skill, weaponSlot);
            ClassShotEffect.ShowHitSpark(chosen.transform.position, new Color(0.55f, 1f, 0.84f, 0.85f), 0.46f);
        }
        else
        {
            // All enemies cleared mid-chain: complete the remaining constellation cleanly around lastAnchorPos.
            float ang = baseStarAngle + bounceIndex * 2.51327f;
            nextPos = lastAnchorPos + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * 2.85f;
        }

        SpawnSegmentVisual(currentPos, nextPos);
        SpawnStarNode(nextPos);
        nodes.Add(nextPos);
        currentPos = nextPos;
    }

    private void SpawnSegmentVisual(Vector3 from, Vector3 to)
    {
        Vector3 delta = to - from;
        float len = delta.magnitude;
        if (len < 0.05f) return;

        var go = new GameObject("Star Line");
        go.transform.SetParent(transform, false);
        go.transform.position = (from + to) * 0.5f;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        float thickness = tier >= 3 ? 0.16f : 0.13f;
        go.transform.localScale = new Vector3(len, thickness, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = BeamSprite;
        sr.sortingOrder = 16;
        float a = CombatFeedbackFX.EffectAlpha;
        sr.color = tier >= 3 ? new Color(0.84f, 1f, 0.62f, 0.78f * a) : new Color(0.45f, 1f, 0.82f, 0.74f * a);
        lineRenderers.Add(sr);
    }

    private void SpawnStarNode(Vector3 pos)
    {
        var go = new GameObject("Star Node");
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * (tier >= 3 ? 1.05f : 0.90f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = StarSprite;
        sr.sortingOrder = 17;
        sr.color = new Color(0.95f, 1f, 0.82f, 0.88f * CombatFeedbackFX.EffectAlpha);
        starRenderers.Add(sr);
    }

    private void TriggerConstellationFinale()
    {
        finaleHitIds.Clear();
        lineHitIds.Clear();
        float finaleMult = tier >= 3 ? 2.6f : tier == 2 ? 2.0f : 1.4f;
        int finaleDmg = CombatNumbers.LegacyCeil(baseWeaponDamage, finaleMult);
        float nodeRadius = tier >= 3 ? 1.85f : 1.65f;
        Color ringCol = tier >= 3 ? new Color(0.92f, 1f, 0.56f, 0.52f) : new Color(0.45f, 1f, 0.82f, 0.50f);

        for (int i = 0; i < nodes.Count; i++)
        {
            Vector3 p = nodes[i];
            ClassShotEffect.ShowExplosion(p, nodeRadius * 0.85f, ringCol);
            EnemySpatialGrid.QueryCircle(p, nodeRadius, scratch);
            for (int j = 0; j < scratch.Count; j++)
            {
                var foe = scratch[j];
                if (foe == null || !foe.IsAlive) continue;
                EntityId id = foe.GetEntityId();
                if (!finaleHitIds.Add(id)) continue; // Strictly 1 finale hit per enemy
                foe.TakeDamage(finaleDmg, critTier, DamageVisualKind.Skill, weaponSlot);
                ClassShotEffect.ShowHitSpark(foe.transform.position, new Color(1f, 0.96f, 0.68f, 0.82f), 0.50f);
            }
        }

        // Lv.50 Transcendent bonus: resonance slash along every engraved constellation line (1 hit max per enemy).
        if (tier >= 3 && nodes.Count >= 2)
        {
            int lineDmg = CombatNumbers.LegacyCeil(baseWeaponDamage, 1.4f);
            for (int i = 0; i < nodes.Count - 1; i++)
            {
                Vector2 a = nodes[i];
                Vector2 b = nodes[i + 1];
                Vector2 ab = b - a;
                float segLen = ab.magnitude;
                if (segLen < 0.1f) continue;
                Vector2 segDir = ab / segLen;
                Vector3 mid = (nodes[i] + nodes[i + 1]) * 0.5f;
                EnemySpatialGrid.QueryCircle(mid, segLen * 0.5f + 1.0f, scratch);
                for (int j = 0; j < scratch.Count; j++)
                {
                    var foe = scratch[j];
                    if (foe == null || !foe.IsAlive) continue;
                    EntityId id = foe.GetEntityId();
                    if (finaleHitIds.Contains(id) || !lineHitIds.Add(id)) continue;
                    Vector2 rel = (Vector2)foe.transform.position - a;
                    float proj = Vector2.Dot(rel, segDir);
                    if (proj < 0f || proj > segLen) continue;
                    float perp = Mathf.Abs(rel.x * segDir.y - rel.y * segDir.x);
                    if (perp <= 0.85f + foe.CrowdRadius)
                        foe.TakeDamage(lineDmg, 0, DamageVisualKind.Skill, weaponSlot);
                }
            }
        }

        CameraFollow2D.Shake(0.14f, 0.12f);
    }
}

// Phase 167: Original Archer Ultimate — Moonshadow Phantoms (월영 분신).
// Summons 2 (or 3 at Lv.50) glowing emerald phantom archers mirroring the player's pixel-art sprite
// that smoothly follow in formation and fire piercing moonlight arrows in sync with the player.
public sealed class ArcherMoonPhantoms : MonoBehaviour
{
    private static ArcherMoonPhantoms active;
    private static readonly Vector2[] OffsetsTwo = { new Vector2(-1.15f, 0.85f), new Vector2(-1.15f, -0.85f) };
    private static readonly Vector2[] OffsetsThree = { new Vector2(-1.10f, 0.95f), new Vector2(-1.10f, -0.95f), new Vector2(-1.55f, 0f) };

    private PlayerAutoAttack owner;
    private SpriteRenderer ownerSr;
    private PlayerFacing ownerFacing;
    private int tier, count;
    private float remaining, totalDuration, fireTimer, elapsed;
    private readonly Transform[] clones = new Transform[3];
    private readonly SpriteRenderer[] cloneSrs = new SpriteRenderer[3];
    private readonly SpriteRenderer[] auraSrs = new SpriteRenderer[3];

    public static void Clear() { if (active != null) Destroy(active.gameObject); active = null; }

    public static void Activate(PlayerAutoAttack owner, int tier, float duration)
    {
        if (active != null) Destroy(active.gameObject);
        var go = new GameObject("Archer Moon Phantoms");
        var p = go.AddComponent<ArcherMoonPhantoms>();
        active = p;
        p.owner = owner;
        var bodyTf = owner.transform.Find("Visual/Body");
        p.ownerSr = bodyTf != null ? bodyTf.GetComponent<SpriteRenderer>() : null;
        if (p.ownerSr == null)
        {
            foreach (var cand in owner.GetComponentsInChildren<SpriteRenderer>(false))
            {
                if (cand != null && cand.enabled && cand.sprite != null) { p.ownerSr = cand; break; }
            }
        }
        p.ownerFacing = owner.GetComponent<PlayerFacing>();
        p.tier = tier;
        p.count = tier >= 3 ? 3 : 2;
        p.totalDuration = Mathf.Max(1f, duration);
        p.remaining = p.totalDuration;
        p.fireTimer = 0.14f;
        p.BuildClones();
    }

    private void BuildClones()
    {
        Vector3 startPos = owner != null ? owner.transform.position : Vector3.zero;
        Vector3 rawScale = ownerSr != null ? ownerSr.transform.lossyScale : Vector3.one;
        Vector3 baseScale = new Vector3(Mathf.Max(0.25f, Mathf.Abs(rawScale.x)), Mathf.Max(0.25f, Mathf.Abs(rawScale.y)), 1f);
        int baseOrder = ownerSr != null ? ownerSr.sortingOrder - 1 : 14;

        for (int i = 0; i < count; i++)
        {
            var cGo = new GameObject("Moon Phantom " + i);
            cGo.transform.SetParent(transform, false);
            cGo.transform.position = startPos;
            cGo.transform.localScale = baseScale;
            var sr = cGo.AddComponent<SpriteRenderer>();
            if (ownerSr != null)
            {
                sr.sprite = ownerSr.sprite;
                sr.flipX = ownerSr.flipX;
            }
            sr.sortingOrder = baseOrder;
            clones[i] = cGo.transform;
            cloneSrs[i] = sr;

            var aGo = new GameObject("Phantom Aura");
            aGo.transform.SetParent(cGo.transform, false);
            aGo.transform.localPosition = new Vector3(0f, -0.25f, 0f);
            aGo.transform.localScale = new Vector3(0.95f, 0.55f, 1f);
            var aSr = aGo.AddComponent<SpriteRenderer>();
            aSr.sprite = SurvivorSprites.Ring();
            aSr.sortingOrder = baseOrder - 1;
            auraSrs[i] = aSr;
        }
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (owner == null || !owner.IsConfigured || (gm != null && gm.IsGameOver))
        {
            Destroy(gameObject);
            return;
        }
        if (gm != null && gm.IsGameplayBlocked) return;

        float dt = Time.deltaTime;
        elapsed += dt;
        remaining -= dt;

        Vector2 fwd = ownerFacing != null && ownerFacing.Direction.sqrMagnitude > 0.01f ? ownerFacing.Direction.normalized : Vector2.right;
        Vector2 right = new Vector2(-fwd.y, fwd.x);
        Vector2[] offsets = count >= 3 ? OffsetsThree : OffsetsTwo;

        float fadeIn = Mathf.Clamp01(elapsed / 0.18f);
        float fadeOut = remaining < 0.35f ? Mathf.Clamp01(remaining / 0.35f) : 1f;
        float alpha = fadeIn * fadeOut;
        float pulse = 0.88f + 0.12f * Mathf.Sin(elapsed * 9f);
        Color tint = tier >= 3
            ? new Color(0.72f, 1f, 0.78f, 0.80f * alpha * pulse)
            : new Color(0.42f, 1f, 0.88f, 0.76f * alpha * pulse);
        Color auraCol = tier >= 3
            ? new Color(0.88f, 1f, 0.58f, 0.44f * alpha * CombatFeedbackFX.EffectAlpha)
            : new Color(0.38f, 1f, 0.84f, 0.42f * alpha * CombatFeedbackFX.EffectAlpha);

        for (int i = 0; i < count; i++)
        {
            if (clones[i] == null) continue;
            Vector2 local = offsets[i];
            float bob = Mathf.Sin(elapsed * 6f + i * 2.1f) * 0.10f;
            Vector3 targetPos = owner.transform.position + (Vector3)(fwd * local.x + right * local.y) + new Vector3(0f, bob, 0f);
            clones[i].position = Vector3.Lerp(clones[i].position, targetPos, 1f - Mathf.Exp(-10f * dt));

            if (cloneSrs[i] != null)
            {
                if (ownerSr != null)
                {
                    cloneSrs[i].sprite = ownerSr.sprite;
                    cloneSrs[i].flipX = ownerSr.flipX;
                }
                cloneSrs[i].color = tint;
            }
            if (auraSrs[i] != null) auraSrs[i].color = auraCol;
        }

        fireTimer -= dt;
        if (fireTimer <= 0f && remaining > 0.1f)
        {
            fireTimer = owner.PhantomFireInterval(tier);
            for (int i = 0; i < count; i++)
                if (clones[i] != null) owner.FireMoonPhantomArrow(clones[i].position, tier, false);
        }

        if (remaining <= 0f)
        {
            if (tier >= 3)
            {
                for (int i = 0; i < count; i++)
                    if (clones[i] != null) owner.FireMoonPhantomArrow(clones[i].position, tier, true);
                CameraFollow2D.Shake(0.12f, 0.10f);
            }
            for (int i = 0; i < count; i++)
                if (clones[i] != null) ClassShotEffect.ShowHitSpark(clones[i].position, new Color(0.45f, 1f, 0.85f, 0.72f), 0.55f);
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (active == this) active = null;
    }
}
