using System.Collections.Generic;
using UnityEngine;

// Phase 152: High-impact, zero-wireframe fighting-game VFX & custom martial-art HUD icons for 무도가.
public static class MonkVisualFX
{
    private static Sprite softCircle;
    private static Sprite glowRing;
    private static Sprite crescentSlash;
    private static Sprite chiCrescent;
    private static Sprite punchCone;
    private static Sprite awakenedFist;
    private static Sprite awakenedKickRing;
    private static Sprite awakenedRiftPalm;
    private static Sprite awakenedQiBurst;
    private static readonly Sprite[] artIcons = new Sprite[4];

    private static Sprite LoadAwakenedSprite(string resName, ref Sprite cache, Vector2 pivot, float ppuScale)
    {
        if (cache != null) return cache;
        var res = Resources.Load<Texture2D>(resName);
        if (res != null)
        {
            res.filterMode = FilterMode.Bilinear;
            cache = Sprite.Create(res, new Rect(0, 0, res.width, res.height), pivot, res.width * ppuScale);
        }
        return cache;
    }

    private static Sprite GetAwakenedFist() => LoadAwakenedSprite("MonkAwakenedFist", ref awakenedFist, new Vector2(0.55f, 0.5f), 0.55f) ?? GetPunchCone();
    private static Sprite GetAwakenedKickRing() => LoadAwakenedSprite("MonkAwakenedKickRing", ref awakenedKickRing, new Vector2(0.5f, 0.5f), 0.50f) ?? GetCrescentSlash();
    private static Sprite GetAwakenedRiftPalm() => LoadAwakenedSprite("MonkAwakenedRiftPalm", ref awakenedRiftPalm, new Vector2(0.5f, 0.5f), 0.54f) ?? GetChiCrescent();
    private static Sprite GetAwakenedQiBurst() => LoadAwakenedSprite("MonkAwakenedQiBurst", ref awakenedQiBurst, new Vector2(0.5f, 0.5f), 0.50f) ?? GetGlowRing();

