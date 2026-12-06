using System.Collections.Generic;
using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    private static readonly List<EnemyProjectile> live = new List<EnemyProjectile>(64);
    private static Sprite normalBulletSprite;
    private static Sprite heavyBulletSprite;
    private static Sprite mossWaveSprite;
    private static Sprite flameWaveSprite;
    private static Sprite frostWaveSprite;
    private static Sprite voidWaveSprite;
    private bool appliesFrost;
    private PlayerHealth target;
    private Vector2 direction;
    private float speed, age;
    private float extraHitRadius = 0.04f;
    private int damage;
    private SpriteRenderer art;

    // High-contrast bullet-hell orb: dark outer outline + bright neon rim + pure white core
    // so enemy shots pop cleanly against R1 stone, R2 red-orange magma cracks, and Endless void.
    private static Sprite BuildOrbSprite(Color32 rimColor, Color32 midColor)
    {
        const int sz = 24;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[sz * sz];
        float half = (sz - 1) * 0.5f;
        Color32 clear = new Color32(0, 0, 0, 0);
        Color32 darkOutline = new Color32(18, 6, 22, 255);
        Color32 whiteCore = new Color32(255, 255, 245, 255);

        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - half) / half, dy = (y - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 0.96f) px[y * sz + x] = clear;
                else if (r > 0.80f) px[y * sz + x] = darkOutline;
                else if (r > 0.56f) px[y * sz + x] = rimColor;
                else if (r > 0.36f) px[y * sz + x] = midColor;
                else px[y * sz + x] = whiteCore;
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 24f);
    }

    private static Sprite NormalSprite => normalBulletSprite != null ? normalBulletSprite
        : (normalBulletSprite = BuildOrbSprite(new Color32(255, 36, 148, 255), new Color32(255, 130, 210, 255)));

    private static Sprite HeavySprite => heavyBulletSprite != null ? heavyBulletSprite
        : (heavyBulletSprite = BuildOrbSprite(new Color32(255, 48, 92, 255), new Color32(255, 215, 72, 255)));

    // Pixel-art crescent sword/axe energy wave facing +X (rotated along flight direction).
    private static Sprite BuildCrescentWaveSprite(Color32 outerOutline, Color32 rimGlow, Color32 midBlade, Color32 hotEdge)
    {
        const int sz = 36;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[sz * sz];
        float half = (sz - 1) * 0.5f;
        Color32 clear = new Color32(0, 0, 0, 0);

        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x - half) / half; // -1..1
                float ny = (y - half) / half; // -1..1
                // Outer circle centered slightly left (-0.18, 0), radius 0.92; inner cutout shifted further left (-0.52, 0), radius 0.80
                float rOuter = Mathf.Sqrt((nx + 0.18f) * (nx + 0.18f) + ny * ny);
                float rInner = Mathf.Sqrt((nx + 0.54f) * (nx + 0.54f) + ny * ny);
                bool inside = rOuter <= 0.92f && rInner >= 0.72f && nx > -0.35f;
                if (!inside)
                {
                    px[y * sz + x] = clear;
                    continue;
                }
                // Edge distance for crisp dark outline & bright leading blade edge
                if (rOuter >= 0.84f || rInner <= 0.78f)
                    px[y * sz + x] = outerOutline;
                else if (rOuter >= 0.72f && nx > 0.18f)
                    px[y * sz + x] = hotEdge;
                else if (rOuter >= 0.62f)
                    px[y * sz + x] = midBlade;
                else
                    px[y * sz + x] = rimGlow;
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 28f);
    }

    private static Sprite WaveSpriteFor(int themeRegion)
    {
        if (themeRegion >= 3)
            return voidWaveSprite != null ? voidWaveSprite
                : (voidWaveSprite = BuildCrescentWaveSprite(new Color32(22, 6, 38, 255), new Color32(148, 56, 255, 255), new Color32(218, 128, 255, 255), new Color32(195, 250, 255, 255)));
        if (themeRegion == 2)
            return frostWaveSprite != null ? frostWaveSprite
                : (frostWaveSprite = BuildCrescentWaveSprite(new Color32(8, 24, 42, 255), new Color32(52, 185, 245, 255), new Color32(142, 232, 255, 255), new Color32(238, 252, 255, 255)));
        if (themeRegion == 1)
            return flameWaveSprite != null ? flameWaveSprite
                : (flameWaveSprite = BuildCrescentWaveSprite(new Color32(36, 8, 6, 255), new Color32(235, 58, 28, 255), new Color32(255, 148, 42, 255), new Color32(255, 245, 190, 255)));
        return mossWaveSprite != null ? mossWaveSprite
            : (mossWaveSprite = BuildCrescentWaveSprite(new Color32(8, 28, 18, 255), new Color32(38, 188, 118, 255), new Color32(110, 245, 175, 255), new Color32(232, 255, 242, 255)));
    }

    private void OnEnable() { if (!live.Contains(this)) live.Add(this); }
    private void OnDisable() { live.Remove(this); }

    public static void ClearAllActive()
    {
        for (int i = live.Count - 1; i >= 0; i--)
        {
            if (live[i] != null) live[i].Release();
        }
        live.Clear();
    }

    public static void Fire(Vector3 position, Vector2 direction, PlayerHealth target, float speed = 5f, int damage = 1)
    {
        var shot = ObjectPool.RentEnemyProjectile();
        if (shot == null)
        {
            shot = new GameObject("Enemy Projectile").AddComponent<EnemyProjectile>();
            shot.art = shot.gameObject.AddComponent<SpriteRenderer>();
            shot.art.sortingOrder = 26;
        }
        if (shot.art != null)
        {
            shot.art.sprite = damage >= 2 ? HeavySprite : NormalSprite;
            shot.art.color = Color.white;
            shot.art.sortingOrder = 26;
        }
        shot.transform.localScale = Vector3.one * (damage >= 2 ? 0.56f : 0.44f);
        shot.transform.rotation = Quaternion.identity;
        shot.transform.position = position;
        shot.direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        shot.target = target;
        shot.speed = speed;
        shot.damage = damage;
        shot.extraHitRadius = 0.04f;
        shot.appliesFrost = false;
        shot.age = 0f;
    }

    public static void FireWave(Vector3 position, Vector2 direction, PlayerHealth target, int themeRegion, float speed = 7.6f, int damage = 1, float scale = 1.18f)
    {
        var shot = ObjectPool.RentEnemyProjectile();
        if (shot == null)
        {
            shot = new GameObject("Enemy Projectile").AddComponent<EnemyProjectile>();
            shot.art = shot.gameObject.AddComponent<SpriteRenderer>();
            shot.art.sortingOrder = 27;
        }
        Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        if (shot.art != null)
        {
            shot.art.sprite = WaveSpriteFor(themeRegion);
            shot.art.color = Color.white;
            shot.art.sortingOrder = 27;
        }
        shot.transform.localScale = Vector3.one * scale;
        shot.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        shot.transform.position = position;
        shot.direction = dir;
        shot.target = target;
        shot.speed = speed;
        shot.damage = damage;
        shot.extraHitRadius = 0.16f;
        shot.appliesFrost = (themeRegion == 2);
        shot.age = 0f;
    }

    private void Release()
    {
        ObjectPool.ReleaseEnemyProjectile(this);
    }

    private void Update()
    {
        if (target == null || target.CurrentHealth <= 0 || (GameManager.Instance != null && GameManager.Instance.IsGameOver)) { Release(); return; }
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        Vector2 from = transform.position;
        Vector2 to = from + direction * speed * Time.deltaTime;
        Vector2 delta = to - from;
        Vector2 hero = target.ClosestBodyPoint((from + to) * 0.5f);
        float along = Mathf.Clamp01(Vector2.Dot(hero - from, delta) / Mathf.Max(0.000001f, delta.sqrMagnitude));
        if (target.OverlapsBody(from + delta * along, extraHitRadius))
        {
            target.TakeDamage(damage); if (appliesFrost) PlayerFrostStatus.ApplyFrost(target, 1); Release(); return;
        }
        transform.position = new Vector3(to.x, to.y, transform.position.z);
        age += Time.deltaTime;
        if (age >= 4.5f) Release();
    }
}
