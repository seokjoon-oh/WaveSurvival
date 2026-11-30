using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum RiftRelicKind
{
    VampiricRing,
    CorpseBomb,
    FrostCloak,
    WarBanner,
    WindBoots,
    ArcaneHeart
}

// Boss / Midboss 3-choice Rift Relic system for distinct run-to-run build variety.
public sealed class RiftRelicSystem : MonoBehaviour
{
    private static RiftRelicSystem instance;
    private static readonly HashSet<RiftRelicKind> owned = new HashSet<RiftRelicKind>();
    private static readonly List<EnemyChase> scratch = new List<EnemyChase>(32);
    private static int vampKillCounter;
    private static float vampReadyAt;
    private static float frostCloakReadyAt;

    public static bool IsOpen => instance != null && instance.modal != null && instance.modal.activeSelf;
    public static bool Has(RiftRelicKind kind) => owned.Contains(kind);
    public static bool AllOwned => owned.Count >= 6;

    public static void ResetForRun()
    {
        owned.Clear();
        vampKillCounter = 0;
        vampReadyAt = 0f;
        frostCloakReadyAt = 0f;
        if (instance != null && instance.modal != null) instance.modal.SetActive(false);
    }

    public static string NameOf(RiftRelicKind kind)
    {
        switch (kind)
        {
            case RiftRelicKind.VampiricRing: return "흡혈의 반지";
            case RiftRelicKind.CorpseBomb: return "폭약 주머니";
            case RiftRelicKind.FrostCloak: return "서리 망토";
            case RiftRelicKind.WarBanner: return "전투의 문장";
            case RiftRelicKind.WindBoots: return "신속의 장화";
            default: return "마력의 심장";
        }
    }

    public static string DescOf(RiftRelicKind kind)
    {
        switch (kind)
        {
            case RiftRelicKind.VampiricRing: return "적 85마리 처치마다\n체력 +1 회복 (쿨 6초)";
            case RiftRelicKind.CorpseBomb: return "적 처치 시 18% 확률로\n시체 폭발 (광역 피해)";
            case RiftRelicKind.FrostCloak: return "피격 시 주변 적 강한 밀치기\n+ 2.5초 빙결 (쿨 10초)";
            case RiftRelicKind.WarBanner: return "보스 · 중간보스 · 정예 대상\n모든 피해 +25%";
            case RiftRelicKind.WindBoots: return "이동속도 +0.75\n공격속도 +12% 즉시 강화";
            default: return "궁극기 충전 효율 +30%\n경험치 획득 +15% 즉시 강화";
        }
    }

    public static string SummaryText()
    {
        if (owned.Count == 0) return "";
        var names = new List<string>(owned.Count);
        foreach (var k in owned) names.Add(NameOf(k));
        return string.Join(" · ", names);
    }

    public static void OnEnemyKilled(EnemyChase foe, PlayerHealth hero)
    {
        if (foe == null) return;
        if (Has(RiftRelicKind.VampiricRing) && hero != null && hero.CurrentHealth > 0)
        {
            vampKillCounter++;
            if (vampKillCounter >= 85 && Time.time >= vampReadyAt)
            {
                vampKillCounter = 0;
                if (hero.CurrentHealth < hero.MaxHealth)
                {
                    vampReadyAt = Time.time + 6f;
                    hero.Heal(1);
                    KnightRecoveryEffect.Show(hero.transform, 1, "흡혈의 반지 +1");
                }
            }
        }
        if (Has(RiftRelicKind.CorpseBomb) && Random.value < 0.18f)
        {
            Vector3 pos = foe.transform.position;
            int blastDmg = Mathf.Max(200, Mathf.CeilToInt(foe.MaxHealth * 0.35f));
            ClassShotEffect.ShowExplosion(pos, 2.4f, new Color(1f, 0.48f, 0.14f, 0.90f));
            EnemySpatialGrid.QueryCircle(pos, 2.4f, scratch);
            for (int i = 0; i < scratch.Count; i++)
            {
                var other = scratch[i];
                if (other == null || other == foe || !other.IsAlive) continue;
                other.TakeDamage(blastDmg, 0, DamageVisualKind.Heavy);
            }
        }
    }

    public static void OnPlayerDamaged(PlayerHealth hero)
    {
        if (hero == null || !Has(RiftRelicKind.FrostCloak) || Time.time < frostCloakReadyAt) return;
        frostCloakReadyAt = Time.time + 10f;
        FieldPowerupState.TriggerFreeze(2.5f);
        ClassShotEffect.ShowExplosion(hero.transform.position, 4.2f, new Color(0.42f, 0.92f, 1f, 0.92f));
        EnemySpatialGrid.QueryCircle(hero.transform.position, 4.2f, scratch);
        for (int i = 0; i < scratch.Count; i++)
        {
            var foe = scratch[i];
            if (foe == null || !foe.IsAlive) continue;
            Vector2 away = (Vector2)(foe.transform.position - hero.transform.position);
            if (away.sqrMagnitude < 0.001f) away = Vector2.up;
            foe.ApplyKnockback(away.normalized, 6.2f, 0.14f);
        }
        KnightRecoveryEffect.Show(hero.transform, 1, "서리 망토 발동!");
    }