    private static Sprite GetSoftCircle()
    {
        if (softCircle != null) return softCircle;
        const int sz = 48;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[sz * sz];
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Clamp01(1f - d * d);
                px[y * sz + x] = new Color32(255, 255, 255, (byte)(a * a * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        softCircle = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return softCircle;
    }

    private static Sprite GetGlowRing()
    {
        if (glowRing != null) return glowRing;
        const int sz = 96;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[sz * sz];
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float band = Mathf.Exp(-Mathf.Pow((d - 0.80f) / 0.14f, 2f));
                float inner = Mathf.Clamp01(1f - d) * 0.14f;
                float a = Mathf.Clamp01(band + inner) * (d <= 1f ? 1f : 0f);
                px[y * sz + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        glowRing = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz * 0.5f);
        return glowRing;
    }

    // Sweeping crescent slash texture (bright leading edge tapering along a 200-deg arc) for 회오리각!
    private static Sprite GetCrescentSlash()
    {
        if (crescentSlash != null) return crescentSlash;
        var res = Resources.Load<Texture2D>("MonkKickRing");
        if (res != null)
        {
            res.filterMode = FilterMode.Point;
            crescentSlash = Sprite.Create(res, new Rect(0, 0, res.width, res.height), new Vector2(0.5f, 0.5f), res.width * 0.5f);
            return crescentSlash;
        }
        const int sz = 128;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[sz * sz];
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - c) / c;
                float dy = (y - c) / c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 1f || r < 0.30f) { px[y * sz + x] = new Color32(0, 0, 0, 0); continue; }
                float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg; // -180..180
                if (ang < 0f) ang += 360f;
                // Arc spans 0..210 deg: bright crisp blade at 0 deg, tapering smoothly to 210 deg
                if (ang > 220f) { px[y * sz + x] = new Color32(0, 0, 0, 0); continue; }
                float arcFade = 1f - Mathf.Clamp01(ang / 220f);
                arcFade = Mathf.Pow(arcFade, 0.85f);
                // Radial blade thickness tapers along the arc
                float centerR = 0.82f - (1f - arcFade) * 0.10f;
                float halfW = 0.16f * (0.35f + 0.65f * arcFade);
                float radial = Mathf.Exp(-Mathf.Pow((r - centerR) / Mathf.Max(0.03f, halfW), 2f));
                float a = Mathf.Clamp01(radial * arcFade * 1.15f);
                byte whiteCore = (byte)Mathf.Clamp(180 + a * 75, 0, 255);
                px[y * sz + x] = new Color32(255, whiteCore, (byte)(whiteCore * 0.75f), (byte)(a * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        crescentSlash = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz * 0.5f);
        return crescentSlash;
    }

    // Crisp forward-facing curved punch shockwave cone for 파열권!
    private static Sprite GetPunchCone()
    {
        if (punchCone != null) return punchCone;
        var res = Resources.Load<Texture2D>("MonkFistStrike");
        if (res != null)
        {
            res.filterMode = FilterMode.Point;
            punchCone = Sprite.Create(res, new Rect(0, 0, res.width, res.height), new Vector2(0.55f, 0.5f), res.height * 0.58f);
            return punchCone;
        }
        const int w = 64, h = 64;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w;          // 0 (back) -> 1 (fist tip)
                float ny = ((y + 0.5f) / h) * 2f - 1f; // -1..1
                // Curved shockwave crescent concentrated near x = 0.72 - 0.35 * ny^2
                float curveX = 0.78f - 0.42f * ny * ny;
                float dx = nx - curveX;
                float front = dx > 0f ? Mathf.Exp(-dx * dx * 90f) : Mathf.Exp(-dx * dx * 18f);
                float edgeY = Mathf.Clamp01(1f - ny * ny);
                float a = Mathf.Clamp01(front * edgeY * 1.15f);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        punchCone = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.55f, 0.5f), h * 0.75f);
        return punchCone;
    }

    // Wide luminous crescent energy wave for 균열장!
    private static Sprite GetChiCrescent()
    {
        if (chiCrescent != null) return chiCrescent;
        var res = Resources.Load<Texture2D>("MonkRiftPalm");
        if (res != null)
        {
            res.filterMode = FilterMode.Point;
            chiCrescent = Sprite.Create(res, new Rect(0, 0, res.width, res.height), new Vector2(0.5f, 0.5f), res.height * 0.58f);
            return chiCrescent;
        }
        const int sz = 64;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[sz * sz];
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float nx = ((x + 0.5f) / sz) * 2f - 1f;
                float ny = ((y + 0.5f) / sz) * 2f - 1f;
                float rOuter = Mathf.Sqrt(nx * nx + ny * ny);
                float rInner = Mathf.Sqrt((nx + 0.48f) * (nx + 0.48f) + ny * ny * 1.08f);
                if (rOuter > 0.96f || nx < -0.35f) { px[y * sz + x] = new Color32(0, 0, 0, 0); continue; }
                float mask = Mathf.Clamp01((0.96f - rOuter) * 5f) * Mathf.Clamp01((rInner - 0.62f) * 4.2f);
                float core = Mathf.Clamp01(mask * 1.35f);
                px[y * sz + x] = new Color32(255, 255, 255, (byte)(core * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        chiCrescent = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz * 0.65f);
        return chiCrescent;
    }

    // 4 custom crisp 32x32 pixel-art icons for the bottom HUD & ESC martial-arts slots!
    public static Sprite ArtIcon(MonkArtKind kind)
    {
        int idx = (int)kind;
        if (idx < 0 || idx > 3) idx = 0;
        if (artIcons[idx] != null) return artIcons[idx];

        const int sz = 32;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var px = new Color32[sz * sz];
        float c = (sz - 1) * 0.5f;

        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - c) / c;
                float dy = (y - c) / c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                Color col = Color.clear;

                if (kind == MonkArtKind.Fist)
                {
                    // Blazing golden fist/impact burst
                    float ang = Mathf.Atan2(dy, dx);
                    float star = 0.55f + 0.32f * Mathf.Abs(Mathf.Cos(ang * 3f));
                    if (r < star && r > 0.18f) col = new Color(1f, 0.62f, 0.16f, 1f);
                    if (dx > -0.38f && dx < 0.36f && dy > -0.34f && dy < 0.34f) col = new Color(1f, 0.90f, 0.55f, 1f);
                    if (dx > -0.25f && dx < 0.25f && dy > -0.18f && dy < 0.18f) col = Color.white;
                }
                else if (kind == MonkArtKind.Kick)
                {
                    // Spinning fiery crescent arc
                    float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    if (ang < 0f) ang += 360f;
                    if (r > 0.42f && r < 0.88f && ang < 250f)
                        col = Color.Lerp(new Color(1f, 0.36f, 0.12f, 1f), new Color(1f, 0.92f, 0.48f, 1f), 1f - ang / 250f);
                }
                else if (kind == MonkArtKind.Palm)
                {
                    // Radiant crescent energy wave
                    float rIn = Mathf.Sqrt((dx + 0.42f) * (dx + 0.42f) + dy * dy);
                    if (r < 0.88f && rIn > 0.56f && dx > -0.25f) col = new Color(1f, 0.78f, 0.24f, 1f);
                    if (r < 0.72f && rIn > 0.64f && dx > -0.05f) col = Color.white;
                }
                else
                {
                    // Qi Circulation crimson-gold pulse emblem
                    if (r < 0.84f && r > 0.60f) col = new Color(1f, 0.38f, 0.24f, 1f);
                    if (r < 0.46f) col = new Color(1f, 0.76f, 0.32f, 1f);
                    if (r < 0.24f) col = Color.white;
                }

                px[y * sz + x] = (Color32)col;
            }
        }
        tex.SetPixels32(px); tex.Apply();
        artIcons[idx] = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return artIcons[idx];
    }

    public static void ShowFistThrust(Vector3 origin, Vector2 dir, float reach, bool awakened, bool gateActive, int strikeIdx = 0)
    {
        if (dir.sqrMagnitude < 0.001f) dir = Vector2.right;
        dir.Normalize();
        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        float spread = strikeIdx == 0 ? 0f : (strikeIdx % 2 == 1 ? 11f : -11f);
        Vector2 sDir = (Vector2)(Quaternion.Euler(0f, 0f, spread) * (Vector3)dir);

        Color fistCol = awakened ? new Color(1f, 1f, 1f, 0.98f)
            : gateActive ? new Color(1f, 0.94f, 0.84f, 0.94f)
            : new Color(1f, 0.92f, 0.84f, 0.90f);

        Vector3 start = origin + (Vector3)(sDir * 0.45f);
        Vector3 end = origin + (Vector3)(sDir * Mathf.Clamp(reach * 0.84f, 1.15f, 3.3f));
        float scale = awakened ? 1.44f : gateActive ? 1.20f : 1.04f;

        SpawnDashCone(start, end, ang + spread, scale, fistCol, 0.14f, 18, awakened);

        if (strikeIdx == 0)
            ClassShotEffect.ShowHitSpark(end, awakened ? new Color(1f, 0.94f, 0.48f) : new Color(1f, 0.76f, 0.26f), awakened ? 0.56f : 0.40f);
    }

    public static void ShowWhirlwindKick(Vector3 center, Vector2 dir, float radius, float arcDeg, bool awakened, bool gateActive)
    {
        Color col = awakened ? new Color(1f, 1f, 1f, 0.98f)
            : gateActive ? new Color(1f, 0.94f, 0.84f, 0.92f)
            : new Color(1f, 0.92f, 0.84f, 0.88f);

        float startAng = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - arcDeg * 0.45f;
        var go = new GameObject("MonkSpinSlashFX");
        go.transform.position = center;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = awakened ? GetAwakenedKickRing() : GetCrescentSlash();
        sr.color = col;
        sr.sortingOrder = 17;
        var spin = go.AddComponent<MonkSpinSlashFX>();
        spin.Init(sr, radius * 1.04f, startAng, Mathf.Max(220f, arcDeg), col, 0.22f);

        // Secondary crisp inner ring pulse
        SpawnExpandingRing(center, radius * 0.35f, radius * 1.05f, new Color(col.r, col.g, col.b, 0.52f), 0.20f, 16);
    }

    public static void ShowDodgeCounter(Vector3 center, float radius, bool awakened)
    {
        if (awakened)
        {
            SpawnExpandingRing(center, 0.55f, radius * 1.18f, new Color(1f, 1f, 1f, 0.98f), 0.30f, 19, GetAwakenedQiBurst());
            SpawnExpandingRing(center, 0.30f, radius * 0.78f, new Color(1f, 0.95f, 0.72f, 0.76f), 0.20f, 17);
            return;
        }
        Color c = new Color(0.98f, 0.64f, 0.20f, 0.88f);
        SpawnExpandingRing(center, 0.45f, radius * 1.08f, c, 0.26f, 18);
        SpawnExpandingRing(center, 0.25f, radius * 0.72f, new Color(1f, 0.95f, 0.72f, 0.82f), 0.18f, 17);
    }

    public static void ShowEightGatesAwakening(Vector3 center)
    {
        SpawnExpandingRing(center, 0.8f, 5.6f, new Color(1f, 1f, 1f, 0.98f), 0.52f, 19, GetAwakenedQiBurst());
        SpawnExpandingRing(center, 0.4f, 3.8f, new Color(1f, 0.99f, 0.84f, 0.90f), 0.34f, 18);
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f;
            Vector2 d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
            SpawnDashCone(center, center + (Vector3)(d * 3.8f), a, 1.45f, new Color(1f, 1f, 1f, 0.96f), 0.34f, 17, true);
        }
    }

    public static void ShowNightGuyDragon(Vector3 origin, Vector2 dir, float length, float width)
    {
        if (dir.sqrMagnitude < 0.001f) dir = Vector2.right;
        dir.Normalize();
        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        // Radiant solar-gold & white-gold shockwaves tearing down the path (zero red enemy-bullet clash!)
        int waves = 6;
        for (int i = 0; i < waves; i++)
        {
            float frac = (i + 0.5f) / waves;
            Vector3 p0 = origin + (Vector3)(dir * (length * Mathf.Max(0f, frac - 0.18f)));
            Vector3 p1 = origin + (Vector3)(dir * (length * frac));
            SpawnDashCone(p0, p1, ang, width * (0.95f + frac * 0.45f), new Color(1f, 0.82f, 0.18f, 0.92f), 0.30f + i * 0.03f, 17);
            SpawnDashCone(p0, p1, ang, width * 0.55f, new Color(1f, 1f, 0.90f, 0.98f), 0.22f + i * 0.02f, 18);
            SpawnExpandingRing(p1, 0.4f, width * 1.15f, new Color(1f, 0.90f, 0.36f, 0.78f), 0.32f, 18);
        }
    }

    public static void SpawnChiWave(Vector3 origin, Vector2 dir, float speed, float range, float radius,
        int damage, int pierce, bool awakened, bool gateActive, MonkMartialArts owner)
    {
        var go = new GameObject("MonkChiWave");
        go.transform.position = origin;
        var wave = go.AddComponent<MonkChiWaveProjectile>();
        wave.Init(dir, speed, range, radius, damage, pierce, awakened, gateActive, owner, awakened ? GetAwakenedRiftPalm() : GetChiCrescent(), GetSoftCircle());
    }

    public static void SpawnAuraPuff(Vector3 pos, bool awakened)
    {
        var go = new GameObject("MonkAuraPuff");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSoftCircle();
        Color c = awakened
            ? new Color(1f, Random.Range(0.84f, 0.96f), Random.Range(0.28f, 0.55f), 0.62f)
            : new Color(1f, Random.Range(0.56f, 0.72f), 0.18f, 0.52f);
        sr.color = c;
        sr.sortingOrder = 14;
        var puff = go.AddComponent<MonkAuraPuffFX>();
        puff.Init(sr, c, awakened ? Random.Range(0.34f, 0.56f) : Random.Range(0.24f, 0.40f));
    }

    private static void SpawnDashCone(Vector3 start, Vector3 end, float angleDeg, float scale, Color color, float duration, int order, bool awakened = false)
    {
        var go = new GameObject("MonkPunchConeFX");
        go.transform.position = start;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = awakened ? GetAwakenedFist() : GetPunchCone();
        sr.color = color;
        sr.sortingOrder = order;
        var fx = go.AddComponent<MonkDashConeFX>();
        fx.Init(sr, start, end, scale, color, duration);
    }

    private static void SpawnExpandingRing(Vector3 center, float startR, float endR, Color color, float duration, int order, Sprite customSprite = null)
    {
        var go = new GameObject("MonkGlowRingFX");
        go.transform.position = center;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = customSprite != null ? customSprite : GetGlowRing();
        sr.color = color;
        sr.sortingOrder = order;
        var fx = go.AddComponent<MonkRingFX>();
        fx.Init(sr, startR, endR, color, duration);
    }
}

