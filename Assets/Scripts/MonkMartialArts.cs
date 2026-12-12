using System.Collections.Generic;
using UnityEngine;

public enum MonkArtKind { Fist = 0, Kick = 1, Palm = 2, Body = 3 }

// Phase 151b: 5th Class (무도가 / Martial Artist) — pure original Night of the Rift martial-arts progression.
// Fixed 4 martial arts (Lv.0 -> Lv.12); reaching Lv.12 on all 4 awakens "극의 개방 · 금염 파멸격"!
[DisallowMultipleComponent]
public class MonkMartialArts : MonoBehaviour
{
    public const int MaxArtLevel = 12;

    public static MonkMartialArts Active { get; private set; }

    public int FistLevel { get; private set; } = 1;  // 파열권 (주먹 — starts Lv.1)
    public int KickLevel { get; private set; } = 0;  // 회오리각 (발차기 — unlocked via level-up)
    public int PalmLevel { get; private set; } = 0;  // 균열장 (장풍/기공 — unlocked via level-up)
    public int BodyLevel { get; private set; } = 0;  // 기혈 순환 (처치 기반 투기 폭발 + 회복)
    public bool IsAwakened { get; private set; }     // 극의 개방 (all 4 at Lv.12)

    private long fistDamage, kickDamage, palmDamage, counterDamage, ultDamage;
    public long FistDamage => fistDamage;
    public long KickDamage => kickDamage;
    public long PalmDamage => palmDamage;
    public long CounterDamage => counterDamage;
    public long UltDamage => ultDamage;
    public int KillProgress { get; private set; }

    private PlayerAutoAttack attack;
    private PlayerHealth health;
    private ClassSkillController skills;
    private float kickTimer, palmTimer, auraTimer, healCooldown;
    private float lungeTimer;
    private Vector2 lungeDir;
    private readonly List<EnemyChase> buf = new List<EnemyChase>(48);

    public bool IsMonkActive => attack != null && attack.IsConfigured && attack.CurrentClass == SurvivorClassKind.Monk;
    public int MaxedArtCount => (FistLevel >= MaxArtLevel ? 1 : 0) + (KickLevel >= MaxArtLevel ? 1 : 0) +
                                (PalmLevel >= MaxArtLevel ? 1 : 0) + (BodyLevel >= MaxArtLevel ? 1 : 0);
    public int TotalArtLevels => FistLevel + KickLevel + PalmLevel + BodyLevel;
    public bool IsGateOverdrive => IsMonkActive && skills != null && skills.IsMonkGateActive;
    public float MoveSpeedScale => !IsMonkActive ? 1f : IsGateOverdrive ? 1.24f : IsAwakened ? 1.12f : 1f;

    public static int KillsRequired(int lv) => lv <= 0 ? 36 : Mathf.RoundToInt(Mathf.Lerp(36f, 20f, (lv - 1) / 11f));
    public static float HealCooldownFor(int lv) => lv >= 10 ? 10f : 12f;
    public int CurrentKillsRequired => KillsRequired(BodyLevel);

    public string EncodeBuildSummary(string baseSummary)
    {
        var kept = new List<string>(6);
        if (!string.IsNullOrWhiteSpace(baseSummary))
        {
            string[] tokens = baseSummary.Split('|');
            for (int i = 0; i < tokens.Length; i++)
                if (tokens[i].StartsWith("L:") || tokens[i].StartsWith("S:")) kept.Add(tokens[i]);
        }
        char tier = IsAwakened ? 'T' : 'B';
        long[] dmgs = { fistDamage, kickDamage, palmDamage, counterDamage + ultDamage };
        for (int i = 0; i < 4; i++)
        {
            var art = (MonkArtKind)i;
            int lv = LevelOf(art);
            if (lv <= 0) continue;
            string safeName = NameOf(art).Replace("|", " ").Replace(":", " ").Trim();
            kept.Add($"W:4:{i}:{lv}:{tier}:{safeName}:{dmgs[i]}");
        }
        return string.Join("|", kept);
    }

    public int LevelOf(MonkArtKind kind)
    {
        switch (kind)
        {
            case MonkArtKind.Fist: return FistLevel;
            case MonkArtKind.Kick: return KickLevel;
            case MonkArtKind.Palm: return PalmLevel;
            default: return BodyLevel;
        }
    }

