using UnityEngine;
using UnityEngine.UI;

// Phase 156: Subtle combat game-feel ("juice"):
// 1) 0.14s boss-kill slow-mo hitstop, 2) region-matched footstep dust puffs, 3) 1-HP low-health heartbeat edge tint.
[DisallowMultipleComponent]
public sealed class CombatJuiceFX : MonoBehaviour
{
    private static CombatJuiceFX instance;
    private static Sprite dustSprite;
    private static Sprite lowHpSprite;

    private PlayerHealth health;
    private PlayerMovement movement;
    private Vector3 lastPos;
    private float stepTimer;
    private float slowMoRemaining;
    private Image lowHpBorder;

    public static void TriggerBossKillSlowMo()
    {
        if (instance == null) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        instance.slowMoRemaining = 0.14f;
        Time.timeScale = 0.25f;
    }

    public static void SpawnDeathShards(Vector3 pos, bool isBoss, int region)
    {
        float alphaScale = Mathf.Max(0.18f, CombatFeedbackFX.EffectAlpha);
        bool mobile = SurvivorDevice.IsMobile;
        int maxShards = mobile ? 24 : 64;
        int count = isBoss ? (mobile ? 7 : 11) : (mobile ? 2 : 4);
        if (DeathShardFX.ActiveCount + count > maxShards) count = Mathf.Max(0, maxShards - DeathShardFX.ActiveCount);
        if (count <= 0) return;

        Color baseCol = region == 2 ? new Color(0.68f, 0.92f, 1f, 0.85f * alphaScale)
            : region == 1 ? new Color(1f, 0.48f, 0.22f, 0.85f * alphaScale)
            : region >= 3 ? new Color(0.76f, 0.48f, 1f, 0.85f * alphaScale)
            : new Color(0.76f, 0.80f, 0.72f, 0.82f * alphaScale);

        var sp = GetDustSprite();
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("DeathShard");
            go.transform.position = pos + new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(-0.12f, 0.18f), 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = 14;
            Color c = Color.Lerp(baseCol, new Color(1f, 0.96f, 0.86f, baseCol.a), Random.Range(0f, 0.35f));
            sr.color = c;
            var fx = go.AddComponent<DeathShardFX>();
            fx.Init(sr, c, isBoss);
        }
    }

    private void Awake()
    {
        instance = this;
        health = GetComponent<PlayerHealth>();
        movement = GetComponent<PlayerMovement>();
        lastPos = transform.position;
        BuildLowHpBorder();
    }

    private void OnDestroy()
    {
        if (slowMoRemaining > 0f && (GameManager.Instance == null || !GameManager.Instance.IsGameplayBlocked))
            Time.timeScale = 1f;
        if (instance == this) instance = null;
    }

    private void BuildLowHpBorder()
    {
        var canvasGo = new GameObject("Low HP Pulse Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 48;

        var imgGo = new GameObject("Low HP Edge", typeof(RectTransform), typeof(Image));
        imgGo.transform.SetParent(canvasGo.transform, false);
        var r = (RectTransform)imgGo.transform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;

        if (lowHpSprite == null)
        {
            // Procedural soft radial-edge frame (clear center, crimson border), cached once across restarts
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[sz * sz];
            float c = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float dx = Mathf.Abs((x - c) / c);
                    float dy = Mathf.Abs((y - c) / c);
                    float edge = Mathf.Max(dx, dy);
                    float a = Mathf.Clamp01((edge - 0.72f) / 0.28f);
                    px[y * sz + x] = new Color32(190, 20, 24, (byte)(a * a * 255f));
                }
            tex.SetPixels32(px); tex.Apply();
            lowHpSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f));
        }
        lowHpBorder = imgGo.GetComponent<Image>();
        lowHpBorder.sprite = lowHpSprite;
        lowHpBorder.color = new Color(1f, 1f, 1f, 0f);
        lowHpBorder.raycastTarget = false;
    }

    private static Sprite GetDustSprite()
    {
        if (dustSprite != null) return dustSprite;
        const int sz = 12;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var px = new Color32[sz * sz];
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                px[y * sz + x] = d <= 0.85f ? new Color32(255, 255, 255, 210) : new Color32(0, 0, 0, 0);
            }
        tex.SetPixels32(px); tex.Apply();
        dustSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return dustSprite;
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        bool blocked = gm != null && gm.IsGameplayBlocked;

        // 1. Boss-kill slow-mo hitstop recovery
        if (slowMoRemaining > 0f)
        {
            if (blocked)
            {
                slowMoRemaining = 0f;
            }
            else
            {
                slowMoRemaining -= Time.unscaledDeltaTime;
                if (slowMoRemaining <= 0f) Time.timeScale = 1f;
            }
        }

        // 2. Subtle 1-HP heartbeat vignette
        if (lowHpBorder != null)
        {
            bool danger = !blocked && health != null && health.CurrentHealth == 1 && health.MaxHealth > 1;
            if (danger)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f);
                lowHpBorder.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.18f, 0.48f, pulse));
            }
            else if (lowHpBorder.color.a > 0.001f)
            {
                lowHpBorder.color = new Color(1f, 1f, 1f, 0f);
            }
        }

        // 3. Footstep dust puffs matched to current region
        if (blocked || health == null || health.CurrentHealth <= 0)
        {
            lastPos = transform.position;
            return;
        }
        float moved = Vector3.Distance(transform.position, lastPos);
        lastPos = transform.position;
        if (moved > 0.01f)
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                stepTimer = 0.22f;
                SpawnFootDust();
            }
        }
    }

    private void SpawnFootDust()
    {
        int reg = ArenaFloorVisual.Active != null ? ArenaFloorVisual.Active.Region : 0;
        Color col = reg == 2 ? new Color(0.86f, 0.94f, 1f, 0.55f)
            : reg == 1 ? new Color(1f, 0.58f, 0.22f, 0.50f)
            : reg >= 3 ? new Color(0.72f, 0.52f, 0.96f, 0.45f)
            : new Color(0.70f, 0.72f, 0.68f, 0.42f);

        var go = new GameObject("FootDust");
        go.transform.position = transform.position + new Vector3(Random.Range(-0.14f, 0.14f), -0.46f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetDustSprite();
        sr.color = col;
        sr.sortingOrder = 11;
        var fx = go.AddComponent<FootDustPuff>();
        fx.Init(sr, col);
    }
}

