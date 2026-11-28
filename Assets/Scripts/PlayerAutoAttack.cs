using System.Collections.Generic;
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
    private WeaponUpgradeProfile sharedUpgrades = new WeaponUpgradeProfile();
    private readonly List<EquippedWeapon> weapons = new List<EquippedWeapon>(MaxWeapons);
    private readonly List<EnemyChase> targets = new List<EnemyChase>();
    private KnightSustain sustain;
    private PlayerFacing facing;
    private ClassSkillController skills;
    private ClassWeaponVisual weaponVisual;
    private AudioSource audioOut;
    private float projectileSpeed = 9f;
    private bool classConfigured;
    public WeaponUpgradeProfile CommonUpgrades => sharedUpgrades;
    public void AddCommonCriticalChance() { }
    public void AddCommonCriticalDamage() { }
    private int pinnedRepresentativeSlot = 0;
    public bool IsRepresentativeAutomatic => pinnedRepresentativeSlot < 0;
    public void SelectRepresentative(int slot)
    {
        if(slot < -1 || slot >= weapons.Count)return;
        pinnedRepresentativeSlot=slot;RefreshWeaponVisuals();
    }
    public int RepresentativeSlot
    {
        get
        {
            if(pinnedRepresentativeSlot>=0 && pinnedRepresentativeSlot<weapons.Count)return pinnedRepresentativeSlot;
            int best=0;
            for(int i=1;i<weapons.Count;i++)
                if(RepresentativeWeapon.Better(weapons[i],weapons[best])) best=i;
            return weapons.Count>0?best:-1;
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
    public bool CanAcquire(int choice) => CanAcquire(CurrentClass, choice);
    public bool CanAcquire(SurvivorClassKind kind, int choice)
    {
        if (!classConfigured || WeaponDatabase.Get(kind,choice) == null || weapons.Count >= MaxWeapons) return false;
        foreach (var weapon in weapons) if (weapon.Kind == kind && weapon.Choice == choice) return false;
        return true;
    }
    public bool AcquireWeapon(int choice) => AcquireWeapon(CurrentClass, choice);
    public bool AcquireWeapon(SurvivorClassKind kind, int choice)
    {
        if (!CanAcquire(kind, choice) || (kind != SurvivorClassKind.Knight && bulletPrefab == null)) return false;
        var d = kind == SurvivorClassKind.Knight ? SurvivorClassDefinition.KnightDefaults() :
            kind == SurvivorClassKind.Archer ? SurvivorClassDefinition.ArcherDefaults() :
            kind == SurvivorClassKind.Mage ? SurvivorClassDefinition.MageDefaults() : SurvivorClassDefinition.GunnerDefaults();
        // Never replace slot zero: its identity and every upgrade survive acquisition.
        var weapon = new EquippedWeapon(kind, d.damage, StartingInterval(kind, d), d.attackRange, d.projectileSpeed, sharedUpgrades);
        weapon.Specialize(choice); weapon.Timer = .18f; weapons.Add(weapon);
        RefreshWeaponVisuals(); return true;
    }
    public int CompatibleWeaponCount
    {
        get { int n = 0; foreach (var w in weapons) if (w.Kind == CurrentClass) n++; return Mathf.Max(1,n); }
    }
    public string EvolutionFor(int slot)
    {
        var w = WeaponAt(slot);
        if (w == null || w.Rank < 5 || w.Evolved) return null;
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
        weapons[slot].Evolve(name); RefreshWeaponVisuals(); return true;
    }
    public void RefreshWeaponVisuals()
    {
        if (weaponVisual == null) return;
        for (int i = 0; i < weapons.Count; i++)
            weaponVisual.SetSlot(i, weapons[i].Kind, weapons[i].Choice, weapons[i].SwordStyle, weapons[i].Size);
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
    public int DamageAfterUpgrade(int added) => First!=null?First.DamageAfterUpgrade(added):EffectiveAttackDamage+CombatNumbers.FromLegacy(added);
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
    public void ImproveAttackSpeed(float fraction) { sharedUpgrades.Speed++; sharedUpgrades.SpeedPower += Mathf.Clamp(fraction,0f,.5f)/Mathf.Max(.01f,1f-Mathf.Clamp(fraction,0f,.5f)); RefreshAttackTimer(); }
    public void AddCaliber() { sharedUpgrades.Caliber++; }
    public void AddSpread() { sharedUpgrades.Spread++; }
    public void IncreaseAttackDamage(int amount) { sharedUpgrades.Damage += Mathf.Max(0,amount); }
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
        if (kind == SurvivorClassKind.Knight) return "무기별 3타 연계 · 스킬: 5초간 흡혈 확률 증가";
        if (kind == SurvivorClassKind.Archer) return "적 무리 자동 조준 · 관통 사격 · 스킬: 화살 폭풍";
        if (kind == SurvivorClassKind.Mage) return "경험치와 시간으로 충전 · 스킬: 범위 폭발";
        return "적중으로 충전 · 스킬: 4초간 빠른 연사";
    }
    private void Awake()
    {
        facing=GetComponent<PlayerFacing>(); if(facing==null)facing=gameObject.AddComponent<PlayerFacing>();
        sustain = GetComponent<KnightSustain>();
        if (sustain == null) sustain = gameObject.AddComponent<KnightSustain>();
        skills = GetComponent<ClassSkillController>();
        if (skills == null) skills = gameObject.AddComponent<ClassSkillController>();
        var retired = GetComponent<SecondaryWeaponController>();
        if (retired != null) retired.enabled = false;
        audioOut = gameObject.AddComponent<AudioSource>();
        audioOut.playOnAwake = false; audioOut.spatialBlend = 0f;
    }
    public void ConfigureClass(SurvivorClassKind kind, SurvivorClassDefinition definition)
    {
        definition.Validate(); CurrentClass = kind;
        attackDamage = definition.damage; attackInterval = StartingInterval(kind, definition);
        attackRange = definition.attackRange; projectileSpeed = definition.projectileSpeed;
        sharedUpgrades = new WeaponUpgradeProfile();
        var gamble=GetComponent<RiftGamble>();if(gamble!=null)gamble.ResetForRun();
        pinnedRepresentativeSlot=0;
        var upgrades=GetComponent<LevelUpController>();if(upgrades!=null)upgrades.ResetForRun();
        weapons.Clear(); weapons.Add(new EquippedWeapon(kind, attackDamage, attackInterval, attackRange, projectileSpeed, sharedUpgrades));
        if (sustain != null) sustain.ResetForRun();
        if (skills != null) skills.ResetForRun();
        classConfigured = true;
        weaponVisual = GetComponent<ClassWeaponVisual>();
        RefreshWeaponVisuals();
    }
    public string CurrentWeaponStats(int slot) { var w=WeaponAt(slot); return w!=null?w.GetDetailedStats(IntervalFor(w),TravelSpeed(w)):""; }
    public float TravelSpeed(EquippedWeapon w) => Mathf.Max(.1f, w.Speed * Mathf.Clamp(projectileSpeedMultiplier, .25f, 1.5f));
    public float IntervalFor(EquippedWeapon w) => w.Interval * (skills != null && w.Kind == CurrentClass ? skills.AttackIntervalScale : 1f);
    private void SwingSword(EquippedWeapon w, int slot, Vector2 direction, bool finisher = false)
    {
        if (weaponVisual != null) weaponVisual.FireSlot(slot, direction);
        var hitRoll = w.RollHit();
        int rolledDamage = hitRoll.Amount;
        if(w.AttackType==WeaponAttackType.Reaper)
        {
            PlayerMeleeSwing.Spawn(transform,direction,w.MeleeReach,360f,rolledDamage,w.SustainWindow);
            return;
        }
        if (w.Evolved && finisher)
        {
            Vector3 center = transform.position + (Vector3)direction * w.MeleeReach * .6f;
            CombatTelegraph.Sector(center, Vector2.right, 1.35f, 360f, new Color(.45f,.9f,1f), .22f);
            var snapshot = new List<EnemyChase>(EnemyChase.Live);
            foreach (var foe in snapshot) if (foe != null && foe.IsAlive && Vector2.Distance(foe.transform.position, center) <= 1.35f) foe.TakeDamage(rolledDamage,hitRoll.CriticalTier);
        }
        if (finisher && w.ThrustLevel > 0)
        {
            PlayerMeleeSwing.SpawnThrust(transform, direction, w.MeleeReach * (1.6f + .2f * w.ThrustLevel),
                .35f * w.Size, CombatNumbers.LegacyCeil(rolledDamage,1.5f + .25f * w.ThrustLevel), w.SustainWindow,hitRoll.CriticalTier);
            return;
        }
        float arc = finisher ? 360f : (w.SwordStyle == 1 ? 90f : 110f) + w.Caliber * 10f;
        PlayerMeleeSwing.Spawn(transform, direction, w.MeleeReach, arc,
            finisher ? CombatNumbers.LegacyCeil(rolledDamage,1.5f) : rolledDamage, w.SustainWindow,hitRoll.CriticalTier);
    }
    private void Update()
    {
        if (!classConfigured ||
            (GameManager.Instance && GameManager.Instance.IsGameplayBlocked)) return;
        for (int slot = 0; slot < weapons.Count; slot++)
        {
            var w=weapons[slot];
            TickWeapon(w,slot,Time.deltaTime);
            // A work budget, not a fire-rate ceiling: remaining debt survives the next frame.
            int budget=7;
            while(w.Timer<=0f && w.ComboLeft==0 && budget-- >0) TickWeapon(w,slot,0f);
        }
    }
    private void TickWeapon(EquippedWeapon w, int slot, float delta)
    {
        // Keep extra slashes within the same attack period. A per-frame budget
        // carries excess work forward instead of discarding high-level upgrades.
        w.Timer -= delta;
        if (w.ComboLeft > 0)
        {
            w.ComboTimer -= delta;
            int budget = 8;
            while (w.ComboTimer <= 0f && w.ComboLeft > 0 && budget-- > 0)
            {
                CollectTargets(w.MeleeReach);
                Vector2 comboAim=targets.Count>0?DirectionTo(targets[0]):w.ComboDirection;
                SwingSword(w, slot, comboAim); w.ComboLeft--;
                w.ComboTimer += Mathf.Min(.12f, IntervalFor(w) * .35f / Mathf.Max(1,w.Spread));
            }
            if (w.ComboLeft > 0) return;
        }
        if (w.Timer > 0f) return;
        float range = w.Kind == SurvivorClassKind.Knight ? w.MeleeReach : w.Range;
        if (w.Kind == SurvivorClassKind.Knight && w.ThrustLevel > 0 && (w.Sequence + 1) % 3 == 0)
            range *= 1.6f + .2f * w.ThrustLevel;
        CollectTargets(range);
        if (targets.Count == 0) { w.Timer = .06f; return; }
        Vector2 direction = w.Kind==SurvivorClassKind.Archer
            ? ArcherTargeting.Choose(transform.position,targets,w) : DirectionTo(targets[0]);
        if (w.Kind == SurvivorClassKind.Knight)
        {
            w.ComboDirection = direction; w.Sequence++;
            w.SustainWindow = sustain != null && CurrentClass == SurvivorClassKind.Knight ? sustain.NewAttack() : null;
            SwingSword(w, slot, direction, w.Sequence % 3 == 0);
            w.ComboLeft = w.Spread; w.ComboTimer = Mathf.Min(.12f, IntervalFor(w) * .35f / Mathf.Max(1,w.Spread));
        }
        else if(w.AttackType==WeaponAttackType.ChainLightning)
        {
            if(weaponVisual!=null)weaponVisual.FireSlot(slot,direction);
            var charge=skills!=null && w.Kind==CurrentClass?skills.NewRangedAttack(w.Interval,w.ChainTargets):null;
            WeaponSpecialAttacks.Lightning(transform.position,targets[0],w,charge);
            PlayShot(.25f,w.Kind);
        }
        else
        {
            if (weaponVisual != null) weaponVisual.FireSlot(slot, direction);
            var window = skills != null && w.Kind == CurrentClass ? skills.NewRangedAttack(w.Interval, w.Projectiles) : null;
            for (int i = 0; i < w.Projectiles; i++)
                SpawnProjectile(w, Quaternion.Euler(0, 0, ArcherTargeting.FanOffset(i, w.Projectiles)) * (Vector3)direction,
                    w.RollHit(), w.Piercing, window);
            PlayShot(.35f, w.Kind);
        }
        w.Timer += IntervalFor(w);
    }
    private Vector2 DirectionTo(EnemyChase target)
    {
        Vector2 offset=target.transform.position-transform.position;
        return offset.sqrMagnitude>.0001f?offset.normalized:facing.Direction;
    }
    private void CollectTargets(float range)
    {
        targets.Clear();
        foreach (var enemy in EnemyChase.Live)
            if (enemy != null && enemy.isActiveAndEnabled && enemy.IsAlive &&
                ((Vector2)(enemy.transform.position - transform.position)).sqrMagnitude <= range * range) targets.Add(enemy);
        targets.Sort((a, b) => (a.transform.position - transform.position).sqrMagnitude.CompareTo(
            (b.transform.position - transform.position).sqrMagnitude));
    }
    private void SpawnProjectile(EquippedWeapon w, Vector2 direction, DamageRoll roll, int hits, ClassSkillController.HitWindow window, bool skillShot=false)
    {
        if (bulletPrefab == null) return;
        var bullet = Instantiate(bulletPrefab, transform.position, Quaternion.identity);
        float speed = TravelSpeed(w);
        if(w.AttackType==WeaponAttackType.PoisonArrow && !skillShot)bullet.SetPoison(w.PoisonDamage,w.PoisonDuration);
        bullet.SetDamageVisual(skillShot?DamageVisualKind.Skill:w.AttackType==WeaponAttackType.Rocket || w.Choice==2?DamageVisualKind.Heavy:DamageVisualKind.Normal);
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
        if (w.Evolved) bullet.SetBuildTint(new Color(.5f,.95f,1f), w.IsLance);
        else if (w.Build != null) bullet.SetBuildTint(w.Build.color, w.IsLance);
    }
    private void PlayShot(float volume, SurvivorClassKind? weaponKind = null)
    {
        var kind = weaponKind ?? CurrentClass;
        AudioClip clip = kind == SurvivorClassKind.Archer ? bowShot : kind == SurvivorClassKind.Mage ? magicShot : gunShot;
        if (clip != null && audioOut != null) audioOut.PlayOneShot(clip, volume);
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
    public void FireArcherSkillVolley()
    {
        if (!classConfigured || CurrentClass != SurvivorClassKind.Archer ||
            (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        var w = SkillWeapon; var target = FindNearestTarget(); if (target == null) return;
        Vector2 direction = DirectionTo(target);
        if (weaponVisual != null) weaponVisual.FireSlot(weapons.IndexOf(w), direction);
        for (int i = -2; i <= 2; i++) SpawnProjectile(w, Quaternion.Euler(0, 0, i * 12f) * (Vector3)direction, w.RollHit(), Mathf.Max(3, w.Piercing), null, true);
        PlayShot(.3f);
    }
    public void CastMageSkill()
    {
        if (!classConfigured || CurrentClass != SurvivorClassKind.Mage ||
            (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        var w = SkillWeapon; var target = FindNearestTarget(); if (target == null) return;
        Vector3 center = target.transform.position; float radius = 3.2f * w.Size;
        var roll=w.RollHit();
        int damage = CombatNumbers.LegacyCeil(roll.Amount,5f);
        var snapshot = EnemyChase.Live.ToArray();
        foreach (var enemy in snapshot)
            if (enemy != null && enemy.IsAlive && ((Vector2)(enemy.transform.position - center)).sqrMagnitude <= radius * radius)
                enemy.TakeDamage(damage,roll.CriticalTier,DamageVisualKind.Skill);
        ClassShotEffect.ShowExplosion(center, radius); PlayShot(.5f);
    }
}