    public string NameOf(MonkArtKind kind)
    {
        if (IsAwakened)
        {
            switch (kind)
            {
                case MonkArtKind.Fist: return "금염 연격";
                case MonkArtKind.Kick: return "열풍 파쇄각";
                case MonkArtKind.Palm: return "금광 파동장";
                default: return "금염 기혈";
            }
        }
        switch (kind)
        {
            case MonkArtKind.Fist: return "파열권";
            case MonkArtKind.Kick: return "회오리각";
            case MonkArtKind.Palm: return "균열장";
            default: return "기혈 순환";
        }
    }

    public string UpgradePreview(MonkArtKind kind, int addLevels)
    {
        int cur = LevelOf(kind);
        int next = Mathf.Min(MaxArtLevel, cur + Mathf.Max(1, addLevels));
        bool unlock = cur == 0;
        switch (kind)
        {
            case MonkArtKind.Fist:
                int curStrikes = FistStrikeCount(cur);
                int nextStrikes = FistStrikeCount(next);
                return $"전방 초고속 연속 찌르기\n피해 배율 {FistScale(cur):0.00}배 → <color=#7FFFA0><b>{FistScale(next):0.00}배</b></color>" +
                    (nextStrikes > curStrikes ? $"\n연타 수 {curStrikes}타 → <color=#7FFFA0><b>{nextStrikes}타</b></color>" : "") +
                    $"\n사거리 {FistReach(cur):0.00} → <color=#7FFFA0><b>{FistReach(next):0.00}</b></color>";
            case MonkArtKind.Kick:
                if (unlock) return "신규 무술 해금 · 전방 부채꼴 회전 발차기\n넓은 범위 적에게 강한 넉백 부여\nLv.9 이상 시 360° 회전각으로 진화";
                return $"주변 회전 발차기 (주기 {KickInterval(cur):0.00}초 → <color=#7FFFA0><b>{KickInterval(next):0.00}초</b></color>)\n" +
                    $"범위 {KickRadius(cur):0.00} → <color=#7FFFA0><b>{KickRadius(next):0.00}</b></color> · 각도 {KickArc(next):0}°";
            case MonkArtKind.Palm:
                if (unlock) return "신규 무술 해금 · 전방 관통 기공 파동\n근접 사거리 밖 적·보스·고드름 기둥 타격";
                return $"관통 기공 파동 (주기 {PalmInterval(cur):0.00}초 → <color=#7FFFA0><b>{PalmInterval(next):0.00}초</b></color>)\n" +
                    $"관통 {PalmPierce(cur)}명 → <color=#7FFFA0><b>{PalmPierce(next)}명</b></color>";
            default:
                if (unlock) return "신규 무술 해금 · 적 36처치마다 투기 파열 충격파\n체력 +1 회복 (쿨타임 12초 · 만피 시 궁극기 +10%)";
                return $"필요 처치 수 {KillsRequired(cur)} → <color=#7FFFA0><b>{KillsRequired(next)}처치</b></color>\n" +
                    $"회복 쿨타임 {HealCooldownFor(next):0}초 · 만피 시 궁극기 +10% 충전";
        }
    }

    private void Awake()
    {
        Active = this;
        attack = GetComponent<PlayerAutoAttack>();
        health = GetComponent<PlayerHealth>();
        skills = GetComponent<ClassSkillController>();
    }

    private void OnEnable()
    {
        EnemyChase.Killed += OnEnemyDied;
    }

    private void OnDisable()
    {
        EnemyChase.Killed -= OnEnemyDied;
    }

    private void OnDestroy()
    {
        if (Active == this) Active = null;
    }

    public void ResetForRun()
    {
        FistLevel = 1;
        KickLevel = 0;
        PalmLevel = 0;
        BodyLevel = 0;
        IsAwakened = false;
        fistDamage = kickDamage = palmDamage = counterDamage = ultDamage = 0L;
        KillProgress = 0;
        kickTimer = 1.0f;
        palmTimer = 1.2f;
        auraTimer = 0f;
        healCooldown = 0f;
        lungeTimer = 0f;
    }

    public bool CanUpgrade(MonkArtKind kind) => LevelOf(kind) < MaxArtLevel;