public sealed class MonkDashConeFX : MonoBehaviour
{
    private SpriteRenderer sr;
    private Vector3 p0, p1;
    private float baseScale, duration, elapsed;
    private Color baseColor;

    public void Init(SpriteRenderer renderer, Vector3 start, Vector3 end, float scale, Color color, float life)
    {
        sr = renderer; p0 = start; p1 = end; baseScale = scale; baseColor = new Color(color.r, color.g, color.b, color.a * CombatFeedbackFX.EffectAlpha); duration = Mathf.Max(0.04f, life);
        if (sr != null) sr.color = baseColor;
        transform.localScale = Vector3.one * (baseScale * 0.72f);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        float ease = 1f - (1f - t) * (1f - t);
        transform.position = Vector3.Lerp(p0, p1, ease);
        transform.localScale = new Vector3(baseScale * (0.75f + ease * 0.55f), baseScale * (0.85f + ease * 0.25f), 1f);
        if (sr != null) sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - t * t));
        if (elapsed >= duration) Destroy(gameObject);
    }
}

public sealed class MonkSpinSlashFX : MonoBehaviour
{
    private SpriteRenderer sr;
    private float radius, startAng, sweepDeg, duration, elapsed;
    private Color baseColor;

    public void Init(SpriteRenderer renderer, float rad, float startAngle, float sweep, Color color, float life)
    {
        sr = renderer; radius = rad; startAng = startAngle; sweepDeg = sweep; baseColor = new Color(color.r, color.g, color.b, color.a * CombatFeedbackFX.EffectAlpha); duration = Mathf.Max(0.06f, life);
        if (sr != null) sr.color = baseColor;
        transform.rotation = Quaternion.Euler(0f, 0f, startAng);
        transform.localScale = Vector3.one * (radius * 0.82f);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        float ease = 1f - Mathf.Pow(1f - t, 2.2f);
        transform.rotation = Quaternion.Euler(0f, 0f, startAng + sweepDeg * ease);
        transform.localScale = Vector3.one * (radius * (0.84f + ease * 0.26f));
        if (sr != null) sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - t * t));
        if (elapsed >= duration) Destroy(gameObject);
    }
}

