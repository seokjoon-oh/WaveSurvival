using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Temporary icy ground patch left by Stage 3 IceSlideDash / FrostLeap: slows & builds frost stacks.
public sealed class IcePatchZone : MonoBehaviour
{
    private static readonly List<IcePatchZone> active = new List<IcePatchZone>();
    private static int playerInsideCount;
    private static float nextPatchFrostAt;
    private bool playerInside;
    private float radius = 1.25f;
    private float expiresAt;
    private PlayerHealth hero;

    public static float MoveSpeedScale => playerInsideCount > 0 ? 0.82f : 1f;
    private SpriteRenderer discRenderer;
    private SpriteRenderer ringRenderer;
    private static Sprite frostDisc;

    public static void ClearAll()
    {
        for (int i = active.Count - 1; i >= 0; i--)
            if (active[i] != null) Destroy(active[i].gameObject);
        active.Clear();
        playerInsideCount = 0;
        nextPatchFrostAt = 0f;
    }

    private static Sprite FrostDisc
    {
        get
        {
            if (frostDisc != null) return frostDisc;
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half, dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 0.96f) { px[y * sz + x] = new Color32(0, 0, 0, 0); continue; }
                    if (r > 0.84f) { px[y * sz + x] = new Color32(175, 238, 255, 190); continue; }
                    float crack = Mathf.Abs(Mathf.Sin((dx + dy) * 7f) * Mathf.Cos((dx - dy) * 5f));
                    px[y * sz + x] = crack > 0.72f
                        ? new Color32(210, 248, 255, 175)
                        : new Color32(95, 195, 240, 135);
                }
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            frostDisc = Sprite.Create(tex, new Rect(0, 0, sz, sz), Vector2.one * 0.5f, sz);
            return frostDisc;
        }
    }

    public static void Spawn(Vector2 position, float radius, float duration, PlayerHealth target)
    {
        if (active.Count >= 16)
        {
            var oldest = active[0];
            active.RemoveAt(0);
            if (oldest != null) Destroy(oldest.gameObject);
        }
        var go = new GameObject("IcePatchZone");
        go.transform.position = new Vector3(position.x, position.y, 0f);
        var zone = go.AddComponent<IcePatchZone>();
        zone.radius = radius;
        zone.expiresAt = Time.time + duration;
        zone.hero = target;

        var dGo = new GameObject("Disc");
        dGo.transform.SetParent(go.transform, false);
        dGo.transform.localScale = Vector3.one * (radius * 2f);
        zone.discRenderer = dGo.AddComponent<SpriteRenderer>();
        zone.discRenderer.sprite = FrostDisc;
        zone.discRenderer.sortingOrder = -2;

        var rGo = new GameObject("Rim");
        rGo.transform.SetParent(go.transform, false);
        rGo.transform.localScale = Vector3.one * (radius * 1.96f);
        zone.ringRenderer = rGo.AddComponent<SpriteRenderer>();
        zone.ringRenderer.sprite = SurvivorSprites.Ring();
        zone.ringRenderer.color = new Color(0.68f, 0.94f, 1f, 0.55f);
        zone.ringRenderer.sortingOrder = -1;

        active.Add(zone);
    }

    private void OnDestroy()
    {
        if (playerInside) { playerInside = false; playerInsideCount = Mathf.Max(0, playerInsideCount - 1); }
        active.Remove(this);
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameplayBlocked) { expiresAt += Time.deltaTime; return; }

        float rem = expiresAt - Time.time;
        if (rem <= 0f) { Destroy(gameObject); return; }

        float fade = Mathf.Clamp01(rem / 0.6f);
        if (discRenderer != null) discRenderer.color = new Color(1f, 1f, 1f, 0.78f * fade);
        if (ringRenderer != null) ringRenderer.color = new Color(0.68f, 0.94f, 1f, 0.55f * fade);

        if (hero == null || hero.CurrentHealth <= 0)
        {
            if (playerInside) { playerInside = false; playerInsideCount = Mathf.Max(0, playerInsideCount - 1); }
            return;
        }
        bool inside = Vector2.Distance(hero.FootPosition, transform.position) <= radius * 0.92f;
        if (inside && !playerInside) { playerInside = true; playerInsideCount++; }
        else if (!inside && playerInside) { playerInside = false; playerInsideCount = Mathf.Max(0, playerInsideCount - 1); }

        if (inside && Time.time >= nextPatchFrostAt)
        {
            nextPatchFrostAt = Time.time + 1.2f;
            PlayerFrostStatus.ApplyFrost(hero, 1);
        }
    }
}

