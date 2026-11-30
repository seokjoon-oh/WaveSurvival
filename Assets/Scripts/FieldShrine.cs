using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// High-stakes Megabonk-inspired interactive field shrines (Charge Shrine & Greed Shrine)
// with clear HUD alert/explanation/direction indicator, world-space remaining timer, + Boss Treasure Chest.
public sealed class FieldShrine : MonoBehaviour
{
    public enum Kind { Charge, Greed }
    private Kind kind;
    private PlayerHealth hero;
    private PlayerExperience xp;
    private CombatTelegraph ring;
    private SpriteRenderer pillar;
    private TextMeshPro worldTimer;
    private float chargeTime, requiredTime, radius, lifeRemaining = 30f;
    private float hazardTimer;
    private int lastDamageSeq;
    private bool activated, completed;
    private static readonly List<FieldShrine> active = new List<FieldShrine>();

    private GameObject hudRoot;
    private TMP_Text hudLabel;
    private string lastHudText;
    private string lastWorldText;

    public static void ClearAll()
    {
        for (int i = active.Count - 1; i >= 0; i--)
            if (active[i] != null) Destroy(active[i].gameObject);
        active.Clear();
    }

    public static void TrySpawn(Transform player, int region)
    {
        if (player == null) return;
        ClearAll();
        Vector2 playerPos = player.position;
        Vector2 spot = playerPos;
        bool found = false;
        Vector2 min, max;
        if (ArenaFloorVisual.Active != null)
        {
            min = ArenaFloorVisual.Active.WalkMin + Vector2.one * 2.2f;
            max = ArenaFloorVisual.Active.WalkMax - Vector2.one * 2.2f;
        }
        else if (WorldBounds2D.Active != null)
        {
            min = WorldBounds2D.Active.Min + Vector2.one * 3.0f;
            max = WorldBounds2D.Active.Max - Vector2.one * 3.0f;
        }
        else
        {
            min = playerPos - new Vector2(18f, 12f);
            max = playerPos + new Vector2(18f, 12f);
        }
        // Pick a random free location across the entire map, preferring spots at least 8.5u from the player.
        for (int i = 0; i < 48; i++)
        {
            Vector2 cand = new Vector2(Random.Range(min.x, max.x), Random.Range(min.y, max.y));
            if (i < 32 && Vector2.Distance(cand, playerPos) < 8.5f) continue;
            if (TerrainCollision.IsFree(cand, 1.75f)) { spot = cand; found = true; break; }
        }
        if (!found) return;

        var go = new GameObject("Field Shrine");
        go.transform.position = spot;
        var shrine = go.AddComponent<FieldShrine>();
        shrine.kind = Random.value < 0.55f ? Kind.Charge : Kind.Greed;
        shrine.requiredTime = shrine.kind == Kind.Charge ? 3.5f : 3.0f;
        shrine.radius = shrine.kind == Kind.Charge ? 3.6f : 3.3f;
        shrine.hero = player.GetComponent<PlayerHealth>();
        shrine.xp = player.GetComponent<PlayerExperience>();
        shrine.lastDamageSeq = shrine.hero != null ? shrine.hero.DamageSequence : 0;
        shrine.hazardTimer = 1.3f;

        Color col = shrine.kind == Kind.Charge ? new Color(1f, 0.85f, 0.30f, 0.9f) : new Color(1f, 0.24f, 0.34f, 0.95f);
        shrine.ring = CombatTelegraph.WarningSector(spot, Vector2.right, shrine.radius, 360f, col);
        shrine.pillar = go.AddComponent<SpriteRenderer>();
        shrine.pillar.sprite = ExpeditionArt.Cell("EmberHuntersAtlas", 2, 2, 1, 1, 1.4f);
        shrine.pillar.color = col;
        shrine.pillar.sortingOrder = 10;
        shrine.BuildWorldTimer(col);
        shrine.BuildHUD(col);
        active.Add(shrine);
    }

    private void BuildWorldTimer(Color accent)
    {
        var labelGo = new GameObject("Shrine Timer Label");
        labelGo.transform.SetParent(transform, false);
        labelGo.transform.localPosition = new Vector3(0f, 1.32f, 0f);
        worldTimer = labelGo.AddComponent<TextMeshPro>();
        worldTimer.font = SurvivorUIFont.Resolve(null);
        worldTimer.fontSize = 3.2f;
        worldTimer.alignment = TextAlignmentOptions.Center;
        worldTimer.rectTransform.sizeDelta = new Vector2(4.2f, 1.1f);
        worldTimer.color = Color.Lerp(accent, Color.white, 0.35f);
        worldTimer.GetComponent<MeshRenderer>().sortingOrder = 35;
    }

