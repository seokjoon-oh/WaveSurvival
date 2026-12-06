using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class ControlsGuideUI
{
    public static void Build(Transform parent, TMP_FontAsset font, bool mobile)
    {
        var move = Box("Movement Guide", parent, new Vector2(.07f, .42f), new Vector2(.55f, .72f));
        var actions = Box("Action Guide", parent, new Vector2(.58f, .42f), new Vector2(.93f, .72f));
        Text(move, font, "이동", new Vector2(.05f, .84f), new Vector2(.95f, .98f), 24);
        if (mobile) TouchMovement(move, font);
        else KeyboardMovement(move, font);
        if (mobile)
        {
            Action(actions, font, "스킬", "게이지 100%일 때\n오른쪽 스킬 버튼", .64f);
            Action(actions, font, "일시정지", "오른쪽 위 버튼 터치", .36f);
            Action(actions, font, "카드", "직업·강화 카드 터치", .08f);
        }
        else
        {
            Action(actions, font, "Space", "준비 중 전투 시작", .76f);
            Action(actions, font, "R / 좌클릭", "게이지 100%일 때 직업 스킬", .52f);
            Action(actions, font, "P / ESC", "일시정지 / 계속하기 (전체화면 P)", .28f);
            Action(actions, font, "1~5", "직업 1~5 · 강화 1~3 · 서약 1~2", .04f);
        }

        // Concise 3-step progression guide for new players
        var guide = Box("Progression Guide", parent, new Vector2(.07f, .245f), new Vector2(.93f, .405f));
        var guideText = Rect("Guide Body", guide, new Vector2(.025f, .06f), new Vector2(.975f, .94f)).gameObject.AddComponent<TextMeshProUGUI>();
        guideText.font = font;
        guideText.fontSize = 15;
        guideText.fontSizeMin = 11;
        guideText.fontSizeMax = 15;
        guideText.enableAutoSizing = true;
        guideText.alignment = TextAlignmentOptions.MidlineLeft;
        guideText.raycastTarget = false;
        guideText.color = Color.white;
        guideText.text =
            "<color=#FFD27D><b>성장 핵심 가이드</b></color>  <size=86%><color=#B8C8D4>(가까운 적 자동 조준 · 최대 4슬롯 · 타 직업 무기 혼합 가능)</color></size>\n" +
            "<color=#7FFFA0><b>1. 시너지 진화 (24종 · 1+1→1)</b></color>  모든 기본 무기 2종씩 궁합 존재 · Lv.5+Lv.3 합체 진화 (빈 슬롯 1칸 생성 · 도감 참고)\n" +
            "<color=#FFD27D><b>2. 직업 초월 (4→1) & 패시브</b></color>  직업별 지정 4종 모두 Lv.6+ 시 초월 합체 · 진화/초월 3개 완성 시 4번 슬롯 패시브 해금\n" +
            "<color=#9EE6FF><b>3. 균열 경로 & 보스 유물</b></color>  스테이지 시작(1W) 균열 서약 2지선다 · 보스 처치 시 유물 획득 · Lv.25 각성 / Lv.50 초월 궁극기\n" +
            "<color=#FFA46B><b>4. 속성 공명</b></color>  화염+빙결=열충격(+24%·취약12%) · 화염+독=부식폭발(+42%광역) · 빙결+번개=과전도(+35%연쇄) · 공허+원소=균열붕괴(+32%·취약10%)\n" +
            "<color=#FFB86C><b>5. 무투가 (신규)</b></color>  무기 드롭 없음 · 고정 4종 무술(파열권·회오리각·균열장·기혈 순환) + 능력치 전용 · 4종 모두 Lv.12 달성 시 극의 개방(금염 파멸격)";
    }

    private static void KeyboardMovement(RectTransform parent, TMP_FontAsset font)
    {
        Keys(parent, font, .065f, false);
        Keys(parent, font, .565f, true);
        Text(parent, font, "또는", new Vector2(.43f, .37f), new Vector2(.57f, .60f), 19);
        Text(parent, font, "WASD", new Vector2(.05f, .06f), new Vector2(.44f, .20f), 22);
        Text(parent, font, "방향키", new Vector2(.56f, .06f), new Vector2(.95f, .20f), 22);
    }

    private static void Keys(RectTransform parent, TMP_FontAsset font, float left, bool arrows)
    {
        float w = .105f, h = .235f, gap = .015f;
        Key(parent, font, arrows ? "" : "W", left + w + gap, .52f, w, h, arrows ? 0 : -1);
        Key(parent, font, arrows ? "" : "A", left, .25f, w, h, arrows ? 90 : -1);
        Key(parent, font, arrows ? "" : "S", left + w + gap, .25f, w, h, arrows ? 180 : -1);
        Key(parent, font, arrows ? "" : "D", left + 2 * (w + gap), .25f, w, h, arrows ? 270 : -1);
    }

    private static void TouchMovement(RectTransform parent, TMP_FontAsset font)
    {
        var area = Rect("Joystick Area", parent, new Vector2(.32f, .25f), new Vector2(.68f, .79f));
        var pad = Rect("Joystick Diagram", area, Vector2.zero, Vector2.one);
        var aspect = pad.gameObject.AddComponent<AspectRatioFitter>();
        aspect.aspectRatio = 1f; aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        var ring = pad.gameObject.AddComponent<ControlsGuideGlyph>(); ring.Configure(ControlsGuideGlyph.Shape.Ring);
        ring.color = new Color(.25f, .6f, .7f);
        var knob = Rect("Thumb Position", pad, new Vector2(.43f, .43f), new Vector2(.88f, .88f));
        var disc = knob.gameObject.AddComponent<ControlsGuideGlyph>(); disc.Configure(ControlsGuideGlyph.Shape.Disc);
        disc.color = new Color(.4f, .9f, 1f);
        Text(parent, font, MobileJoystick.FixedMode ? "왼쪽 고정 패드를 끌어 이동" : "왼쪽 빈 곳을 터치한 뒤 끌어 이동", new Vector2(.05f, .04f), new Vector2(.95f, .20f), 22);
    }

    private static void Action(RectTransform parent, TMP_FontAsset font, string key, string label, float bottom)
    {
        Key(parent, font, key, .04f, bottom, .26f, .19f, -1);
        Text(parent, font, label, new Vector2(.33f, bottom), new Vector2(.97f, bottom + .19f), 20);
    }

    private static void Key(RectTransform parent, TMP_FontAsset font, string key, float x, float y, float w, float h, int arrow)
    {
        var shadow = Rect("Key Shadow", parent, new Vector2(x, y - .018f), new Vector2(x + w, y + h - .018f));
        var shadowImage = shadow.gameObject.AddComponent<Image>(); shadowImage.color = new Color(.03f, .08f, .12f); shadowImage.raycastTarget = false;
        var rect = Rect("Key " + key, parent, new Vector2(x, y), new Vector2(x + w, y + h));
        var background = rect.gameObject.AddComponent<Image>(); background.color = new Color(.22f, .4f, .48f); background.raycastTarget = false;
        if (arrow < 0) Text(rect, font, key, new Vector2(.05f, .06f), new Vector2(.95f, .94f), 27);
        else
        {
            var glyphRect = Rect("Arrow", rect, new Vector2(.22f, .22f), new Vector2(.78f, .78f));
            glyphRect.localRotation = Quaternion.Euler(0, 0, arrow);
            var glyph = glyphRect.gameObject.AddComponent<ControlsGuideGlyph>();
            glyph.Configure(ControlsGuideGlyph.Shape.Arrow); glyph.color = Color.white;
        }
    }

    private static RectTransform Box(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = Rect(name, parent, min, max);
        var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(.08f, .17f, .22f); image.raycastTarget = false;
        return rect;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
    }

    private static void Text(Transform parent, TMP_FontAsset font, string value, Vector2 min, Vector2 max, int size)
    {
        var text = Rect(value, parent, min, max).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font; text.text = value; text.fontSize = size; text.fontSizeMin = 13; text.fontSizeMax = size;
        text.enableAutoSizing = true; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false; text.color = Color.white;
    }
}
