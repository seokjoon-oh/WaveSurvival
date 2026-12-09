using System.Collections.Generic;
using UnityEngine;

// Post-death telegraphed blast for Region 2 Heavy/Brute enemies so melee/close-range players stay alert on kill.
public sealed class DeathNovaHazard : MonoBehaviour
{
    private static readonly List<DeathNovaHazard> activeNovas = new List<DeathNovaHazard>();
    private PlayerHealth hero;
    private CombatTelegraph tell;
    private float radius, duration, remaining;

    public static void Spawn(Vector2 pos, float radius, float duration, PlayerHealth target)
    {
        var go = new GameObject("Death Nova Hazard");
        go.transform.position = pos;
        var h = go.AddComponent<DeathNovaHazard>();
        h.hero = target; h.radius = radius; h.duration = duration; h.remaining = duration;
        h.tell = CombatTelegraph.WarningSector(pos, Vector2.right, radius, 360f, new Color(1f, 0.35f, 0.15f));
        activeNovas.Add(h);
    }

    public static void ClearAll()
    {
        for (int i = activeNovas.Count - 1; i >= 0; i--)
        {
            var n = activeNovas[i];
            if (n == null) continue;
            if (n.tell != null) { n.tell.Release(); n.tell = null; }
            Destroy(n.gameObject);
        }
        activeNovas.Clear();
    }

    private void OnDestroy()
    {
        activeNovas.Remove(this);
        if (tell != null) { tell.Release(); tell = null; }
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameOver) { if (tell != null) { tell.Release(); tell = null; } Destroy(gameObject); return; }
        if (gm != null && gm.IsGameplayBlocked) return;
        remaining -= Time.deltaTime;
        if (tell != null) tell.SetProgress(1f - remaining / Mathf.Max(0.01f, duration));
        if (remaining <= 0f)
        {
            if (hero != null && hero.CurrentHealth > 0 && Vector2.Distance(hero.FootPosition, transform.position) <= radius)
                hero.TakeDamage(1);
            if (tell != null) { tell.Impact(); tell = null; }
            ClassShotEffect.ShowExplosion(transform.position, radius, new Color(1f, 0.42f, 0.12f, 0.85f));
            Destroy(gameObject);
        }
    }
}

// Persistent fire hazard zone spawned by Ember midboss/boss patterns with clear glowing flame fill.
public sealed class BossHazardZone : MonoBehaviour
{
    private static readonly List<BossHazardZone> activeZones = new List<BossHazardZone>();
    private static Sprite softFireSprite;
    private PlayerHealth hero;
    private SpriteRenderer fillRenderer, rimRenderer;
    private float radius, duration, remaining, tickTimer;

    private static Sprite SoftFire
    {
        get
        {
            if (softFireSprite != null) return softFireSprite;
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
                    float a = r > 1f ? 0f : Mathf.Clamp01((1f - r * r) * 1.2f);
                    px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            softFireSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), Vector2.one * 0.5f, sz);
            return softFireSprite;
        }
    }

    public static void ClearAll()
    {
        for (int i = activeZones.Count - 1; i >= 0; i--)
            if (activeZones[i] != null) Destroy(activeZones[i].gameObject);
        activeZones.Clear();
    }

    public static void Spawn(Vector2 position, float radius, float duration, PlayerHealth target)
    {
        var go = new GameObject("Boss Hazard Zone");
        go.transform.position = position;
        var zone = go.AddComponent<BossHazardZone>();
        zone.hero = target;
        zone.radius = radius;
        zone.duration = Mathf.Min(duration, 2.5f);
        zone.remaining = zone.duration;
        zone.tickTimer = 0.30f;

        var fillGo = new GameObject("Fire Fill");
        fillGo.transform.SetParent(go.transform, false);
        fillGo.transform.localScale = Vector3.one * (radius * 2f);
        zone.fillRenderer = fillGo.AddComponent<SpriteRenderer>();
        zone.fillRenderer.sprite = SoftFire;
        zone.fillRenderer.color = new Color(1f, 0.36f, 0.08f, 0.45f);
        zone.fillRenderer.sortingOrder = 1;

        var rimGo = new GameObject("Fire Rim");
        rimGo.transform.SetParent(go.transform, false);
        rimGo.transform.localScale = Vector3.one * (radius * 2f);
        zone.rimRenderer = rimGo.AddComponent<SpriteRenderer>();
        zone.rimRenderer.sprite = SurvivorSprites.Ring();
        zone.rimRenderer.color = new Color(1f, 0.65f, 0.18f, 0.65f);
        zone.rimRenderer.sortingOrder = 2;

        activeZones.Add(zone);
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameOver) { Destroy(gameObject); return; }
        if (gm != null && gm.IsGameplayBlocked) return;
        remaining -= Time.deltaTime;
        if (remaining <= 0f) { Destroy(gameObject); return; }
        float fade = Mathf.Clamp01(remaining / Mathf.Min(0.6f, duration));
        float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 10f);
        if (fillRenderer != null) fillRenderer.color = new Color(1f, 0.36f, 0.08f, 0.44f * fade * pulse);
        if (rimRenderer != null) rimRenderer.color = new Color(1f, 0.65f, 0.18f, 0.62f * fade);
        tickTimer -= Time.deltaTime;
        if (tickTimer <= 0f)
        {
            tickTimer = 0.50f;
            if (hero != null && hero.CurrentHealth > 0 && Vector2.Distance(hero.FootPosition, transform.position) <= radius)
                hero.TakeDamage(1);
        }
    }

    private void OnDestroy()
    {
        activeZones.Remove(this);
    }
}

// One motor owns each campaign enemy. Every attack step locks its geometry before the tell resolves.
[DisallowMultipleComponent]
public class ExpeditionEnemyMotor : MonoBehaviour
{
    private enum State { Pursue, Tell, Dash, Leap, Backstep, Recover }
    private State state;
    private float waddleSeed, afterimageTimer, castPopUntil, roarUntil, blizzardStealthUntil, blizzardRevealTimer, blizzardExposedUntil;
    private SpriteRenderer stealthRevealRing;
    public bool IsBlizzardStealthActive => Time.time < blizzardStealthUntil && hero != null && Vector2.Distance(Pos, hero.transform.position) > 4.2f;
    private int lastPhaseTier;
    private string bossSheet;
    private float bossWorldSize = 3.5f;
    private int bossDir8 = 1;
    private float bossWalkTimer;
    public void SetBossSheet(string sheet, float worldSize) { bossSheet = sheet; bossWorldSize = worldSize; }
    private static readonly HashSet<ExpeditionEnemyMotor> attacking = new HashSet<ExpeditionEnemyMotor>();
    private Vector2 chainOrigin;
    private float flankSide;
    private EnemyChase enemy;
    private PlayerHealth hero;
    private char role;
    private int region, cycle, remaining, chainIndex;
    private float clock, warning, dashDuration, routeAt, contactTimer, backstepCooldown, noBackstepUntil;
    private bool dashHit, dashTrackingActive;
    private int summonPhaseTriggered;
    private Vector2 origin, aim, destination, waypoint;
    private EncounterPatterns.Kind pattern;
    private readonly List<Vector2> centers = new List<Vector2>();
    private readonly List<Vector2> rays = new List<Vector2>();
    private readonly List<float> raySpeeds = new List<float>();
    private readonly List<Vector2> beamEnds = new List<Vector2>();
    private readonly List<CombatTelegraph> tells = new List<CombatTelegraph>();
    private SpriteRenderer art;
    private Vector3 neutralScale, neutralPosition, lastPosition;
    private static float globalDonutLockUntil;
    public static void ResetGlobalLocks() { globalDonutLockUntil = 0f; attacking.Clear(); }
    private float radius, innerSafeRadius, arc, dashWidth, rotatingCrossBaseAngle, rotatingCrossStepDeg;
    public bool IsWinding => state != State.Pursue;
    public bool IsAirborne => state == State.Leap;
    public bool CanReceiveCrowdPush => state == State.Pursue || state == State.Recover;
    private bool Boss => role == 'B' || role == 'M';
    private static int EndlessWaveNum => (WaveSpawner.Active != null && WaveSpawner.Active.IsEndlessMode) ? WaveSpawner.Active.EndlessWave : 0;
    private int EffectiveTier => EndlessWaveNum > 0 ? Mathf.Max(region, 3) : region;
    private float EndlessSpeedBoost => EndlessWaveNum > 0 ? Mathf.Min(1.38f, 1f + 0.045f * EndlessWaveNum) : 1f;
    private int HeavyDamage => Boss
        ? (EndlessWaveNum >= 8 ? 5 : EndlessWaveNum >= 5 ? 4 : EndlessWaveNum >= 3 ? 3 : 2)
        : (EndlessWaveNum >= 6 ? 3 : (EndlessWaveNum >= 3 || (region >= 1 && (role == 'H' || role == 'J' || role == 'E'))) ? 2 : 1);
    private bool Phase3 => role == 'B' && EffectiveTier >= 1 && enemy.HealthRatio <= 0.30f;
    private bool Enraged => Boss && enemy.HealthRatio <= (role == 'B' && EffectiveTier >= 1 ? 0.60f : 0.50f);
    private int ProjectileDamage => Boss
        ? (EndlessWaveNum >= 6 ? 4 : EndlessWaveNum >= 3 ? 3 : region >= 1 ? 2 : 1)
        : (EndlessWaveNum >= 5 ? 2 : 1);
    private Vector2 Pos => transform.position;

    public void Configure(char value, int stage = 0)
    {
        role = value; region = stage; enemy = GetComponent<EnemyChase>(); enemy.UseExpeditionMotor(Boss);
        foreach (var m in GetComponents<MonoBehaviour>())
            if (m is ArenaBoss || m is BatLunge || m is EnemyCombatPattern) m.enabled = false;
        var blade = transform.Find("Gate blade"); if (blade != null) blade.gameObject.SetActive(false);
        state = State.Pursue; clock = Random.Range(.45f, 1.25f); contactTimer = 0f; summonPhaseTriggered = 0;
        waddleSeed = Random.Range(0f, 6.283f); afterimageTimer = 0f; castPopUntil = 0f; roarUntil = 0f; lastPhaseTier = 0;
        bossDir8 = 1; bossWalkTimer = 0f;
        if (Boss && string.IsNullOrEmpty(bossSheet))
        {
            bool endLook = region >= 3;
            bossSheet = ExpeditionArt.BossSheetName(region, role, endLook);
            bossWorldSize = role == 'B' ? 2.95f : 2.35f;
        }
    }

