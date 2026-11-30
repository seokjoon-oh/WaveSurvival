using UnityEngine;

// Lightweight WebGL-safe procedural shadows, footstep dust puffs, and boss dash afterimages.
public static class DynamicMotionFX
{
    private static Sprite shadowSprite;
    private static Sprite dustSprite;

    public static Sprite ShadowSprite
    {
        get
        {
            if (shadowSprite != null) return shadowSprite;
            const int w = 32, h = 16;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            float cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x - cx) / cx;
                float dy = (y - cy) / cy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * 0.52f;
                tex.SetPixel(x, y, new Color(0.03f, 0.04f, 0.07f, a));
            }
            tex.Apply(false, false);
            shadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.one * 0.5f, 16f);
            return shadowSprite;
        }
    }

    private static Sprite DustSprite
    {
        get
        {
            if (dustSprite != null) return dustSprite;
            const int s = 12;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                tex.SetPixel(x, y, d <= 0.85f ? new Color(1f, 1f, 1f, Mathf.Clamp01(1.1f - d)) : Color.clear);
            }
            tex.Apply(false, false);
            dustSprite = Sprite.Create(tex, new Rect(0, 0, s, s), Vector2.one * 0.5f, 16f);
            return dustSprite;
        }
    }

    public static Transform AttachShadow(Transform owner, float width, float height, float yOffset, int sortingOrder = 11)
    {
        if (owner == null) return null;
        var existing = owner.Find("Ground Shadow");
        if (existing != null) return existing;
        var go = new GameObject("Ground Shadow");
        go.transform.SetParent(owner, false);
        go.transform.localPosition = new Vector3(0f, yOffset, 0f);
        Vector3 ps = owner.lossyScale;
        float invX = 1f / Mathf.Max(0.001f, Mathf.Abs(ps.x));
        float invY = 1f / Mathf.Max(0.001f, Mathf.Abs(ps.y));
        go.transform.localScale = new Vector3(width * invX, height * invY, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ShadowSprite;
        sr.sortingOrder = sortingOrder;
        return go.transform;
    }

    public static void SpawnFootDust(Vector3 worldPos, Color tint, float scale = 0.32f)
    {
        var go = new GameObject("FootDust");
        go.transform.position = worldPos + new Vector3(Random.Range(-0.10f, 0.10f), Random.Range(-0.04f, 0.04f), 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = DustSprite;
        sr.color = tint;
        sr.sortingOrder = 12;
        go.AddComponent<MotionFadeSprite>().Init(sr, tint, scale, scale * 1.45f, 0.24f, new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.25f, 0.55f), 0f));
    }

    public static void SpawnAfterimage(SpriteRenderer source, Color tint, float duration = 0.24f)
    {
        if (source == null || source.sprite == null) return;
        var go = new GameObject("BossAfterimage");
        go.transform.position = source.transform.position;
        go.transform.rotation = source.transform.rotation;
        go.transform.localScale = source.transform.lossyScale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.flipX = source.flipX;
        sr.flipY = source.flipY;
        sr.color = tint;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder - 1;
        go.AddComponent<MotionFadeSprite>().Init(sr, tint, 1f, 1.06f, duration, Vector3.zero, true);
    }
}

public sealed class MotionFadeSprite : MonoBehaviour
{
    private SpriteRenderer sr;
    private Color startColor;
    private Vector3 startScale, endScale, velocity;
    private float duration, elapsed;

    public void Init(SpriteRenderer renderer, Color color, float fromScale, float toScale, float seconds, Vector3 drift, bool relativeToCurrentScale = false)
    {
        sr = renderer;
        startColor = color;
        Vector3 baseScale = relativeToCurrentScale ? transform.localScale : Vector3.one;
        startScale = baseScale * fromScale;
        endScale = baseScale * toScale;
        transform.localScale = startScale;
        duration = Mathf.Max(0.05f, seconds);
        velocity = drift;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        transform.position += velocity * Time.deltaTime;
        transform.localScale = Vector3.Lerp(startScale, endScale, t);
        if (sr != null)
            sr.color = new Color(startColor.r, startColor.g, startColor.b, startColor.a * (1f - t));
        if (elapsed >= duration) Destroy(gameObject);
    }
}

public sealed class SpriteFrameAnimator : MonoBehaviour
{
    private SpriteRenderer target;
    private Sprite frameA, frameB;
    private float interval = 0.19f;
    private float timer;
    private bool useB;
    private bool alwaysAnimate;
    private Vector3 lastPos;

    public void Configure(SpriteRenderer renderer, Sprite a, Sprite b, float stepInterval, bool alwaysLoop)
    {
        target = renderer;
        frameA = a;
        frameB = b;
        interval = Mathf.Max(0.08f, stepInterval);
        alwaysAnimate = alwaysLoop;
        timer = Random.Range(0f, interval);
        useB = false;
        lastPos = transform.position;
        if (target != null && frameA != null) target.sprite = frameA;
    }

    private void LateUpdate()
    {
        if (target == null || frameA == null || frameB == null) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) { lastPos = transform.position; return; }
        bool moving = (transform.position - lastPos).sqrMagnitude > 0.000004f;
        lastPos = transform.position;
        if (!moving && !alwaysAnimate)
        {
            if (useB) { useB = false; target.sprite = frameA; }
            return;
        }
        timer += Time.deltaTime;
        if (timer >= interval)
        {
            timer -= interval;
            useB = !useB;
            target.sprite = useB ? frameB : frameA;
        }
    }
}
