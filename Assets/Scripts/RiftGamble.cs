using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Optional, once-per-run acquisition. One immutable result per wave, never permanent stat mutation.
[DisallowMultipleComponent]
public sealed class RiftGamble : MonoBehaviour
{
    public static RiftGamble Active { get; private set; }
    public bool Owned { get; private set; }
    public bool HasResult { get; private set; }
    public int Result { get; private set; } // 0 jackpot, 1 normal, 2 misfortune
    public int Contract { get; private set; }
    private int rolledWave = -1;
    private bool revealing;
    private GameObject canvasRoot, revealPanel, hud;
    private TMP_Text compact, revealText;
    private PlayerAutoAttack attack;
    private string lastCompactText;

    private static bool Applies => Active != null && Active.Owned && Active.HasResult;
    private static bool Positive => Applies && Active.Result != 2;
    private static bool Negative => Applies && Active.Result != 0;
    public static float DamageScale => Positive && Active.Contract == 0 ? 1.30f : Positive && Active.Contract == 5 ? 1.20f : Negative && (Active.Contract == 1 || Active.Contract == 4) ? .85f : 1f;
    public static float AttackRateScale => Positive && Active.Contract == 1 ? 1.35f : Negative && Active.Contract == 2 ? .85f : Negative && Active.Contract == 3 ? .88f : 1f;
    public static float MoveScale => Positive && Active.Contract == 2 ? 1.25f : 1f;
    public static float SizeScale => Positive && Active.Contract == 3 ? 1.35f : Negative && Active.Contract == 5 ? .85f : 1f;
    public static float ExperienceScale => Positive && Active.Contract == 4 ? 1.35f : Negative && Active.Contract == 0 ? .85f : 1f;
    public static float CritBonus => 0f;
    public static float CritMultiplierBonus => 0f;
    public static int Outcome(float roll) => roll < .10f ? 0 : roll < .90f ? 1 : 2;
    public static string ContractName(int i) => new[] { "광전사의 계약", "폭주", "질풍", "거인의 힘", "탐구자의 계약", "응축된 힘" }[Mathf.Clamp(i, 0, 5)];
    private static string BonusText(int i) => new[] { "피해 +30%", "공속 +35%", "이속 +25%", "크기 +35%", "경험치 +35%", "피해 +20%" }[i];
    private static string PenaltyText(int i) => new[] { "경험치 -15%", "피해 -15%", "공속 -15%", "공속 -12%", "피해 -15%", "크기 -15%" }[i];
    public string StatusText => !Owned ? "미획득" : !HasResult ? "다음 웨이브 추첨 대기" :
        (Result == 0 ? "대성공" : Result == 2 ? "대실패" : "일반") + " · " + ContractName(Contract) + "\n" +
        (Result != 2 ? "<color=#91DBAC>" + BonusText(Contract) + "</color>" : "") +
        (Result == 1 ? " / " : "") + (Result != 0 ? "<color=#F0A29B>" + PenaltyText(Contract) + "</color>" : "");

    private void Awake() { Active = this; attack = GetComponent<PlayerAutoAttack>(); }
    public void Acquire() { Owned = true; } // Deliberately no immediate roll or reroll on acquisition.
    public void ResetForRun() { Owned = false; ClearWave(); rolledWave = -1; lastCompactText = null; }
    public void ClearWave() { HasResult = false; }

    public bool RollForWave(int key, float roll, int contract)
    {
        if (!Owned || rolledWave == key) return false;
        rolledWave = key; Contract = Mathf.Clamp(contract, 0, 5); Result = Outcome(roll); HasResult = true; return true;
    }

