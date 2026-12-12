using System.Collections.Generic;
using UnityEngine;

// Tracks hits per fired volley so point-blank multi-shot overlap uses fair diminishing returns.
public sealed class VolleyHitTracker
{
    private readonly Dictionary<EntityId, int> hitCounts = new Dictionary<EntityId, int>(8);
    private bool closeRangeSpreadWeapon;
    private int activeUsers;
    private static readonly Stack<VolleyHitTracker> pool = new Stack<VolleyHitTracker>(32);

    public static VolleyHitTracker Rent(bool closeRangeSpread, int projectileCount)
    {
        var tracker = pool.Count > 0 ? pool.Pop() : new VolleyHitTracker();
        tracker.hitCounts.Clear();
        tracker.closeRangeSpreadWeapon = closeRangeSpread;
        tracker.activeUsers = Mathf.Max(1, projectileCount);
        return tracker;
    }

    public float NextDamageMultiplier(EnemyChase enemy)
    {
        if (enemy == null) return 1f;
        EntityId id = enemy.GetEntityId();
        hitCounts.TryGetValue(id, out int previousHits);
        hitCounts[id] = previousHits + 1;
        if (previousHits == 0) return 1f;
        if (closeRangeSpreadWeapon)
        {
            if (previousHits == 1) return 0.85f;
            if (previousHits == 2) return 0.70f;
            return 0.55f;
        }
        return 0.50f;
    }

    public void ReleaseUser()
    {
        activeUsers--;
        if (activeUsers <= 0)
        {
            hitCounts.Clear();
            activeUsers = 0;
            if (pool.Count < 64) pool.Push(this);
        }
    }
}