    public bool UpgradeArt(MonkArtKind kind, int steps = 1)
    {
        int before = LevelOf(kind);
        if (before >= MaxArtLevel) return false;
        int after = Mathf.Min(MaxArtLevel, before + Mathf.Max(1, steps));
        switch (kind)
        {
            case MonkArtKind.Fist: FistLevel = after; break;
            case MonkArtKind.Kick: KickLevel = after; if (before == 0) kickTimer = 0.25f; break;
            case MonkArtKind.Palm: PalmLevel = after; if (before == 0) palmTimer = 0.25f; break;
            case MonkArtKind.Body: BodyLevel = after; break;
        }
        CheckMasteryAwakening();
        return true;
    }

    private void CheckMasteryAwakening()
    {
        if (IsAwakened) return;
        if (FistLevel >= MaxArtLevel && KickLevel >= MaxArtLevel && PalmLevel >= MaxArtLevel && BodyLevel >= MaxArtLevel)
        {
            IsAwakened = true;
            MonkVisualFX.ShowEightGatesAwakening(transform.position);
            if (health != null) health.Heal(2);
            ExpeditionHUD.ShowAlert("★★★ 극의 개방! 4종 무술이 금염의 극의로 진화합니다!", 4.2f, new Color(1f, 0.88f, 0.32f));
            KnightRecoveryEffect.Show(transform, 0, "극의 개방!");
            AchievementSystem.Unlock("monk_golden_flame");
            EnemySpatialGrid.QueryCircle(transform.position, 5.2f, buf);
            int burstDmg = Mathf.Max(1500, ComputeBasePower() * 6);
            for (int i = 0; i < buf.Count; i++)
            {
                var foe = buf[i];
                if (foe == null || !foe.IsAlive) continue;
                int dealt = foe.TakeDamage(burstDmg, 0, DamageVisualKind.Heavy, -1);
                Vector2 away = (Vector2)(foe.transform.position - transform.position);
                foe.ApplyKnockback(away.sqrMagnitude > 0.001f ? away.normalized : Vector2.right, 5.5f, 0.14f);
                RecordDamage(ref ultDamage, dealt);
            }
        }
    }

    private void OnEnemyDied(EnemyChase enemy)
    {
        if (!IsMonkActive || BodyLevel <= 0 || health == null || health.CurrentHealth <= 0) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;

        KillProgress++;
        int needed = KillsRequired(BodyLevel);
        if (KillProgress < needed) return;
        KillProgress = 0;

        float rad = (2.6f + BodyLevel * 0.14f) * (IsAwakened ? 1.35f : 1f);
        MonkVisualFX.ShowDodgeCounter(transform.position, rad, IsAwakened);

        int burstDmg = Mathf.Max(40, Mathf.CeilToInt(ComputeBasePower() * (1.80f + BodyLevel * 0.16f) * (IsAwakened ? 1.40f : 1f)));
        EnemySpatialGrid.QueryCircle(transform.position, rad, buf);
        for (int i = 0; i < buf.Count; i++)
        {
            var foe = buf[i];
            if (foe == null || !foe.IsAlive) continue;
            int dealt = foe.TakeDamage(burstDmg, 0, DamageVisualKind.Heavy, -1);
            Vector2 away = (Vector2)(foe.transform.position - transform.position);
            foe.ApplyKnockback(away.sqrMagnitude > 0.001f ? away.normalized : Vector2.right, 4.6f, 0.10f);
            RecordDamage(ref counterDamage, dealt);
        }

        if (health.CurrentHealth < health.MaxHealth)
        {
            if (healCooldown <= 0f)
            {
                health.Heal(1);
                healCooldown = HealCooldownFor(BodyLevel);
                KnightRecoveryEffect.Show(transform, 1, "기혈 순환");
            }
            else
            {
                KnightRecoveryEffect.Show(transform, 0, "투기 파열!");
            }
        }
        else if (skills != null)
        {
            skills.RecordMonkHit(10f);
            KnightRecoveryEffect.Show(transform, 0, "투기 충전!");
        }
    }

    private int ComputeBasePower()
    {
        if (attack == null) return 100;
        var w = attack.WeaponAt(0);
        int baseDmg = (w != null ? w.Damage : CombatNumbers.FromLegacy(attack.AttackDamage)) + 50;
        float masteryScale = 1f + TotalArtLevels * 0.012f + (IsAwakened ? 0.28f : 0f);
        float gateScale = IsGateOverdrive ? 1.22f : 1f;
        return Mathf.Max(10, Mathf.CeilToInt(baseDmg * masteryScale * gateScale));
    }