    public static bool TryOpenOffer(Transform playerTransform)
    {
        if (AllOwned || playerTransform == null) return false;
        if (instance == null)
        {
            var go = new GameObject("Rift Relic System");
            instance = go.AddComponent<RiftRelicSystem>();
            instance.BuildUI();
        }
        instance.Open(playerTransform);
        return true;
    }

    private GameObject modal;
    private readonly Button[] buttons = new Button[3];
    private readonly TMP_Text[] labels = new TMP_Text[3];
    private readonly List<RiftRelicKind> offered = new List<RiftRelicKind>(3);
    private Transform playerRef;

    private void BuildUI()
    {
        var font = SurvivorUIFont.Resolve(null);
        var canvasGo = new GameObject("Relic Modal Canvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 62;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        var root = MakeRect("Relic Backdrop", canvasGo.transform, Vector2.zero, Vector2.one);
        modal = root.gameObject;
        var bg = root.gameObject.AddComponent<Image>();
        bg.color = new Color(0.02f, 0.02f, 0.04f, 0.86f);

        var title = MakeText(MakeRect("Title", root, new Vector2(0.10f, 0.77f), new Vector2(0.90f, 0.90f)), font, 36, TextAlignmentOptions.Center);
        title.text = "<color=#FFD27D><b>균열 유물 획득</b></color>\n<size=20><color=#D8CFC0>보스 처치 보상 · 1종 선택 (1 / 2 / 3)</color></size>";

        for (int i = 0; i < 3; i++)
        {
            float left = 0.11f + i * 0.27f;
            var card = MakeRect("Relic Card " + (i + 1), root, new Vector2(left, 0.26f), new Vector2(left + 0.24f, 0.72f));
            var img = card.gameObject.AddComponent<Image>();
            SurvivorUITheme.ApplyCard(img, SurvivorUITheme.CardEvolve);
            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            int idx = i;
            btn.onClick.AddListener(() => Pick(idx));
            buttons[i] = btn;
            labels[i] = MakeText(MakeRect("Text", card, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f)), font, 22, TextAlignmentOptions.Center);
        }
        MobileSafeArea.Attach(canvas);
        modal.SetActive(false);
    }

    private void Open(Transform playerTransform)
    {
        playerRef = playerTransform;
        offered.Clear();
        var pool = new List<RiftRelicKind>();
        for (int i = 0; i < 6; i++)
        {
            var k = (RiftRelicKind)i;
            if (!owned.Contains(k)) pool.Add(k);
        }
        while (offered.Count < 3 && pool.Count > 0)
        {
            int r = Random.Range(0, pool.Count);
            offered.Add(pool[r]);
            pool.RemoveAt(r);
        }
        for (int i = 0; i < 3; i++)
        {
            bool vis = i < offered.Count;
            buttons[i].gameObject.SetActive(vis);
            if (vis)
            {
                var k = offered[i];
                labels[i].text = $"<b>{i + 1}. {NameOf(k)}</b>\n<color=#FFD27D>[균열 유물]</color>\n\n{DescOf(k)}";
            }
        }
        modal.SetActive(true);
        if (GameManager.Instance != null) Time.timeScale = 0f;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void Pick(int index)
    {
        if (modal == null || !modal.activeSelf || index < 0 || index >= offered.Count) return;
        var chosen = offered[index];
        owned.Add(chosen);
        EvolutionCodex.UnlockRelic(chosen);
        ApplyImmediate(chosen);
        CombatFeedbackFX.PlayRelicChime();
        modal.SetActive(false);
        if (GameManager.Instance != null) GameManager.Instance.BeginUpgradeResume();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void ApplyImmediate(RiftRelicKind kind)
    {
        if (playerRef == null) return;
        if (kind == RiftRelicKind.WindBoots)
        {
            var mv = playerRef.GetComponent<PlayerMovement>();
            if (mv != null) mv.IncreaseMoveSpeed(0.75f);
            var att = playerRef.GetComponent<PlayerAutoAttack>();
            if (att != null) att.ImproveAttackSpeed(0.12f);
        }
        else if (kind == RiftRelicKind.ArcaneHeart)
        {
            var att = playerRef.GetComponent<PlayerAutoAttack>();
            if (att != null && att.Skills != null) { att.Skills.ImproveChargeRate(); att.Skills.ImproveChargeRate(); }
            var xp = playerRef.GetComponent<PlayerExperience>();
            if (xp != null) xp.IncreaseExperienceBonus(15);
        }
        KnightRecoveryEffect.Show(playerRef, 1, $"유물 획득: {NameOf(kind)}!");
    }

    private void Update()
    {
        if (modal == null || !modal.activeSelf) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) { modal.SetActive(false); return; }
        if (SurvivorInput.GetKeyDown(KeyCode.Alpha1)) Pick(0);
        else if (SurvivorInput.GetKeyDown(KeyCode.Alpha2)) Pick(1);
        else if (SurvivorInput.GetKeyDown(KeyCode.Alpha3)) Pick(2);
    }

    private static RectTransform MakeRect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    private static TMP_Text MakeText(RectTransform rect, TMP_FontAsset font, float size, TextAlignmentOptions align)
    {
        var t = rect.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font; t.fontSize = size; t.alignment = align;
        t.color = Color.white; t.textWrappingMode = TextWrappingModes.Normal;
        t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = size;
        return t;
    }

    private void OnDestroy() { if (instance == this) instance = null; }
}
