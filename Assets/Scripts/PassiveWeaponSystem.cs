using System.Collections.Generic;
using UnityEngine;

public enum PassiveWeaponKind
{
    RiftPulse = 0,       // Common: 균열의 파동 (AoE pulse + knockback + vulnerability)
    AstralSatellites = 1,// Common: 별빛 위성 (2~5 orbiting light orbs)
    VoidSingularity = 2, // Common: 공허의 인력구 (pickup radius + mini black hole pull)
    EmberBoots = 3,      // Common: 잿불 장화 (burning fire trail while moving)
    FrostCrystal = 4,    // Common: 서리 결정 (periodic frost ring burst + knockback)
    LightningTotem = 5,  // Common: 번개 토템 (periodic sky lightning + chain arc)
    BloodmoonChalice = 6,// Rare:   혈월의 잔 (kill heal w/ 12s CD + full-HP damage buff)
    ChronoHourglass = 7, // Rare:   시간의 모래시계 (haste + skill charge + slow pulse)
    AegisWall = 8,       // Rare:   수호의 성벽 (periodic shield regen 24s -> 14s)
    ReaperSeal = 9       // Rare:   사신의 인장 (normal-mob execute + boss finisher bonus)
}

// 4th-slot exclusive Passive Weapon system (unlocked after 3 evolved/transcendent weapons, max Lv.5).
public sealed class PassiveWeaponSystem : MonoBehaviour
{
    public const int MaxLevel = 5;
    public const int TotalCount = 10;
    public static PassiveWeaponSystem Active { get; private set; }

    private PassiveWeaponKind? owned;
    public bool HasPassive => owned.HasValue;
    public PassiveWeaponKind CurrentKind => owned ?? PassiveWeaponKind.RiftPulse;
    public int Level { get; private set; }
    public long TotalDamageDealt { get; private set; }
    public bool IsMaxLevel => Level >= MaxLevel;

    private PlayerAutoAttack attack;
    private PlayerHealth health;
    private PlayerExperience xp;
    private float pulseTimer, orbitAngle, blackHoleTimer, trailTimer, frostTimer, totemTimer, chronoTimer, aegisTimer;
    private float bloodBuffUntil, bloodHealReadyAt;
    private int bloodKillCount;
    private Vector3 lastTrailPos;
    private readonly List<Transform> satellites = new List<Transform>(6);
    private static readonly List<EnemyChase> scratch = new List<EnemyChase>(48);
    private static readonly Dictionary<int, float> vulnerableUntil = new Dictionary<int, float>(64);
    private static Sprite iconSprite;
    private static Sprite orbSprite;

    public static bool IsRare(PassiveWeaponKind kind) => (int)kind >= 6;
    public static int WeightOf(PassiveWeaponKind kind) => IsRare(kind) ? 12 : 30;

    public static string NameOf(PassiveWeaponKind kind)
    {
        switch (kind)
        {
            case PassiveWeaponKind.RiftPulse: return "균열의 파동";
            case PassiveWeaponKind.AstralSatellites: return "별빛 위성";
            case PassiveWeaponKind.VoidSingularity: return "공허의 인력구";
            case PassiveWeaponKind.EmberBoots: return "잿불 장화";
            case PassiveWeaponKind.FrostCrystal: return "서리 결정";
            case PassiveWeaponKind.LightningTotem: return "번개 토템";
            case PassiveWeaponKind.BloodmoonChalice: return "혈월의 잔";
            case PassiveWeaponKind.ChronoHourglass: return "시간의 모래시계";
            case PassiveWeaponKind.AegisWall: return "수호의 성벽";
            default: return "사신의 인장";
        }
    }