public sealed class FootDustPuff : MonoBehaviour
{
    private SpriteRenderer sr;
    private Color c;
    private float t;
    private Vector3 drift;

    public void Init(SpriteRenderer r, Color col)
    {
        sr = r; c = col;
        drift = new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.25f, 0.55f), 0f);
        transform.localScale = Vector3.one * Random.Range(0.14f, 0.22f);
    }

    private void Update()
    {
        t += Time.deltaTime;
        transform.position += drift * Time.deltaTime;
        float k = Mathf.Clamp01(t / 0.28f);
        if (sr != null) sr.color = new Color(c.r, c.g, c.b, c.a * (1f - k));
        if (t >= 0.28f) Destroy(gameObject);
    }
}

public sealed class DeathShardFX : MonoBehaviour
{
    public static int ActiveCount { get; private set; }
    private SpriteRenderer sr;
    private Color c;
    private Vector3 vel;
    private float t, dur;

    public void Init(SpriteRenderer r, Color col, bool boss)
    {
        ActiveCount++;
        sr = r; c = col;
        dur = boss ? Random.Range(0.28f, 0.40f) : Random.Range(0.20f, 0.27f);
        float ang = Random.Range(0f, Mathf.PI * 2f);
        float spd = boss ? Random.Range(2.4f, 5.2f) : Random.Range(1.5f, 3.2f);
        vel = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd + 0.9f, 0f);
        float sz = boss ? Random.Range(0.14f, 0.24f) : Random.Range(0.10f, 0.17f);
        transform.localScale = Vector3.one * sz;
    }

    private void OnDestroy() { ActiveCount = Mathf.Max(0, ActiveCount - 1); }

    private void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        vel.y -= 5.8f * dt;
        transform.position += vel * dt;
        float k = Mathf.Clamp01(t / dur);
        if (sr != null) sr.color = new Color(c.r, c.g, c.b, c.a * (1f - k * k));
        if (t >= dur) Destroy(gameObject);
    }
}
