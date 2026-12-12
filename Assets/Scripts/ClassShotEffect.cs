using System.Collections.Generic;
using UnityEngine;

public class ClassShotEffect : MonoBehaviour
{
    private enum EffectStyle { Ring, Muzzle, HitSpark, SlashCross, PoisonCloud, ArcaneBeam, JudgementSword, RuinSlashRing, WeaknessBreak }
    private EffectStyle style = EffectStyle.Ring;
    private SpriteRenderer ring;
    private SpriteRenderer crossBar;
    private float radius;
    private float beamLength;
    private Vector3 swordTargetPos;
    private float swordStartY;
    private float elapsed;
    private float duration = 0.22f;
    private Color baseColor = new Color(0.35f, 0.85f, 1f, 1f);
    private Vector3 driftVelocity;
    private float spinSpeed;
    private bool countedAsDecorative;
    private static int activeDecorativeCount;

    private static bool CanSpawnDecorative()
        => activeDecorativeCount < (SurvivorDevice.IsMobile ? 36 : 96);

    private void MarkDecorative()
    {
        if (!countedAsDecorative)
        {
            countedAsDecorative = true;
            activeDecorativeCount++;
        }
    }

    private void OnDisable()
    {
        if (countedAsDecorative)
        {
            countedAsDecorative = false;
            if (activeDecorativeCount > 0) activeDecorativeCount--;
        }
    }
    private static Sprite squareSprite;
    private static Sprite softCloudSprite;
    private static Sprite genesisCrestSprite;
    private static Sprite ruinSlashRingSprite;
    private static readonly Dictionary<string, Sprite> namedEffectSprites = new Dictionary<string, Sprite>(16);