    private float SizeMult()
    {
        var w = attack != null ? attack.WeaponAt(0) : null;
        return w != null ? Mathf.Clamp(w.Size, 1f, 2.2f) : 1f;
    }

    private float SpeedScale()
    {
        float s = FieldPowerupState.AttackIntervalScale * PassiveWeaponSystem.AttackIntervalScale * PlayerFrostStatus.AttackIntervalScale * EndlessHazardDirector.PlayerAttackIntervalScale;
        if (attack != null && attack.CommonUpgrades != null)
            s /= (1f + Mathf.Max(0f, attack.CommonUpgrades.SpeedPower));
        if (IsGateOverdrive) s *= 0.65f;
        if (IsAwakened) s *= 0.82f;
        return Mathf.Clamp(s, 0.28f, 1.4f);
    }

    private static int FistStrikeCount(int lv) => lv >= 10 ? 3 : lv >= 5 ? 2 : 1;
    private static float FistScale(int lv) => 1.05f + (lv - 1) * 0.075f;
    private static float FistReach(int lv) => 2.45f + (lv - 1) * 0.15f;
    private static float KickInterval(int lv) => Mathf.Max(1.15f, 2.75f - (lv - 1) * 0.14f);
    private static float KickRadius(int lv) => 2.50f + (lv - 1) * 0.16f;
    private static float KickArc(int lv) => lv >= 9 ? 360f : lv >= 5 ? 220f : 160f;
    private static float PalmInterval(int lv) => Mathf.Max(0.92f, 2.15f - (lv - 1) * 0.11f);
    private static int PalmPierce(int lv) => 2 + lv / 2;

    public float CurrentFistReach => FistReach(FistLevel) * SizeMult() * (IsAwakened ? 1.25f : 1f);

    public void PerformFistAttack(Vector2 direction)
    {
        if (!IsMonkActive) return;
        if (direction.sqrMagnitude < 0.001f) direction = Vector2.right;
        direction.Normalize();

        lungeDir = direction;
        lungeTimer = 0.09f;
        var wv = GetComponent<ClassWeaponVisual>();
        if (wv != null) wv.TriggerMonkLunge(direction);

        bool gate = IsGateOverdrive;
        int strikes = FistStrikeCount(FistLevel) + (IsAwakened ? 1 : 0);
        float reach = CurrentFistReach;
        float halfWidth = (0.72f + FistLevel * 0.03f) * SizeMult();
        // Total punch burst scales smoothly without multiplying raw damage by strike count
        int totalPunchDmg = Mathf.Max(10, Mathf.CeilToInt(ComputeBasePower() * FistScale(FistLevel) * (IsAwakened ? 1.18f : 1f)));

        EnemySpatialGrid.QueryCircle(transform.position + (Vector3)(direction * (reach * 0.5f)), reach * 0.72f + halfWidth, buf);
        int hitsLanded = 0;
        for (int s = 0; s < strikes; s++)
            MonkVisualFX.ShowFistThrust(transform.position, direction, reach, IsAwakened, gate, s);

        for (int i = 0; i < buf.Count; i++)
        {
            var foe = buf[i];
            if (foe == null || !foe.IsAlive) continue;
            Vector2 rel = (Vector2)(foe.transform.position - transform.position);
            float forward = Vector2.Dot(rel, direction);
            if (forward < -0.25f || forward > reach + foe.CrowdRadius) continue;
            float side = Mathf.Abs(rel.x * (-direction.y) + rel.y * direction.x);
            if (side > halfWidth + foe.CrowdRadius) continue;

            int dealt = foe.TakeDamage(totalPunchDmg, 0, IsAwakened ? DamageVisualKind.Heavy : DamageVisualKind.Normal, -1);
            foe.ApplyKnockback(direction, IsAwakened ? 2.4f : 1.3f, 0.04f);
            RecordDamage(ref fistDamage, dealt);
            hitsLanded++;

            if (gate || IsAwakened)
                ClassShotEffect.ShowExplosion(foe.transform.position, 1.15f, new Color(1f, 0.86f, 0.28f, 0.42f));
        }

        if (hitsLanded > 0 && skills != null)
            skills.RecordMonkHit(Mathf.Min(3, hitsLanded) * 2.2f);
    }