public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 9f;
    [SerializeField] private int damage = 1;
    private EnemyChase target;
    private int criticalTier;
    private int poisonDamage;
    private float poisonDuration;
    private DamageVisualKind damageVisual;
    private int weaponSlot = -1;
    private string evolutionName;
    private int overchargeTier;
    private static readonly List<EnemyChase> overchargeTargets = new List<EnemyChase>(32);
    private static float nextRangedKillHealAt;
    private static Sprite genesisLanceSprite;
    private VolleyHitTracker volleyTracker;
    private Vector3 defaultPrefabScale;
    private bool capturedDefaultScale;
    private SpriteRenderer classVisualRenderer;
    private SpriteRenderer[] baseRenderers;
    private SpriteRenderer haloRenderer;
    private SpriteRenderer ringRenderer;
    private TrailRenderer visualTrail;
    public enum CustomProjectileShape
    {
        None = 0,
        MeteorRock = 1,        // 운석 포격
        VenomBolt = 2,         // 역병 뇌전
        WindArrow = 3,         // 폭풍 연발
        SkyPiercer = 4,        // 천공 관통포
        StormBuckshot = 5,     // 폭풍 산탄포
        AstralRailBeam = 6,    // 성좌 레일건
        FrostFireOrb = 7,      // 빙결 화염포
        GoldenBullet = 8,      // 쌍권총 난사
        HolyWingArrow = 9,     // 성광의 활
        ArcaneTornado = 10,    // 비전 폭풍봉
        ThunderSpike = 11,     // 뇌전 산탄포
        ApocalypseMissile = 12,// 종말의 화력포 (초월)
        StarlightTrident = 13, // 별빛 신기전 (초월)
        VoidGalaxyOrb = 14     // 공허의 대현자 (초월)
    }

    public enum FlightMode { Standard = 0, HomingMissile = 1, AcceleratingRail = 2, SpiralOrbit = 3 }
    private FlightMode flightMode = FlightMode.Standard;
    private EnemyChase homingTarget;
    private float homingTurnRate = 420f;
    private float flightAge;
    private float spiralTurnDegPerSec;
    private float baseLaunchSpeed = 9f;
    private bool spinVisualRing;
    private bool spinBodyVisual;
    private bool pooled;
    private bool isRelicSubShot;
    private static Material sharedTrailMat;
    private static Sprite sharedGlowDisc;
    private static readonly Sprite[] customShapeCache = new Sprite[15];
    private static readonly Dictionary<string, Sprite> resourceSpriteCache = new Dictionary<string, Sprite>(8);
    private static readonly List<EnemyChase> homingScanBuffer = new List<EnemyChase>(24);

    public void SetPoison(int amount, float duration) { poisonDamage = amount; poisonDuration = duration; }
    public void SetDamageVisual(DamageVisualKind kind) { damageVisual = kind; }
    public void SetWeaponSlot(int slot) { weaponSlot = slot; }
    public void SetEvolution(string name) { evolutionName = name; }
    public void SetOverchargeTier(int tier) { overchargeTier = tier; }
    public void SetVolleyTracker(VolleyHitTracker tracker) { volleyTracker = tracker; }
    public void SetPooled(bool value) { pooled = value; }
    public void SetRelicSubShot(bool value) { isRelicSubShot = value; }

    public void SetCriticalTier(int tier) { criticalTier = 0; }
    private ClassSkillController.HitWindow chargeWindow;
    public void SetChargeWindow(ClassSkillController.HitWindow window) { chargeWindow = window; }

    private void Awake()
    {
        defaultPrefabScale = transform.localScale;
        capturedDefaultScale = true;
        baseRenderers = GetComponentsInChildren<SpriteRenderer>(true);
    }

    public void ResetState()
    {
        if (capturedDefaultScale) transform.localScale = defaultPrefabScale;
        transform.rotation = Quaternion.identity;
        target = null;
        criticalTier = 0;
        poisonDamage = 0;
        poisonDuration = 0f;
        damageVisual = DamageVisualKind.Normal;
        weaponSlot = -1;
        evolutionName = null;
        overchargeTier = 0;
        volleyTracker = null;
        chargeWindow = null;
        hitRadius = 0.2f;
        linear = false;
        direction = Vector2.right;
        hitsLeft = 1;
        classKind = SurvivorClassKind.Gunner;
        explosionRadius = 0f;
        lifetime = 3f;
        spent = false;
        explodedOnce = false;
        maxTravelDistance = float.PositiveInfinity;
        travelled = 0f;
        struck.Clear();
        if (baseRenderers != null)
            for (int i = 0; i < baseRenderers.Length; i++)
                if (baseRenderers[i] != null) { baseRenderers[i].enabled = true; baseRenderers[i].color = Color.white; }
        if (classVisualRenderer != null)
        {
            classVisualRenderer.enabled = false;
            classVisualRenderer.color = Color.white;
            classVisualRenderer.transform.localRotation = Quaternion.identity;
        }
        if (haloRenderer != null) haloRenderer.enabled = false;
        if (ringRenderer != null) ringRenderer.enabled = false;
        if (visualTrail != null) { visualTrail.Clear(); visualTrail.emitting = false; }
        flightMode = FlightMode.Standard;
        homingTarget = null;
        homingTurnRate = 420f;
        flightAge = 0f;
        spiralTurnDegPerSec = 0f;
        baseLaunchSpeed = 9f;
        spinVisualRing = false;
        spinBodyVisual = false;
        isRelicSubShot = false;
    }

    private static Sprite GetCustomShapeSprite(CustomProjectileShape shape)
    {
        int idx = (int)shape;
        if (idx <= 0 || idx >= customShapeCache.Length) return null;
        if (customShapeCache[idx] != null) return customShapeCache[idx];
        const int s = 32;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[s * s];
        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        for (int x = 0; x < s; x++)
        {
            float nx = (x - c) / c;
            float ny = (y - c) / c;
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            float ang = Mathf.Atan2(ny, nx);
            Color col = Color.clear;

            switch (shape)
            {
                case CustomProjectileShape.MeteorRock:
                {
                    float jagged = 0.78f + 0.14f * Mathf.Sin(ang * 5f + 0.6f) + 0.08f * Mathf.Cos(ang * 3f);
                    if (r <= jagged)
                    {
                        float crack = Mathf.Abs(Mathf.Sin(nx * 7f + ny * 5f));
                        col = crack < 0.18f ? new Color(1f, 0.92f, 0.45f, 1f)
                            : r > jagged * 0.75f ? new Color(1f, 0.44f, 0.10f, 1f)
                            : new Color(0.45f, 0.18f, 0.12f, 1f);
                    }
                    break;
                }
                case CustomProjectileShape.VenomBolt:
                {
                    bool shaft = Mathf.Abs(ny) <= 0.12f && nx >= -0.90f && nx <= 0.65f;
                    bool barb = nx >= 0.10f && nx <= 0.96f && Mathf.Abs(ny) <= (0.96f - nx) * 0.68f;
                    bool zig = nx >= -0.80f && nx <= 0.20f && Mathf.Abs(ny - Mathf.Sin(nx * 14f) * 0.28f) < 0.11f;
                    if (barb || shaft) col = barb && Mathf.Abs(ny) < 0.15f ? Color.white : new Color(0.32f, 1f, 0.42f, 1f);
                    else if (zig) col = new Color(0.85f, 1f, 0.35f, 0.95f);
                    break;
                }
                case CustomProjectileShape.WindArrow:
                {
                    bool shaft = Mathf.Abs(ny) <= 0.10f && nx >= -0.92f && nx <= 0.75f;
                    bool head = nx >= 0.25f && nx <= 0.96f && Mathf.Abs(ny) <= (0.96f - nx) * 0.52f;
                    bool fin1 = nx >= -0.75f && nx <= -0.15f && Mathf.Abs(Mathf.Abs(ny) - (0.12f + (-0.15f - nx) * 0.85f)) < 0.12f;
                    if (head || shaft || fin1) col = head ? Color.white : new Color(0.32f, 0.94f, 1f, 1f);
                    break;
                }
                case CustomProjectileShape.SkyPiercer:
                {
                    float d = Mathf.Abs(nx) * 0.92f + Mathf.Abs(ny) * 3.1f;
                    bool ring = Mathf.Abs(nx + 0.15f) < 0.10f && Mathf.Abs(ny) < 0.55f;
                    if (d <= 0.96f) col = d < 0.45f ? Color.white : new Color(0.55f, 0.90f, 1f, 1f);
                    else if (ring) col = new Color(1f, 0.86f, 0.35f, 1f);
                    break;
                }
                case CustomProjectileShape.StormBuckshot:
                {
                    float d = Mathf.Abs(nx) * 1.15f + Mathf.Abs(ny) * 1.15f;
                    bool tri = nx >= -0.60f && nx <= 0.85f && Mathf.Abs(ny) <= 0.55f * (1f - Mathf.Abs(nx - 0.15f) * 0.85f);
                    if (d < 0.52f || tri) col = d < 0.30f ? Color.white : new Color(0.38f, 0.76f, 1f, 1f);
                    break;
                }
                case CustomProjectileShape.AstralRailBeam:
                {
                    bool core = Mathf.Abs(ny) <= 0.18f && Mathf.Abs(nx) <= 0.95f;
                    bool star = (Mathf.Abs(nx - 0.30f) + Mathf.Abs(ny)) < 0.46f;
                    if (core || star) col = (Mathf.Abs(ny) < 0.09f || (Mathf.Abs(nx - 0.30f) + Mathf.Abs(ny)) < 0.22f)
                        ? Color.white : new Color(0.76f, 0.45f, 1f, 1f);
                    break;
                }
                case CustomProjectileShape.FrostFireOrb:
                {
                    if (r <= 0.86f)
                    {
                        bool iceHalf = ny > Mathf.Sin(nx * 3.2f) * 0.25f;
                        if (r < 0.24f) col = Color.white;
                        else col = iceHalf ? new Color(0.38f, 0.94f, 1f, 1f) : new Color(1f, 0.44f, 0.12f, 1f);
                    }
                    break;
                }
                case CustomProjectileShape.GoldenBullet:
                {
                    bool upper = nx >= -0.65f && nx <= 0.85f && Mathf.Abs(ny - 0.32f) <= (nx > 0.35f ? (0.85f - nx) * 0.48f : 0.22f);
                    bool lower = nx >= -0.65f && nx <= 0.85f && Mathf.Abs(ny + 0.32f) <= (nx > 0.35f ? (0.85f - nx) * 0.48f : 0.22f);
                    if (upper || lower) col = nx > 0.25f ? new Color(1f, 0.98f, 0.78f, 1f) : new Color(1f, 0.80f, 0.22f, 1f);
                    break;
                }
                case CustomProjectileShape.HolyWingArrow:
                {
                    bool shaft = Mathf.Abs(ny) <= 0.12f && nx >= -0.90f && nx <= 0.80f;
                    bool tip = nx >= 0.25f && nx <= 0.96f && Mathf.Abs(ny) <= (0.96f - nx) * 0.60f;
                    bool wings = nx >= -0.20f && nx <= 0.28f && Mathf.Abs(ny) >= 0.14f && Mathf.Abs(ny) <= 0.84f && Mathf.Abs(nx - (0.20f - Mathf.Abs(ny) * 0.42f)) < 0.15f;
                    if (tip || shaft || wings) col = (shaft && Mathf.Abs(ny) < 0.06f) || tip ? Color.white : new Color(1f, 0.90f, 0.42f, 1f);
                    break;
                }
                case CustomProjectileShape.ArcaneTornado:
                {
                    if (r <= 0.92f)
                    {
                        float swirl = Mathf.Sin(ang * 3f - r * 8f);
                        if (r < 0.28f) col = Color.white;
                        else if (swirl > 0.1f) col = new Color(0.84f, 0.52f, 1f, Mathf.Clamp01(1.05f - r));
                    }
                    break;
                }
                case CustomProjectileShape.ThunderSpike:
                {
                    float zigY = (nx < -0.30f) ? (nx + 0.60f) * 0.9f : (nx < 0.30f) ? -(nx) * 1.1f : (nx - 0.60f) * 0.9f;
                    if (nx >= -0.92f && nx <= 0.94f && Mathf.Abs(ny - zigY) <= 0.18f)
                        col = Mathf.Abs(ny - zigY) < 0.08f ? Color.white : new Color(1f, 0.92f, 0.24f, 1f);
                    break;
                }
                case CustomProjectileShape.ApocalypseMissile:
                {
                    float body = Mathf.Abs(ny) / Mathf.Max(0.08f, (1.02f - nx) * 0.58f);
                    bool nose = nx >= -0.35f && nx <= 0.95f && body <= 1f;
                    bool fins = nx >= -0.92f && nx <= -0.20f && Mathf.Abs(ny) <= 0.82f && Mathf.Abs(ny) >= 0.26f;
                    bool flame = nx >= -0.96f && nx < -0.35f && Mathf.Abs(ny) <= 0.34f;
                    if (nose) col = nx > 0.42f ? new Color(1f, 0.96f, 0.72f, 1f) : Mathf.Abs(ny) < 0.18f ? new Color(1f, 0.72f, 0.22f, 1f) : new Color(0.88f, 0.22f, 0.10f, 1f);
                    else if (fins) col = new Color(1f, 0.80f, 0.26f, 1f);
                    else if (flame) col = new Color(1f, 0.55f, 0.14f, 0.95f);
                    break;
                }
                case CustomProjectileShape.StarlightTrident:
                {
                    bool main = Mathf.Abs(ny) <= 0.14f && nx >= -0.94f && nx <= 0.96f;
                    bool midHead = nx >= 0.30f && nx <= 0.96f && Mathf.Abs(ny) <= (0.96f - nx) * 0.55f;
                    bool sideProng = nx >= 0.05f && nx <= 0.78f && Mathf.Abs(Mathf.Abs(ny) - (0.28f + (nx - 0.05f) * 0.35f)) < 0.11f;
                    bool guard = Mathf.Abs(nx - 0.08f) < 0.11f && Mathf.Abs(ny) < 0.62f;
                    if (midHead || main || sideProng || guard)
                        col = (midHead || guard) ? new Color(1f, 0.96f, 0.68f, 1f) : new Color(0.38f, 1f, 0.84f, 1f);
                    break;
                }
                case CustomProjectileShape.VoidGalaxyOrb:
                {
                    if (r <= 0.96f)
                    {
                        float arm = Mathf.Sin(ang * 2f + r * 8.5f);
                        if (r < 0.30f) col = Color.white;
                        else if (arm > 0.08f) col = new Color(0.92f, 0.54f, 1f, Mathf.Clamp01(1.1f - r));
                        else if (r < 0.70f) col = new Color(0.36f, 0.10f, 0.74f, 0.90f);
                    }
                    break;
                }
            }
            px[y * s + x] = col;
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        customShapeCache[idx] = Sprite.Create(tex, new Rect(0, 0, s, s), Vector2.one * 0.5f, 20f);
        return customShapeCache[idx];
    }

    public void SetCustomShape(CustomProjectileShape shape, Color tint, bool spinBody)
    {
        if (shape == CustomProjectileShape.None) return;
        var sp = GetCustomShapeSprite(shape);
        if (sp == null) return;
        if (baseRenderers != null)
            for (int i = 0; i < baseRenderers.Length; i++)
                if (baseRenderers[i] != null) baseRenderers[i].enabled = false;
        if (classVisualRenderer == null)
        {
            var visual = new GameObject("Class Projectile Art");
            visual.transform.SetParent(transform, false);
            classVisualRenderer = visual.AddComponent<SpriteRenderer>();
            classVisualRenderer.sortingOrder = 20;
        }
        classVisualRenderer.enabled = true;
        classVisualRenderer.transform.localScale = Vector3.one;
        classVisualRenderer.sprite = sp;
        Color cTint = Color.Lerp(tint, Color.white, 0.25f);
        cTint.a *= CombatFeedbackFX.EffectAlpha;
        classVisualRenderer.color = cTint;
        spinBodyVisual = spinBody;
        if (!spinBody)
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    public void SetGenesisLanceSprite(float worldSize = 1.68f)
    {
        if (genesisLanceSprite == null)
        {
            var tex = Resources.Load<Texture2D>("GenesisStarLance");
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                genesisLanceSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f, tex.width);
            }
        }
        if (genesisLanceSprite == null)
        {
            SetAtlasSprite(2, 0, worldSize, new Color(0.84f, 0.96f, 1f), false);
            return;
        }
        if (baseRenderers != null)
            for (int i = 0; i < baseRenderers.Length; i++)
                if (baseRenderers[i] != null) baseRenderers[i].enabled = false;
        if (classVisualRenderer == null)
        {
            var visual = new GameObject("Class Projectile Art");
            visual.transform.SetParent(transform, false);
            classVisualRenderer = visual.AddComponent<SpriteRenderer>();
            classVisualRenderer.sortingOrder = 20;
        }
        classVisualRenderer.enabled = true;
        classVisualRenderer.sprite = genesisLanceSprite;
        float classNorm = classKind == SurvivorClassKind.Gunner ? 2.50f
            : classKind == SurvivorClassKind.Mage ? 1.75f
            : 1.25f;
        classVisualRenderer.transform.localScale = Vector3.one * Mathf.Max(0.45f, worldSize * classNorm * 0.65f);
        classVisualRenderer.color = new Color(1f, 1f, 1f, CombatFeedbackFX.EffectAlpha);
        spinBodyVisual = false;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    public void SetResourceSprite(string resourceName, float worldSize, Color tint, bool spinBody = false)
    {
        if (string.IsNullOrEmpty(resourceName)) return;
        if (!resourceSpriteCache.TryGetValue(resourceName, out Sprite sp) || sp == null)
        {
            var tex = Resources.Load<Texture2D>(resourceName);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Bilinear;
                sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f, tex.width);
                resourceSpriteCache[resourceName] = sp;
            }
        }
        if (sp == null)
        {
            SetAtlasSprite(3, classKind == SurvivorClassKind.Gunner ? 0 : classKind == SurvivorClassKind.Archer ? 1 : 2, worldSize, tint, spinBody);
            return;
        }
        if (baseRenderers != null)
            for (int i = 0; i < baseRenderers.Length; i++)
                if (baseRenderers[i] != null) baseRenderers[i].enabled = false;
        if (classVisualRenderer == null)
        {
            var visual = new GameObject("Class Projectile Art");
            visual.transform.SetParent(transform, false);
            classVisualRenderer = visual.AddComponent<SpriteRenderer>();
            classVisualRenderer.sortingOrder = 20;
        }
        classVisualRenderer.enabled = true;
        classVisualRenderer.sprite = sp;
        float classNorm = classKind == SurvivorClassKind.Gunner ? 2.15f
            : classKind == SurvivorClassKind.Mage ? 1.80f
            : 1.38f;
        classVisualRenderer.transform.localScale = Vector3.one * Mathf.Max(0.45f, worldSize * classNorm * 0.58f);
        Color cTint = tint;
        cTint.a *= CombatFeedbackFX.EffectAlpha;
        classVisualRenderer.color = cTint;
        spinBodyVisual = spinBody;
        if (!spinBody)
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    public void ConfigureHomingMissile(EnemyChase initialTarget, float turnDegPerSec = 440f)
    {
        flightMode = FlightMode.HomingMissile;
        homingTarget = initialTarget;
        homingTurnRate = Mathf.Max(120f, turnDegPerSec);
        baseLaunchSpeed = speed;
        flightAge = 0f;
        maxTravelDistance = Mathf.Max(maxTravelDistance * 1.45f, 22f);
        lifetime = Mathf.Max(lifetime * 1.45f, 2.2f);
    }

    public void ConfigureAcceleratingRail()
    {
        flightMode = FlightMode.AcceleratingRail;
        baseLaunchSpeed = speed;
        flightAge = 0f;
    }

    public void ConfigureSpiralOrbit(float turnDegPerSec)
    {
        flightMode = FlightMode.SpiralOrbit;
        spiralTurnDegPerSec = turnDegPerSec;
        baseLaunchSpeed = speed;
        flightAge = 0f;
        maxTravelDistance *= 1.25f;
        lifetime *= 1.25f;
    }

    public void SetAtlasSprite(int col, int topRow, float worldSize, Color tint, bool spinBody = false)
    {
        float classNorm = classKind == SurvivorClassKind.Gunner ? 2.80f
            : classKind == SurvivorClassKind.Mage ? 1.85f
            : 1.15f;
        Sprite sp = ExpeditionArt.Cell("ProjectileAtlas", 4, 3, col, topRow, Mathf.Max(0.25f, worldSize * classNorm));
        if (sp == null) return;
        if (baseRenderers != null)
            for (int i = 0; i < baseRenderers.Length; i++)
                if (baseRenderers[i] != null) baseRenderers[i].enabled = false;
        if (classVisualRenderer == null)
        {
            var visual = new GameObject("Class Projectile Art");
            visual.transform.SetParent(transform, false);
            classVisualRenderer = visual.AddComponent<SpriteRenderer>();
            classVisualRenderer.sortingOrder = 20;
        }
        classVisualRenderer.enabled = true;
        classVisualRenderer.transform.localScale = Vector3.one;
        classVisualRenderer.sprite = sp;
        Color cTint = tint;
        cTint.a *= CombatFeedbackFX.EffectAlpha;
        classVisualRenderer.color = cTint;
        spinBodyVisual = spinBody;
        if (!spinBody)
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    private static Sprite GlowDiscSprite
    {
        get
        {
            if (sharedGlowDisc != null) return sharedGlowDisc;
            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply(false, false);
            sharedGlowDisc = Sprite.Create(tex, new Rect(0, 0, s, s), Vector2.one * 0.5f, s);
            return sharedGlowDisc;
        }
    }

    public void SetVisualTier(int tier, Color glowColor, bool spinRing)
    {
        spinVisualRing = spinRing && tier >= 2;
        if (tier <= 0)
        {
            if (haloRenderer != null) haloRenderer.enabled = false;
            if (ringRenderer != null) ringRenderer.enabled = false;
            if (visualTrail != null) { visualTrail.Clear(); visualTrail.emitting = false; }
            return;
        }

        bool mobile = SurvivorDevice.IsMobile;
        float efAlpha = CombatFeedbackFX.EffectAlpha;
        if (!mobile || tier >= 2)
        {
            if (haloRenderer == null)
            {
                var go = new GameObject("Tier Halo");
                go.transform.SetParent(transform, false);
                haloRenderer = go.AddComponent<SpriteRenderer>();
                haloRenderer.sprite = GlowDiscSprite;
                haloRenderer.sortingOrder = 19;
            }
            haloRenderer.enabled = true;
            haloRenderer.color = new Color(glowColor.r, glowColor.g, glowColor.b, (tier >= 2 ? 0.68f : 0.42f) * efAlpha);
            haloRenderer.transform.localScale = Vector3.one * (tier >= 2 ? 2.25f : 1.65f);
        }
        else if (haloRenderer != null) haloRenderer.enabled = false;

        if (tier >= 2 && spinRing)
        {
            if (ringRenderer == null)
            {
                var rgo = new GameObject("Transcendent Ring");
                rgo.transform.SetParent(transform, false);
                ringRenderer = rgo.AddComponent<SpriteRenderer>();
                ringRenderer.sprite = SurvivorSprites.Ring();
                ringRenderer.sortingOrder = 21;
            }
            ringRenderer.enabled = true;
            Color rCol = Color.Lerp(glowColor, new Color(1f, 0.92f, 0.45f, 1f), 0.55f);
            rCol.a *= efAlpha;
            ringRenderer.color = rCol;
            ringRenderer.transform.localScale = Vector3.one * 1.95f;
        }
        else if (ringRenderer != null) ringRenderer.enabled = false;

        if (mobile && tier < 2)
        {
            if (visualTrail != null) { visualTrail.Clear(); visualTrail.emitting = false; }
            return;
        }
        if (visualTrail == null)
        {
            visualTrail = gameObject.AddComponent<TrailRenderer>();
            if (sharedTrailMat == null)
            {
                var sh = Shader.Find("Sprites/Default");
                if (sh != null) sharedTrailMat = new Material(sh);
            }
            if (sharedTrailMat != null) visualTrail.sharedMaterial = sharedTrailMat;
            visualTrail.sortingOrder = 18;
            visualTrail.numCapVertices = 2;
        }
        visualTrail.minVertexDistance = mobile ? 0.22f : 0.08f;
        visualTrail.Clear();
        visualTrail.time = mobile ? 0.14f : (tier >= 2 ? 0.25f : 0.14f);
        visualTrail.startWidth = tier >= 2 ? 0.40f : 0.22f;
        visualTrail.endWidth = tier >= 2 ? 0.04f : 0.02f;
        Color startCol = tier >= 2 ? Color.Lerp(glowColor, new Color(1f, 0.95f, 0.65f, 1f), 0.45f) : Color.Lerp(glowColor, Color.white, 0.30f);
        startCol.a = (tier >= 2 ? 0.90f : 0.68f) * efAlpha;
        visualTrail.startColor = startCol;
        visualTrail.endColor = new Color(glowColor.r, glowColor.g, glowColor.b, 0f);
        visualTrail.emitting = true;
    }

    private void DealDamage(EnemyChase enemy)
    {
        if (enemy == null || !enemy.IsAlive) return;
        float mult = volleyTracker != null ? volleyTracker.NextDamageMultiplier(enemy) : 1f;
        int finalDamage = Mathf.Max(1, Mathf.RoundToInt(damage * mult));
        long before = enemy.CurrentHealth;
        if ((evolutionName == "천공 관통포" || evolutionName == "성좌 레일건" || evolutionName == "성광의 활" || evolutionName == "공허 저격포" ||
             evolutionName == "운석 포격" || evolutionName == "종말의 화력포" || evolutionName == "별빛 신기전" || evolutionName == "공허의 대현자" || evolutionName == "창세의 원초병기") && enemy.IsBoss)
        {
            float bm = evolutionName == "창세의 원초병기" ? 1.75f
                : evolutionName == "별빛 신기전" ? 1.45f
                : (evolutionName == "종말의 화력포" || evolutionName == "공허의 대현자") ? 1.40f
                : evolutionName == "공허 저격포" ? 1.20f
                : evolutionName == "천공 관통포" ? 1.32f
                : evolutionName == "성좌 레일건" ? 1.18f
                : (evolutionName == "운석 포격" || evolutionName == "성광의 활") ? 1.15f : 1.15f;
            finalDamage = Mathf.CeilToInt(finalDamage * bm);
        }
        if (overchargeTier >= 1 && enemy.IsBoss)
            finalDamage = Mathf.CeilToInt(finalDamage * 1.20f);
        enemy.TakeDamage(finalDamage, criticalTier, damageVisual, weaponSlot);
        if (enemy.CurrentHealth < before)
            RiftRelicSystem.OnProjectileHit(enemy, enemy.transform.position, direction, finalDamage, weaponSlot, isRelicSubShot);
        if (enemy.CurrentHealth < before)
        {
            Color sparkColor = poisonDamage > 0 ? new Color(0.45f, 1f, 0.35f, 0.9f)
                : classKind == SurvivorClassKind.Archer ? new Color(0.75f, 1f, 0.65f, 0.9f)
                : classKind == SurvivorClassKind.Mage ? new Color(0.65f, 0.45f, 1f, 0.9f)
                : damageVisual == DamageVisualKind.Heavy ? new Color(1f, 0.65f, 0.25f, 0.95f)
                : new Color(1f, 0.90f, 0.45f, 0.9f);
            ClassShotEffect.ShowHitSpark(enemy.transform.position, sparkColor, damageVisual == DamageVisualKind.Heavy ? 0.58f : 0.38f);
        }
        if (enemy.CurrentHealth < before && enemy.IsAlive)
        {
            if (poisonDamage > 0)
            {
                PoisonStatus.Apply(enemy, poisonDamage, poisonDuration, weaponSlot);
                if (evolutionName == "역병 뇌전")
                    WeaponSpecialAttacks.MiniArc(enemy.transform.position, enemy, Mathf.Max(80, finalDamage / 2), weaponSlot);
            }
            if (evolutionName == "뇌전 산탄포" || evolutionName == "뇌전 쌍발총")
                WeaponSpecialAttacks.MiniArc(enemy.transform.position, enemy, Mathf.Max(90, Mathf.CeilToInt(finalDamage * 0.62f)), weaponSlot);
            else if (evolutionName == "공허의 대현자")
                WeaponSpecialAttacks.MiniArc(enemy.transform.position, enemy, Mathf.Max(110, Mathf.CeilToInt(finalDamage * 0.65f)), weaponSlot, 3, 4.4f);
            if (evolutionName == "맹독 폭우궁" && poisonDamage <= 0)
                PoisonStatus.Apply(enemy, Mathf.Max(65, finalDamage / 3), 3.0f, weaponSlot);
            if (evolutionName == "서리 유탄포")
                ClassShotEffect.ShowExplosion(enemy.transform.position, 1.35f, new Color(0.50f, 0.92f, 1f, 0.62f));
            else if (evolutionName == "마검 아케인")
                ClassShotEffect.ShowHitSpark(enemy.transform.position, new Color(0.84f, 0.44f, 1f, 0.95f), 0.72f);
            if (evolutionName == "별빛 신기전")
                ClassShotEffect.ShowStarlightPierce(enemy.transform.position, 0.86f);
            else if (evolutionName == "종말의 화력포")
                ClassShotEffect.ShowApocalypseImpact(enemy.transform.position, 1.32f);
            else if (evolutionName == "공허의 대현자")
            {
                ClassShotEffect.ShowExplosion(enemy.transform.position, 1.15f, new Color(0.76f, 0.36f, 1f, 0.50f));
                ClassShotEffect.ShowHitSpark(enemy.transform.position, new Color(0.90f, 0.54f, 1f), 0.78f);
            }
            else if (evolutionName == "창세의 원초병기")
            {
                ClassShotEffect.ShowExplosion(enemy.transform.position, 1.28f, new Color(0.52f, 0.94f, 1f, 0.42f));
                ClassShotEffect.ShowHitSpark(enemy.transform.position, new Color(0.86f, 0.62f, 1f, 0.82f), 0.64f);
            }
            if (overchargeTier >= 1)
            {
                float ocGrow = Mathf.Lerp(1f, PlayerAutoAttack.ActiveInstance != null && PlayerAutoAttack.ActiveInstance.Skills != null ? PlayerAutoAttack.ActiveInstance.Skills.UltimateScale : 1f, 0.50f);
                float ocRad = (overchargeTier >= 3 ? 1.85f : overchargeTier == 2 ? 1.48f : 1.18f) * ocGrow;
                int ocSplash = Mathf.Max(80, Mathf.CeilToInt(finalDamage * (overchargeTier >= 3 ? 0.80f : overchargeTier == 2 ? 0.60f : 0.45f)));
                if (overchargeTier >= 3)
                {
                    ClassShotEffect.ShowExplosion(enemy.transform.position, ocRad, new Color(1f, 0.30f, 0.14f, 0.56f));
                    ClassShotEffect.ShowExplosion(enemy.transform.position, ocRad * 0.48f, new Color(1f, 0.82f, 0.32f, 0.48f));
                    ClassShotEffect.ShowHitSpark(enemy.transform.position, new Color(1f, 0.88f, 0.42f, 0.62f), 0.46f);
                }
                else if (overchargeTier == 2)
                {
                    ClassShotEffect.ShowExplosion(enemy.transform.position, ocRad, new Color(1f, 0.66f, 0.18f, 0.64f));
                    ClassShotEffect.ShowHitSpark(enemy.transform.position, new Color(1f, 0.78f, 0.28f, 0.55f), 0.38f);
                }
                else
                {
                    ClassShotEffect.ShowExplosion(enemy.transform.position, ocRad, new Color(1f, 0.46f, 0.16f, 0.62f));
                }
                EnemySpatialGrid.QueryCircle(enemy.transform.position, ocRad, overchargeTargets);
                for (int i = 0; i < overchargeTargets.Count; i++)
                {
                    var other = overchargeTargets[i];
                    if (other == null || other == enemy || !other.IsAlive) continue;
                    other.TakeDamage(ocSplash, 0, DamageVisualKind.Skill, weaponSlot);
                }
                if (enemy.IsAlive)
                {
                    float directRatio = overchargeTier >= 3 ? 0.35f : overchargeTier == 2 ? 0.25f : 0.15f;
                    int bonusBurn = Mathf.Max(45, Mathf.CeilToInt(finalDamage * directRatio));
                    enemy.TakeDamage(bonusBurn, 0, DamageVisualKind.Skill, weaponSlot);
                }
            }
            float kb = (evolutionName == "별빛 신기전" || evolutionName == "종말의 화력포" || evolutionName == "빙결 화염포" || evolutionName == "서리 유탄포" || evolutionName == "폭풍 산탄포" || evolutionName == "빙결 사신낫") ? 4.8f : explosionRadius > 0f ? 3.2f : (damageVisual == DamageVisualKind.Heavy ? 3.0f : 1.8f);
            enemy.ApplyKnockback(linear ? direction : (Vector2)(enemy.transform.position - transform.position), kb, 0.055f);
        }
        if (enemy.CurrentHealth < before && !enemy.IsAlive && (evolutionName == "성광의 활" || evolutionName == "마검 아케인") && Time.time >= nextRangedKillHealAt && Random.value < 0.18f)
        {
            var inst = PlayerAutoAttack.ActiveInstance;
            var hp = inst != null ? inst.GetComponent<PlayerHealth>() : null;
            if (hp != null && hp.CurrentHealth > 0 && hp.CurrentHealth < hp.MaxHealth)
            {
                nextRangedKillHealAt = Time.time + 8f;
                hp.Heal(1);
                KnightRecoveryEffect.Show(hp.transform, 1, evolutionName == "성광의 활" ? "성광 회복" : "비전 흡수");
            }
        }
        if (enemy.CurrentHealth < before && chargeWindow != null) chargeWindow.Record(enemy, !enemy.IsAlive);
    }

    private float hitRadius = 0.2f;
    private bool linear;
    private Vector2 direction;
    private int hitsLeft;
    private SurvivorClassKind classKind = SurvivorClassKind.Gunner;
    private float explosionRadius;
    private float lifetime = 3f;
    private bool spent;
    private bool explodedOnce;
    private float maxTravelDistance = float.PositiveInfinity, travelled;
    public void SetMaxTravelDistance(float value) { maxTravelDistance = Mathf.Max(0.1f, value); }

    public void SetBuildTint(Color color, bool lance)
    {
        Color tinted = new Color(color.r, color.g, color.b, color.a * CombatFeedbackFX.EffectAlpha);
        if (classKind == SurvivorClassKind.Gunner)
        {
            if (baseRenderers != null)
                for (int i = 0; i < baseRenderers.Length; i++)
                    if (baseRenderers[i] != null && baseRenderers[i].enabled) baseRenderers[i].color = tinted;
        }
        else if (classVisualRenderer != null)
        {
            classVisualRenderer.color = tinted;
        }
        if (lance)
        {
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            transform.localScale = Vector3.Scale(transform.localScale, new Vector3(2f, 0.5f, 1f));
        }
    }

    private readonly HashSet<EnemyChase> struck = new HashSet<EnemyChase>();
    private static readonly List<EnemyChase> queryBuffer = new List<EnemyChase>(32);
    private static readonly List<EnemyChase> explodeBuffer = new List<EnemyChase>(32);

    public void SetHitRadius(float radius) { hitRadius = Mathf.Max(0.01f, radius); }
    public void SetTarget(EnemyChase enemy) { target = enemy; linear = false; }
    public void SetDamage(int value) { damage = Mathf.Max(1, value); }

    public void ConfigureClass(SurvivorClassKind kind, float shotSpeed, float blastRadius, float seconds)
    {
        classKind = kind;
        speed = Mathf.Max(0.1f, shotSpeed);
        explosionRadius = Mathf.Max(0f, blastRadius);
        lifetime = Mathf.Max(0.1f, seconds);
        float efAlpha = CombatFeedbackFX.EffectAlpha;
        if (kind == SurvivorClassKind.Gunner)
        {
            if (baseRenderers != null)
                for (int i = 0; i < baseRenderers.Length; i++)
                    if (baseRenderers[i] != null) { baseRenderers[i].enabled = true; baseRenderers[i].color = new Color(1f, 1f, 1f, efAlpha); }
            if (classVisualRenderer != null) classVisualRenderer.enabled = false;
            return;
        }
        if (baseRenderers != null)
            for (int i = 0; i < baseRenderers.Length; i++)
                if (baseRenderers[i] != null) baseRenderers[i].enabled = false;
        if (classVisualRenderer == null)
        {
            var visual = new GameObject("Class Projectile Art");
            visual.transform.SetParent(transform, false);
            classVisualRenderer = visual.AddComponent<SpriteRenderer>();
            classVisualRenderer.sortingOrder = 20;
        }
        classVisualRenderer.enabled = true;
        classVisualRenderer.sprite = SurvivorSprites.Projectile(kind);
        classVisualRenderer.color = new Color(1f, 1f, 1f, efAlpha);
        transform.localScale = Vector3.one * (kind == SurvivorClassKind.Archer ? 0.7f : 0.4f);
    }

    public void Launch(Vector2 shotDirection, int hits)
    {
        linear = true;
        direction = shotDirection.sqrMagnitude > 0.0001f ? shotDirection.normalized : Vector2.right;
        hitsLeft = classKind == SurvivorClassKind.Archer ? Mathf.Max(1, hits) : 1;
        if (classKind == SurvivorClassKind.Archer)
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    private void Finish()
    {
        if (volleyTracker != null)
        {
            volleyTracker.ReleaseUser();
            volleyTracker = null;
        }
        if (visualTrail != null) { visualTrail.Clear(); visualTrail.emitting = false; }
        spent = true;
        if (pooled)
        {
            ObjectPool.ReleaseBullet(this);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (volleyTracker != null)
        {
            volleyTracker.ReleaseUser();
            volleyTracker = null;
        }
    }

    // Lifetime advances only during combat, just like movement and poison ticks.
    private void Update()
    {
        if (spent || (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        lifetime -= Time.deltaTime;
        if (lifetime <= 0) { Finish(); return; }
        if (spinVisualRing && ringRenderer != null && ringRenderer.enabled)
            ringRenderer.transform.Rotate(0f, 0f, 360f * Time.deltaTime);
        if (spinBodyVisual && classVisualRenderer != null && classVisualRenderer.enabled)
            classVisualRenderer.transform.Rotate(0f, 0f, -420f * Time.deltaTime);
        if (linear) { Fly(); return; }
        if (target == null || !target.IsAlive) { Finish(); return; }
        transform.position = Vector3.MoveTowards(transform.position, target.transform.position, speed * Time.deltaTime);
        float homingReach = hitRadius + (target.IsBoss ? 0.65f : Mathf.Min(0.22f, target.CrowdRadius * 0.45f));
        if (Vector2.Distance(transform.position, target.transform.position) <= homingReach)
        {
            if (explosionRadius > 0f) Explode(transform.position, target);
            else DealDamage(target);
            Finish();
        }
    }

    private void Fly()
    {
        Vector2 start = transform.position;
        float dt = Time.deltaTime;
        if (flightMode != FlightMode.Standard)
        {
            flightAge += dt;
            if (flightMode == FlightMode.HomingMissile)
            {
                if (flightAge < 0.065f)
                {
                    speed = baseLaunchSpeed * 0.78f;
                }
                else
                {
                    float accelT = Mathf.Clamp01((flightAge - 0.065f) / 0.22f);
                    speed = Mathf.Lerp(baseLaunchSpeed * 0.88f, baseLaunchSpeed * 1.28f, accelT);
                    if (homingTarget == null || !homingTarget.IsAlive || struck.Contains(homingTarget))
                    {
                        homingTarget = null;
                        EnemySpatialGrid.QueryCircle(start, 13f, homingScanBuffer);
                        float bestScore = float.PositiveInfinity;
                        for (int k = 0; k < homingScanBuffer.Count; k++)
                        {
                            var cand = homingScanBuffer[k];
                            if (cand == null || !cand.IsAlive || struck.Contains(cand)) continue;
                            float d2 = ((Vector2)cand.transform.position - start).sqrMagnitude;
                            if (cand.IsBoss) d2 *= 0.45f;
                            if (d2 < bestScore) { bestScore = d2; homingTarget = cand; }
                        }
                    }
                    if (homingTarget != null && homingTarget.IsAlive)
                    {
                        Vector2 desired = (Vector2)homingTarget.transform.position - start;
                        float dist = desired.magnitude;
                        if (dist > 0.05f)
                        {
                            desired /= dist;
                            float curAng = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                            float tgtAng = Mathf.Atan2(desired.y, desired.x) * Mathf.Rad2Deg;
                            float closeBoost = dist < 3.2f ? 1.85f : 1f;
                            float nextAng = Mathf.MoveTowardsAngle(curAng, tgtAng, homingTurnRate * closeBoost * dt);
                            direction = new Vector2(Mathf.Cos(nextAng * Mathf.Deg2Rad), Mathf.Sin(nextAng * Mathf.Deg2Rad));
                            if (!spinBodyVisual)
                                transform.rotation = Quaternion.Euler(0f, 0f, nextAng);
                        }
                    }
                }
            }
            else if (flightMode == FlightMode.AcceleratingRail)
            {
                if (flightAge < 0.09f)
                    speed = baseLaunchSpeed * 0.62f;
                else
                    speed = Mathf.Lerp(baseLaunchSpeed * 0.85f, baseLaunchSpeed * 1.55f, Mathf.Clamp01((flightAge - 0.09f) / 0.18f));
            }
            else if (flightMode == FlightMode.SpiralOrbit)
            {
                float taper = Mathf.Lerp(1f, 0.42f, Mathf.Clamp01(flightAge / 1.15f));
                float curAng = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                float nextAng = curAng + spiralTurnDegPerSec * taper * dt;
                direction = new Vector2(Mathf.Cos(nextAng * Mathf.Deg2Rad), Mathf.Sin(nextAng * Mathf.Deg2Rad));
            }
        }
        float step = Mathf.Min(speed * dt, Mathf.Max(0f, maxTravelDistance - travelled));
        Vector2 end = start + direction * step;
        travelled += step;
        float length = (end - start).magnitude;

        Vector2 mid = (start + end) * 0.5f;
        float searchRadius = length * 0.5f + hitRadius + 1.5f;
        EnemySpatialGrid.QueryCircle(mid, searchRadius, queryBuffer);

        // Check the whole travelled segment, including at low frame rates.
        while (hitsLeft > 0)
        {
            EnemyChase nearest = null;
            float first = float.PositiveInfinity;
            for (int i = 0; i < queryBuffer.Count; i++)
            {
                var enemy = queryBuffer[i];
                if (!enemy || !enemy.IsAlive || struck.Contains(enemy)) continue;
                Vector2 diff = (Vector2)enemy.transform.position - start;
                float along = Vector2.Dot(diff, direction);
                float perpendicular = Mathf.Max(0f, diff.sqrMagnitude - along * along);
                float bodyPad = enemy.IsBoss ? 0.65f : Mathf.Min(0.22f, enemy.CrowdRadius * 0.45f);
                float effectiveRadius = hitRadius + bodyPad;
                float radiusSquared = effectiveRadius * effectiveRadius;
                if (perpendicular > radiusSquared) continue;
                float half = Mathf.Sqrt(Mathf.Max(0f, radiusSquared - perpendicular));
                float entry = Mathf.Max(0f, along - half);
                if (along + half < 0f || entry > length || entry >= first) continue;
                nearest = enemy;
                first = entry;
            }
            if (!nearest) break;
            struck.Add(nearest);
            hitsLeft--;
            if (explosionRadius > 0f && !explodedOnce)
            {
                explodedOnce = true;
                Vector2 contact = start + direction * first;
                Explode(new Vector3(contact.x, contact.y, transform.position.z), nearest);
                if (hitsLeft <= 0)
                {
                    Finish();
                    return;
                }
                continue;
            }
            DealDamage(nearest);
        }
        transform.position = new Vector3(end.x, end.y, transform.position.z);
        if (hitsLeft <= 0 || travelled >= maxTravelDistance) Finish();
    }

    private void Explode(Vector3 center, EnemyChase directHit)
    {
        EnemySpatialGrid.QueryCircle(center, explosionRadius + 1.0f, explodeBuffer);
        bool directIncluded = false;
        // Include the direct hit in this loop: do not deal a second direct-hit damage.
        for (int i = 0; i < explodeBuffer.Count; i++)
        {
            var enemy = explodeBuffer[i];
            if (!enemy || !enemy.IsAlive) continue;
            if (enemy == directHit) directIncluded = true;
            float blastReach = explosionRadius + (enemy.IsBoss ? 0.55f : 0f);
            if (enemy == directHit || ((Vector2)(enemy.transform.position - center)).sqrMagnitude <= blastReach * blastReach)
            {
                struck.Add(enemy);
                DealDamage(enemy);
            }
        }
        if (!directIncluded && directHit != null && directHit.IsAlive)
        {
            struck.Add(directHit);
            DealDamage(directHit);
        }

        Color blastColor = damageVisual == DamageVisualKind.Heavy
            ? new Color(1f, 0.52f, 0.16f)
            : new Color(0.35f, 0.85f, 1f);
        ClassShotEffect.ShowExplosion(center, explosionRadius, blastColor);
    }
}