    private static Sprite GetNamedEffectSprite(string resourceName)
    {
        if (string.IsNullOrEmpty(resourceName)) return null;
        if (namedEffectSprites.TryGetValue(resourceName, out Sprite cached) && cached != null) return cached;
        var tex = Resources.Load<Texture2D>(resourceName);
        if (tex == null) return null;
        tex.filterMode = FilterMode.Bilinear;
        var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f, tex.width * 0.5f);
        namedEffectSprites[resourceName] = sp;
        return sp;
    }
    private static readonly Sprite[] weaknessBreakSprites = new Sprite[6];

    private static Sprite Square
    {
        get
        {
            if (squareSprite == null)
                squareSprite = Sprite.Create(Texture2D.whiteTexture,
                    new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                    Vector2.one * 0.5f, Texture2D.whiteTexture.width);
            return squareSprite;
        }
    }

    private static Sprite SoftCloud
    {
        get
        {
            if (softCloudSprite != null) return softCloudSprite;
            const int size = 48;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    byte a = (byte)Mathf.RoundToInt(d * d * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            softCloudSprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            return softCloudSprite;
        }
    }

    private static ClassShotEffect Rent(Vector3 position)
    {
        var effect = ObjectPool.RentShotEffect();
        if (effect == null)
        {
            var go = new GameObject("Combat VFX");
            effect = go.AddComponent<ClassShotEffect>();
        }
        effect.EnsureRing();
        effect.transform.position = position;
        effect.transform.rotation = Quaternion.identity;
        effect.elapsed = 0f;
        effect.driftVelocity = Vector3.zero;
        effect.spinSpeed = 0f;
        if (effect.crossBar != null) effect.crossBar.enabled = false;
        return effect;
    }

    public static void ShowExplosion(Vector3 position, float blastRadius)
        => ShowExplosion(position, blastRadius, new Color(0.35f, 0.85f, 1f, 1f));

    public static void ShowExplosion(Vector3 position, float blastRadius, Color color)
    {
        if (!CanSpawnDecorative()) return;
        var effect = Rent(position);
        effect.MarkDecorative();
        effect.style = EffectStyle.Ring;
        effect.ring.sprite = SurvivorSprites.Ring();
        effect.ring.sortingOrder = 19;
        effect.radius = Mathf.Max(0.1f, blastRadius);
        effect.duration = 0.22f;
        effect.baseColor = new Color(color.r, color.g, color.b, color.a * CombatFeedbackFX.EffectAlpha);
        effect.ApplyFrame();
    }

    public static void ShowDeathBurst(Vector3 position, Color color)
    {
        ShowExplosion(position, 0.55f, color);
        ShowHitSpark(position, color, 0.65f);
    }

    // Crisp 4-element starburst cross + single thin platinum ring for Genesis Primordial Armament (non-cluttering).
    private static Sprite GenesisCrest
    {
        get
        {
            if (genesisCrestSprite != null) return genesisCrestSprite;
            var tex = Resources.Load<Texture2D>("GenesisNovaCrest");
            if (tex != null)
            {
                tex.filterMode = FilterMode.Bilinear;
                genesisCrestSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f, tex.width * 0.5f);
            }
            return genesisCrestSprite;
        }
    }

    public static void ShowGenesisCrossBurst(Vector3 position, float blastRadius)
    {
        float r = Mathf.Max(1.4f, blastRadius);
        var crest = GenesisCrest;
        if (crest != null)
        {
            var effect = Rent(position);
            effect.style = EffectStyle.Ring;
            effect.ring.sprite = crest;
            effect.ring.sortingOrder = 21;
            effect.radius = r * 1.15f;
            effect.duration = 0.42f;
            effect.baseColor = new Color(1f, 1f, 1f, 0.92f * Mathf.Max(0.35f, CombatFeedbackFX.EffectAlpha));
            effect.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-18f, 18f));
            effect.ApplyFrame();
        }
        else
        {
            ShowExplosion(position, r, new Color(0.62f, 0.94f, 1f, 0.58f));
        }
        ShowSlashHit(position, new Color(0.76f, 0.96f, 1f, 0.72f), r * 0.54f);
    }

    private static Sprite RuinSlashRing
    {
        get
        {
            if (ruinSlashRingSprite != null) return ruinSlashRingSprite;
            var tex = Resources.Load<Texture2D>("TranscendRuinSlash");
            if (tex != null)
            {
                tex.filterMode = FilterMode.Bilinear;
                ruinSlashRingSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f, tex.width * 0.5f);
            }
            return ruinSlashRingSprite;
        }
    }

    public static void ShowRuinSlashRing(Vector3 position, float reach)
    {
        float r = Mathf.Max(1.6f, reach);
        var sp = RuinSlashRing;
        if (sp != null)
        {
            var effect = Rent(position);
            effect.style = EffectStyle.RuinSlashRing;
            effect.ring.sprite = sp;
            effect.ring.sortingOrder = 22;
            effect.radius = r;
            effect.duration = 0.28f;
            effect.spinSpeed = -540f;
            effect.baseColor = new Color(1f, 1f, 1f, 0.96f * Mathf.Max(0.42f, CombatFeedbackFX.EffectAlpha));
            effect.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            effect.ApplyFrame();
        }
        else
        {
            ShowExplosion(position, r, new Color(1f, 0.36f, 0.16f, 0.75f));
        }
    }

    public static void ShowEvolvedMeleeRing(Vector3 position, float reach, string resourceName, float spinDegPerSec = -460f)
    {
        if (!CanSpawnDecorative()) return;
        var sp = GetNamedEffectSprite(resourceName);
        if (sp == null) return;
        var effect = Rent(position);
        effect.MarkDecorative();
        effect.style = EffectStyle.RuinSlashRing;
        effect.ring.sprite = sp;
        effect.ring.sortingOrder = 21;
        effect.radius = Mathf.Max(1.35f, reach);
        effect.duration = 0.24f;
        effect.spinSpeed = spinDegPerSec;
        effect.baseColor = new Color(1f, 1f, 1f, 0.94f * Mathf.Max(0.42f, CombatFeedbackFX.EffectAlpha));
        effect.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        effect.ApplyFrame();
    }

    public static void ShowEvolvedMeleeArc(Vector3 position, Vector2 direction, float reach, string resourceName)
    {
        if (!CanSpawnDecorative()) return;
        var sp = GetNamedEffectSprite(resourceName);
        if (sp == null) return;
        Vector2 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        var effect = Rent(position + (Vector3)(dir * (reach * 0.42f)));
        effect.MarkDecorative();
        effect.style = EffectStyle.RuinSlashRing;
        effect.ring.sprite = sp;
        effect.ring.sortingOrder = 21;
        effect.radius = Mathf.Max(1.30f, reach * 0.96f);
        effect.duration = 0.20f;
        effect.spinSpeed = 0f;
        effect.driftVelocity = (Vector3)(dir * 2.2f);
        effect.baseColor = new Color(1f, 1f, 1f, 0.95f * Mathf.Max(0.42f, CombatFeedbackFX.EffectAlpha));
        effect.transform.rotation = Quaternion.Euler(0f, 0f, ang);
        effect.ApplyFrame();
    }

    public static void ShowApocalypseImpact(Vector3 position, float blastRadius)
    {
        float r = Mathf.Max(0.6f, blastRadius);
        ShowExplosion(position, r * 1.15f, new Color(1f, 0.28f, 0.10f, 0.68f));
        ShowExplosion(position, r * 0.54f, new Color(1f, 0.84f, 0.32f, 0.72f));
        ShowHitSpark(position, new Color(1f, 0.76f, 0.24f, 0.88f), 0.56f);
    }

    public static void ShowStarlightPierce(Vector3 position, float size = 0.84f)
    {
        ShowSlashHit(position, new Color(0.44f, 1f, 0.88f, 0.92f), size);
        ShowExplosion(position, size * 0.58f, new Color(0.70f, 1f, 0.96f, 0.45f));
    }

    private static Sprite GetWeaknessBreakSprite(ElementTag element)
    {
        int idx = (int)element;
        if (idx <= 0 || idx >= weaknessBreakSprites.Length) return null;
        if (weaknessBreakSprites[idx] != null) return weaknessBreakSprites[idx];
        string resName = element == ElementTag.Fire ? "WeaknessBreak_Fire"
            : element == ElementTag.Frost ? "WeaknessBreak_Frost"
            : element == ElementTag.Lightning ? "WeaknessBreak_Lightning"
            : element == ElementTag.Poison ? "WeaknessBreak_Poison"
            : "WeaknessBreak_Void";
        var tex = Resources.Load<Texture2D>(resName);
        if (tex != null)
        {
            tex.filterMode = FilterMode.Bilinear;
            weaknessBreakSprites[idx] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f, tex.width * 0.5f);
        }
        return weaknessBreakSprites[idx];
    }

    // Diegetic, unobtrusive boss elemental weakness-break burst (compact rim size, 72% alpha, quick 0.26s fade).
    public static void ShowBossWeaknessBreak(Vector3 position, ElementTag element, float bossRadius = 0.8f)
    {
        float r = Mathf.Clamp(bossRadius * 1.35f, 1.10f, 1.45f);
        var sp = GetWeaknessBreakSprite(element);
        if (sp != null)
        {
            var effect = Rent(position);
            effect.style = EffectStyle.WeaknessBreak;
            effect.ring.sprite = sp;
            effect.ring.sortingOrder = 18;
            effect.radius = r;
            effect.duration = 0.26f;
            effect.spinSpeed = 110f;
            effect.baseColor = new Color(1f, 1f, 1f, 0.72f * Mathf.Max(0.35f, CombatFeedbackFX.EffectAlpha));
            effect.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            effect.ApplyFrame();
        }
        else
        {
            Color fallback = element == ElementTag.Fire ? new Color(1f, 0.48f, 0.14f, 0.65f)
                : element == ElementTag.Frost ? new Color(0.45f, 0.90f, 1f, 0.65f)
                : element == ElementTag.Lightning ? new Color(1f, 0.92f, 0.28f, 0.65f)
                : element == ElementTag.Poison ? new Color(0.38f, 1f, 0.42f, 0.65f)
                : new Color(0.76f, 0.42f, 1f, 0.65f);
            ShowExplosion(position, r, fallback);
        }
    }

    // Weapon-specific muzzle flash / cast burst at the firing point.
    public static void ShowMuzzleFlash(Vector3 position, Vector2 direction, SurvivorClassKind kind, WeaponAttackType attackType)
    {
        if (!CanSpawnDecorative()) return;
        Vector2 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        Vector3 pos = position + (Vector3)(dir * 0.42f);
        var effect = Rent(pos);
        effect.MarkDecorative();
        effect.style = EffectStyle.Muzzle;
        effect.duration = 0.11f;
        effect.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

        if (attackType == WeaponAttackType.Rocket)
        {
            effect.ring.sprite = SurvivorSprites.Ring();
            effect.radius = 0.52f;
            effect.baseColor = new Color(1f, 0.55f, 0.16f, 0.95f);
        }
        else if (attackType == WeaponAttackType.PoisonArrow)
        {
            effect.ring.sprite = Square;
            effect.radius = 0.34f;
            effect.baseColor = new Color(0.45f, 1f, 0.35f, 0.85f);
        }
        else if (attackType == WeaponAttackType.ChainLightning)
        {
            effect.ring.sprite = SurvivorSprites.Ring();
            effect.radius = 0.45f;
            effect.baseColor = new Color(0.55f, 0.88f, 1f, 0.95f);
        }
        else if (kind == SurvivorClassKind.Gunner)
        {
            effect.ring.sprite = Square;
            effect.radius = 0.32f;
            effect.baseColor = new Color(1f, 0.86f, 0.38f, 0.95f);
        }
        else if (kind == SurvivorClassKind.Archer)
        {
            effect.ring.sprite = Square;
            effect.radius = 0.28f;
            effect.baseColor = new Color(0.75f, 1f, 0.78f, 0.8f);
        }
        else
        {
            effect.ring.sprite = SurvivorSprites.Ring();
            effect.radius = 0.38f;
            effect.baseColor = new Color(0.68f, 0.48f, 1f, 0.9f);
        }
        effect.ring.sortingOrder = 22;
        effect.ApplyFrame();
    }

    // Crisp directional impact spark when a projectile/lightning/poison hits an enemy.
    public static void ShowHitSpark(Vector3 position, Color color, float size = 0.42f)
    {
        if (!CanSpawnDecorative()) return;
        var effect = Rent(position);
        effect.MarkDecorative();
        effect.style = EffectStyle.HitSpark;
        effect.ring.sprite = Square;
        effect.ring.sortingOrder = 23;
        effect.radius = size;
        effect.duration = 0.13f;
        effect.baseColor = color;
        effect.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
        effect.driftVelocity = (Vector3)(Random.insideUnitCircle * 1.1f);
        effect.ApplyFrame();
    }

    // X-shaped slash impact spark for Knight melee hits.
    public static void ShowSlashHit(Vector3 position, Color color, float size = 0.55f)
    {
        if (!CanSpawnDecorative()) return;
        var effect = Rent(position);
        effect.MarkDecorative();
        effect.style = EffectStyle.SlashCross;
        effect.ring.sprite = Square;
        effect.ring.sortingOrder = 23;
        if (effect.crossBar == null)
        {
            var barGo = new GameObject("Cross Bar");
            barGo.transform.SetParent(effect.transform, false);
            barGo.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            effect.crossBar = barGo.AddComponent<SpriteRenderer>();
            effect.crossBar.sprite = Square;
            effect.crossBar.sortingOrder = 23;
        }
        effect.crossBar.enabled = true;
        effect.radius = size;
        effect.duration = 0.14f;
        effect.baseColor = color;
        effect.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-30f, 30f) + 45f);
        effect.ApplyFrame();
    }

    // Spreading toxic green poison mist cloud + drifting wisps (pooled).
    public static void ShowPoisonSpread(Vector3 position, float radius = 0.95f)
    {
        if (!CanSpawnDecorative()) return;
        var cloud = Rent(position);
        cloud.MarkDecorative();
        cloud.style = EffectStyle.PoisonCloud;
        cloud.ring.sprite = SoftCloud;
        cloud.ring.sortingOrder = 14;
        cloud.radius = radius;
        cloud.duration = 0.42f;
        cloud.baseColor = new Color(0.28f, 0.95f, 0.30f, 0.46f);
        cloud.driftVelocity = new Vector3(Random.Range(-0.18f, 0.18f), 0.32f, 0f);
        cloud.ApplyFrame();

        int wispCount = SurvivorDevice.IsMobile ? 1 : 3;
        for (int i = 0; i < wispCount; i++)
        {
            if (!CanSpawnDecorative()) break;
            Vector2 dir = Random.insideUnitCircle.normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
            var wisp = Rent(position + (Vector3)(dir * (radius * 0.18f)));
            wisp.MarkDecorative();
            wisp.style = EffectStyle.PoisonCloud;
            wisp.ring.sprite = SoftCloud;
            wisp.ring.sortingOrder = 15;
            wisp.radius = radius * Random.Range(0.32f, 0.48f);
            wisp.duration = Random.Range(0.30f, 0.46f);
            wisp.baseColor = i == 0 ? new Color(0.55f, 1f, 0.32f, 0.52f) : new Color(0.22f, 0.85f, 0.28f, 0.44f);
            wisp.driftVelocity = new Vector3(dir.x * 1.15f, dir.y * 0.85f + 0.55f, 0f);
            wisp.ApplyFrame();
        }
    }

    // Lux-ultimate style piercing arcane laser beam (outer violet glow + blinding cyan-white core + caster ring).
    public static void ShowArcaneBeam(Vector3 origin, Vector2 direction, float length, float width)
    {
        Vector2 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        Vector3 mid = origin + (Vector3)(dir * (length * 0.5f));

        // Outer arcane glow beam
        var outer = Rent(mid);
        outer.style = EffectStyle.ArcaneBeam;
        outer.ring.sprite = Square;
        outer.ring.sortingOrder = 22;
        outer.beamLength = length;
        outer.radius = width * 1.45f;
        outer.duration = 0.48f;
        outer.baseColor = new Color(0.45f, 0.35f, 1.0f, 0.72f);
        outer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        outer.ApplyFrame();

        // Blinding inner laser core
        var core = Rent(mid);
        core.style = EffectStyle.ArcaneBeam;
        core.ring.sprite = Square;
        core.ring.sortingOrder = 24;
        core.beamLength = length;
        core.radius = width * 0.58f;
        core.duration = 0.40f;
        core.baseColor = new Color(0.86f, 0.98f, 1.0f, 0.98f);
        core.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        core.ApplyFrame();

        // Caster arcane burst ring
        ShowExplosion(origin + (Vector3)(dir * 0.45f), 1.35f, new Color(0.55f, 0.75f, 1.0f, 0.95f));
    }

    // Garen-R style colossal golden Judgement Sword plunging from the heavens with sky pillar & crater blast!
    public static void ShowJudgementSword(Vector3 targetPos, float radius)
    {
        // Radiant sky light pillar
        var pillar = Rent(targetPos + Vector3.up * 4.5f);
        pillar.style = EffectStyle.ArcaneBeam;
        pillar.ring.sprite = Square;
        pillar.ring.sortingOrder = 21;
        pillar.beamLength = 10.5f;
        pillar.radius = radius * 0.85f;
        pillar.duration = 0.52f;
        pillar.baseColor = new Color(1f, 0.88f, 0.36f, 0.45f);
        pillar.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        pillar.ApplyFrame();

        // Falling giant golden blade
        var blade = Rent(targetPos + Vector3.up * 7.2f);
        blade.style = EffectStyle.JudgementSword;
        blade.ring.sprite = Square;
        blade.ring.sortingOrder = 25;
        blade.swordTargetPos = targetPos + Vector3.up * 1.45f;
        blade.swordStartY = targetPos.y + 7.2f;
        blade.radius = 3.2f; // blade length
        blade.duration = 0.58f;
        blade.baseColor = new Color(1f, 0.96f, 0.72f, 1f);
        blade.transform.rotation = Quaternion.identity;
        if (blade.crossBar == null)
        {
            var guardGo = new GameObject("Cross Bar");
            guardGo.transform.SetParent(blade.transform, false);
            blade.crossBar = guardGo.AddComponent<SpriteRenderer>();
            blade.crossBar.sprite = Square;
            blade.crossBar.sortingOrder = 26;
        }
        blade.crossBar.enabled = true;
        blade.crossBar.transform.localRotation = Quaternion.identity;
        blade.ApplyFrame();

        // Massive golden-cyan impact shockwave rings + radial sparks
        ShowExplosion(targetPos, radius, new Color(1f, 0.84f, 0.28f, 0.96f));
        ShowExplosion(targetPos, radius * 0.62f, new Color(0.75f, 0.96f, 1f, 0.95f));
        for (int i = 0; i < 6; i++)
            ShowHitSpark(targetPos + (Vector3)(Random.insideUnitCircle * (radius * 0.45f)), new Color(1f, 0.92f, 0.45f, 0.95f), 0.72f);
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            ObjectPool.ReleaseShotEffect(this);
            return;
        }
        if (driftVelocity.sqrMagnitude > 0.0001f) transform.position += driftVelocity * Time.deltaTime;
        if (Mathf.Abs(spinSpeed) > 0.01f) transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
        ApplyFrame();
    }

    private void EnsureRing()
    {
        if (ring == null) ring = GetComponent<SpriteRenderer>();
        if (ring == null)
        {
            ring = gameObject.AddComponent<SpriteRenderer>();
            ring.sortingOrder = 22;
        }
    }

    private void ApplyFrame()
    {
        EnsureRing();
        if (ring == null) return;
        float progress = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
        float alpha = (1f - progress) * baseColor.a;
        Color c = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
        ring.color = c;

        if (style == EffectStyle.Ring)
        {
            transform.localScale = Vector3.one * radius * 2f * Mathf.Lerp(0.45f, 1f, progress);
        }
        else if (style == EffectStyle.RuinSlashRing)
        {
            float easeOut = 1f - (1f - progress) * (1f - progress);
            float scale = radius * Mathf.Lerp(0.72f, 1.16f, easeOut);
            transform.localScale = Vector3.one * scale;
            float fade = progress < 0.55f ? 1f : Mathf.Clamp01(1f - (progress - 0.55f) / 0.45f);
            ring.color = new Color(baseColor.r, baseColor.g, baseColor.b, fade * baseColor.a);
        }
        else if (style == EffectStyle.WeaknessBreak)
        {
            float easeOut = 1f - (1f - progress) * (1f - progress);
            float scale = radius * Mathf.Lerp(0.58f, 1.08f, easeOut);
            transform.localScale = Vector3.one * scale;
            float fade = progress < 0.38f ? 1f : Mathf.Clamp01(1f - (progress - 0.38f) / 0.62f);
            ring.color = new Color(baseColor.r, baseColor.g, baseColor.b, fade * baseColor.a);
        }
        else if (style == EffectStyle.Muzzle)
        {
            float sx = radius * Mathf.Lerp(1.35f, 0.35f, progress);
            float sy = radius * Mathf.Lerp(0.55f, 0.15f, progress);
            transform.localScale = new Vector3(sx, sy, 1f);
        }
        else if (style == EffectStyle.SlashCross)
        {
            float len = radius * Mathf.Lerp(0.5f, 1.35f, progress);
            float thick = radius * 0.16f * (1f - progress * 0.6f);
            transform.localScale = new Vector3(len, thick, 1f);
            if (crossBar != null)
            {
                crossBar.color = c;
                crossBar.transform.localScale = new Vector3(thick / Mathf.Max(0.01f, len), len / Mathf.Max(0.01f, thick), 1f);
            }
        }
        else if (style == EffectStyle.PoisonCloud)
        {
            float s = radius * 2f * Mathf.Lerp(0.38f, 1.45f, progress);
            transform.localScale = new Vector3(s, s, 1f);
        }
        else if (style == EffectStyle.ArcaneBeam)
        {
            // Brief dramatic swell then razor-sharp fade-out.
            float pulse = progress < 0.22f ? Mathf.Lerp(0.45f, 1.25f, progress / 0.22f) : Mathf.Lerp(1.25f, 0.08f, (progress - 0.22f) / 0.78f);
            transform.localScale = new Vector3(beamLength, radius * pulse, 1f);
        }
        else if (style == EffectStyle.JudgementSword)
        {
            // Fast slam down in first 25% of lifetime, then hold gleaming in the crater and dissolve.
            float drop = Mathf.Clamp01(progress / 0.25f);
            float ease = 1f - (1f - drop) * (1f - drop);
            float y = Mathf.Lerp(swordStartY, swordTargetPos.y, ease);
            transform.position = new Vector3(swordTargetPos.x, y, swordTargetPos.z);
            float fade = progress < 0.65f ? 1f : Mathf.Clamp01(1f - (progress - 0.65f) / 0.35f);
            ring.color = new Color(baseColor.r, baseColor.g, baseColor.b, fade);
            float bw = 0.44f, bh = radius;
            transform.localScale = new Vector3(bw, bh, 1f);
            if (crossBar != null)
            {
                crossBar.color = new Color(1f, 0.76f, 0.20f, fade);
                crossBar.transform.localPosition = new Vector3(0f, 0.26f, 0f);
                crossBar.transform.localScale = new Vector3(1.55f / bw, 0.24f / bh, 1f);
            }
        }
        else // HitSpark
        {
            float s = radius * Mathf.Lerp(1.1f, 0.25f, progress);
            transform.localScale = new Vector3(s, s * 0.45f, 1f);
        }
    }
}
