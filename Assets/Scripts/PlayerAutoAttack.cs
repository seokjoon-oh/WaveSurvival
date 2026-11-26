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
    private KnightSustain sustain;
    private KnightSustain.HitWindow sustainWindow;
    public float ProjectileTravelSpeed => Mathf.Max(0.1f,
        projectileSpeed * (Build != null ? Build.speed : 1f) * Mathf.Clamp(projectileSpeedMultiplier, 0.25f, 1.5f));
    private float attackTimer;
    private ClassSkillController skills;
    public ClassSkillController Skills => skills;
    private int attackSequence;
    public int SwordStyle { get; private set; } // 0 standard, 1 katana, 2 greatsword
    public int ThrustLevel { get; private set; }
    public int BuildChoice { get; private set; }
    public WeaponBuild Build => WeaponBuild.Get(CurrentClass, BuildChoice);
    public int ProjectileCount => (Build != null ? Build.pellets : 1) + Spread;
    public string BuildName => Build != null ? Build.name : SurvivorClassDefinition.WeaponName(CurrentClass);
    public void ChooseBuild(int choice)
    {
        if (!classConfigured || BuildChoice != 0 || choice < 1 || choice > 3) return;
        BuildChoice = choice;
        if (CurrentClass == SurvivorClassKind.Knight)
        {
            if (choice <= 2) ChooseSwordStyle(choice);
            else ThrustLevel = Mathf.Max(1, ThrustLevel);
        }
        // Keep the existing attack cooldown and skill charge when choosing a build.
        if (weaponVisual != null) weaponVisual.SetBuild(choice);
    }
    // Compatibility adapters for old scene UnityEvents. Ammunition no longer gates attacks.
    public int Ammo => 0;
    public int Capacity => 0;
    public bool IsReloading => false;
    public float ReloadRemaining => 0f;
    public float ReloadDuration => 0f;
    public float ReloadAfterUpgrade(int added) => 0f;
    public bool IsConfigured => classConfigured;
    public string WeaponStatus => BuildName + " · 자동 공격" +
        (CurrentClass == SurvivorClassKind.Knight ? " · 연계 " + (attackSequence % 3 + 1) + "/3" : "") +
        (MobileGameControls.TouchUIActive ? " · 오른쪽 버튼: 스킬" : " · R: 스킬");
    public float StartingInterval(SurvivorClassKind kind, SurvivorClassDefinition definition) =>
        kind == SurvivorClassKind.Gunner ? Mathf.Max(definition.attackInterval, gunnerMinimumInterval) * 1.4f :
        kind == SurvivorClassKind.Archer ? definition.attackInterval + .1f :
        kind == SurvivorClassKind.Mage ? definition.attackInterval * 1.15f : definition.attackInterval;
    public string PacingDescription(SurvivorClassKind kind)
    {
        if (kind == SurvivorClassKind.Knight) return "3타 연계 · 스킬: 5초간 흡혈 확률 증가";
        if (kind == SurvivorClassKind.Archer) return "회수 화살로 충전 · 스킬: 화살 폭풍";
        if (kind == SurvivorClassKind.Mage) return "경험치와 시간으로 충전 · 스킬: 범위 폭발";
        return "적중으로 충전 · 스킬: 4초간 빠른 연사";
    }
    public void ImproveReload() { if (skills != null) skills.ImproveChargeRate(); }
    public void ChooseSwordStyle(int style)
    {
        if (CurrentClass != SurvivorClassKind.Knight || SwordStyle != 0 || (style != 1 && style != 2)) return;
        SwordStyle = style;
        if (weaponVisual != null) { weaponVisual.SetSwordStyle(style); weaponVisual.SetSize(AttackSize); }
    }
    public void ImproveThrust() { if (CurrentClass == SurvivorClassKind.Knight) ThrustLevel++; }
    public void BeginReload() { TryActivateSkill(); }
    public bool TryActivateSkill() => skills != null && skills.TryActivate();
    public void RefreshAttackTimer() { attackTimer = Mathf.Min(attackTimer, AttackInterval); }
    private int attackUpgradeBonus;
    private int sizeLevel;
    private int comboLeft;
    private float comboTimer;
    private Vector2 comboDirection;
    public float AttackSize => 1f + 0.15f * sizeLevel;
    public float MeleeReach => attackRange * AttackSize * (SwordStyle == 2 ? 1.25f : 1f);
    public void IncreaseAttackSize() { sizeLevel++; if (CurrentClass == SurvivorClassKind.Knight && weaponVisual != null) weaponVisual.SetSize(AttackSize); }
    private AudioSource audioOut;
    private ClassWeaponVisual weaponVisual;
    private float projectileSpeed = 9f;
    private bool classConfigured;
    private readonly List<EnemyChase> targets = new List<EnemyChase>();

    public SurvivorClassKind CurrentClass { get; private set; } = SurvivorClassKind.Gunner;
    public bool HasBulletPrefab => bulletPrefab != null;
    public int AttackDamage => attackDamage + attackUpgradeBonus;
    public int EffectiveAttackDamage => DamageAfterUpgrade(0);
    public int DamageAfterUpgrade(int added) => CurrentClass == SurvivorClassKind.Knight ?
        attackDamage + attackUpgradeBonus + added + Caliber + (SwordStyle == 2 ? 1 : 0) :
        Mathf.Max(1, Mathf.CeilToInt(attackDamage * (Build != null ? Build.damage : 1f))) + attackUpgradeBonus + added +
        (CurrentClass == SurvivorClassKind.Gunner ? Caliber : 0);
    public float BaseAttackInterval => Mathf.Max(0.1f, attackInterval * (Build != null ? Build.interval : 1f) * (SwordStyle == 1 ? 0.85f : SwordStyle == 2 ? 1.2f : 1f));
    public float AttackInterval => Mathf.Max(.1f, BaseAttackInterval * (skills != null ? skills.AttackIntervalScale : 1f));
    public float AttackRange => attackRange * (Build != null ? Build.range : 1f);
    public int Caliber { get; private set; }
    public int Spread { get; private set; }
    public int PiercingHits => CurrentClass == SurvivorClassKind.Archer ? (Build != null ? Build.piercing : 2) + Caliber : 1;
    public bool IsMagicLance => CurrentClass == SurvivorClassKind.Mage && BuildChoice == 2;
    public float ExplosionRadius => CurrentClass == SurvivorClassKind.Mage ? ((Build != null ? Build.blast : 1.2f) + 0.35f * Caliber) * AttackSize : 0f;
    public string ProjectileName => CurrentClass == SurvivorClassKind.Knight ? "검" : CurrentClass == SurvivorClassKind.Archer ? "화살" :
        CurrentClass == SurvivorClassKind.Mage ? "마법탄" : "총알";
    public string CaliberUpgradeName => CurrentClass == SurvivorClassKind.Knight ? "검술 숙련" : CurrentClass == SurvivorClassKind.Archer ? "관통 화살" :
        CurrentClass == SurvivorClassKind.Mage ? "폭발 범위" : "탄두 강화";
    public string SpreadUpgradeName => CurrentClass == SurvivorClassKind.Knight ? "연속 베기" : CurrentClass == SurvivorClassKind.Archer ? "다중 화살" :
        CurrentClass == SurvivorClassKind.Mage ? "다중 마법탄" : "분산 사격";
    public string CaliberUpgradeDescription
    {
        get
        {
            if (CurrentClass == SurvivorClassKind.Knight) return "베기 피해 +1 · 공격 각도 +10도";
            if (CurrentClass == SurvivorClassKind.Mage)
                return "폭발 반경 +" + (0.35f * AttackSize).ToString("0.00") + "\n" + ExplosionRadius.ToString("0.00") + " → " +
                    (ExplosionRadius + 0.35f * AttackSize).ToString("0.00") + "\n범위 안 적에게 각각 1회 피해";
            if (CurrentClass == SurvivorClassKind.Gunner) return "기본 타격 피해 +1\n" + EffectiveAttackDamage + " → " +
                (EffectiveAttackDamage + 1) + "\n탄환 크기와 판정 범위 증가";
            return "관통 가능한 적 +1\n총 명중 수 " + PiercingHits + " → " + (PiercingHits + 1);
        }
    }

    private void Awake()
    {
        sustain = GetComponent<KnightSustain>();
        if (sustain == null) sustain = gameObject.AddComponent<KnightSustain>();
        skills = GetComponent<ClassSkillController>();
        if (skills == null) skills = gameObject.AddComponent<ClassSkillController>();
        audioOut = gameObject.AddComponent<AudioSource>();
        audioOut.playOnAwake = false;
        audioOut.spatialBlend = 0f;
    }

    public void ConfigureClass(SurvivorClassKind kind, SurvivorClassDefinition definition)
    {
        definition.Validate();
        CurrentClass = kind;
        attackDamage = definition.damage;
        attackUpgradeBonus = 0;
        attackInterval = StartingInterval(kind, definition);
        attackRange = definition.attackRange;
        projectileSpeed = definition.projectileSpeed;
        Caliber = 0; BuildChoice = 0; sustainWindow = null;
        if (sustain != null) sustain.ResetForRun();
        SwordStyle = 0; ThrustLevel = 0; attackSequence = 0;
        if (skills != null) skills.ResetForRun();
        sizeLevel = 0; comboLeft = 0;
        Spread = 0;
        attackTimer = 0f;
        classConfigured = true;
        weaponVisual = GetComponent<ClassWeaponVisual>();
    }

    public void ImproveAttackSpeed(float fraction)
    {
        float styleFactor = (Build != null ? Build.interval : 1f) * (SwordStyle == 1 ? 0.85f : SwordStyle == 2 ? 1.2f : 1f);
        attackInterval = Mathf.Max(0.1f / styleFactor, attackInterval * (1f - Mathf.Clamp(fraction, 0f, 0.5f)));
        attackTimer = Mathf.Min(attackTimer, AttackInterval);
    }
    public void AddCaliber() { Caliber++; }
    public void AddSpread() { Spread++; }
    public void IncreaseAttackDamage(int amount) { if (amount > 0) attackUpgradeBonus += amount; }

    private void SwingSword(Vector2 direction, bool finisher = false)
    {
        if (weaponVisual != null) weaponVisual.Fire(direction);
        if (finisher && ThrustLevel > 0)
        {
            PlayerMeleeSwing.SpawnThrust(transform, direction, MeleeReach * (1.6f + 0.2f * ThrustLevel),
                0.35f * AttackSize, Mathf.CeilToInt(EffectiveAttackDamage * (1.5f + 0.25f * ThrustLevel)), sustainWindow);
            return;
        }
        float arc = finisher ? 360f : (SwordStyle == 1 ? 90f : 110f) + Caliber * 10f;
        PlayerMeleeSwing.Spawn(transform, direction, MeleeReach, arc,
            finisher ? Mathf.CeilToInt(EffectiveAttackDamage * 1.5f) : EffectiveAttackDamage, sustainWindow);
    }

    private void Update()
    {
        if (!classConfigured || (CurrentClass != SurvivorClassKind.Knight && !bulletPrefab) ||
            (GameManager.Instance && GameManager.Instance.IsGameplayBlocked)) return;
        if (comboLeft > 0)
        {
            comboTimer -= Time.deltaTime;
            if (comboTimer <= 0f) { SwingSword(comboDirection); comboLeft--; comboTimer = 0.20f; }
            return;
        }
        attackTimer -= Time.deltaTime;
        if (attackTimer > 0f) return;
        targets.Clear();
        float searchRange = CurrentClass == SurvivorClassKind.Knight ? MeleeReach : AttackRange;
        if (CurrentClass == SurvivorClassKind.Knight && ThrustLevel > 0 && (attackSequence + 1) % 3 == 0)
            searchRange *= 1.6f + 0.2f * ThrustLevel;
        float rangeSquared = searchRange * searchRange;
        foreach (var enemy in EnemyChase.Live)
            if (enemy && enemy.IsAlive &&
                ((Vector2)(enemy.transform.position - transform.position)).sqrMagnitude <= rangeSquared)
                targets.Add(enemy);
        if (targets.Count == 0) { attackTimer = 0.06f; return; }
        targets.Sort((a, b) => (a.transform.position - transform.position).sqrMagnitude.CompareTo(
            (b.transform.position - transform.position).sqrMagnitude));
        Vector2 direction = targets[0].transform.position - transform.position;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.right;
        direction.Normalize();

        if (CurrentClass == SurvivorClassKind.Knight)
        {
            comboDirection = direction;
            attackSequence++;
            sustainWindow = sustain != null ? sustain.NewAttack() : null;
            SwingSword(direction, attackSequence % 3 == 0);
            comboLeft = Spread; comboTimer = 0.20f;
            attackTimer = AttackInterval;
            return;
        }
        if (weaponVisual != null) weaponVisual.Fire(direction);
        int count = ProjectileCount;
        var chargeWindow = skills != null ? skills.NewRangedAttack(BaseAttackInterval, count) : null;
        for (int i = 0; i < count; i++)
        {
            int pair = (i + 1) / 2;
            int maxPairs = Mathf.Max(1, Mathf.CeilToInt((count - 1) / 2f));
            float angleStep = Mathf.Min(16f, 80f / maxPairs);
            float offset = i == 0 ? 0f : pair * angleStep * (i % 2 == 1 ? 1f : -1f);
            SpawnProjectile(Quaternion.Euler(0, 0, offset) * (Vector3)direction,
                EffectiveAttackDamage, PiercingHits, chargeWindow);
        }
        AudioClip sound = CurrentClass == SurvivorClassKind.Archer ? bowShot :
            CurrentClass == SurvivorClassKind.Mage ? magicShot : gunShot;
        if (sound != null) audioOut.PlayOneShot(sound, 0.35f);
        attackTimer = AttackInterval;
    }
    private void SpawnProjectile(Vector2 direction, int damage, int hits, ClassSkillController.HitWindow chargeWindow)
    {
        if (bulletPrefab == null) return;
        var bullet = Instantiate(bulletPrefab, transform.position, Quaternion.identity);
        bullet.SetDamage(damage);
        bullet.ConfigureClass(CurrentClass, ProjectileTravelSpeed, ExplosionRadius,
            (AttackRange + .5f) / ProjectileTravelSpeed);
        bullet.SetMaxTravelDistance(AttackRange + .5f);
        if (CurrentClass == SurvivorClassKind.Gunner)
        {
            bullet.transform.localScale *= (1f + .35f * Caliber) * AttackSize;
            bullet.SetHitRadius((.22f + .09f * Caliber) * AttackSize);
        }
        else
        {
            bullet.transform.localScale *= AttackSize;
            bullet.SetHitRadius((CurrentClass == SurvivorClassKind.Archer ? .24f : .30f) * AttackSize);
        }
        bullet.SetChargeWindow(chargeWindow);
        bullet.Launch(direction, hits);
        if (Build != null) bullet.SetBuildTint(Build.color, IsMagicLance);
    }
    public EnemyChase FindNearestTarget()
    {
        EnemyChase nearest = null; float best = AttackRange * AttackRange;
        foreach (var enemy in EnemyChase.Live)
        {
            if (enemy == null || !enemy.IsAlive) continue;
            float distance = ((Vector2)(enemy.transform.position - transform.position)).sqrMagnitude;
            if (distance > best) continue;
            nearest = enemy; best = distance;
        }
        return nearest;
    }
    public void FireArcherSkillVolley()
    {
        if (!classConfigured || CurrentClass != SurvivorClassKind.Archer ||
            (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        var target = FindNearestTarget(); if (target == null) return;
        Vector2 direction = target.transform.position - transform.position;
        direction = direction.sqrMagnitude < .0001f ? Vector2.right : direction.normalized;
        if (weaponVisual != null) weaponVisual.Fire(direction);
        for (int i = -2; i <= 2; i++)
            SpawnProjectile(Quaternion.Euler(0,0,i * 12f) * (Vector3)direction,
                EffectiveAttackDamage, Mathf.Max(3, PiercingHits), null);
        if (bowShot != null && audioOut != null) audioOut.PlayOneShot(bowShot, .3f);
    }
    public void CastMageSkill()
    {
        if (!classConfigured || CurrentClass != SurvivorClassKind.Mage ||
            (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        var target = FindNearestTarget(); if (target == null) return;
        Vector3 center = target.transform.position;
        float radius = 3.2f * AttackSize;
        int damage = Mathf.CeilToInt(EffectiveAttackDamage * 5f);
        var snapshot = EnemyChase.Live.ToArray();
        foreach (var enemy in snapshot)
            if (enemy != null && enemy.IsAlive && ((Vector2)(enemy.transform.position - center)).sqrMagnitude <= radius * radius)
                enemy.TakeDamage(damage);
        ClassShotEffect.ShowExplosion(center, radius);
        if (magicShot != null && audioOut != null) audioOut.PlayOneShot(magicShot, .5f);
    }

}