    public static Color ColorOf(PassiveWeaponKind kind)
    {
        switch (kind)
        {
            case PassiveWeaponKind.RiftPulse: return new Color(0.76f, 0.42f, 1f);
            case PassiveWeaponKind.AstralSatellites: return new Color(0.48f, 0.90f, 1f);
            case PassiveWeaponKind.VoidSingularity: return new Color(0.56f, 0.34f, 0.95f);
            case PassiveWeaponKind.EmberBoots: return new Color(1f, 0.46f, 0.16f);
            case PassiveWeaponKind.FrostCrystal: return new Color(0.42f, 0.96f, 1f);
            case PassiveWeaponKind.LightningTotem: return new Color(1f, 0.90f, 0.35f);
            case PassiveWeaponKind.BloodmoonChalice: return new Color(0.98f, 0.24f, 0.38f);
            case PassiveWeaponKind.ChronoHourglass: return new Color(1f, 0.82f, 0.30f);
            case PassiveWeaponKind.AegisWall: return new Color(0.55f, 0.85f, 1f);
            default: return new Color(0.88f, 0.30f, 0.55f);
        }
    }

    public static string SummaryOf(PassiveWeaponKind kind, int lv)
    {
        int l = Mathf.Clamp(lv, 1, MaxLevel);
        switch (kind)
        {
            case PassiveWeaponKind.RiftPulse:
                return $"주변 파동 피해 · 반경 {(2.1f + (l - 1) * 0.30f):0.0} · 취약 +{10 + (l - 1) * 3}%";
            case PassiveWeaponKind.AstralSatellites:
                return $"공전 성좌 구체 {1 + l}개 · 접촉 피해+밀치기";
            case PassiveWeaponKind.VoidSingularity:
                return $"획득 반경 +{(1.0f + (l - 1) * 0.4f):0.0} · {(5.2f - (l - 1) * 0.4f):0.0}초마다 블랙홀";
            case PassiveWeaponKind.EmberBoots:
                return $"이동 시 화염 장판 · 반경 {(0.95f + (l - 1) * 0.14f):0.00}";
            case PassiveWeaponKind.FrostCrystal:
                return $"{(3.6f - (l - 1) * 0.3f):0.0}초마다 얼음 폭발 · 반경 {(2.1f + (l - 1) * 0.25f):0.0}";
            case PassiveWeaponKind.LightningTotem:
                return $"{(2.6f - (l - 1) * 0.25f):0.0}초마다 벼락 · 연쇄 {2 + (l - 1)}명";
            case PassiveWeaponKind.BloodmoonChalice:
                return $"{35 - (l - 1) * 3}처치당 회복(쿨12초) · 풀피 공+{12 + (l - 1) * 2}%";
            case PassiveWeaponKind.ChronoHourglass:
                return $"공속 +{6 + (l - 1) * 2.5f:0.#}% · 궁충전 +{10 + (l - 1) * 3.5f:0.#}% · 둔화 파동";
            case PassiveWeaponKind.AegisWall:
                return $"보호막 +1 보유 · {24 - (l - 1) * 2.5f:0.#}초마다 자동 재생";
            default:
                return $"잡몹 체력 {12 + (l - 1) * 1.5f:0.#}%↓ 처형 · 보스 마무리 +{10 + (l - 1) * 2}%";
        }
    }