// Destructible icicle pillar summoned by Stage 3 Midboss & Final Boss.
// Attached to a stationary targetable EnemyChase so all player weapons automatically hit it.
public sealed class IciclePillarHazard : MonoBehaviour
{
    private static readonly List<IciclePillarHazard> active = new List<IciclePillarHazard>();
    public static int ExplodedCount { get; private set; }

    private EnemyChase hostEnemy;
    private PlayerHealth hero;
    private float duration = 8.0f;
    private float elapsed;
    private float blastRadius = 4.6f;
    private bool resolved;
    private SpriteRenderer ringRenderer;
    private SpriteRenderer innerRingRenderer;

    public static void ClearAll()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var p = active[i];
            if (p != null)
            {
                p.resolved = true;
                Destroy(p.gameObject);
            }
        }
        active.Clear();
    }

    public static void Spawn(Vector2 position, int hp, float durationSec, float blastRad, PlayerHealth target)
    {
        if (WaveSpawner.Active == null) return;
        if (active.Count >= 6) return;
        var enemy = WaveSpawner.Active.SpawnIciclePillarHost(position, hp);
        if (enemy == null) return;

        // Lock movement & combat motors so the pillar acts as a stationary destructible objective.
        enemy.UseExpeditionMotor(false);
        var motor = enemy.GetComponent<ExpeditionEnemyMotor>();
        if (motor != null) motor.enabled = false;
        var combat = enemy.GetComponent<EnemyCombatPattern>();
        if (combat != null) combat.enabled = false;
        var anim = enemy.GetComponent<SpriteFrameAnimator>();
        if (anim != null) anim.enabled = false;

        // Set crisp jagged icicle stalagmite sprite from FrostPropsAtlas col 2 and disable prefab Animator/extra parts!
        var bodyTransform = enemy.transform.Find("Visual/Body");
        var body = bodyTransform != null ? bodyTransform.GetComponent<SpriteRenderer>() : enemy.GetComponent<SpriteRenderer>();
        if (body != null)
        {
            var animator = body.GetComponent<Animator>();
            if (animator != null) animator.enabled = false;
            foreach (var sr in enemy.GetComponentsInChildren<SpriteRenderer>())
                if (sr != body) sr.enabled = false;
            var sp = ExpeditionArt.Cell("FrostPropsAtlas", 4, 1, 2, 0, 2.75f);
            if (sp != null) body.sprite = sp;
            body.color = new Color(0.92f, 0.98f, 1f, 1f);
            body.sortingOrder = 13;
            var ps = body.transform.parent != null ? body.transform.parent.lossyScale : Vector3.one;
            body.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, Mathf.Abs(ps.x)), 1f / Mathf.Max(0.001f, Mathf.Abs(ps.y)), 1f);
        }

        // Clear overhead label so players immediately recognize the destructible icicle pillar.
        var tagGo = new GameObject("PillarLabel");
        tagGo.transform.SetParent(enemy.transform, false);
        tagGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
        var tmp = tagGo.AddComponent<TextMeshPro>();
        tmp.font = SurvivorUIFont.Resolve(null);
        tmp.text = "고드름 파괴!";
        tmp.fontSize = 3.4f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(1f, 0.88f, 0.25f, 1f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(4f, 0.8f);
        tmp.GetComponent<MeshRenderer>().sortingOrder = 35;

        if (active.Count == 0)
            ExpeditionHUD.ShowAlert("고드름 기둥 소환! 8초 안에 파괴하세요!", 2.4f, new Color(1f, 0.62f, 0.22f, 1f));

        var hazard = enemy.gameObject.AddComponent<IciclePillarHazard>();
        hazard.hostEnemy = enemy;
        hazard.hero = target;
        hazard.duration = Mathf.Max(4f, durationSec);
        hazard.blastRadius = blastRad;

        var ringGo = new GameObject("PillarBlastRing");
        ringGo.transform.SetParent(enemy.transform, false);
        ringGo.transform.localScale = Vector3.one * (blastRad * 2f);
        hazard.ringRenderer = ringGo.AddComponent<SpriteRenderer>();
        hazard.ringRenderer.sprite = SurvivorSprites.Ring();
        hazard.ringRenderer.color = new Color(1f, 0.30f, 0.45f, 0.52f);
        hazard.ringRenderer.sortingOrder = 1;

        var timerGo = new GameObject("PillarTimerRing");
        timerGo.transform.SetParent(enemy.transform, false);
        timerGo.transform.localScale = Vector3.one * 0.2f;
        hazard.innerRingRenderer = timerGo.AddComponent<SpriteRenderer>();
        hazard.innerRingRenderer.sprite = SurvivorSprites.Ring();
        hazard.innerRingRenderer.color = new Color(1f, 0.45f, 0.20f, 0.72f);
        hazard.innerRingRenderer.sortingOrder = 2;

        ClassShotEffect.ShowHitSpark(position, new Color(0.65f, 0.95f, 1f, 0.95f), 1.0f);
        active.Add(hazard);
    }

    private void OnDestroy()
    {
        active.Remove(this);
        if (!resolved && hostEnemy != null && !hostEnemy.IsAlive)
        {
            // Destroyed by player before timeout -> reward by cleansing 1 frost stack!
            resolved = true;
            PlayerFrostStatus.ReduceFrost(1);
            ClassShotEffect.ShowHitSpark(transform.position, new Color(0.62f, 0.96f, 1f, 1f), 1.25f);
            ExpeditionHUD.ShowAlert("고드름 파괴! 서리 스택 -1", 1.8f, new Color(0.50f, 1f, 0.78f, 1f));
        }
    }

    private void Update()
    {
        if (resolved) return;
        if (hostEnemy == null || !hostEnemy.IsAlive)
        {
            resolved = true;
            PlayerFrostStatus.ReduceFrost(1);
            ClassShotEffect.ShowHitSpark(transform.position, new Color(0.62f, 0.96f, 1f, 1f), 1.25f);
            ExpeditionHUD.ShowAlert("고드름 파괴! 서리 스택 -1", 1.8f, new Color(0.50f, 1f, 0.78f, 1f));
            return;
        }
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameplayBlocked) return;

        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / duration);

        if (innerRingRenderer != null)
        {
            innerRingRenderer.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, blastRadius * 2f, progress);
            innerRingRenderer.color = Color.Lerp(new Color(1f, 0.52f, 0.18f, 0.65f), new Color(1f, 0.12f, 0.28f, 0.95f), progress);
        }
        if (ringRenderer != null)
        {
            float pulse = progress > 0.72f ? (0.45f + 0.32f * Mathf.Abs(Mathf.Sin(Time.time * 16f))) : 0.28f;
            ringRenderer.color = progress > 0.72f
                ? new Color(1f, 0.42f, 0.48f, pulse)
                : new Color(1f, 0.28f, 0.42f, 0.55f);
        }

        if (elapsed >= duration)
        {
            resolved = true;
            ExplodedCount++;
            // Time expired: frostbite explosion!
            ClassShotEffect.ShowHitSpark(transform.position, new Color(0.48f, 0.92f, 1f, 1f), 2.1f);
            CameraFollow2D.Shake(0.14f, 0.14f);
            if (hero != null && hero.CurrentHealth > 0 && Vector2.Distance(hero.FootPosition, transform.position) <= blastRadius)
            {
                hero.TakeDamage(2);
                PlayerFrostStatus.ApplyFrost(hero, 2);
            }
            // Silently remove the pillar without granting frost-cleanse reward
            Destroy(gameObject);
        }
    }
}