    private void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) hero = p.GetComponent<PlayerHealth>();
        var t = transform.Find("Visual/Body"); art = t != null ? t.GetComponent<SpriteRenderer>() : GetComponent<SpriteRenderer>();
        if (art != null) { neutralScale = art.transform.localScale; neutralPosition = art.transform.localPosition; }
        lastPosition = transform.position;
    }

    private void UpdateContactHazard()
    {
        if (state == State.Dash || state == State.Leap) { contactTimer = 0f; return; }
        bool heavyBody = Boss || role == 'H' || role == 'J' || role == 'D' || role == 'F' || role == 'U' || role == 'V';
        float bodyReach = enemy.CrowdRadius + (Boss || role == 'H' || role == 'J' ? 0.32f : 0.26f);
        float sqrDist = ((Vector2)hero.transform.position - Pos).sqrMagnitude;
        if (sqrDist <= bodyReach * bodyReach)
        {
            contactTimer += Time.deltaTime;
            // All enemies deal contact damage on body collision; shares 1.0s player invincibility so crowds never insta-melt.
            float grace = heavyBody ? 0.08f : 0.15f;
            if (contactTimer >= grace)
            {
                contactTimer = 0f;
                hero.TakeDamage(1);
            }
        }
        else
        {
            contactTimer = Mathf.Max(0f, contactTimer - Time.deltaTime * 2f);
        }
    }

    private void Update()
    {
        if (enemy == null || !enemy.IsAlive || hero == null || hero.CurrentHealth <= 0) { Clear(); return; }
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;

        // Phased tactical minion summons for Midboss (50%) and Region Boss (75% / 50% / 25%), capped at 4 live escorts.
        if (Boss && WaveSpawner.Active != null)
        {
            float ratio = enemy.HealthRatio;
            int targetPhase = role == 'M'
                ? (ratio <= 0.50f ? 1 : 0)
                : (ratio <= 0.25f ? 3 : ratio <= 0.50f ? 2 : ratio <= 0.75f ? 1 : 0);
            if (targetPhase > summonPhaseTriggered)
            {
                summonPhaseTriggered = targetPhase;
                int liveMinions = Mathf.Max(0, EnemyChase.Live.Count - 1);
                if (liveMinions <= 4)
                {
                    CameraFollow2D.Shake(0.14f, 0.14f);
                    ClassShotEffect.ShowExplosion(Pos, 3.2f, new Color(1f, 0.32f, 0.15f, 0.9f));
                    if (role == 'M')
                    {
                        char escort = region == 0 ? 'F' : 'V';
                        WaveSpawner.Active.SpawnBossMinion(escort, Pos);
                        WaveSpawner.Active.SpawnBossMinion(escort, Pos);
                    }
                    else
                    {
                        char escort = region == 0 ? 'D' : 'V';
                        WaveSpawner.Active.SpawnBossMinion(escort, Pos);
                        WaveSpawner.Active.SpawnBossMinion(escort, Pos);
                        if (targetPhase >= 3) WaveSpawner.Active.SpawnBossMinion('E', Pos);
                    }
                }
            }
        }

        UpdateContactHazard();

        // Megabonk-style Stopwatch powerup freezes normal enemies completely and slows bosses by 50%.
        float dtScale = FieldPowerupState.IsFrozen ? (Boss ? 0.5f : 0f) : 1f;
        if (dtScale <= 0f) return;
        float dt = Time.deltaTime * dtScale;
        if (backstepCooldown > 0f) backstepCooldown = Mathf.Max(0f, backstepCooldown - dt);

        clock -= dt;
        if (state == State.Tell)
        {
            float progress = Mathf.Clamp01(1f - clock / Mathf.Max(0.01f, warning));
            // Brief early tracking during the first 22% of a normal Dash tell, then 100% locked for fair dodging.
            if (dashTrackingActive && progress <= (Boss ? 0.28f : 0.22f) && pattern == EncounterPatterns.Kind.Dash)
            {
                Vector2 newAim = ((Vector2)hero.transform.position - origin).normalized;
                if (newAim.sqrMagnitude > 0.01f)
                {
                    aim = newAim;
                    float reach = CombatFeedbackPolicy.DashReach(role, EffectiveTier);
                    destination = StraightMove(origin, origin + aim * Mathf.Min(reach, Vector2.Distance(origin, hero.transform.position) + 1.2f));
                    if (tells.Count == 1 && tells[0] != null)
                    {
                        tells[0].Release();
                        Color c = Boss ? new Color(1, .38f, .12f) : role == 'D' ? new Color(1, .7f, .2f) : new Color(1, .55f, .32f);
                        tells[0] = CombatTelegraph.WarningCapsule(origin, destination, dashWidth, c);
                    }
                }
            }
            else
            {
                dashTrackingActive = false;
            }

            foreach (var tell in tells) if (tell != null) tell.SetProgress(progress);
            if (clock <= 0) Resolve(); return;
        }
        if (state == State.Leap)
        {
            float progress = Mathf.Clamp01(1 - clock / dashDuration);
            Vector2 to = Vector2.Lerp(origin, destination, progress);
            transform.position = new Vector3(to.x, to.y, transform.position.z);
            if (clock <= 0)
            {
                if (Vector2.Distance(hero.FootPosition, destination) <= radius) hero.TakeDamage(HeavyDamage);
                if (Boss) CameraFollow2D.Shake(0.11f, 0.12f);
                if (region >= 1 && (Boss || role == 'J')) BossHazardZone.Spawn(destination, radius * 0.85f, Boss ? 4.0f : 3.0f, hero);
                if (region >= 3 && !Boss && role == 'J')
                {
                    for (int k = 0; k < 4; k++)
                        EnemyProjectile.Fire(destination, Ray(k * 90f + 45f), hero, 6.4f, ProjectileDamage);
                }
                if (pattern == EncounterPatterns.Kind.FrostLeap)
                {
                    if (Vector2.Distance(hero.FootPosition, destination) <= radius) PlayerFrostStatus.ApplyFrost(hero, 1);
                    IcePatchZone.Spawn(destination, 1.85f, 3.8f, hero);
                    ClassShotEffect.ShowHitSpark(destination, new Color(.55f, .94f, 1f, 1f), 1.45f);
                    int fWaves = Enraged ? 10 : 8;
                    float fSpd = Enraged ? 9.4f : 8.4f;
                    for (int k = 0; k < fWaves; k++)
                        EnemyProjectile.FireWave(destination, Ray(k * 360f / fWaves), hero, 2, fSpd, ProjectileDamage, 1.02f);
                }
                else if (Boss)
                {
                    int waves = EffectiveTier >= 3 ? (Phase3 ? 12 : Enraged ? 10 : 8) : EffectiveTier >= 1 ? (Phase3 ? 10 : Enraged ? 8 : 6) : 6;
                    float spd = (EffectiveTier >= 3 ? (Phase3 ? 10.4f : 9.4f) : EffectiveTier == 2 ? (Phase3 ? 9.8f : 8.8f) : EffectiveTier == 1 ? (Phase3 ? 9.4f : 8.4f) : 7.4f) * EndlessSpeedBoost;
                    for (int k = 0; k < waves; k++)
                        EnemyProjectile.FireWave(destination, Ray(k * 360f / waves), hero, region, spd, ProjectileDamage, region >= 3 ? 1.12f : 1.05f);
                }
                EndStep();
            }
            return;
        }
        if (state == State.Dash)
        {
            Vector2 from = Pos;
            Vector2 intended = Vector2.Lerp(origin, destination, Mathf.Clamp01(1 - clock / dashDuration));
            Vector2 to = StraightMove(from, intended);
            transform.position = new Vector3(to.x, to.y, transform.position.z);
            float dashHitR = dashWidth + hero.BodyRadius * 0.85f;
            if (!dashHit && (CombatTelegraph.ContainsCapsule(hero.HitboxCenter, from, to, dashHitR) || CombatTelegraph.ContainsCapsule(hero.FootPosition, from, to, dashHitR)))
            {
                dashHit = true;
                hero.TakeDamage(1);
                if (pattern == EncounterPatterns.Kind.IceSlideDash) PlayerFrostStatus.ApplyFrost(hero, 1);
            }
            if (pattern == EncounterPatterns.Kind.IceSlideDash && Vector2.Distance(to, from) > 0.05f && Random.value < Time.deltaTime * 9f)
            {
                IcePatchZone.Spawn(to, Boss ? 2.10f : 1.65f, 4.5f, hero);
            }
            if (clock <= 0 || Vector2.Distance(to, intended) > .02f)
            {
                if (pattern == EncounterPatterns.Kind.IceSlideDash)
                    IcePatchZone.Spawn(Pos, Boss ? 2.25f : 1.75f, 4.5f, hero);
                if (EffectiveTier >= 1 && !Boss && (role == 'U' || role == 'V'))
                {
                    int shots = EffectiveTier >= 3 ? 4 : (role == 'V' ? 3 : 2);
                    float spd = (EffectiveTier >= 3 ? 6.8f : EffectiveTier == 2 ? 6.0f : 5.4f) * EndlessSpeedBoost;
                    for (int k = 0; k < shots; k++)
                    {
                        float deg = EffectiveTier >= 3
                            ? (role == 'U' ? k * 90f : -45f + k * 30f)
                            : (role == 'U' ? (k == 0 ? 90f : -90f) : Random.Range(-55f, 55f));
                        EnemyProjectile.Fire(Pos, Ray(deg), hero, spd, ProjectileDamage);
                    }
                }
                else if (EffectiveTier >= 1 && Boss)
                {
                    int waveCount = EffectiveTier >= 3 ? (Enraged ? 7 : 5) : (Enraged ? 5 : 3);
                    float spread = EffectiveTier >= 3 ? (Enraged ? 68f : 50f) : (Enraged ? 56f : 38f);
                    float spd = (EffectiveTier >= 3 ? (Phase3 ? 9.8f : 8.8f) : EffectiveTier == 2 ? (Phase3 ? 9.4f : 8.4f) : (Phase3 ? 9.0f : 8.0f)) * EndlessSpeedBoost;
                    Vector2 toHero = hero != null ? ((Vector2)hero.transform.position - Pos).normalized : aim;
                    if (toHero.sqrMagnitude < 0.001f) toHero = Vector2.right;
                    for (int k = 0; k < waveCount; k++)
                    {
                        float t = waveCount == 1 ? 0f : (k / (float)(waveCount - 1) - 0.5f) * 2f;
                        Vector2 dir = (Vector2)(Quaternion.Euler(0f, 0f, t * spread) * (Vector3)toHero);
                        EnemyProjectile.FireWave(Pos, dir, hero, region, spd, ProjectileDamage, region >= 3 ? 1.12f : 1.05f);
                    }
                }
                EndStep();
            }
            return;
        }
        if (state == State.Backstep)
        {
            float progress = Mathf.Clamp01(1f - clock / Mathf.Max(0.01f, dashDuration));
            Vector2 to = StraightMove(Pos, Vector2.Lerp(origin, destination, progress));
            transform.position = new Vector3(to.x, to.y, transform.position.z);
            if (clock <= 0f)
            {
                state = State.Pursue;
                clock = Enraged ? 0.25f : 0.40f;
            }
            return;
        }
        if (state == State.Recover)
        {
            if (clock <= 0) { state = State.Pursue; clock = Boss ? (Enraged ? .15f : .24f) : Random.Range(.45f, .90f); } return;
        }

        Vector2 delta = (Vector2)hero.transform.position - Pos; float distance = delta.magnitude;
        // Phase 180: Fair boss backstep — disabled during 2.2s melee punish window after big attacks, readable 4-way cross shots + clearer nova tell.
        if (Boss && backstepCooldown <= 0f && Time.time >= noBackstepUntil && distance < 2.9f)
        {
            Vector2 away = delta.sqrMagnitude > 0.001f ? -delta.normalized : Vector2.left;
            float sideAngle = (Random.value < 0.5f ? 1f : -1f) * Random.Range(20f, 48f);
            Vector2 evadeDir = Quaternion.Euler(0, 0, sideAngle) * (Vector3)away;
            Vector2 retreatSpot = StraightMove(Pos, Pos + evadeDir * 4.4f);
            if (Vector2.Distance(Pos, retreatSpot) >= 1.8f)
            {
                backstepCooldown = Enraged ? 5.2f : 6.8f;
                origin = Pos; destination = retreatSpot;
                dashDuration = 0.28f; clock = dashDuration; state = State.Backstep;
                float baseDeg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg + 45f;
                float shotSpd = (Boss && EffectiveTier >= 1 ? (Phase3 ? 9.0f : 7.8f) : 6.4f) * EndlessSpeedBoost;
                for (int k = 0; k < 4; k++)
                {
                    float deg = baseDeg + k * 90f;
                    Vector2 rDir = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
                    EnemyProjectile.Fire(origin, rDir, hero, shotSpd, ProjectileDamage);
                }
                ClassShotEffect.ShowExplosion(origin, 1.45f, new Color(0.85f, 0.25f, 1f, 0.72f));
                DeathNovaHazard.Spawn(origin, 1.70f, 0.90f, hero);
                return;
            }
        }
        var nextPattern = EncounterPatterns.Choose(role, region, cycle, Phase3, region >= 3);
        bool isDonutRing = nextPattern == EncounterPatterns.Kind.AbsoluteZero
            || nextPattern == EncounterPatterns.Kind.FrostRing
            || nextPattern == EncounterPatterns.Kind.DoubleRing
            || nextPattern == EncounterPatterns.Kind.ShockwaveRing;
        if (Boss && isDonutRing && Time.time < globalDonutLockUntil && globalDonutLockUntil - Time.time < 10f)
            nextPattern = region == 2 ? EncounterPatterns.Kind.FrostRake : EncounterPatterns.Kind.Cross;
        if ((Boss && distance < 2.3f && pattern != EncounterPatterns.Kind.Slash) || (!Boss && distance < 1.25f))
            nextPattern = EncounterPatterns.Kind.Slash;
        else if (Boss && nextPattern == EncounterPatterns.Kind.Slash && distance > 3.3f)
            nextPattern = EncounterPatterns.Kind.Dash;

        float trigger = CombatFeedbackPolicy.StartRange(role, EffectiveTier, nextPattern);
        float preferredStop = role == 'E' ? 4.8f : role == 'N' ? 1.0f : Boss ? 3.0f : 4.5f;
        float stop = Mathf.Min(preferredStop, trigger - .2f);
        Vector2 target = hero.transform.position;
        if (role == 'E')
        {
            Vector2 radial = delta.sqrMagnitude > .001f ? delta.normalized : Vector2.right;
            Vector2 tangent = new Vector2(-radial.y, radial.x) * (GetEntityId().GetHashCode() % 2 == 0 ? 1 : -1);
            target = Pos + (distance > 5.5f ? radial : distance < 3.4f ? -radial : tangent) * 2f;
        }
        else if (EffectiveTier >= 1 && role == 'N' && distance > 2f)
            target += new Vector2(-delta.y, delta.x).normalized * (GetEntityId().GetHashCode() % 2 == 0 ? 1.3f : -1.3f);

        if (distance > stop || role == 'E') MoveToward(target);

        if (clock <= 0 && distance <= trigger)
        {
            if (EncounterPatterns.IsDash(nextPattern) && nextPattern != EncounterPatterns.Kind.FlankDash &&
                Vector2.Distance(Pos, StraightMove(Pos, (Vector2)hero.transform.position)) < distance - .45f)
            { if (distance <= stop) MoveToward(target); clock = .15f; return; }
            if (!ReserveAttack()) { clock = .18f; return; }
            chainOrigin = Pos; flankSide = Random.value < .5f ? -1 : 1;
            pattern = nextPattern; cycle++;
            if (Boss && (pattern == EncounterPatterns.Kind.AbsoluteZero
                || pattern == EncounterPatterns.Kind.FrostRing
                || pattern == EncounterPatterns.Kind.DoubleRing
                || pattern == EncounterPatterns.Kind.ShockwaveRing))
                globalDonutLockUntil = Time.time + 3.2f;
            remaining = EncounterPatterns.Repeats(role, region, pattern, Enraged);
            if (pattern == EncounterPatterns.Kind.RotatingCrossBeam && Phase3) remaining = 8;
            chainIndex = 0; BeginStep();
        }
    }

    private bool ReserveAttack()
    {
        if (Boss) return true;
        attacking.RemoveWhere(m => m == null || !m.isActiveAndEnabled || m.enemy == null || !m.enemy.IsAlive);
        // Allow more simultaneous attackers so waves feel active and dangerous.
        if (attacking.Count >= (region >= 3 ? 7 : region == 2 ? 6 : region == 1 ? 5 : 4)) return false;
        if (role == 'E')
        {
            int activeElites = 0;
            foreach (var other in attacking) if (other.role == 'E') activeElites++;
            if (activeElites >= (region >= 2 ? 3 : 2)) return false;
        }
        attacking.Add(this); return true;
    }

    private Vector2 ClampToArena(Vector2 p)
    {
        var arena = ArenaFloorVisual.Active;
        if (arena == null) return p;
        float pad = Mathf.Max(0.45f, enemy.CrowdRadius);
        return new Vector2(
            Mathf.Clamp(p.x, arena.WalkMin.x + pad, arena.WalkMax.x - pad),
            Mathf.Clamp(p.y, arena.WalkMin.y + pad, arena.WalkMax.y - pad));
    }

    private void MoveToward(Vector2 target)
    {
        float bossMult = Boss ? (Phase3 ? 1.42f : Enraged ? 1.30f : 1.15f) : 1f;
        if (Boss)
        {
            Vector2 next = ClampToArena(Vector2.MoveTowards(Pos, target, enemy.MoveSpeed * bossMult * Time.deltaTime));
            transform.position = new Vector3(next.x, next.y, transform.position.z);
            return;
        }
        if (Time.time >= routeAt || (waypoint - Pos).sqrMagnitude < 0.0625f)
        {
            waypoint = TerrainCollision.NextWaypoint(Pos, target, enemy.CrowdRadius);
            routeAt = Time.time + .35f;
        }
        Vector2 step = Vector2.MoveTowards(Pos, waypoint, enemy.MoveSpeed * bossMult * Time.deltaTime);
        transform.position = TerrainCollision.Move(transform.position, new Vector3(step.x, step.y, transform.position.z), enemy.CrowdRadius);
    }

    private Vector2 StraightMove(Vector2 from, Vector2 to)
    {
        if (Boss) return ClampToArena(to);
        int count = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) / .1f)); Vector2 safe = from;
        for (int i = 1; i <= count; i++)
        {
            Vector2 p = Vector2.Lerp(from, to, (float)i / count);
            if (!TerrainCollision.IsFree(p, enemy.CrowdRadius)) break; safe = p;
        }
        return safe;
    }

    private Vector2 Ray(float degrees) => Quaternion.Euler(0, 0, degrees) * (Vector3)aim;
    private bool BeamHitsHero(Vector2 from, Vector2 to, float halfWidth)
    {
        float r = halfWidth + 0.34f;
        return CombatTelegraph.ContainsCapsule(hero.HitboxCenter, from, to, r)
            || CombatTelegraph.ContainsCapsule(hero.FootPosition, from, to, r);
    }

    private void BeginStep()
    {
        Clear(); state = State.Tell; origin = Pos; dashTrackingActive = false; innerSafeRadius = 0f;
        aim = ((Vector2)hero.transform.position - origin).normalized; if (aim.sqrMagnitude < .01f) aim = Vector2.right;
        warning = EncounterPatterns.Warning(role, EffectiveTier, pattern) * (EffectiveTier < 3 ? RiftPathChoice.WarningScale : 1f);
        if (Phase3) warning *= 0.80f; else if (Boss && Enraged) warning *= 0.88f;
        if (EndlessWaveNum > 0) warning *= Mathf.Max(0.78f, 1f - 0.025f * EndlessWaveNum);
        if (!Boss && pattern == EncounterPatterns.Kind.Slash && Vector2.Distance(origin, hero.transform.position) < 1.15f)
            warning = 0.45f;
        clock = warning;
        Color color = region == 2 ? (Boss ? new Color(1f, .18f, .44f) : new Color(1f, .26f, .52f)) : Boss ? new Color(1, .38f, .12f) : role == 'D' ? new Color(1, .7f, .2f) : new Color(1, .55f, .32f);

        if (EncounterPatterns.IsDash(pattern))
        {
            float reach = CombatFeedbackPolicy.DashReach(role, EffectiveTier);
            destination = StraightMove(origin, origin + aim * Mathf.Min(reach, Vector2.Distance(origin, hero.transform.position) + 1.2f));
            if (pattern == EncounterPatterns.Kind.ReturnDash)
            {
                if (chainIndex == 0) destination = StraightMove(origin, origin + aim * Mathf.Min(7f, Vector2.Distance(origin, hero.transform.position) + 1.8f));
                else destination = StraightMove(origin, chainOrigin);
            }
            else if (pattern == EncounterPatterns.Kind.FlankDash)
            {
                Vector2 side = new Vector2(-aim.y, aim.x) * flankSide;
                destination = chainIndex == 0 ? StraightMove(origin, origin + side * 2.3f + aim * .7f) : StraightMove(origin, origin + aim * Mathf.Min(7f, Vector2.Distance(origin, hero.transform.position) + 1.1f));
            }
            else
            {
                dashTrackingActive = true;
            }
            if (Vector2.Distance(origin, destination) < 0.85f)
            {
                dashTrackingActive = false;
                pattern = EncounterPatterns.Kind.Slash;
                radius = Boss ? 2.65f : 1.45f; arc = Boss ? 160f : 110f;
                tells.Add(CombatTelegraph.WarningSector(origin, aim, radius, arc, color));
                return;
            }
            dashWidth = Boss ? .58f : role == 'D' ? .46f : .40f;
            tells.Add(CombatTelegraph.WarningCapsule(origin, destination, dashWidth, color));
        }
        else if (pattern == EncounterPatterns.Kind.Leap || pattern == EncounterPatterns.Kind.FrostLeap)
        {
            Vector2 targetPos = hero.transform.position;
            if (Boss && PlayerFrostStatus.MoveSpeedScale > 0.001f)
            {
                Vector2 moveDir = SurvivorInput.KeyboardMovement;
                if (moveDir.sqrMagnitude < 0.001f) moveDir = MobileGameControls.Movement;
                if (moveDir.sqrMagnitude > 0.04f)
                    targetPos += moveDir.normalized * (Enraged ? 1.35f : 0.95f);
            }
            Vector2 rawDest = ClampToArena(Vector2.MoveTowards(origin, targetPos, Boss ? 9.6f : 5.6f));
            if (Boss || TerrainCollision.IsFree(rawDest, enemy.CrowdRadius))
                destination = rawDest;
            else
            {
                // Non-boss airborne jumper: leap over obstacle and land on closest free point near target
                bool foundFree = false;
                destination = rawDest;
                for (int step = 1; step <= 8; step++)
                {
                    Vector2 cand = Vector2.Lerp(rawDest, origin, step / 9f);
                    if (TerrainCollision.IsFree(cand, enemy.CrowdRadius)) { destination = cand; foundFree = true; break; }
                }
                if (!foundFree) destination = ClampToArena(TerrainCollision.NearestFree(rawDest, enemy.CrowdRadius));
            }
            radius = Boss ? (Enraged ? 2.55f : 2.20f) : 1.4f;
            Color leapCol = pattern == EncounterPatterns.Kind.FrostLeap ? new Color(1f, .18f, .44f) : new Color(.95f, .65f, .15f);
            tells.Add(CombatTelegraph.WarningSector(destination, Vector2.right, radius, 360, leapCol));
        }
        else if (pattern == EncounterPatterns.Kind.Slash)
        {
            bool spinSlash = role == 'M' && region == 0;
            radius = Boss ? 2.75f : 1.45f;
            arc = spinSlash ? 360f : Boss ? (EffectiveTier >= 2 ? 175f : EffectiveTier == 1 ? 160f : 130f) : (EffectiveTier >= 2 ? 135f : EffectiveTier == 1 ? 120f : 95f);
            tells.Add(CombatTelegraph.WarningSector(origin, aim, radius, arc, color));
        }
        else if (pattern == EncounterPatterns.Kind.IcicleDrop)
        {
            radius = Boss ? (Enraged ? 1.50f : 1.32f) : 1.15f;
            int count = role == 'B' ? (Enraged ? 5 : 4) : 1;
            Vector2 centerPt = hero.transform.position;
            centers.Add(centerPt);
            for (int i = 1; i < count; i++)
            {
                Vector2 spot = centerPt + Random.insideUnitCircle * 4.5f;
                if (TerrainCollision.IsFree(spot, 0.5f)) centers.Add(spot);
            }
            foreach (var c in centers) tells.Add(CombatTelegraph.WarningSector(c, Vector2.right, radius, 360f, new Color(1f, .20f, .46f)));
        }
        else if (pattern == EncounterPatterns.Kind.FrostWave)
        {
            radius = Boss ? 1.55f : 1.25f;
            int steps = Boss ? 4 : 3;
            for (int s = 1; s <= steps; s++)
            {
                float d = s * (Boss ? 2.15f : 1.85f);
                Vector2 c = origin + aim * d;
                if (TerrainCollision.IsFree(c, 0.4f)) centers.Add(c);
                if (s >= 2)
                {
                    Vector2 left = origin + Ray(-22f) * d;
                    Vector2 right = origin + Ray(22f) * d;
                    if (TerrainCollision.IsFree(left, 0.4f)) centers.Add(left);
                    if (TerrainCollision.IsFree(right, 0.4f)) centers.Add(right);
                }
            }
            foreach (var c in centers) tells.Add(CombatTelegraph.WarningSector(c, Vector2.right, radius, 360f, new Color(1f, .22f, .48f)));
        }
        else if (pattern == EncounterPatterns.Kind.FrostRake)
        {
            dashWidth = 0.62f;
            float len = Enraged ? 10.5f : 9.0f;
            float[] angles = Enraged ? new[] { -30f, -10f, 10f, 30f } : new[] { -24f, 0f, 24f };
            for (int i = 0; i < angles.Length; i++)
            {
                Vector2 dir = Ray(angles[i]);
                Vector2 end = origin + dir * len;
                beamEnds.Add(end);
                tells.Add(CombatTelegraph.WarningCapsule(origin, end, dashWidth, new Color(1f, .16f, .42f)));
            }
        }
        else if (pattern == EncounterPatterns.Kind.IciclePillar)
        {
            radius = 1.25f;
            int count = role == 'B' ? (Enraged ? 3 : 2) : 2;
            Vector2 pCenter = hero.transform.position;
            for (int i = 0; i < count; i++)
            {
                float ang = (i * (360f / count) + Random.Range(-30f, 30f)) * Mathf.Deg2Rad;
                float dist = Random.Range(4.8f, 7.6f);
                Vector2 spot = pCenter + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
                if (ArenaFloorVisual.Active != null)
                {
                    spot.x = Mathf.Clamp(spot.x, ArenaFloorVisual.Active.WalkMin.x + 1.2f, ArenaFloorVisual.Active.WalkMax.x - 1.2f);
                    spot.y = Mathf.Clamp(spot.y, ArenaFloorVisual.Active.WalkMin.y + 1.2f, ArenaFloorVisual.Active.WalkMax.y - 1.2f);
                }
                if (TerrainCollision.IsFree(spot, 0.7f)) centers.Add(spot);
            }
            if (centers.Count == 0) centers.Add(ClampToArena(TerrainCollision.NearestFree(pCenter, 0.7f)));
            foreach (var c in centers) tells.Add(CombatTelegraph.WarningSector(c, Vector2.right, radius, 360f, new Color(1f, .34f, .14f)));
        }
        else if (pattern == EncounterPatterns.Kind.FrostRing)
        {
            if (chainIndex % 2 == 0)
            {
                innerSafeRadius = 0f;
                radius = 3.4f;
                tells.Add(CombatTelegraph.WarningSector(origin, Vector2.right, radius, 360f, new Color(1f, .18f, .44f)));
            }
            else
            {
                innerSafeRadius = 2.7f;
                radius = Enraged ? 7.2f : 6.4f;
                tells.Add(CombatTelegraph.WarningSector(origin, Vector2.right, radius, 360f, new Color(1f, .16f, .38f)));
                tells.Add(CombatTelegraph.WarningSector(origin, Vector2.right, innerSafeRadius, 360f, new Color(.20f, .92f, .55f)));
            }
        }
        else if (pattern == EncounterPatterns.Kind.BlizzardMirage)
        {
            // Phase 2/3 Twitch-style blizzard stealth: fade out, leave ghostly afterimage, glide to flank, then ambush!
            if (Enraged || Phase3)
            {
                blizzardStealthUntil = Time.time + 4.5f;
                blizzardRevealTimer = 0f;
                FrostWeatherFX.TriggerBlizzard(4.5f);
                ExpeditionHUD.ShowAlert("눈보라 은신! 보스에게 가까이 붙어 발각하세요!", 3.2f, new Color(1f, 0.90f, 0.28f, 1f));
                SpawnBlizzardAfterimage(Pos);
                Vector2 flank = new Vector2(-aim.y, aim.x) * (Random.value < 0.5f ? 1f : -1f);
                Vector2 dest = StraightMove(origin, (Vector2)hero.transform.position + flank * 4.2f - aim * 1.4f);
                destination = dest;
                centers.Add(dest);
                tells.Add(CombatTelegraph.WarningSector(dest, Vector2.right, 3.1f, 360f, new Color(1f, .18f, .46f)));
            }
            else
            {
                // Phase 1 preview: crisp ice ring without full stealth
                innerSafeRadius = 0f;
                radius = 3.2f;
                tells.Add(CombatTelegraph.WarningSector(origin, Vector2.right, radius, 360f, new Color(1f, .18f, .44f)));
            }
        }
        else if (pattern == EncounterPatterns.Kind.AbsoluteZero)
        {
            // Outer blizzard ring (inner r < 3.6 around boss is safe!), plus 3 falling icicles outside
            FrostWeatherFX.TriggerBlizzard(3.2f);
            innerSafeRadius = 3.6f;
            radius = 8.8f;
            tells.Add(CombatTelegraph.WarningSector(origin, Vector2.right, radius, 360f, new Color(1f, .16f, .40f)));
            tells.Add(CombatTelegraph.WarningSector(origin, Vector2.right, innerSafeRadius, 360f, new Color(.18f, .96f, .52f)));
            for (int i = 0; i < 4; i++)
            {
                float ang = (i * 90f + chainIndex * 45f) * Mathf.Deg2Rad;
                Vector2 spot = origin + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 5.8f;
                if (TerrainCollision.IsFree(spot, 0.5f))
                {
                    centers.Add(spot);
                    tells.Add(CombatTelegraph.WarningSector(spot, Vector2.right, 1.45f, 360f, new Color(1f, .32f, .18f)));
                }
            }
        }
        else if (pattern == EncounterPatterns.Kind.MeteorRain)
        {
            radius = Enraged ? 1.55f : 1.35f;
            int count = role == 'B' ? (Enraged ? 7 : 5) : 4;
            Vector2 centerPt = hero.transform.position;
            centers.Add(centerPt);
            for (int i = 1; i < count; i++)
            {
                Vector2 randSpot = centerPt + Random.insideUnitCircle * 5.2f;
                if (TerrainCollision.IsFree(randSpot, 0.5f)) centers.Add(randSpot);
            }
            foreach (var c in centers) tells.Add(CombatTelegraph.WarningSector(c, Vector2.right, radius, 360f, new Color(1f, .25f, .05f)));
        }
        else if (pattern == EncounterPatterns.Kind.DoubleRing)
        {
            // Step 0: inner blast (0 ~ 3.2) -> Step 1: outer ring blast (2.6 ~ 6.8), forcing out-then-in footwork!
            if (chainIndex % 2 == 0)
            {
                innerSafeRadius = 0f;
                radius = 3.2f;
                tells.Add(CombatTelegraph.WarningSector(origin, Vector2.right, radius, 360f, new Color(1f, .32f, .10f)));
            }
            else
            {
                innerSafeRadius = 2.6f;
                radius = Enraged ? 7.0f : 6.4f;
                tells.Add(CombatTelegraph.WarningSector(origin, Vector2.right, radius, 360f, new Color(1f, .18f, .28f)));
                tells.Add(CombatTelegraph.Sector(origin, Vector2.right, innerSafeRadius, 360f, new Color(.35f, 1f, .65f), warning + 0.18f));
            }
        }
        else if (pattern == EncounterPatterns.Kind.ShockwaveRing)
        {
            // Donut shockwave: outer ring hurts (2.3 ~ 6.2), inner circle (< 2.3) is a safe zone to reward dodging inward.
            innerSafeRadius = 2.3f;
            radius = Enraged ? 6.6f : 6.0f;
            tells.Add(CombatTelegraph.WarningSector(origin, Vector2.right, radius, 360f, new Color(1f, .28f, .18f)));
            tells.Add(CombatTelegraph.Sector(origin, Vector2.right, innerSafeRadius, 360f, new Color(.35f, 1f, .65f), warning + 0.18f));
        }
        else if (pattern == EncounterPatterns.Kind.CrossBeam)
        {
            // Four long arena-splitting beams (+ then X on repeat).
            dashWidth = 0.52f;
            float baseAngle = chainIndex % 2 == 0 ? 0f : 45f;
            for (int i = 0; i < 4; i++)
            {
                Vector2 dir = Ray(baseAngle + i * 90f);
                Vector2 end = origin + dir * 10.5f;
                beamEnds.Add(end);
                tells.Add(CombatTelegraph.WarningCapsule(origin, end, dashWidth, new Color(1f, .32f, .14f)));
            }
        }
        else if (pattern == EncounterPatterns.Kind.RotatingCrossBeam)
        {
            // Sweeping cross beams rotating 15 degrees per pulse; escalates sequentially from 4 rays -> 6 rays mid-combo.
            int sixRayStart = region >= 3
                ? (Phase3 ? 2 : Enraged ? 3 : 99)
                : (Phase3 ? 3 : Enraged ? 4 : 99);
            int rayCount = chainIndex >= sixRayStart ? 6 : 4;
            bool justExpanded = chainIndex == sixRayStart;
            dashWidth = rayCount >= 6 ? 0.44f : 0.48f;
            if (chainIndex == 0)
            {
                rotatingCrossBaseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
                rotatingCrossStepDeg = (cycle % 2 == 0) ? 15f : -15f;
            }
            else
            {
                warning = justExpanded ? 0.44f : (Phase3 ? (rayCount >= 6 ? 0.30f : 0.27f) : Enraged ? 0.34f : 0.40f);
                clock = warning;
            }
            float baseAngle = rotatingCrossBaseAngle + chainIndex * rotatingCrossStepDeg;
            float rayStep = 360f / rayCount;
            Color beamColor = rayCount >= 6
                ? (region >= 3 ? new Color(1f, .28f, .92f) : new Color(1f, .42f, .12f))
                : (region >= 3 ? new Color(.86f, .28f, 1f) : new Color(1f, .22f, .36f));
            for (int i = 0; i < rayCount; i++)
            {
                float rad = (baseAngle + i * rayStep) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                Vector2 end = origin + dir * 14.5f;
                beamEnds.Add(end);
                tells.Add(CombatTelegraph.WarningCapsule(origin, end, dashWidth, beamColor));
            }
        }
        else if (pattern == EncounterPatterns.Kind.EmberTempest)
        {
            // Phase 3 signature: fast rotating 12-bolt ember storm + 3 targeted meteor strikes simultaneously.
            int boltCount = EffectiveTier >= 3 ? (Phase3 ? 20 : 18) : EffectiveTier >= 1 ? 16 : 12;
            float spin = chainIndex * 18f;
            for (int i = 0; i < boltCount; i++)
            {
                rays.Add(Ray(i * 360f / boltCount + spin));
                raySpeeds.Add((Phase3 ? 10.6f : 9.8f) * EndlessSpeedBoost);
            }
            tells.Add(CombatTelegraph.WarningSector(origin, Vector2.right, 1.15f, 360f, new Color(1f, .32f, .12f)));
            radius = 1.55f;
            Vector2 p = hero.transform.position;
            centers.Add(p);
            for (int i = 0; i < 2; i++)
            {
                Vector2 randSpot = p + Random.insideUnitCircle * 3.8f;
                if (TerrainCollision.IsFree(randSpot, 0.5f)) centers.Add(randSpot);
            }
            foreach (var c in centers) tells.Add(CombatTelegraph.WarningSector(c, Vector2.right, radius, 360f, new Color(1f, .22f, .05f)));
        }
        else if (pattern == EncounterPatterns.Kind.RandomScatter)
        {
            int count = Boss ? (Enraged ? 18 : 13) : 8;
            for (int i = 0; i < count; i++)
            {
                float randAngle = Random.Range(0f, 360f);
                rays.Add(Ray(randAngle));
                raySpeeds.Add((Boss ? (EffectiveTier >= 3 ? Random.Range(Phase3 ? 9.0f : 8.2f, Phase3 ? 11.8f : 11.0f) : EffectiveTier == 2 ? Random.Range(Phase3 ? 8.6f : 7.8f, Phase3 ? 11.2f : 10.4f) : EffectiveTier == 1 ? Random.Range(Phase3 ? 8.2f : 7.4f, Phase3 ? 10.6f : 9.8f) : Random.Range(5.2f, 7.4f)) : (EffectiveTier >= 3 ? Random.Range(5.6f, 8.0f) : EffectiveTier == 2 ? Random.Range(5.0f, 7.4f) : EffectiveTier == 1 ? Random.Range(4.4f, 6.8f) : Random.Range(3.6f, 5.8f))) * EndlessSpeedBoost);
            }
            tells.Add(CombatTelegraph.WarningSector(origin, Vector2.right, Boss ? 1.05f : 0.65f, 360f, new Color(1f, .45f, .75f)));
        }
        else if (pattern == EncounterPatterns.Kind.Fan || pattern == EncounterPatterns.Kind.Nova || pattern == EncounterPatterns.Kind.SpiralNova)
        {
            if (pattern == EncounterPatterns.Kind.Fan)
            {
                int half = Boss ? (EffectiveTier >= 3 ? 4 : EffectiveTier >= 1 ? 3 : 2) : (EffectiveTier >= 3 ? 3 : EffectiveTier >= 1 ? 2 : 1);
                for (int i = -half; i <= half; i++) rays.Add(Ray(i * 19f + (chainIndex % 2 == 1 ? 12f : 0f)));
            }
            else if (pattern == EncounterPatterns.Kind.SpiralNova)
            {
                int count = EffectiveTier >= 3 ? (Enraged ? 18 : 14) : EffectiveTier >= 1 ? (Enraged ? 16 : 12) : (Enraged ? 14 : 10);
                float spin = chainIndex * 22f;
                for (int i = 0; i < count; i++) rays.Add(Ray(i * 360f / count + spin));
            }
            else
            {
                int count = EffectiveTier >= 3 ? (Enraged ? 22 : 18) : EffectiveTier >= 1 ? (Enraged ? 20 : 16) : 12;
                float gap = chainIndex * 35f;
                for (int i = 0; i < count; i++) { float a = i * 360f / count; if (Mathf.Abs(Mathf.DeltaAngle(gap, a)) >= 30f) rays.Add(Ray(a)); }
            }
            tells.Add(CombatTelegraph.WarningSector(origin, Vector2.right, Boss ? 1.05f : 0.65f, 360f, color));
        }
        else if (pattern == EncounterPatterns.Kind.FlameZone)
        {
            radius = role == 'B' ? 1.65f : 1.4f;
            Vector2 p = hero.transform.position;
            centers.Add(p);
            Vector2 side = new Vector2(-aim.y, aim.x);
            if (TerrainCollision.IsFree(p + side * 2.8f, 0.5f)) centers.Add(p + side * 2.8f);
            if (TerrainCollision.IsFree(p - side * 2.8f, 0.5f)) centers.Add(p - side * 2.8f);
            foreach (var c in centers) tells.Add(CombatTelegraph.WarningSector(c, Vector2.right, radius, 360, new Color(1f, .35f, .08f)));
        }
        else if (pattern == EncounterPatterns.Kind.StaggerSlam)
        {
            radius = Enraged ? 1.85f : 1.55f;
            Vector2 targetPoint = hero.transform.position;
            centers.Add(targetPoint);
            Vector2 lead = targetPoint + aim * 2.2f;
            if (TerrainCollision.IsFree(lead, 0.5f)) centers.Add(lead);
            foreach (var c in centers) tells.Add(CombatTelegraph.WarningSector(c, Vector2.right, radius, 360, new Color(1f, .28f, .55f)));
        }
        else
        {
            radius = Boss ? (pattern == EncounterPatterns.Kind.Cross ? 1.25f : Enraged ? 2.2f : 1.85f) : (EffectiveTier >= 3 ? 1.75f : EffectiveTier == 2 ? 1.65f : EffectiveTier == 1 ? 1.55f : 1.30f);
            Vector2 point = hero.transform.position;
            centers.Add(point);
            if (pattern == EncounterPatterns.Kind.Cross)
            {
                Vector2 side = new Vector2(-aim.y, aim.x);
                centers.Add(point + side * 3.2f); centers.Add(point - side * 3.2f);
                if (role == 'B' || role == 'H') { centers.Add(point + aim * 3.2f); centers.Add(point - aim * 3.2f); }
            }
            foreach (var p in centers) tells.Add(CombatTelegraph.WarningSector(p, Vector2.right, radius, 360, color));
        }
    }

    private void Resolve()
    {
        if (EncounterPatterns.IsDash(pattern))
        {
            foreach (var t in tells) if (t != null) t.Release();
            tells.Clear();
            state = State.Dash; dashDuration = Boss ? .44f : .34f; clock = dashDuration; dashHit = false; return;
        }
        if (pattern == EncounterPatterns.Kind.Leap || pattern == EncounterPatterns.Kind.FrostLeap)
        { state = State.Leap; dashDuration = Boss ? .35f : .42f; clock = dashDuration; return; }
        if (pattern == EncounterPatterns.Kind.Slash)
        {
            float slashHitR = radius + hero.BodyRadius * 0.85f;
            if (CombatTelegraph.ContainsSector(hero.HitboxCenter, origin, aim, slashHitR, arc) || CombatTelegraph.ContainsSector(hero.FootPosition, origin, aim, slashHitR, arc)) hero.TakeDamage(1);
            if (Boss)
            {
                float waveSpd = (EffectiveTier >= 3 ? 10.0f : EffectiveTier == 2 ? 9.2f : EffectiveTier == 1 ? 8.6f : 7.4f) * EndlessSpeedBoost;
                float waveScale = role == 'B' ? 1.28f : 1.05f;
                EnemyProjectile.FireWave(origin + aim * 0.45f, aim, hero, region, waveSpd, ProjectileDamage, waveScale);
                if (Enraged || role == 'B')
                {
                    EnemyProjectile.FireWave(origin + aim * 0.4f, Ray(-22f), hero, region, waveSpd * 0.94f, ProjectileDamage, waveScale * 0.92f);
                    EnemyProjectile.FireWave(origin + aim * 0.4f, Ray(22f), hero, region, waveSpd * 0.94f, ProjectileDamage, waveScale * 0.92f);
                }
            }
        }
        else if (pattern == EncounterPatterns.Kind.IcicleDrop)
        {
            bool hit = false;
            foreach (var p in centers)
            {
                ClassShotEffect.ShowHitSpark(p, new Color(.55f, .94f, 1f, 1f), 0.95f);
                IcePatchZone.Spawn(p, 1.65f, 4.2f, hero);
                for (int k = 0; k < 4; k++)
                    EnemyProjectile.FireWave(p, Ray(k * 90f + 45f), hero, 2, Boss ? (Enraged ? 8.4f : 7.6f) : 6.4f, 1, 0.88f);
                if (!hit && Vector2.Distance(hero.FootPosition, p) <= radius)
                {
                    hit = true;
                    hero.TakeDamage(Boss ? HeavyDamage : 1);
                    PlayerFrostStatus.ApplyFrost(hero, 1);
                }
            }
            if (Boss) CameraFollow2D.Shake(0.09f, 0.09f);
        }
        else if (pattern == EncounterPatterns.Kind.FrostWave)
        {
            bool hit = false;
            int fwHalf = (Boss && Enraged) ? 2 : 1;
            float fwSpd = Boss ? (Enraged ? 9.8f : 8.8f) : 7.6f;
            float fwStep = fwHalf == 2 ? 15f : 20f;
            for (int k = -fwHalf; k <= fwHalf; k++)
                EnemyProjectile.FireWave(origin + aim * 0.4f, Ray(k * fwStep), hero, 2, fwSpd, Boss ? ProjectileDamage : 1, Boss ? 1.04f : 0.95f);
            foreach (var p in centers)
            {
                ClassShotEffect.ShowHitSpark(p, new Color(.48f, .90f, 1f, 0.95f), 0.9f);
                if (!hit && Vector2.Distance(hero.FootPosition, p) <= radius)
                {
                    hit = true;
                    hero.TakeDamage(Boss ? HeavyDamage : 1);
                    PlayerFrostStatus.ApplyFrost(hero, 1);
                }
            }
            CameraFollow2D.Shake(0.09f, 0.08f);
        }
        else if (pattern == EncounterPatterns.Kind.FrostRake)
        {
            bool hit = false;
            for (int i = 0; i < beamEnds.Count; i++)
            {
                Vector2 mid = (origin + beamEnds[i]) * 0.5f;
                Vector2 dir = (beamEnds[i] - origin).normalized;
                ClassShotEffect.ShowHitSpark(mid, new Color(.45f, .92f, 1f, 1f), 1.15f);
                ClassShotEffect.ShowHitSpark(beamEnds[i], new Color(.45f, .92f, 1f, 1f), 0.95f);
                IcePatchZone.Spawn(mid, 1.85f, 4.5f, hero);
                EnemyProjectile.FireWave(origin + dir * 0.6f, dir, hero, 2, Enraged ? 9.8f : 8.6f, ProjectileDamage, 1.08f);
                if (role == 'B')
                {
                    Vector2 sideL = (Vector2)(Quaternion.Euler(0, 0, -16f) * (Vector3)dir);
                    Vector2 sideR = (Vector2)(Quaternion.Euler(0, 0, 16f) * (Vector3)dir);
                    EnemyProjectile.FireWave(mid, sideL, hero, 2, 8.2f, 1, 0.92f);
                    EnemyProjectile.FireWave(mid, sideR, hero, 2, 8.2f, 1, 0.92f);
                }
                if (!hit && BeamHitsHero(origin, beamEnds[i], dashWidth))
                {
                    hit = true;
                    hero.TakeDamage(HeavyDamage);
                    PlayerFrostStatus.ApplyFrost(hero, 1);
                }
            }
            CameraFollow2D.Shake(0.11f, 0.10f);
        }
        else if (pattern == EncounterPatterns.Kind.IciclePillar)
        {
            int pillarHp = role == 'B' ? 1500 : 800; // Legacy units (ApplyWaveStats multiplies by 100 -> 150k / 80k actual HP)
            foreach (var p in centers)
            {
                if (Vector2.Distance(hero.FootPosition, p) <= radius)
                {
                    hero.TakeDamage(1);
                    PlayerFrostStatus.ApplyFrost(hero, 1);
                }
                IciclePillarHazard.Spawn(p, pillarHp, 8.0f, 5.8f, hero);
            }
            CameraFollow2D.Shake(0.11f, 0.10f);
        }
        else if (pattern == EncounterPatterns.Kind.FrostRing)
        {
            float dist = Vector2.Distance(hero.FootPosition, origin);
            ClassShotEffect.ShowHitSpark(origin, new Color(.45f, .92f, 1f, 1f), 1.35f);
            if (innerSafeRadius <= 0f)
            {
                int blades = role == 'B' ? (Enraged ? 12 : 10) : 8;
                float spin = chainIndex * 18f;
                for (int k = 0; k < blades; k++)
                    EnemyProjectile.FireWave(origin, Ray(k * 360f / blades + spin), hero, 2, Enraged ? 9.2f : 8.0f, ProjectileDamage, 1.0f);
                IcePatchZone.Spawn(origin, 2.2f, 4.6f, hero);
            }
            if (dist >= innerSafeRadius && dist <= radius)
            {
                hero.TakeDamage(HeavyDamage);
                PlayerFrostStatus.ApplyFrost(hero, 1);
            }
            CameraFollow2D.Shake(0.12f, 0.12f);
        }
        else if (pattern == EncounterPatterns.Kind.BlizzardMirage)
        {
            if (centers.Count > 0)
            {
                Vector2 mid = Vector2.Lerp(origin, destination, 0.5f);
                SpawnBlizzardAfterimage(origin);
                SpawnBlizzardAfterimage(mid);
                transform.position = new Vector3(destination.x, destination.y, transform.position.z);
                ClassShotEffect.ShowHitSpark(destination, new Color(.65f, .98f, 1f, 1f), 1.55f);
                IcePatchZone.Spawn(destination, 2.25f, 4.8f, hero);
                int mBlades = Enraged ? 10 : 8;
                for (int k = 0; k < mBlades; k++)
                    EnemyProjectile.FireWave(destination, Ray(k * 360f / mBlades), hero, 2, 8.8f, ProjectileDamage, 1.0f);
                if (Vector2.Distance(hero.FootPosition, destination) <= 3.1f)
                {
                    hero.TakeDamage(HeavyDamage);
                    PlayerFrostStatus.ApplyFrost(hero, 1);
                }
                CameraFollow2D.Shake(0.13f, 0.12f);
            }
            else
            {
                float dist = Vector2.Distance(hero.FootPosition, origin);
                ClassShotEffect.ShowHitSpark(origin, new Color(.55f, .94f, 1f, 1f), 1.25f);
                if (dist <= radius)
                {
                    hero.TakeDamage(HeavyDamage);
                    PlayerFrostStatus.ApplyFrost(hero, 1);
                }
            }
        }
        else if (pattern == EncounterPatterns.Kind.AbsoluteZero)
        {
            float dist = Vector2.Distance(hero.FootPosition, origin);
            bool hit = false;
            if (dist >= innerSafeRadius && dist <= radius)
            {
                hit = true;
                hero.TakeDamage(HeavyDamage);
                PlayerFrostStatus.ApplyFrost(hero, 2);
            }
            // Inner green safe circle (dist < innerSafeRadius) is genuinely safe — no un-telegraphed point-blank burst from origin.
            foreach (var p in centers)
            {
                ClassShotEffect.ShowHitSpark(p, new Color(.65f, .98f, 1f, 1f), 1.15f);
                IcePatchZone.Spawn(p, 2.10f, 4.8f, hero);
                if (!hit && Vector2.Distance(hero.FootPosition, p) <= 1.45f)
                {
                    hit = true;
                    hero.TakeDamage(HeavyDamage);
                    PlayerFrostStatus.ApplyFrost(hero, 1);
                }
            }
            CameraFollow2D.Shake(0.16f, 0.15f);
        }
        else if (pattern == EncounterPatterns.Kind.ShockwaveRing || pattern == EncounterPatterns.Kind.DoubleRing)
        {
            float dist = Vector2.Distance(hero.FootPosition, origin);
            if (dist >= innerSafeRadius && dist <= radius) hero.TakeDamage(HeavyDamage);
            CameraFollow2D.Shake(0.12f, 0.12f);
        }
        else if (pattern == EncounterPatterns.Kind.MeteorRain)
        {
            foreach (var p in centers)
            {
                if (Vector2.Distance(hero.FootPosition, p) <= radius) hero.TakeDamage(HeavyDamage);
                if (Boss) BossHazardZone.Spawn(p, radius * 0.9f, 3.6f, hero);
            }
            CameraFollow2D.Shake(0.13f, 0.13f);
        }
        else if (pattern == EncounterPatterns.Kind.CrossBeam || pattern == EncounterPatterns.Kind.RotatingCrossBeam)
        {
            for (int i = 0; i < beamEnds.Count; i++)
            {
                if (BeamHitsHero(origin, beamEnds[i], dashWidth))
                { hero.TakeDamage(HeavyDamage); break; }
            }
            CameraFollow2D.Shake(0.11f, 0.10f);
        }
        else if (pattern == EncounterPatterns.Kind.EmberTempest)
        {
            for (int i = 0; i < rays.Count; i++)
            {
                float spd = i < raySpeeds.Count ? raySpeeds[i] : 9.6f;
                if (Boss && i % 2 == 0)
                    EnemyProjectile.FireWave(origin, rays[i], hero, region, spd, ProjectileDamage, 1.15f);
                else
                    EnemyProjectile.Fire(origin, rays[i], hero, spd, ProjectileDamage);
            }
            foreach (var p in centers)
            {
                if (Vector2.Distance(hero.FootPosition, p) <= radius) hero.TakeDamage(HeavyDamage);
                BossHazardZone.Spawn(p, radius * 0.85f, 2.5f, hero);
            }
            CameraFollow2D.Shake(0.15f, 0.14f);
        }
        else if (rays.Count > 0)
        {
            float defaultSpd = (pattern == EncounterPatterns.Kind.SpiralNova
                ? (Boss ? (EffectiveTier >= 3 ? (Phase3 ? 10.0f : 8.8f) : EffectiveTier == 2 ? (Phase3 ? 9.4f : 8.4f) : EffectiveTier == 1 ? (Phase3 ? 9.0f : 8.0f) : 6.6f) : (EffectiveTier >= 3 ? 7.0f : EffectiveTier == 2 ? 6.4f : EffectiveTier == 1 ? 5.8f : 4.6f))
                : (Boss ? (EffectiveTier >= 3 ? (Phase3 ? 10.8f : 9.6f) : EffectiveTier == 2 ? (Phase3 ? 10.2f : 9.2f) : EffectiveTier == 1 ? (Phase3 ? 9.6f : 8.6f) : 7.0f) : (EffectiveTier >= 3 ? 7.6f : EffectiveTier == 2 ? 7.0f : EffectiveTier == 1 ? 6.4f : 5.0f))) * EndlessSpeedBoost;
            bool useBladeWaves = Boss && (pattern == EncounterPatterns.Kind.Fan || pattern == EncounterPatterns.Kind.SpiralNova);
            for (int i = 0; i < rays.Count; i++)
            {
                float spd = i < raySpeeds.Count ? raySpeeds[i] : defaultSpd;
                if (useBladeWaves)
                    EnemyProjectile.FireWave(origin, rays[i], hero, region, spd, ProjectileDamage, pattern == EncounterPatterns.Kind.Fan ? 1.18f : 0.96f);
                else
                    EnemyProjectile.Fire(origin, rays[i], hero, spd, ProjectileDamage);
            }
        }
        else if (pattern == EncounterPatterns.Kind.FlameZone)
        {
            foreach (var p in centers)
            {
                if (Vector2.Distance(hero.FootPosition, p) <= radius) hero.TakeDamage(1);
                BossHazardZone.Spawn(p, radius, 4.2f, hero);
            }
            CameraFollow2D.Shake(0.08f, 0.08f);
        }
        else
        {
            foreach (var p in centers)
            {
                if (Vector2.Distance(hero.FootPosition, p) <= radius) { hero.TakeDamage(HeavyDamage); break; }
            }
            if (Boss && EffectiveTier >= 1 && pattern == EncounterPatterns.Kind.Cross)
            {
                foreach (var p in centers) BossHazardZone.Spawn(p, radius * 0.8f, 3.2f, hero);
            }
            if (Boss) CameraFollow2D.Shake(0.09f, 0.09f);
        }
        EndStep();
    }

    private void EndStep()
    {
        foreach (var t in tells) if (t != null) t.Impact(); tells.Clear(); centers.Clear(); rays.Clear(); raySpeeds.Clear(); beamEnds.Clear();
        remaining--; chainIndex++;
        if (remaining > 0) { BeginStep(); return; }
        attacking.Remove(this); state = State.Recover; castPopUntil = Time.time + (Boss ? 0.38f : 0.18f);
        if (Boss && pattern != EncounterPatterns.Kind.Slash) noBackstepUntil = Time.time + 2.2f;
        float stageCd = EffectiveTier >= 3 ? 0.80f : EffectiveTier == 2 ? 0.86f : EffectiveTier == 1 ? 0.93f : 1.0f;
        float endlessCd = EndlessWaveNum > 0 ? Mathf.Max(0.65f, 1f - 0.04f * EndlessWaveNum) : 1f;
        clock = (Boss ? (Phase3 ? .28f : Enraged ? .36f : .52f) : role == 'D' ? .80f : .60f) * stageCd * endlessCd;
    }

    private void LateUpdate()
    {
        if (art == null || hero == null || (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        bool moving = (transform.position - lastPosition).sqrMagnitude > .00001f; lastPosition = transform.position;
        int phaseTier = Phase3 ? 2 : Enraged ? 1 : 0;
        if (Boss && phaseTier > lastPhaseTier)
        {
            lastPhaseTier = phaseTier;
            roarUntil = Time.time + 0.45f;
            ClassShotEffect.ShowExplosion(transform.position, phaseTier >= 2 ? 3.0f : 2.3f,
                phaseTier >= 2 ? new Color(1f, 0.32f, 0.12f, 0.72f) : new Color(1f, 0.65f, 0.25f, 0.65f));
        }

        float t = state == State.Tell ? Mathf.Clamp01(1 - clock / Mathf.Max(0.05f, warning)) : 0f;
        float hitSquash = enemy != null ? enemy.HitSquashFactor : 0f;
        float castPop = Time.time < castPopUntil ? Mathf.Clamp01((castPopUntil - Time.time) / 0.18f) : 0f;
        float roar = Time.time < roarUntil ? Mathf.Clamp01((roarUntil - Time.time) / 0.45f) : 0f;

        // Crouch on Tell -> snap up on Cast -> elongate on Dash -> swell on Phase Roar + hit squash
        float stretchX = (state == State.Dash ? 0.14f : 0f) + (t * 0.10f) - (castPop * 0.06f) + (hitSquash * 0.08f) + (roar * 0.14f);
        float stretchY = (state == State.Dash ? -0.10f : 0f) - (t * 0.11f) + (castPop * 0.12f) - (hitSquash * 0.07f) + (roar * 0.14f);
        float phase = Time.time * (Boss ? 8.5f : 10.5f) + waddleSeed;
        float walkHop = (moving && state == State.Pursue) ? Mathf.Abs(Mathf.Sin(phase)) * 0.045f : 0f;
        float breath = (!moving && state == State.Pursue) ? Mathf.Sin(Time.time * 2.8f + waddleSeed) * 0.015f : 0f;
        float height = state == State.Leap ? 1.45f * Mathf.Sin(Mathf.Clamp01(1 - clock / Mathf.Max(0.05f, dashDuration)) * Mathf.PI) : 0f;

        bool useBossSheet = Boss && !string.IsNullOrEmpty(bossSheet);
        Vector2 toHero = (Vector2)(hero.transform.position - transform.position);
        if (useBossSheet)
        {
            art.flipX = false;
            Vector2 faceVec = toHero.sqrMagnitude > 0.0001f ? toHero : Vector2.down;
            float deg = Mathf.Atan2(faceVec.y, faceVec.x) * Mathf.Rad2Deg;
            bossDir8 = Mathf.FloorToInt(Mathf.Repeat(deg + 90f + 22.5f, 360f) / 45f) % 8;

            int col = 8; // idle default
            bool isDashPattern = EncounterPatterns.IsDash(pattern) || pattern == EncounterPatterns.Kind.Leap;
            bool isSlamPattern = pattern == EncounterPatterns.Kind.Slam || pattern == EncounterPatterns.Kind.StaggerSlam
                || pattern == EncounterPatterns.Kind.MeteorRain || pattern == EncounterPatterns.Kind.ShockwaveRing
                || pattern == EncounterPatterns.Kind.FlameZone || pattern == EncounterPatterns.Kind.DoubleRing
                || pattern == EncounterPatterns.Kind.IciclePillar || pattern == EncounterPatterns.Kind.FrostRing
                || pattern == EncounterPatterns.Kind.FrostWave || pattern == EncounterPatterns.Kind.AbsoluteZero;

            if (state == State.Dash || state == State.Leap)
            {
                // Style 1 (Dash/Leap): slash-through frames 12..15 synced to dash/leap travel
                float dp = Mathf.Clamp01(1f - clock / Mathf.Max(0.05f, dashDuration));
                col = 12 + Mathf.Clamp(Mathf.FloorToInt(dp * 4f), 0, 3);
            }
            else if (state == State.Tell)
            {
                if (isDashPattern)
                    col = 9 + Mathf.Clamp(Mathf.FloorToInt(t * 3f), 0, 2);       // Style 1: coil back & hold charge
                else if (isSlamPattern)
                    col = t < 0.45f ? (9 + Mathf.FloorToInt(t / 0.45f * 2f)) : 11; // Style 2: raise high & hold peak
                else
                    col = 9 + Mathf.Clamp(Mathf.FloorToInt(t * 2f), 0, 1);       // Style 3: brief windup for barrage
            }
            else if (castPop > 0f)
            {
                // Finish follow-through swing (frames 12..15)
                float fp = 1f - castPop;
                col = 12 + Mathf.Clamp(Mathf.FloorToInt(fp * 4f), 0, 3);
            }
            else if (moving)
            {
                bossWalkTimer += Time.deltaTime * (Phase3 ? 11.5f : Enraged ? 10.2f : 8.8f);
                col = Mathf.FloorToInt(bossWalkTimer) % 8;
            }
            var bsp = ExpeditionArt.BossFrame(bossSheet, bossDir8, col, bossWorldSize);
            if (bsp != null && art.sprite != bsp) art.sprite = bsp;
            if (region == 2 && role == 'B')
            {
                if (Time.time < blizzardStealthUntil)
                {
                    float distToHero = hero != null ? Vector2.Distance(Pos, hero.transform.position) : 99f;
                    bool close = distToHero <= 4.2f;
                    if (stealthRevealRing == null)
                    {
                        var rgo = new GameObject("BrokisRevealRing");
                        stealthRevealRing = rgo.AddComponent<SpriteRenderer>();
                        stealthRevealRing.sprite = SurvivorSprites.Ring();
                        stealthRevealRing.sortingOrder = 12;
                        rgo.transform.localScale = Vector3.one * (4.2f * 2f);
                    }
                    // Phase 157e: Hidden when far (>= 6.0) so stealth tension stays intact; fades in smoothly as hero approaches 4.2.
                    float prox = Mathf.Clamp01((6.0f - distToHero) / 1.8f);
                    if (prox <= 0.01f)
                    {
                        stealthRevealRing.gameObject.SetActive(false);
                    }
                    else
                    {
                        stealthRevealRing.gameObject.SetActive(true);
                        stealthRevealRing.transform.position = transform.position;
                        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);
                        stealthRevealRing.color = close
                            ? new Color(0.42f, 1f, 0.72f, 0.85f)
                            : new Color(1f, 0.88f, 0.36f, prox * Mathf.Lerp(0.34f, 0.58f, pulse));
                    }
                    if (enemy != null) enemy.IsStealthUntargetable = !close;
                    float targetAlpha = close ? 0.82f : 0.16f;
                    art.color = new Color(0.70f, 0.94f, 1f, Mathf.Lerp(art.color.a, targetAlpha, Time.deltaTime * 10f));
                    if (close)
                    {
                        blizzardRevealTimer += Time.deltaTime;
                        if (blizzardRevealTimer >= 0.25f)
                        {
                            blizzardStealthUntil = 0f;
                            blizzardExposedUntil = Time.time + 1.8f;
                            if (enemy != null) { enemy.IsStealthUntargetable = false; enemy.IsStealthExposed = true; }
                            ClassShotEffect.ShowHitSpark(Pos, new Color(1f, 0.92f, 0.48f, 1f), 1.5f);
                            FrostWeatherFX.ClearBlizzard();
                            ExpeditionHUD.ShowAlert("은신 발각! 보스 받는 피해 +25%", 2.2f, new Color(0.45f, 1f, 0.65f, 1f));
                        }
                    }
                    else blizzardRevealTimer = Mathf.Max(0f, blizzardRevealTimer - Time.deltaTime);
                }
                else
                {
                    if (stealthRevealRing != null && stealthRevealRing.gameObject.activeSelf)
                        stealthRevealRing.gameObject.SetActive(false);
                    if (enemy != null)
                    {
                        enemy.IsStealthUntargetable = false;
                        enemy.IsStealthExposed = Time.time < blizzardExposedUntil;
                    }
                    Color restCol = Time.time < blizzardExposedUntil ? new Color(1f, 0.95f, 0.72f, 1f) : Color.white;
                    art.color = Color.Lerp(art.color, restCol, Time.deltaTime * 10f);
                }
            }
        }
        else
        {
            art.flipX = hero.transform.position.x < transform.position.x;
        }

        float tilt = 0f;

        Vector3 jitter = Vector3.zero;
        if (roar > 0f)
            jitter = new Vector3(Mathf.Sin(Time.time * 55f) * 0.11f * roar, Mathf.Cos(Time.time * 48f) * 0.07f * roar, 0f);
        else if (state == State.Tell && t > 0.55f)
            jitter = new Vector3(Mathf.Sin(Time.time * 45f) * 0.05f * t, 0f, 0f);

        art.transform.localScale = Vector3.Scale(neutralScale, new Vector3(1f + stretchX - breath * 0.5f, 1f + stretchY + breath, 1f));
        if (art.transform != transform)
        {
            art.transform.localPosition = neutralPosition + Vector3.up * (height + walkHop) + jitter;
            art.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }

        if (Boss)
        {
            bool brokisStealth = region == 2 && role == 'B' && Time.time < blizzardStealthUntil;
            if (!brokisStealth)
            {
                Color baseCol = Phase3 ? new Color(1f, 0.36f, 0.18f, 1f)
                    : Enraged ? new Color(1f, 0.58f, 0.52f, 1f)
                    : (region == 2 && role == 'B' && Time.time < blizzardExposedUntil) ? new Color(1f, 0.95f, 0.72f, 1f)
                    : Color.white;
                if (enemy != null && enemy.IsHitFlashing)
                {
                    // Contrast hit-flash cleanly against Phase 3 crimson tint too.
                    art.color = Phase3 ? new Color(1f, 0.88f, 0.42f, baseCol.a) : new Color(1f, 0.36f, 0.30f, baseCol.a);
                }
                else
                {
                    art.color = baseCol;
                }
            }
            else if (enemy != null && enemy.IsHitFlashing)
            {
                art.color = new Color(1f, 0.55f, 0.45f, art.color.a);
            }
        }

        // Spawn crimson/ember ghost afterimages during Boss Dash & Leap
        if ((Boss || role == 'E' || role == 'D') && (state == State.Dash || state == State.Leap))
        {
            afterimageTimer -= Time.deltaTime;
            if (afterimageTimer <= 0f)
            {
                afterimageTimer = Boss ? 0.06f : 0.08f;
                Color ghostCol = Phase3 ? new Color(1f, 0.25f, 0.10f, 0.58f)
                    : Boss ? new Color(1f, 0.48f, 0.22f, 0.52f)
                    : new Color(0.85f, 0.35f, 0.45f, 0.42f);
                DynamicMotionFX.SpawnAfterimage(art, ghostCol, Boss ? 0.26f : 0.18f);
            }
        }
        else afterimageTimer = 0f;

        // Keep ground shadow anchored and shrink cleanly during Leap/hop
        if (enemy != null && enemy.GroundShadow != null && enemy.ShadowBaseScale.sqrMagnitude > 0.0001f)
        {
            float shScale = Mathf.Clamp(1f - (height * 0.24f + walkHop * 1.4f), 0.52f, 1f);
            enemy.GroundShadow.localScale = new Vector3(enemy.ShadowBaseScale.x * shScale, enemy.ShadowBaseScale.y * shScale, 1f);
        }
    }

    private void Clear()
    {
        foreach (var t in tells) if (t != null) t.Release();
        tells.Clear(); centers.Clear(); rays.Clear(); raySpeeds.Clear(); beamEnds.Clear();
    }
    private void OnDisable() { attacking.Remove(this); Clear(); if (stealthRevealRing != null) { Destroy(stealthRevealRing.gameObject); stealthRevealRing = null; } }

    private void SpawnBlizzardAfterimage(Vector2 at)
    {
        if (art == null || art.sprite == null) return;
        var ghost = new GameObject("BlizzardMirageGhost");
        ghost.transform.position = new Vector3(at.x, at.y, 0f);
        ghost.transform.localScale = art.transform.lossyScale;
        var sr = ghost.AddComponent<SpriteRenderer>();
        sr.sprite = art.sprite;
        sr.sortingOrder = 11;
        sr.color = new Color(0.58f, 0.92f, 1f, 0.42f);
        ghost.AddComponent<BlizzardMirageFade>();
    }
}

public sealed class BlizzardMirageFade : MonoBehaviour
{
    private float age;
    private SpriteRenderer sr;
    private void Awake() { sr = GetComponent<SpriteRenderer>(); }
    private void Update()
    {
        age += Time.deltaTime;
        if (age >= 0.95f) { Destroy(gameObject); return; }
        if (sr != null)
        {
            float a = Mathf.Lerp(0.42f, 0f, age / 0.95f);
            sr.color = new Color(0.58f, 0.92f, 1f, a);
        }
    }
}
