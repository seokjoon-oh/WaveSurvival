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
    ArcaneHeart,
    RicochetSigil,
    SplitCore,
    BladeWaveTome
}

// Boss / Midboss 3-choice Rift Relic system for distinct run-to-run build variety.
public sealed class RiftRelicSystem : MonoBehaviour
{
    private static RiftRelicSystem instance;
    private static readonly HashSet<RiftRelicKind> owned = new HashSet<RiftRelicKind>();
    private static readonly List<EnemyChase> scratch = new List<EnemyChase>(32);
    public const int TotalCount = 9;
    private static int vampKillCounter;
    private static float vampReadyAt;
    private static float frostCloakReadyAt;
    private static readonly float[] splitReadyAt = new float[5];
    private static readonly float[] bladeWaveReadyAt = new float[5];
    private static readonly int[] rangedWaveCounters = new int[5];
    private static float meleeRicochetReadyAt;
    private static int corpseBombDepth;

    public static bool IsOpen => instance != null && instance.modal != null && instance.modal.activeSelf;
    public static bool Has(RiftRelicKind kind) => owned.Contains(kind);
    public static bool AllOwned => owned.Count >= TotalCount;

    public static void ResetForRun()
    {
        owned.Clear();
        vampKillCounter = 0;
        vampReadyAt = 0f;
        frostCloakReadyAt = 0f;
        meleeRicochetReadyAt = 0f;
        for (int i = 0; i < 5; i++) { splitReadyAt[i] = 0f; bladeWaveReadyAt[i] = 0f; rangedWaveCounters[i] = 0; }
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
            case RiftRelicKind.ArcaneHeart: return "마력의 심장";
            case RiftRelicKind.RicochetSigil: return "도탄의 인장";
            case RiftRelicKind.SplitCore: return "분열의 핵";
            default: return "검기의 서";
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
            case RiftRelicKind.ArcaneHeart: return "궁극기 충전 효율 +30%\n경험치 획득 +15% 즉시 강화";
            case RiftRelicKind.RicochetSigil: return "명중 시 주변 적에게 1회 도탄 (55% 피해)\n근접 타격 시 주변 1명에게 파편 반사";
            case RiftRelicKind.SplitCore: return "적 명중 시 좌우 2갈래 파편탄 분열\n(42% 피해 · 슬롯별 0.32초 쿨)";
            default: return "근접 공격 시 전방 관통 검기 발사 (55% 피해)\n원거리 무기 4타마다 관통 충격파 발사";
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
        if (Has(RiftRelicKind.CorpseBomb) && corpseBombDepth < 3 && Random.value < 0.18f)
        {
            Vector3 pos = foe.transform.position;
            int blastDmg = (int)System.Math.Min(int.MaxValue, System.Math.Max(200L, (long)(foe.MaxHealth * 0.35d)));
            ClassShotEffect.ShowExplosion(pos, 2.4f, new Color(1f, 0.48f, 0.14f, 0.90f));
            var blastTargets = new List<EnemyChase>(16);
            EnemySpatialGrid.QueryCircle(pos, 2.4f, blastTargets);
            corpseBombDepth++;
            try
            {
                for (int i = 0; i < blastTargets.Count; i++)
                {
                    var other = blastTargets[i];
                    if (other == null || other == foe || !other.IsAlive) continue;
                    other.TakeDamage(blastDmg, 0, DamageVisualKind.Heavy);
                }
            }
            finally
            {
                corpseBombDepth--;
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

    public static void OnProjectileHit(EnemyChase hitEnemy, Vector2 hitPos, Vector2 dir, int baseDamage, int weaponSlot, bool isRelicSubShot)
    {
        if (isRelicSubShot || hitEnemy == null || baseDamage <= 0) return;
        int slotIdx = Mathf.Clamp(weaponSlot, 0, 4);
        if (Has(RiftRelicKind.RicochetSigil))
        {
            EnemyChase bounceTarget = FindNearestOther(hitPos, hitEnemy, 5.2f);
            if (bounceTarget != null)
            {
                int dmg = Mathf.Max(50, Mathf.CeilToInt(baseDamage * 0.55f));
                WeaponLightningTrace.Show(hitPos, bounceTarget.transform.position);
                bounceTarget.TakeDamage(dmg, 0, DamageVisualKind.Normal, weaponSlot);
                ClassShotEffect.ShowHitSpark(bounceTarget.transform.position, new Color(1f, 0.90f, 0.42f, 0.90f), 0.42f);
            }
        }
        if (Has(RiftRelicKind.SplitCore) && Time.time >= splitReadyAt[slotIdx])
        {
            splitReadyAt[slotIdx] = Time.time + 0.32f;
            Vector2 fwd = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            int splitDmg = Mathf.Max(40, Mathf.CeilToInt(baseDamage * 0.42f));
            Vector2 leftDir = Quaternion.Euler(0f, 0f, 38f) * (Vector3)fwd;
            Vector2 rightDir = Quaternion.Euler(0f, 0f, -38f) * (Vector3)fwd;
            Color shardCol = new Color(0.55f, 1f, 0.65f, 0.95f);
            PlayerAutoAttack.SpawnRelicSubBolt(hitPos + leftDir * 0.35f, leftDir, splitDmg, weaponSlot, shardCol, 1, 0, 0.78f, 1, 5.5f, 11.5f);
            PlayerAutoAttack.SpawnRelicSubBolt(hitPos + rightDir * 0.35f, rightDir, splitDmg, weaponSlot, shardCol, 1, 0, 0.78f, 1, 5.5f, 11.5f);
        }
    }

    public static void OnMeleeHit(EnemyChase hitEnemy, Vector2 playerPos, int baseDamage, int weaponSlot)
    {
        if (hitEnemy == null || baseDamage <= 0) return;
        Vector2 hitPos = hitEnemy.transform.position;
        int slotIdx = Mathf.Clamp(weaponSlot, 0, 4);
        if (Has(RiftRelicKind.RicochetSigil) && Time.time >= meleeRicochetReadyAt)
        {
            EnemyChase bounceTarget = FindNearestOther(hitPos, hitEnemy, 4.8f);
            if (bounceTarget != null)
            {
                meleeRicochetReadyAt = Time.time + 0.16f;
                int dmg = Mathf.Max(50, Mathf.CeilToInt(baseDamage * 0.45f));
                WeaponLightningTrace.Show(hitPos, bounceTarget.transform.position);
                bounceTarget.TakeDamage(dmg, 0, DamageVisualKind.Normal, weaponSlot);
                ClassShotEffect.ShowHitSpark(bounceTarget.transform.position, new Color(1f, 0.90f, 0.42f, 0.88f), 0.40f);
            }
        }
        if (Has(RiftRelicKind.SplitCore) && Time.time >= splitReadyAt[slotIdx])
        {
            splitReadyAt[slotIdx] = Time.time + 0.32f;
            Vector2 outDir = hitPos - playerPos;
            if (outDir.sqrMagnitude < 0.001f) outDir = Vector2.right;
            else outDir.Normalize();
            int splitDmg = Mathf.Max(40, Mathf.CeilToInt(baseDamage * 0.42f));
            Vector2 leftDir = Quaternion.Euler(0f, 0f, 34f) * (Vector3)outDir;
            Vector2 rightDir = Quaternion.Euler(0f, 0f, -34f) * (Vector3)outDir;
            Color shardCol = new Color(0.55f, 1f, 0.65f, 0.95f);
            PlayerAutoAttack.SpawnRelicSubBolt(hitPos + leftDir * 0.35f, leftDir, splitDmg, weaponSlot, shardCol, 1, 0, 0.78f, 1, 5.2f, 11.0f);
            PlayerAutoAttack.SpawnRelicSubBolt(hitPos + rightDir * 0.35f, rightDir, splitDmg, weaponSlot, shardCol, 1, 0, 0.78f, 1, 5.2f, 11.0f);
        }
    }

    public static void OnWeaponAttack(Transform playerTransform, Vector2 dir, EquippedWeapon weapon, int weaponSlot)
    {
        if (playerTransform == null || weapon == null || !Has(RiftRelicKind.BladeWaveTome)) return;
        int slotIdx = Mathf.Clamp(weaponSlot, 0, 4);
        Vector2 fwd = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
        if (weapon.Kind == SurvivorClassKind.Knight)
        {
            if (Time.time < bladeWaveReadyAt[slotIdx]) return;
            bladeWaveReadyAt[slotIdx] = Time.time + 0.30f;
            int waveDmg = Mathf.Max(60, Mathf.CeilToInt(weapon.Damage * 0.55f));
            PlayerAutoAttack.SpawnRelicSubBolt(playerTransform.position + (Vector3)(fwd * 0.55f), fwd, waveDmg, weaponSlot, new Color(0.62f, 0.90f, 1f, 0.95f), 2, 2, 1.15f, 4, 7.8f, 12.5f);
        }
        else
        {
            rangedWaveCounters[slotIdx]++;
            if (rangedWaveCounters[slotIdx] < 4 || Time.time < bladeWaveReadyAt[slotIdx]) return;
            rangedWaveCounters[slotIdx] = 0;
            bladeWaveReadyAt[slotIdx] = Time.time + 0.35f;
            int waveDmg = Mathf.Max(60, Mathf.CeilToInt(weapon.Damage * 0.65f));
            PlayerAutoAttack.SpawnRelicSubBolt(playerTransform.position + (Vector3)(fwd * 0.55f), fwd, waveDmg, weaponSlot, new Color(0.70f, 0.94f, 1f, 0.95f), 2, 2, 1.10f, 4, 8.2f, 13.0f);
        }
    }

    private static EnemyChase FindNearestOther(Vector2 origin, EnemyChase exclude, float maxDist)
    {
        EnemySpatialGrid.QueryCircle(origin, maxDist, scratch);
        EnemyChase best = null;
        float bestSqr = maxDist * maxDist;
        for (int i = 0; i < scratch.Count; i++)
        {
            var e = scratch[i];
            if (e == null || e == exclude || !e.IsAlive) continue;
            float sqr = ((Vector2)e.transform.position - origin).sqrMagnitude;
            if (sqr < bestSqr) { bestSqr = sqr; best = e; }
        }
        return best;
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
    private bool picking;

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
        picking = false;
        offered.Clear();
        for (int i = 0; i < buttons.Length; i++) if (buttons[i] != null) { buttons[i].interactable = true; buttons[i].transform.localScale = Vector3.one; }
        var pool = new List<RiftRelicKind>();
        for (int i = 0; i < TotalCount; i++)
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
        if (picking || modal == null || !modal.activeSelf || index < 0 || index >= offered.Count) return;
        picking = true;
        for (int i = 0; i < buttons.Length; i++) if (buttons[i] != null) buttons[i].interactable = false;
        StartCoroutine(FinishPickWithFeedback(index));
    }

    private System.Collections.IEnumerator FinishPickWithFeedback(int index)
    {
        var origColors = new Color[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i] != null && buttons[i].targetGraphic != null)
                origColors[i] = buttons[i].targetGraphic.color;

        const float duration = 0.18f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duration);
            float scale = p < 0.35f
                ? Mathf.Lerp(1f, 0.93f, p / 0.35f)
                : Mathf.Lerp(0.93f, 1.05f, (p - 0.35f) / 0.65f);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                var g = buttons[i].targetGraphic;
                if (i == index)
                {
                    buttons[i].transform.localScale = Vector3.one * scale;
                    if (g != null) g.color = Color.Lerp(origColors[i], new Color(1f, 0.92f, 0.56f, 1f), 0.72f);
                }
                else
                {
                    buttons[i].transform.localScale = Vector3.one * 0.97f;
                    if (g != null) g.color = Color.Lerp(origColors[i], new Color(0.08f, 0.08f, 0.10f, 1f), 0.58f);
                }
            }
            yield return null;
        }
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            buttons[i].transform.localScale = Vector3.one;
            if (buttons[i].targetGraphic != null) buttons[i].targetGraphic.color = origColors[i];
        }
        picking = false;
        if (modal == null || !modal.activeSelf || index < 0 || index >= offered.Count) yield break;
        var chosen = offered[index];
        owned.Add(chosen);
        EvolutionCodex.UnlockRelic(chosen);
        if (owned.Count >= 3) AchievementSystem.Unlock("relic_3");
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