    private void BuildHUD(Color accent)
    {
        hudRoot = new GameObject("Shrine Alert HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = hudRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 44;
        var scaler = hudRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        var panelGo = new GameObject("Shrine Banner", typeof(RectTransform));
        panelGo.transform.SetParent(hudRoot.transform, false);
        var r = (RectTransform)panelGo.transform;
        r.anchorMin = new Vector2(0.018f, 0.72f);
        r.anchorMax = new Vector2(0.275f, 0.825f);
        r.offsetMin = r.offsetMax = Vector2.zero;
        var bg = panelGo.AddComponent<Image>();
        bg.raycastTarget = false;
        Color tint = kind == Kind.Charge ? new Color(0.18f, 0.14f, 0.08f, 0.92f) : new Color(0.22f, 0.08f, 0.10f, 0.92f);
        SurvivorUITheme.ApplyPanel(bg, tint);

        var textGo = new GameObject("Label", typeof(RectTransform));
        textGo.transform.SetParent(panelGo.transform, false);
        var tr = (RectTransform)textGo.transform;
        tr.anchorMin = new Vector2(0.03f, 0.06f);
        tr.anchorMax = new Vector2(0.97f, 0.94f);
        tr.offsetMin = tr.offsetMax = Vector2.zero;
        hudLabel = textGo.AddComponent<TextMeshProUGUI>();
        hudLabel.font = SurvivorUIFont.Resolve(null);
        hudLabel.fontSize = 15;
        hudLabel.enableAutoSizing = true;
        hudLabel.fontSizeMin = 12;
        hudLabel.fontSizeMax = 15;
        hudLabel.alignment = TextAlignmentOptions.Center;
        hudLabel.raycastTarget = false;
        SurvivorUITheme.ApplyTextShadow(hudLabel);
        MobileSafeArea.Attach(canvas);
    }

    private static string DirectionArrow(Vector2 from, Vector2 to)
    {
        Vector2 d = to - from;
        if (d.sqrMagnitude < 2.25f) return "●";
        float deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        if (deg < 0f) deg += 360f;
        if (deg >= 337.5f || deg < 22.5f) return "→";
        if (deg < 67.5f) return "↗";
        if (deg < 112.5f) return "↑";
        if (deg < 157.5f) return "↖";
        if (deg < 202.5f) return "←";
        if (deg < 247.5f) return "↙";
        if (deg < 292.5f) return "↓";
        return "↘";
    }

    private void OnActivatedAmbush()
    {
        if (WaveSpawner.Active == null) return;
        int reg = WaveSpawner.Active.RegionIndex;
        if (kind == Kind.Charge)
        {
            char chaser = reg == 1 ? 'V' : 'D';
            for (int i = 0; i < 2; i++) WaveSpawner.Active.SpawnBossMinion(chaser, transform.position);
            KnightRecoveryEffect.Show(hero.transform, 1, "성소 기습!");
        }
        else
        {
            WaveSpawner.Active.SpawnBossMinion('E', transform.position);
            WaveSpawner.Active.SpawnBossMinion(reg == 1 ? 'V' : 'F', transform.position);
            KnightRecoveryEffect.Show(hero.transform, 1, "탐욕의 시련 시작!");
        }
        CameraFollow2D.Shake(0.10f, 0.10f);
    }

    private void UpdateHUD(bool inside)
    {
        if (hudRoot == null || hudLabel == null || hero == null) return;
        var gm = GameManager.Instance;
        bool visible = gm == null || !gm.IsGameplayBlocked;
        if (hudRoot.activeSelf != visible) hudRoot.SetActive(visible);
        if (!visible) return;

        string arrow = DirectionArrow(hero.transform.position, transform.position);
        string title = kind == Kind.Charge ? "<color=#FFD27D>충전의 성소</color>" : "<color=#FF7888>탐욕의 성소</color>";
        string shortName = kind == Kind.Charge ? "충전의 성소" : "탐욕의 성소";
        string next;
        string worldNext;
        if (!activated)
        {
            int remainSec = Mathf.Max(1, Mathf.CeilToInt(lifeRemaining));
            string desc = kind == Kind.Charge
                ? "원 안에서 3.5초 버티기 → 추가 강화 1회"
                : "정예 기습 + 3.0초 버티기 → 2배 강화 보상 + 경험치";
            next = $"{title} 등장 {arrow}  <b>{remainSec}초 남음</b>\n<size=85%>{desc}</size>";
            worldNext = remainSec <= 6
                ? $"<color=#FF8877>{shortName}\n{remainSec}초 남음</color>"
                : $"{shortName}\n{remainSec}초";
        }
        else
        {
            float remainCharge = Mathf.Max(0f, requiredTime - chargeTime);
            string state = inside ? "충전 중!" : "<color=#FF9966>원 밖 · 감소 중!</color>";
            next = $"{title} {state}  <b>남은 {remainCharge:0.0}초</b> {arrow}\n<size=85%>피격 시 -10% · 발밑 폭발 회피</size>";
            worldNext = inside
                ? $"<b>남은 {remainCharge:0.0}초</b>"
                : $"<color=#FF8866>원 밖! {remainCharge:0.0}초</color>";
        }
        if (lastHudText != next) { hudLabel.text = next; lastHudText = next; }
        if (worldTimer != null && lastWorldText != worldNext) { worldTimer.text = worldNext; lastWorldText = worldNext; }
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (completed || (gm != null && gm.IsGameOver)) { Destroy(gameObject); return; }
        if (gm != null && gm.IsGameplayBlocked) { UpdateHUD(false); return; }
        if (hero == null || hero.CurrentHealth <= 0) return;

        if (!activated)
        {
            lifeRemaining -= Time.deltaTime;
            if (lifeRemaining <= 0f) { Destroy(gameObject); return; }
        }

        bool inside = Vector2.Distance(hero.transform.position, transform.position) <= radius + 0.35f;
        if (inside)
        {
            if (!activated)
            {
                activated = true;
                OnActivatedAmbush();
            }
            chargeTime += Time.deltaTime;

            if (hero.DamageSequence != lastDamageSeq)
            {
                lastDamageSeq = hero.DamageSequence;
                chargeTime = Mathf.Max(0f, chargeTime - requiredTime * 0.10f);
                KnightRecoveryEffect.Show(hero.transform, 1, "충전 방해!");
            }

            hazardTimer -= Time.deltaTime;
            if (hazardTimer <= 0f)
            {
                hazardTimer = kind == Kind.Greed ? 2.2f : 2.6f;
                DeathNovaHazard.Spawn(hero.transform.position, 0.80f, 1.05f, hero);
            }
        }
        else
        {
            lastDamageSeq = hero.DamageSequence;
            chargeTime = Mathf.Max(0f, chargeTime - Time.deltaTime * 0.55f);
        }

        if (ring != null) ring.SetProgress(Mathf.Clamp01(chargeTime / requiredTime));
        UpdateHUD(inside);

        if (chargeTime >= requiredTime)
        {
            completed = true;
            CombatFeedbackFX.ShowLightPillar(transform.position, kind == Kind.Charge ? new Color(1f, 0.88f, 0.32f, 0.95f) : new Color(1f, 0.32f, 0.52f, 0.95f), true);
            if (kind == Kind.Charge)
            {
                if (xp != null) xp.GrantReward("충전의 성소", 1);
                KnightRecoveryEffect.Show(hero.transform, 1, "충전의 성소 완료!");
                ClassShotEffect.ShowExplosion(transform.position, 3.0f, new Color(1f, 0.88f, 0.35f, 0.9f));
            }
            else
            {
                if (xp != null)
                {
                    xp.AddExperience(15);
                    xp.GrantReward("탐욕의 성소", 2);
                }
                KnightRecoveryEffect.Show(hero.transform, 2, "탐욕의 성소 (2배 보상)!");
                ClassShotEffect.ShowExplosion(transform.position, 3.6f, new Color(1f, 0.28f, 0.38f, 0.95f));
            }
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        active.Remove(this);
        if (ring != null) ring.Release();
        if (hudRoot != null) Destroy(hudRoot);
    }
}

// Vampire Survivors-style golden treasure chest dropped by defeated bosses (1x / 3x / 5x jackpot feel).
public sealed class BossTreasureChest : MonoBehaviour
{
    private PlayerHealth hero;
    private PlayerExperience xp;
    private float age;
    private bool opened;
    private Transform visual;
    private static Sprite square;
    private static readonly List<BossTreasureChest> activeChests = new List<BossTreasureChest>();
    public static bool HasActive
    {
        get
        {
            for (int i = activeChests.Count - 1; i >= 0; i--)
                if (activeChests[i] == null) activeChests.RemoveAt(i);
            return activeChests.Count > 0;
        }
    }

    public static void Spawn(Vector3 position, PlayerHealth target, PlayerExperience experience)
    {
        if (target == null) return;
        var go = new GameObject("Boss Treasure Chest");
        go.transform.position = position;
        var chest = go.AddComponent<BossTreasureChest>();
        chest.hero = target;
        chest.xp = experience;
        if (square == null)
            square = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), Vector2.one * .5f, Texture2D.whiteTexture.width);

        chest.visual = new GameObject("Chest Art").transform;
        chest.visual.SetParent(go.transform, false);
        MakePiece(chest.visual, "Glow", new Vector2(1.05f, 0.95f), new Color(1f, 0.85f, 0.25f, 0.35f), 19, Vector2.zero);
        MakePiece(chest.visual, "Body", new Vector2(0.75f, 0.56f), new Color(0.55f, 0.32f, 0.10f, 1f), 20, Vector2.zero);
        MakePiece(chest.visual, "GoldBand", new Vector2(0.78f, 0.14f), new Color(1f, 0.84f, 0.22f, 1f), 21, new Vector2(0f, 0.08f));
        MakePiece(chest.visual, "Lock", new Vector2(0.16f, 0.20f), new Color(1f, 0.95f, 0.55f, 1f), 22, new Vector2(0f, 0.02f));
        var lblGo = new GameObject("Chest Label");
        lblGo.transform.SetParent(go.transform, false);
        lblGo.transform.localPosition = new Vector3(0f, 0.92f, 0f);
        var tmp = lblGo.AddComponent<TextMeshPro>();
        tmp.font = SurvivorUIFont.Resolve(null);
        tmp.fontSize = 3.0f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(4.5f, 0.8f);
        tmp.color = new Color(1f, 0.90f, 0.42f, 1f);
        tmp.text = "<b>보스 보물상자!</b>";
        tmp.GetComponent<MeshRenderer>().sortingOrder = 36;
        activeChests.Add(chest);
    }

