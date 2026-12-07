using UnityEngine;

public class RecoveryPickup : MonoBehaviour
{
    private FieldRecovery source;
    private PlayerHealth player;
    private FieldPowerupKind kind = FieldPowerupKind.Heal;
    private float age;
    private bool consumed;
    private Transform picture;
    private SpriteRenderer glowRenderer;
    private Color baseGlowColor;
    private static Sprite crystalSprite;
    private static Sprite glowSprite;

    private static Sprite CrystalSprite
    {
        get
        {
            if (crystalSprite != null) return crystalSprite;
            const int w = 16, h = 20;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 outline = new Color32(18, 12, 24, 255);
            Color32 mid = new Color32(220, 220, 220, 255);
            Color32 bright = new Color32(255, 255, 255, 255);
            Color32 shade = new Color32(145, 145, 165, 255);

            for (int y = 0; y < h; y++)
            {
                // Faceted diamond-crystal silhouette: tapered top and bottom points
                float halfW = y < 5 ? (y + 1) * 1.15f : y > 13 ? (h - y) * 1.05f : 5.6f;
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - 7.5f);
                    if (dx > halfW + 0.9f || y == 0 || y == h - 1) { px[y * w + x] = clear; continue; }
                    if (dx > halfW - 0.15f || y == 1 || y == h - 2) { px[y * w + x] = outline; continue; }
                    if (x <= 6 && y >= 7 && y <= 14) px[y * w + x] = bright;
                    else if (x >= 9) px[y * w + x] = shade;
                    else px[y * w + x] = mid;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            crystalSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 20f);
            return crystalSprite;
        }
    }

    private static Sprite GlowSprite
    {
        get
        {
            if (glowSprite != null) return glowSprite;
            const int sz = 32;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half, dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = r >= 1f ? 0f : Mathf.Pow(1f - r, 1.8f);
                    px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            glowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 22f);
            return glowSprite;
        }
    }

    public void Initialize(FieldRecovery owner, PlayerHealth target, FieldPowerupKind powerupKind = FieldPowerupKind.Heal)
    {
        source = owner; player = target; kind = powerupKind;
        picture = new GameObject("Crystal Visual").transform;
        picture.SetParent(transform, false);

        Color bodyColor;
        switch (kind)
        {
            case FieldPowerupKind.Magnet:
                bodyColor = new Color(0.28f, 0.66f, 1.0f, 1f);
                baseGlowColor = new Color(0.20f, 0.58f, 1.0f, 0.42f);
                break;
            case FieldPowerupKind.Stopwatch:
                bodyColor = new Color(1.0f, 0.88f, 0.22f, 1f);
                baseGlowColor = new Color(1.0f, 0.82f, 0.16f, 0.46f);
                break;
            case FieldPowerupKind.Frenzy:
                bodyColor = new Color(0.80f, 0.36f, 1.0f, 1f);
                baseGlowColor = new Color(0.74f, 0.28f, 1.0f, 0.44f);
                break;
            case FieldPowerupKind.Nuke:
                bodyColor = new Color(1.0f, 0.58f, 0.16f, 1f);
                baseGlowColor = new Color(1.0f, 0.46f, 0.12f, 0.48f);
                break;
            default:
                // Ruby Blood Crystal matching the HUD crystal HP pips
                bodyColor = new Color(0.98f, 0.24f, 0.34f, 1f);
                baseGlowColor = new Color(1.0f, 0.20f, 0.30f, 0.44f);
                break;
        }

        var glowGo = new GameObject("Crystal Glow");
        glowGo.transform.SetParent(picture, false);
        glowGo.transform.localScale = Vector3.one * 0.92f;
        glowRenderer = glowGo.AddComponent<SpriteRenderer>();
        glowRenderer.sprite = GlowSprite;
        glowRenderer.color = baseGlowColor;
        glowRenderer.sortingOrder = 20;

        var gemGo = new GameObject("Crystal Gem");
        gemGo.transform.SetParent(picture, false);
        gemGo.transform.localScale = Vector3.one * (kind == FieldPowerupKind.Nuke ? 0.96f : 0.86f);
        var gemSr = gemGo.AddComponent<SpriteRenderer>();
        gemSr.sprite = CrystalSprite;
        gemSr.color = bodyColor;
        gemSr.sortingOrder = 22;
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (consumed) return;
        if (player == null || player.CurrentHealth <= 0 || (gm != null && gm.IsGameOver)) { Destroy(gameObject); return; }
        if (gm != null && gm.IsGameplayBlocked) return;
        age += Time.deltaTime;
        if (age >= FieldRecovery.Lifetime) { Destroy(gameObject); return; }
        picture.localPosition = Vector3.up * (.12f + Mathf.Sin(age * 3.8f) * .06f);
        if (glowRenderer != null)
        {
            float pulse = 0.85f + 0.20f * Mathf.Sin(age * 5.2f);
            glowRenderer.transform.localScale = Vector3.one * (0.90f * pulse);
            var c = baseGlowColor; c.a = baseGlowColor.a * (0.80f + 0.25f * Mathf.Sin(age * 5.2f));
            glowRenderer.color = c;
        }

        if (Vector2.Distance(transform.position, player.transform.position) > .85f ||
            !TerrainCollision.ClearSegment(transform.position, player.transform.position, .12f)) return;

        if (kind == FieldPowerupKind.Heal)
        {
            if (player.CurrentHealth >= player.MaxHealth) return;
            int before = player.CurrentHealth; player.Heal(1);
            if (player.CurrentHealth <= before) return;
            KnightRecoveryEffect.Show(player.transform, player.CurrentHealth - before, "회복 수정");
        }
        else if (kind == FieldPowerupKind.Magnet)
        {
            var xp = PlayerExperience.Active;
            if (xp != null) ExperienceGem.AttractAll(xp);
            KnightRecoveryEffect.Show(player.transform, 1, "자석 흡수!");
            ClassShotEffect.ShowExplosion(player.transform.position, 2.8f, new Color(.25f, .65f, 1f, .85f));
        }
        else if (kind == FieldPowerupKind.Stopwatch)
        {
            FieldPowerupState.TriggerFreeze(4.0f);
            KnightRecoveryEffect.Show(player.transform, 4, "시간 정지!");
            ClassShotEffect.ShowExplosion(player.transform.position, 4.0f, new Color(.45f, .92f, 1f, .85f));
        }
        else if (kind == FieldPowerupKind.Frenzy)
        {
            FieldPowerupState.TriggerFrenzy(5.0f);
            KnightRecoveryEffect.Show(player.transform, 5, "광폭 가속!");
            ClassShotEffect.ShowExplosion(player.transform.position, 2.4f, new Color(.78f, .35f, 1f, .9f));
        }
        else if (kind == FieldPowerupKind.Nuke)
        {
            var snapshot = EnemyChase.Live.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                var foe = snapshot[i];
                if (foe == null || !foe.IsAlive) continue;
                int dmg = (int)System.Math.Min(int.MaxValue, foe.IsBoss ? System.Math.Max(100L, foe.MaxHealth / 20L) : System.Math.Max(200L, foe.MaxHealth / 2L));
                foe.TakeDamage(dmg, 0, DamageVisualKind.Skill);
            }
            CameraFollow2D.Shake(0.20f, 0.22f);
            ClassShotEffect.ShowExplosion(player.transform.position, 9.0f, new Color(1f, .52f, .15f, .95f));
            KnightRecoveryEffect.Show(player.transform, 1, "균열 폭발!");
        }

        consumed = true;
        if (source != null) source.Forget(this);
        Destroy(gameObject);
    }

    private void OnDestroy() { if (source != null) source.Forget(this); }
}