    public IEnumerator RevealForWave(int key)
    {
        if (!RollForWave(key, Random.value, Random.Range(0, 6))) yield break;
        if (Result == 0) AchievementSystem.Unlock("gamble_jackpot");
        var gm = GameManager.Instance; if (gm == null || gm.IsGameOver) yield break;
        revealing = true; gm.SetRiftReveal(true);
        if (revealPanel != null) { revealPanel.SetActive(true); revealText.text = "<size=34>균열의 도박</size>\n\n" + StatusText + "\n\n<size=16>이 웨이브 종료까지 적용 · 다시 뽑기 불가</size>"; }
        float time = 0;
        while (time < 1.4f && gm != null && !gm.IsGameOver) { time += Time.unscaledDeltaTime; yield return null; }
        revealing = false; if (revealPanel != null) revealPanel.SetActive(false);
        if (gm != null) gm.SetRiftReveal(false);
    }

    private void Start()
    {
        canvasRoot = new GameObject("Rift Gamble Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasRoot.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 65;
        var scaler = canvasRoot.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
        // Below the class/weapon count, not on the pause button or the centre wave label.
        var area = Rect("Compact Gamble", canvasRoot.transform, new Vector2(.67f, .866f), new Vector2(.875f, .912f)); hud = area.gameObject;
        var bg = area.gameObject.AddComponent<Image>(); SurvivorUITheme.ApplyPanel(bg, new Color(.10f, .07f, .16f, .74f)); bg.raycastTarget = false;
        compact = Text(Rect("Status", area, new Vector2(.03f, .04f), new Vector2(.97f, .96f)), 12);
        compact.enableAutoSizing = true; compact.fontSizeMin = 9; compact.fontSizeMax = 12;
        var reveal = Rect("Wave Contract Reveal", canvasRoot.transform, new Vector2(.29f, .32f), new Vector2(.71f, .69f)); revealPanel = reveal.gameObject;
        var panel = reveal.gameObject.AddComponent<Image>(); SurvivorUITheme.ApplyCard(panel, SurvivorUITheme.CardGamble); panel.raycastTarget = false;
        revealText = Text(Rect("Result", reveal, new Vector2(.04f, .04f), new Vector2(.96f, .96f)), 23);
        revealPanel.SetActive(false); hud.SetActive(false); MobileSafeArea.Attach(canvas);
    }

    private void LateUpdate()
    {
        if (hud == null) return; var gm = GameManager.Instance;
        bool combat = WaveSpawner.Active == null || WaveSpawner.Active.IsCombatActive;
        bool visible = Owned && HasResult && !revealing && combat && (gm == null || !gm.IsGameplayBlocked);
        if (hud.activeSelf != visible) hud.SetActive(visible);
        if (visible)
        {
            string next = "<color=#D7C2F8>도박</color> " +
                (Result != 2 ? "<color=#91DBAC>" + BonusText(Contract) + "</color>" : "") +
                (Result == 1 ? " / " : "") +
                (Result != 0 ? "<color=#F0A29B>" + PenaltyText(Contract) + "</color>" : "");
            if (lastCompactText != next) { compact.text = next; lastCompactText = next; }
        }
        if (gm != null && gm.IsGameOver) { ClearWave(); if (revealPanel != null) revealPanel.SetActive(false); }
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    { var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false); var r = (RectTransform)go.transform; r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
    private static TMP_Text Text(RectTransform rect, int size)
    { var t = rect.gameObject.AddComponent<TextMeshProUGUI>(); t.font = SurvivorUIFont.Resolve(null); t.fontSize = size; t.color = new Color(.94f, .90f, 1); t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false; return t; }
    private void OnDisable()
    {
        ClearWave(); if (canvasRoot != null) canvasRoot.SetActive(false);
        if (revealing && GameManager.Instance != null) GameManager.Instance.SetRiftReveal(false); revealing = false;
        if (Active == this) Active = null;
    }
    private void OnEnable() { Active = this; if (canvasRoot != null) canvasRoot.SetActive(true); }
    private void OnDestroy() { if (Active == this) Active = null; if (canvasRoot != null) Destroy(canvasRoot); }
}