    private void OnDestroy() { activeChests.Remove(this); }

    private static void MakePiece(Transform parent, string name, Vector2 scale, Color color, int order, Vector2 offset)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        go.transform.localPosition = offset;
        var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = square; sr.color = color; sr.sortingOrder = order;
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (opened || hero == null || hero.CurrentHealth <= 0 || (gm != null && gm.IsGameOver)) { Destroy(gameObject); return; }
        if (gm != null && gm.IsGameplayBlocked) return;
        age += Time.deltaTime;
        if (visual != null) visual.localPosition = Vector3.up * (0.12f + Mathf.Sin(age * 4f) * 0.06f);

        if (Vector2.Distance(hero.transform.position, transform.position) <= 1.15f)
        {
            opened = true;
            float roll = Random.value;
            if (roll < 0.15f)
            {
                hero.Heal(2);
                if (xp != null) { xp.AddExperience(25); xp.GrantReward("황금 상자 대박!", 1); }
                KnightRecoveryEffect.Show(hero.transform, 3, "황금 상자 대박!");
                ClassShotEffect.ShowExplosion(transform.position, 4.5f, new Color(1f, 0.9f, 0.25f, 0.95f));
                CameraFollow2D.Shake(0.16f, 0.15f);
            }
            else if (roll < 0.50f)
            {
                hero.Heal(1);
                if (xp != null) xp.AddExperience(18);
                KnightRecoveryEffect.Show(hero.transform, 1, "보물상자: 체력+1 · 경험치!");
                ClassShotEffect.ShowExplosion(transform.position, 3.2f, new Color(1f, 0.82f, 0.30f, 0.9f));
            }
            else
            {
                if (xp != null) xp.AddExperience(15);
                KnightRecoveryEffect.Show(hero.transform, 1, "보물상자: 경험치 보너스!");
                ClassShotEffect.ShowExplosion(transform.position, 2.5f, new Color(1f, 0.82f, 0.30f, 0.85f));
            }
            Destroy(gameObject);
        }
    }
}