    private void PerformKickAttack()
    {
        float radius = KickRadius(KickLevel) * SizeMult() * (IsAwakened ? 1.28f : 1f);
        float arc = IsAwakened ? 360f : KickArc(KickLevel);
        var nearest = attack.FindNearestTarget();
        Vector2 dir = nearest != null ? ((Vector2)(nearest.transform.position - transform.position)).normalized : Vector2.right;
        if (dir.sqrMagnitude < 0.001f) dir = Vector2.right;

        MonkVisualFX.ShowWhirlwindKick(transform.position, dir, radius, arc, IsAwakened, IsGateOverdrive);
        if (attack != null) attack.PlayMonkSound(1);

        int dmg = Mathf.Max(25, Mathf.CeilToInt(ComputeBasePower() * (1.45f + KickLevel * 0.12f) * (IsAwakened ? 1.30f : 1f)));
        float cosHalf = Mathf.Cos(arc * 0.5f * Mathf.Deg2Rad);
        EnemySpatialGrid.QueryCircle(transform.position, radius + 0.35f, buf);

        int hits = 0;
        for (int i = 0; i < buf.Count; i++)
        {
            var foe = buf[i];
            if (foe == null || !foe.IsAlive) continue;
            Vector2 rel = (Vector2)(foe.transform.position - transform.position);
            float dist = rel.magnitude;
            if (dist > radius + foe.CrowdRadius) continue;
            if (arc < 350f && dist > 0.35f && Vector2.Dot(rel / dist, dir) < cosHalf) continue;

            int dealt = foe.TakeDamage(dmg, 0, DamageVisualKind.Heavy, -1);
            Vector2 push = dist > 0.01f ? rel / dist : dir;
            foe.ApplyKnockback(push, IsAwakened ? 5.6f : 4.2f, 0.11f);
            RecordDamage(ref kickDamage, dealt);
            hits++;
        }

        if (hits > 0 && skills != null)
            skills.RecordMonkHit(Mathf.Min(4, hits) * 2.0f);
    }

    private void PerformPalmAttack()
    {
        var nearest = attack.FindNearestTarget();
        if (nearest == null) { palmTimer = 0.25f; return; }
        Vector2 dir = ((Vector2)(nearest.transform.position - transform.position)).normalized;
        if (dir.sqrMagnitude < 0.001f) dir = Vector2.right;

        float range = (6.8f + PalmLevel * 0.32f) * (IsAwakened ? 1.25f : 1f);
        float speed = IsAwakened ? 16.5f : 13.0f;
        float radius = (0.82f + PalmLevel * 0.04f) * SizeMult() * (IsAwakened ? 1.25f : 1f);
        int dmg = Mathf.Max(30, Mathf.CeilToInt(ComputeBasePower() * (1.50f + PalmLevel * 0.14f) * (IsAwakened ? 1.25f : 1f)));
        int pierce = PalmPierce(PalmLevel) + (IsAwakened ? 4 : 0);

        if (attack != null) attack.PlayMonkSound(2);
        if (IsAwakened)
        {
            for (int k = -1; k <= 1; k++)
            {
                Vector2 spreadDir = (Vector2)(Quaternion.Euler(0f, 0f, k * 14f) * (Vector3)dir);
                MonkVisualFX.SpawnChiWave(transform.position + (Vector3)(spreadDir * 0.4f), spreadDir, speed, range, radius, dmg, pierce, true, IsGateOverdrive, this);
            }
        }
        else
        {
            MonkVisualFX.SpawnChiWave(transform.position + (Vector3)(dir * 0.4f), dir, speed, range, radius, dmg, pierce, false, IsGateOverdrive, this);
        }
    }

    public void RecordPalmHit(int dmg)
    {
        RecordDamage(ref palmDamage, dmg);
        if (skills != null) skills.RecordMonkHit(2.4f);
    }

