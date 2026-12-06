using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Phase 156: Minimal, understated dark-fantasy boss intro title banner (no gameplay freeze, no neon clutter).
public sealed class BossIntroBanner : MonoBehaviour
{
    private static BossIntroBanner instance;
    private CanvasGroup group;
    private RectTransform bandRect;
    private TMP_Text titleLabel;
    private TMP_Text subLabel;
    private float elapsed, totalDuration;
    private bool showing;

    public static void Show(char role, int region, bool isEndless)
    {
        if (role != 'B' && role != 'M') return;
        string title, sub;
        if (isEndless)
        {
            title = role == 'M' ? "공허의 심판자" : "공허의 군주 아자르";
            sub = role == 'M' ? "공허의 무한 균열 · 중간 보스" : "말릭서스의 잔영 · 공허의 무한 균열";
        }
        else if (region == 0)
        {
            title = role == 'M' ? "성채의 파수꾼" : "이끼 낀 성채의 수호자 그란딘";
            sub = role == 'M' ? "1지역 중간 보스" : "타락한 선대 용사 · 1지역 최종 보스";
        }
        else if (region == 1)
        {
            title = role == 'M' ? "잿불의 집행자" : "화염군주 발락";
            sub = role == 'M' ? "2지역 중간 보스" : "봉인을 찢은 화염 · 2지역 최종 보스";
        }
        else
        {
            title = role == 'M' ? "빙하의 방패기사" : "온기를 약탈하는 자 브로키스";
            sub = role == 'M' ? "3지역 중간 보스" : "희망의 불씨를 끄려는 자 · 3지역 최종 보스";
        }
        ShowCustom(title, sub);
    }

    public static void ShowLastWords(int region)
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;
        string speaker, quote;
        if (region == 0)
        {
            speaker = "이끼 낀 성채의 수호자 그란딘";
            quote = "\"…하이덴, 네가 남긴 불씨가 여기까지 왔구나.\"";
        }
        else if (region == 1)
        {
            speaker = "화염군주 발락";
            quote = "\"크윽… 봉인 너머의 혹한은 막지 못할 것이다…\"";
        }
        else return; // Stage 3 Brokis flows straight into the full-screen Ending Cutscene without overlap.

        ShowCustom(quote, speaker, 3.1f, 22, true);
    }

    public static void ShowCustom(string bossTitle, string subtitle, float duration = 2.6f, int maxFontSize = 30, bool bottomSubtitle = false)
    {
        var inst = Ensure();
        if (inst == null) return;
        if (inst.bandRect != null)
        {
            inst.bandRect.anchorMin = bottomSubtitle ? new Vector2(0.16f, 0.165f) : new Vector2(0.18f, 0.58f);
            inst.bandRect.anchorMax = bottomSubtitle ? new Vector2(0.84f, 0.275f) : new Vector2(0.82f, 0.695f);
        }
        inst.titleLabel.fontSizeMax = maxFontSize;
        inst.titleLabel.text = bossTitle;
        inst.subLabel.text = subtitle;
        inst.elapsed = 0f;
        inst.totalDuration = duration;
        inst.showing = true;
        inst.group.alpha = 0f;
        inst.gameObject.SetActive(true);
    }

    private static BossIntroBanner Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject("Boss Intro Banner", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        instance = go.AddComponent<BossIntroBanner>();
        instance.group = go.GetComponent<CanvasGroup>();
        instance.group.blocksRaycasts = false;
        instance.group.interactable = false;
        instance.BuildUI(go.transform);
        return instance;
    }

    private void BuildUI(Transform parent)
    {
        var font = SurvivorUIFont.Resolve(null);

        // Thin dark translucent band across upper-center
        var band = new GameObject("Band", typeof(RectTransform), typeof(Image));
        band.transform.SetParent(parent, false);
        bandRect = (RectTransform)band.transform;
        bandRect.anchorMin = new Vector2(0.18f, 0.58f);
        bandRect.anchorMax = new Vector2(0.82f, 0.695f);
        bandRect.offsetMin = bandRect.offsetMax = Vector2.zero;
        var bImg = band.GetComponent<Image>();
        bImg.color = new Color(0.03f, 0.035f, 0.055f, 0.76f);
        bImg.raycastTarget = false;

        // 1px hairline gold rule at bottom of band
        var rule = new GameObject("Rule", typeof(RectTransform), typeof(Image));
        rule.transform.SetParent(band.transform, false);
        var rr = (RectTransform)rule.transform;
        rr.anchorMin = new Vector2(0.08f, 0.04f);
        rr.anchorMax = new Vector2(0.92f, 0.065f);
        rr.offsetMin = rr.offsetMax = Vector2.zero;
        var rImg = rule.GetComponent<Image>();
        rImg.color = new Color(0.84f, 0.70f, 0.36f, 0.80f);
        rImg.raycastTarget = false;

        // Subtitle (small muted gold-gray)
        var subGo = new GameObject("Sub", typeof(RectTransform));
        subGo.transform.SetParent(band.transform, false);
        var sr = (RectTransform)subGo.transform;
        sr.anchorMin = new Vector2(0.05f, 0.62f);
        sr.anchorMax = new Vector2(0.95f, 0.94f);
        sr.offsetMin = sr.offsetMax = Vector2.zero;
        subLabel = subGo.AddComponent<TextMeshProUGUI>();
        subLabel.font = font;
        subLabel.fontSize = 15;
        subLabel.alignment = TextAlignmentOptions.Center;
        subLabel.color = new Color(0.80f, 0.76f, 0.68f, 1f);
        subLabel.raycastTarget = false;

        // Boss Name (clean serif/display weight in warm gold-ivory)
        var titleGo = new GameObject("Title", typeof(RectTransform));
        titleGo.transform.SetParent(band.transform, false);
        var tr = (RectTransform)titleGo.transform;
        tr.anchorMin = new Vector2(0.05f, 0.12f);
        tr.anchorMax = new Vector2(0.95f, 0.66f);
        tr.offsetMin = tr.offsetMax = Vector2.zero;
        titleLabel = titleGo.AddComponent<TextMeshProUGUI>();
        titleLabel.font = font;
        titleLabel.enableAutoSizing = true;
        titleLabel.fontSizeMin = 15;
        titleLabel.fontSizeMax = 30;
        titleLabel.fontSize = 30;
        titleLabel.fontStyle = FontStyles.Bold;
        titleLabel.alignment = TextAlignmentOptions.Center;
        titleLabel.color = new Color(0.98f, 0.90f, 0.68f, 1f);
        titleLabel.raycastTarget = false;
        SurvivorUITheme.ApplyTextShadow(titleLabel);
    }

    private void Update()
    {
        if (!showing) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            showing = false;
            group.alpha = 0f;
            return;
        }
        elapsed += Time.unscaledDeltaTime;
        float a;
        if (elapsed < 0.35f) a = elapsed / 0.35f;
        else if (elapsed < totalDuration - 0.55f) a = 1f;
        else a = Mathf.Clamp01((totalDuration - elapsed) / 0.55f);

        group.alpha = a;
        if (elapsed >= totalDuration)
        {
            showing = false;
            group.alpha = 0f;
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