    public static Sprite IconSprite
    {
        get
        {
            if (iconSprite != null) return iconSprite;
            const int sz = 24;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = Mathf.Abs((x - half) / half), dy = Mathf.Abs((y - half) / half);
                    float d = dx + dy;
                    if (d > 0.95f) px[y * sz + x] = new Color32(0, 0, 0, 0);
                    else if (d > 0.80f) px[y * sz + x] = new Color32(20, 12, 26, 255);
                    else if (d < 0.35f) px[y * sz + x] = new Color32(255, 255, 248, 255);
                    else px[y * sz + x] = new Color32(235, 235, 245, 255);
                }
            }
            tex.SetPixels32(px); tex.Apply(false, false);
            iconSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), Vector2.one * 0.5f, 24f);
            return iconSprite;
        }
    }

    private static Sprite OrbSprite
    {
        get
        {
            if (orbSprite != null) return orbSprite;
            const int sz = 20;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half, dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = r > 1f ? (byte)0 : (byte)Mathf.RoundToInt(Mathf.Pow(1f - r, 1.2f) * 255f);
                    px[y * sz + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px); tex.Apply(false, false);
            orbSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), Vector2.one * 0.5f, 20f);
            return orbSprite;
        }
    }

    public static List<PassiveWeaponKind> RollThreeCandidates()
    {
        var pool = new List<PassiveWeaponKind>(TotalCount);
        for (int i = 0; i < TotalCount; i++) pool.Add((PassiveWeaponKind)i);
        var picks = new List<PassiveWeaponKind>(3);
        while (picks.Count < 3 && pool.Count > 0)
        {
            int totalW = 0;
            for (int i = 0; i < pool.Count; i++) totalW += WeightOf(pool[i]);
            int roll = Random.Range(0, totalW);
            int acc = 0;
            int chosenIdx = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                acc += WeightOf(pool[i]);
                if (roll < acc) { chosenIdx = i; break; }
            }
            picks.Add(pool[chosenIdx]);
            pool.RemoveAt(chosenIdx);
        }
        return picks;
    }

    public static float AttackIntervalScale
    {
        get
        {
            if (Active == null || !Active.HasPassive || Active.CurrentKind != PassiveWeaponKind.ChronoHourglass) return 1f;
            float haste = 0.06f + (Active.Level - 1) * 0.025f;
            return 1f / (1f + haste);
        }
    }

    public static float SkillChargeBonus
    {
        get
        {
            if (Active == null || !Active.HasPassive || Active.CurrentKind != PassiveWeaponKind.ChronoHourglass) return 0f;
            return 0.10f + (Active.Level - 1) * 0.035f;
        }
    }

    public static int ModifyIncomingDamage(EnemyChase enemy, int damage)
    {
        if (Active == null || !Active.HasPassive || enemy == null || damage <= 0) return damage;
        float mult = 1f;
        int id = enemy.GetEntityId().GetHashCode();
        if (Active.CurrentKind == PassiveWeaponKind.RiftPulse && vulnerableUntil.TryGetValue(id, out float until) && Time.time <= until)
            mult += 0.10f + (Active.Level - 1) * 0.03f;
        if (Active.CurrentKind == PassiveWeaponKind.BloodmoonChalice && Time.time <= Active.bloodBuffUntil)
            mult += 0.12f + (Active.Level - 1) * 0.02f;
        if (Active.CurrentKind == PassiveWeaponKind.ReaperSeal)
        {
            if ((enemy.IsBoss || enemy.EncounterRole == 'E') && enemy.HealthRatio <= 0.35f)
                mult += 0.10f + (Active.Level - 1) * 0.02f;
            else if (!enemy.IsBoss && enemy.EncounterRole != 'E')
            {
                float execThreshold = 0.12f + (Active.Level - 1) * 0.015f;
                if (enemy.HealthRatio <= execThreshold) return (int)System.Math.Min(int.MaxValue, System.Math.Max((long)damage, enemy.CurrentHealth));
            }
        }
        return mult > 1f ? Mathf.CeilToInt(damage * mult) : damage;
    }

    public static void OnEnemyKilled(EnemyChase enemy)
    {
        if (enemy != null) vulnerableUntil.Remove(enemy.GetEntityId().GetHashCode());
        if (Active == null || !Active.HasPassive || Active.CurrentKind != PassiveWeaponKind.BloodmoonChalice) return;
        Active.bloodKillCount++;
        int needed = 35 - (Active.Level - 1) * 3;
        if (Active.bloodKillCount >= needed)
        {
            Active.bloodKillCount = 0;
            if (Active.health != null && Active.health.CurrentHealth > 0)
            {
                if (Active.health.CurrentHealth < Active.health.MaxHealth && Time.time >= Active.bloodHealReadyAt)
                {
                    Active.bloodHealReadyAt = Time.time + 12f;
                    Active.health.Heal(1);
                    KnightRecoveryEffect.Show(Active.transform, 1, "혈월의 잔 회복 +1");
                }
                else
                {
                    Active.bloodBuffUntil = Time.time + 5.0f;
                    KnightRecoveryEffect.Show(Active.transform, 1, "혈월의 잔: 공격력 강화!");
                }
            }
        }
    }

    private void Awake()
    {
        Active = this;
        attack = GetComponent<PlayerAutoAttack>();
        health = GetComponent<PlayerHealth>();
        xp = GetComponent<PlayerExperience>();
    }

    private void OnDestroy()
    {
        if (Active == this) Active = null;
        ClearSatellites();
    }

    public void ResetForRun()
    {
        owned = null;
        Level = 0;
        TotalDamageDealt = 0L;
        pulseTimer = blackHoleTimer = trailTimer = frostTimer = totemTimer = chronoTimer = aegisTimer = 0f;
        bloodBuffUntil = bloodHealReadyAt = 0f;
        bloodKillCount = 0;
        vulnerableUntil.Clear();
        ClearSatellites();
    }

    public bool Acquire(PassiveWeaponKind kind)
    {
        if (HasPassive) return false;
        owned = kind;
        Level = 1;
        lastTrailPos = transform.position;
        if (kind == PassiveWeaponKind.VoidSingularity && xp != null) xp.IncreasePickupRadius(1.0f);
        if (kind == PassiveWeaponKind.AegisWall && health != null) health.IncreaseShield(1);
        if (kind == PassiveWeaponKind.AstralSatellites) RebuildSatellites();
        EvolutionCodex.UnlockPassive(kind);
        AchievementSystem.Unlock("first_passive");
        CombatFeedbackFX.PlayRelicChime();
        KnightRecoveryEffect.Show(transform, 1, $"패시브 획득: {NameOf(kind)}!");
        return true;
    }

    public bool Upgrade()
    {
        if (!HasPassive || IsMaxLevel) return false;
        Level++;
        if (CurrentKind == PassiveWeaponKind.VoidSingularity && xp != null) xp.IncreasePickupRadius(0.4f);
        if (CurrentKind == PassiveWeaponKind.AstralSatellites) RebuildSatellites();
        return true;
    }

    private void ClearSatellites()
    {
        for (int i = 0; i < satellites.Count; i++)
            if (satellites[i] != null) Destroy(satellites[i].gameObject);
        satellites.Clear();
    }

    private void RebuildSatellites()
    {
        ClearSatellites();
        int count = 1 + Level; // Lv.1=2 .. Lv.5=6 -> cap at 5? Actually Lv.1=2, Lv.2=3, Lv.3=4, Lv.4=5, Lv.5=5 (faster)
        if (count > 5) count = 5;
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Astral Satellite " + i);
            go.transform.localScale = Vector3.one * 0.58f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = OrbSprite;
            sr.color = ColorOf(PassiveWeaponKind.AstralSatellites);
            sr.sortingOrder = 24;
            satellites.Add(go.transform);
        }
    }

    private int BasePassiveDamage => 320 + (attack != null ? Mathf.RoundToInt(CombatNumbers.FromLegacy(attack.CommonUpgrades.Damage) * 0.80f) : 0) + (Level - 1) * 145;

    private void Update()
    {
        if (!HasPassive || health == null || health.CurrentHealth <= 0) return;
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameplayBlocked) return;
        if (WaveSpawner.Active == null || !WaveSpawner.Active.IsCombatActive) return;

        float dt = Time.deltaTime;
        switch (CurrentKind)
        {
            case PassiveWeaponKind.RiftPulse:
                pulseTimer -= dt;
                if (pulseTimer <= 0f)
                {
                    pulseTimer = 0.65f;
                    float rad = 2.1f + (Level - 1) * 0.30f;
                    int dmg = BasePassiveDamage;
                    ClassShotEffect.ShowExplosion(transform.position, rad, new Color(0.76f, 0.42f, 1f, 0.42f));
                    EnemySpatialGrid.QueryCircle(transform.position, rad, scratch);
                    for (int i = 0; i < scratch.Count; i++)
                    {
                        var foe = scratch[i];
                        if (foe == null || !foe.IsAlive) continue;
                        vulnerableUntil[foe.GetEntityId().GetHashCode()] = Time.time + 2.0f;
                        TotalDamageDealt += foe.TakeDamage(dmg, 0, DamageVisualKind.Normal);
                        Vector2 away = (Vector2)(foe.transform.position - transform.position);
                        if (away.sqrMagnitude > 0.001f) foe.ApplyKnockback(away.normalized, foe.IsBoss ? 0.4f : 2.6f, 0.06f);
                    }
                }
                break;

            case PassiveWeaponKind.AstralSatellites:
                if (satellites.Count == 0) RebuildSatellites();
                float speed = 155f + (Level - 1) * 28f;
                float orbitRad = 2.25f + (Level - 1) * 0.22f;
                orbitAngle += speed * dt;
                pulseTimer -= dt;
                bool dealTick = pulseTimer <= 0f;
                if (dealTick) pulseTimer = 0.22f;
                int satDmg = Mathf.CeilToInt(BasePassiveDamage * 0.9f);
                for (int i = 0; i < satellites.Count; i++)
                {
                    if (satellites[i] == null) continue;
                    float radAngle = (orbitAngle + i * (360f / satellites.Count)) * Mathf.Deg2Rad;
                    Vector3 p = transform.position + new Vector3(Mathf.Cos(radAngle) * orbitRad, Mathf.Sin(radAngle) * orbitRad, 0f);
                    satellites[i].position = p;
                    if (dealTick)
                    {
                        EnemySpatialGrid.QueryCircle(p, 0.68f, scratch);
                        for (int j = 0; j < scratch.Count; j++)
                        {
                            var foe = scratch[j];
                            if (foe == null || !foe.IsAlive) continue;
                            TotalDamageDealt += foe.TakeDamage(satDmg, 0, DamageVisualKind.Normal);
                            Vector2 away = (Vector2)(foe.transform.position - transform.position);
                            if (away.sqrMagnitude > 0.001f) foe.ApplyKnockback(away.normalized, foe.IsBoss ? 0.3f : 2.4f, 0.05f);
                        }
                    }
                }
                break;

            case PassiveWeaponKind.VoidSingularity:
                blackHoleTimer -= dt;
                if (blackHoleTimer <= 0f)
                {
                    blackHoleTimer = 5.2f - (Level - 1) * 0.4f;
                    EnemySpatialGrid.QueryCircle(transform.position, 8.5f, scratch);
                    if (scratch.Count > 0)
                    {
                        Vector3 center = scratch[Random.Range(0, scratch.Count)].transform.position;
                        float rad = 3.2f + (Level - 1) * 0.35f;
                        int dmg = Mathf.CeilToInt(BasePassiveDamage * 1.15f);
                        ClassShotEffect.ShowExplosion(center, rad, new Color(0.55f, 0.28f, 0.98f, 0.72f));
                        EnemySpatialGrid.QueryCircle(center, rad, scratch);
                        for (int i = 0; i < scratch.Count; i++)
                        {
                            var foe = scratch[i];
                            if (foe == null || !foe.IsAlive) continue;
                            TotalDamageDealt += foe.TakeDamage(dmg, 0, DamageVisualKind.Heavy);
                            if (!foe.IsBoss)
                            {
                                Vector2 pull = (Vector2)(center - foe.transform.position);
                                if (pull.sqrMagnitude > 0.04f) foe.ApplyKnockback(pull.normalized, 4.5f, 0.14f);
                            }
                        }
                    }
                }
                break;

            case PassiveWeaponKind.EmberBoots:
                trailTimer -= dt;
                if (trailTimer <= 0f && Vector2.Distance(transform.position, lastTrailPos) >= 1.15f)
                {
                    trailTimer = 0.42f;
                    lastTrailPos = transform.position;
                    float rad = 0.95f + (Level - 1) * 0.14f;
                    int dmg = Mathf.CeilToInt(BasePassiveDamage * 0.85f);
                    ClassShotEffect.ShowExplosion(transform.position, rad, new Color(1f, 0.44f, 0.14f, 0.65f));
                    EnemySpatialGrid.QueryCircle(transform.position, rad, scratch);
                    for (int i = 0; i < scratch.Count; i++)
                    {
                        var foe = scratch[i];
                        if (foe != null && foe.IsAlive) TotalDamageDealt += foe.TakeDamage(dmg, 0, DamageVisualKind.Normal);
                    }
                }
                break;

            case PassiveWeaponKind.FrostCrystal:
                frostTimer -= dt;
                if (frostTimer <= 0f)
                {
                    frostTimer = 3.6f - (Level - 1) * 0.3f;
                    EnemySpatialGrid.QueryCircle(transform.position, 7.5f, scratch);
                    if (scratch.Count > 0)
                    {
                        Vector3 c = scratch[0].transform.position;
                        float rad = 2.1f + (Level - 1) * 0.25f;
                        int dmg = Mathf.CeilToInt(BasePassiveDamage * 1.25f);
                        ClassShotEffect.ShowExplosion(c, rad, new Color(0.42f, 0.96f, 1f, 0.82f));
                        EnemySpatialGrid.QueryCircle(c, rad, scratch);
                        for (int i = 0; i < scratch.Count; i++)
                        {
                            var foe = scratch[i];
                            if (foe == null || !foe.IsAlive) continue;
                            TotalDamageDealt += foe.TakeDamage(dmg, 0, DamageVisualKind.Heavy);
                            Vector2 away = (Vector2)(foe.transform.position - c);
                            if (away.sqrMagnitude > 0.001f) foe.ApplyKnockback(away.normalized, foe.IsBoss ? 0.4f : 4.2f, 0.10f);
                        }
                    }
                }
                break;

            case PassiveWeaponKind.LightningTotem:
                totemTimer -= dt;
                if (totemTimer <= 0f)
                {
                    totemTimer = 2.6f - (Level - 1) * 0.25f;
                    EnemySpatialGrid.QueryCircle(transform.position, 8.0f, scratch);
                    if (scratch.Count > 0)
                    {
                        var target = scratch[Random.Range(0, scratch.Count)];
                        if (target != null && target.IsAlive)
                        {
                            int dmg = Mathf.CeilToInt(BasePassiveDamage * 1.35f);
                            TotalDamageDealt += target.TakeDamage(dmg, 0, DamageVisualKind.Heavy);
                            ClassShotEffect.ShowExplosion(target.transform.position, 1.25f, new Color(1f, 0.92f, 0.40f, 0.85f));
                            int arcD = Mathf.CeilToInt(dmg * 0.65f); WeaponSpecialAttacks.MiniArc(target.transform.position, target, arcD, -1); TotalDamageDealt += arcD;
                        }
                    }
                }
                break;

            case PassiveWeaponKind.ChronoHourglass:
                chronoTimer -= dt;
                if (chronoTimer <= 0f)
                {
                    chronoTimer = 11.0f;
                    FieldPowerupState.TriggerFreeze(1.3f + (Level - 1) * 0.25f);
                    ClassShotEffect.ShowExplosion(transform.position, 4.5f, new Color(1f, 0.85f, 0.35f, 0.55f));
                }
                break;

            case PassiveWeaponKind.AegisWall:
                if (health.CurrentShield < health.ShieldCapacity)
                {
                    aegisTimer += dt;
                    float cd = 24f - (Level - 1) * 2.5f;
                    if (aegisTimer >= cd)
                    {
                        aegisTimer = 0f;
                        health.RefillShield();
                        KnightRecoveryEffect.Show(transform, 1, "수호의 성벽: 보호막 재생!");
                    }
                }
                else aegisTimer = 0f;
                break;
        }
    }
}