public sealed class MonkRingFX : MonoBehaviour
{
    private SpriteRenderer sr;
    private float r0, r1, duration, elapsed;
    private Color baseColor;

    public void Init(SpriteRenderer renderer, float startR, float endR, Color color, float life)
    {
        sr = renderer; r0 = startR; r1 = endR; baseColor = new Color(color.r, color.g, color.b, color.a * CombatFeedbackFX.EffectAlpha); duration = Mathf.Max(0.06f, life);
        if (sr != null) sr.color = baseColor;
        transform.localScale = Vector3.one * r0;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        float ease = 1f - (1f - t) * (1f - t);
        transform.localScale = Vector3.one * Mathf.Lerp(r0, r1, ease);
        if (sr != null) sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - t));
        if (elapsed >= duration) Destroy(gameObject);
    }
}

public sealed class MonkAuraPuffFX : MonoBehaviour
{
    private SpriteRenderer sr;
    private Color baseColor;
    private float startScale, elapsed, duration;
    private Vector3 drift;

    public void Init(SpriteRenderer renderer, Color color, float scale)
    {
        sr = renderer; baseColor = new Color(color.r, color.g, color.b, color.a * CombatFeedbackFX.EffectAlpha); startScale = scale;
        if (sr != null) sr.color = baseColor;
        duration = Random.Range(0.28f, 0.46f);
        drift = new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(1.35f, 2.40f), 0f);
        transform.localScale = Vector3.one * startScale;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        transform.position += drift * Time.deltaTime;
        transform.localScale = Vector3.one * (startScale * (1f + t * 0.50f));
        if (sr != null) sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - t));
        if (elapsed >= duration) Destroy(gameObject);
    }
}

