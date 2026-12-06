using UnityEngine;

// Lightweight pooled snow & blizzard screen-space particle overlay for Stage 3 (Frosthold).
// Gentle drifting snow normally; intensifies sharply when Brokis triggers BlizzardMirage or AbsoluteZero.
[DisallowMultipleComponent]
public sealed class FrostWeatherFX : MonoBehaviour
{
    public static FrostWeatherFX Active { get; private set; }

    private const int FlakeCount = 42;
    private Transform[] flakes;
    private SpriteRenderer[] flakeRenderers;
    private Vector2[] offsets;
    private float[] speeds;
    private float[] phases;
    private float[] baseSizes;
    private SpriteRenderer mistOverlay;

    private float blizzardUntil;
    private float blizzardBlend;
    private Camera cam;
    private static Sprite flakeSprite;
    private static Sprite solidPixel;

    public static void Ensure()
    {
        if (Active != null) return;
        var go = new GameObject("FrostWeatherFX");
        Active = go.AddComponent<FrostWeatherFX>();
    }

    public static void TriggerBlizzard(float duration)
    {
        Ensure();
        if (Active != null)
            Active.blizzardUntil = Mathf.Max(Active.blizzardUntil, Time.time + duration);
    }

    public static void ClearBlizzard()
    {
        if (Active != null) Active.blizzardUntil = 0f;
    }

    private static Sprite FlakeSprite
    {
        get
        {
            if (flakeSprite != null) return flakeSprite;
            const int sz = 8;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - 3.5f) / 3.5f, dy = (y - 3.5f) / 3.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = r < 0.45f ? (byte)255 : r < 0.85f ? (byte)165 : (byte)0;
                    px[y * sz + x] = new Color32(232, 248, 255, a);
                }
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            flakeSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), Vector2.one * 0.5f, sz);
            return flakeSprite;
        }
    }

    private static Sprite SolidPixel
    {
        get
        {
            if (solidPixel != null) return solidPixel;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[4];
            for (int i = 0; i < 4; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px); tex.Apply(false, true);
            solidPixel = Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.one * 0.5f, 2);
            return solidPixel;
        }
    }

    private void Awake()
    {
        Active = this;
        flakes = new Transform[FlakeCount];
        flakeRenderers = new SpriteRenderer[FlakeCount];
        offsets = new Vector2[FlakeCount];
        speeds = new float[FlakeCount];
        phases = new float[FlakeCount];
        baseSizes = new float[FlakeCount];

        for (int i = 0; i < FlakeCount; i++)
        {
            var go = new GameObject("SnowFlake_" + i);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = FlakeSprite;
            sr.sortingOrder = 40;
            flakes[i] = go.transform;
            flakeRenderers[i] = sr;
            offsets[i] = new Vector2(Random.Range(-14f, 14f), Random.Range(-8.5f, 8.5f));
            speeds[i] = Random.Range(1.4f, 2.8f);
            phases[i] = Random.Range(0f, Mathf.PI * 2f);
            baseSizes[i] = Random.Range(0.10f, 0.22f);
        }

        var mistGo = new GameObject("BlizzardMist");
        mistGo.transform.SetParent(transform, false);
        mistOverlay = mistGo.AddComponent<SpriteRenderer>();
        mistOverlay.sprite = SolidPixel;
        mistOverlay.color = new Color(0.68f, 0.90f, 1f, 0f);
        mistOverlay.sortingOrder = 39;
        mistGo.transform.localScale = new Vector3(34f, 22f, 1f);
    }

    private void OnDestroy()
    {
        if (Active == this) Active = null;
    }

    private void LateUpdate()
    {
        bool inFrostRegion = ArenaFloorVisual.Active != null && ArenaFloorVisual.Active.Region == 2;
        var gm = GameManager.Instance;
        bool visible = inFrostRegion && (gm == null || (!gm.IsChoosingClass && !gm.IsGameOver));
        if (!visible)
        {
            if (mistOverlay != null) mistOverlay.enabled = false;
            for (int i = 0; i < FlakeCount; i++)
                if (flakeRenderers[i] != null) flakeRenderers[i].enabled = false;
            return;
        }

        if (cam == null) cam = Camera.main;
        Vector3 center = cam != null ? cam.transform.position : Vector3.zero;
        center.z = 0f;
        transform.position = center;

        bool storm = Time.time < blizzardUntil;
        blizzardBlend = Mathf.MoveTowards(blizzardBlend, storm ? 1f : 0f, Time.deltaTime * (storm ? 3.5f : 1.8f));

        float dt = (gm != null && gm.IsGameplayBlocked) ? 0f : Time.deltaTime;
        float speedMult = Mathf.Lerp(1f, 3.6f, blizzardBlend);
        float windX = Mathf.Lerp(-0.75f, -7.8f, blizzardBlend);
        float fallY = Mathf.Lerp(-1.35f, -3.6f, blizzardBlend);

        for (int i = 0; i < FlakeCount; i++)
        {
            // During calm snow, show half the flakes softly; during blizzard, show all 42 sharply streaked!
            bool showFlake = (i < 22) || (blizzardBlend > 0.08f);
            flakeRenderers[i].enabled = showFlake;
            if (!showFlake) continue;

            float sway = Mathf.Sin(Time.time * 1.9f + phases[i]) * (1f - blizzardBlend) * 0.45f;
            offsets[i].x += (windX + sway) * speeds[i] * 0.55f * dt;
            offsets[i].y += fallY * speeds[i] * 0.55f * dt;

            if (offsets[i].x < -14.5f) offsets[i].x += 29f;
            else if (offsets[i].x > 14.5f) offsets[i].x -= 29f;
            if (offsets[i].y < -8.8f) offsets[i].y += 17.6f;

            flakes[i].localPosition = new Vector3(offsets[i].x, offsets[i].y, 0f);
            float sz = baseSizes[i] * Mathf.Lerp(1f, 1.35f, blizzardBlend);
            flakes[i].localScale = new Vector3(sz * Mathf.Lerp(1f, 2.6f, blizzardBlend), sz, 1f);
            flakes[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 22f, blizzardBlend));

            float alpha = (i < 22)
                ? Mathf.Lerp(0.42f, 0.85f, blizzardBlend)
                : 0.78f * blizzardBlend;
            flakeRenderers[i].color = new Color(0.84f, 0.96f, 1f, alpha);
        }

        if (mistOverlay != null)
        {
            mistOverlay.enabled = blizzardBlend > 0.01f;
            float pulse = 0.085f + 0.035f * Mathf.Sin(Time.time * 5.5f);
            mistOverlay.color = new Color(0.62f, 0.88f, 1f, pulse * blizzardBlend);
        }
    }
}