    public void CastMonkUltimate(int tier)
    {
        if (!IsMonkActive) return;
        var nearest = attack.FindNearestTarget();
        Vector2 dir = nearest != null ? ((Vector2)(nearest.transform.position - transform.position)).normalized : Vector2.right;
        if (dir.sqrMagnitude < 0.001f) dir = Vector2.right;

        if (attack != null) attack.PlayMonkSound(3);
        if (IsAwakened)
        {
            float len = 12.5f;
            float width = 2.6f;
            MonkVisualFX.ShowNightGuyDragon(transform.position, dir, len, width);
            ExpeditionHUD.ShowAlert("금염 파멸격!! 황금 투기가 전장을 가릅니다!", 2.4f, new Color(1f, 0.90f, 0.34f));

            int dmg = Mathf.Max(1800, Mathf.CeilToInt(ComputeBasePower() * (5.5f + tier * 1.5f)));
            EnemySpatialGrid.QueryCircle(transform.position + (Vector3)(dir * (len * 0.5f)), len * 0.58f + width, buf);
            for (int i = 0; i < buf.Count; i++)
            {
                var foe = buf[i];
                if (foe == null || !foe.IsAlive) continue;
                Vector2 rel = (Vector2)(foe.transform.position - transform.position);
                float fwd = Vector2.Dot(rel, dir);
                if (fwd < -0.6f || fwd > len + foe.CrowdRadius) continue;
                float side = Mathf.Abs(rel.x * (-dir.y) + rel.y * dir.x);
                if (side > width + foe.CrowdRadius) continue;

                int dealt = foe.TakeDamage(dmg, 0, DamageVisualKind.Heavy, -1);
                foe.ApplyKnockback(dir, 6.5f, 0.16f);
                RecordDamage(ref ultDamage, dealt);
            }
        }
        else
        {
            float rad = 3.8f + tier * 0.5f;
            MonkVisualFX.ShowDodgeCounter(transform.position, rad, true);
            int dmg = Mathf.Max(300, Mathf.CeilToInt(ComputeBasePower() * (2.2f + tier * 0.7f)));
            EnemySpatialGrid.QueryCircle(transform.position, rad, buf);
            for (int i = 0; i < buf.Count; i++)
            {
                var foe = buf[i];
                if (foe == null || !foe.IsAlive) continue;
                int dealt = foe.TakeDamage(dmg, 0, DamageVisualKind.Heavy, -1);
                Vector2 away = (Vector2)(foe.transform.position - transform.position);
                foe.ApplyKnockback(away.sqrMagnitude > 0.001f ? away.normalized : Vector2.right, 4.8f, 0.12f);
                RecordDamage(ref ultDamage, dealt);
            }
        }
    }

    private void RecordDamage(ref long bucket, int amount)
    {
        if (amount <= 0) return;
        bucket += amount;
        if (attack != null) attack.RecordSlotDamage(0, amount);
    }

    private void Update()
    {
        if (!IsMonkActive) return;
        if (healCooldown > 0f) healCooldown -= Time.deltaTime;

        var visual = transform.Find("Visual/Body");
        if (visual != null)
        {
            if (lungeTimer > 0f)
            {
                lungeTimer -= Time.deltaTime;
                float p = Mathf.Clamp01(lungeTimer / 0.09f);
                visual.localPosition = (Vector3)(lungeDir * (0.14f * p));
            }
            else if (visual.localPosition.sqrMagnitude > 0.0001f)
            {
                visual.localPosition = Vector3.zero;
            }
        }

        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        if (health != null && health.CurrentHealth <= 0) return;

        if (IsGateOverdrive || IsAwakened)
        {
            auraTimer -= Time.deltaTime;
            if (auraTimer <= 0f)
            {
                auraTimer = IsGateOverdrive ? 0.075f : 0.14f;
                Vector3 offset = new Vector3(Random.Range(-0.34f, 0.34f), Random.Range(-0.42f, 0.22f), 0f);
                MonkVisualFX.SpawnAuraPuff(transform.position + offset, IsAwakened);
            }
        }

        if (skills == null || !skills.IsCombatActive) return;

        if (KickLevel > 0)
        {
            kickTimer -= Time.deltaTime;
            if (kickTimer <= 0f)
            {
                PerformKickAttack();
                kickTimer = KickInterval(KickLevel) * SpeedScale();
            }
        }

        if (PalmLevel > 0)
        {
            palmTimer -= Time.deltaTime;
            if (palmTimer <= 0f)
            {
                PerformPalmAttack();
                palmTimer = PalmInterval(PalmLevel) * SpeedScale();
            }
        }
    }
}