public sealed class MonkChiWaveProjectile : MonoBehaviour
{
    private Vector2 dir;
    private float speed, maxDist, traveled, hitRadius, trailTimer;
    private int damage, pierceLeft;
    private bool awakened, gateActive;
    private MonkMartialArts owner;
    private Sprite trailSprite;
    private Color outerCol;
    private readonly HashSet<EntityId> hitIds = new HashSet<EntityId>();
    private readonly List<EnemyChase> queryBuf = new List<EnemyChase>(16);

    public void Init(Vector2 direction, float moveSpeed, float range, float radius, int dmg, int pierce,
        bool isAwakened, bool isGate, MonkMartialArts monkOwner, Sprite crescentSprite, Sprite orbSprite)
    {
        dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        speed = Mathf.Max(2f, moveSpeed);
        maxDist = Mathf.Max(2f, range);
        hitRadius = Mathf.Max(0.45f, radius);
        damage = Mathf.Max(1, dmg);
        pierceLeft = Mathf.Max(1, pierce);
        awakened = isAwakened;
        gateActive = isGate;
        owner = monkOwner;
        trailSprite = crescentSprite;

        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, ang);

        outerCol = awakened ? new Color(1f, 0.88f, 0.24f, 0.95f)
            : gateActive ? new Color(1f, 0.66f, 0.18f, 0.92f)
            : new Color(0.96f, 0.58f, 0.20f, 0.90f);

        float ea = CombatFeedbackFX.EffectAlpha;
        var body = gameObject.AddComponent<SpriteRenderer>();
        body.sprite = crescentSprite;
        body.color = awakened ? new Color(1f, 1f, 1f, 0.98f * ea) : new Color(outerCol.r, outerCol.g, outerCol.b, outerCol.a * ea);
        body.sortingOrder = 17;
        transform.localScale = Vector3.one * (hitRadius * 1.65f);

        var coreGo = new GameObject("Core");
        coreGo.transform.SetParent(transform, false);
        var coreSr = coreGo.AddComponent<SpriteRenderer>();
        coreSr.sprite = crescentSprite;
        coreSr.color = new Color(1f, 0.97f, 0.84f, 0.98f * ea);
        coreSr.sortingOrder = 18;
        coreGo.transform.localScale = Vector3.one * 0.68f;
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        float step = speed * Time.deltaTime;
        transform.position += (Vector3)(dir * step);
        traveled += step;

        trailTimer -= Time.deltaTime;
        if (trailTimer <= 0f)
        {
            trailTimer = 0.045f;
            var ghost = new GameObject("ChiGhost");
            ghost.transform.position = transform.position;
            ghost.transform.rotation = transform.rotation;
            var gsr = ghost.AddComponent<SpriteRenderer>();
            gsr.sprite = trailSprite;
            gsr.sortingOrder = 16;
            var gx = ghost.AddComponent<MonkRingFX>();
            gx.Init(gsr, hitRadius * 1.45f, hitRadius * 1.10f, new Color(outerCol.r, outerCol.g, outerCol.b, 0.42f), 0.12f);
        }

        EnemySpatialGrid.QueryCircle(transform.position, hitRadius, queryBuf);
        for (int i = 0; i < queryBuf.Count; i++)
        {
            var foe = queryBuf[i];
            if (foe == null || !foe.IsAlive) continue;
            EntityId id = foe.GetEntityId();
            if (!hitIds.Add(id)) continue;

            int dealt = foe.TakeDamage(damage, 0, awakened ? DamageVisualKind.Heavy : DamageVisualKind.Normal, -1);
            foe.ApplyKnockback(dir, awakened ? 3.2f : 2.2f, 0.06f);
            if (owner != null && dealt > 0) owner.RecordPalmHit(dealt);
            ClassShotEffect.ShowHitSpark(foe.transform.position, awakened ? new Color(1f, 0.94f, 0.46f) : new Color(1f, 0.76f, 0.26f), awakened ? 0.64f : 0.46f);

            pierceLeft--;
            if (pierceLeft <= 0)
            {
                Destroy(gameObject);
                return;
            }
        }

        if (traveled >= maxDist) Destroy(gameObject);
    }
}
