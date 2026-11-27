using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class ControlsGuideUI
{
    public static void Build(Transform parent, TMP_FontAsset font, bool mobile)
    {
        var move = Box("Movement Guide", parent, new Vector2(.07f,.32f), new Vector2(.55f,.70f));
        var actions = Box("Action Guide", parent, new Vector2(.58f,.32f), new Vector2(.93f,.70f));
        Text(move, font, "이동", new Vector2(.05f,.84f), new Vector2(.95f,.98f), 26);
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
            Action(actions, font, "R", "게이지 100%일 때 직업 스킬", .52f);
            Action(actions, font, "ESC", "일시정지 / 계속하기", .28f);
            Action(actions, font, "1~4", "직업 선택 1~4\n강화 선택 1~3 · 클릭 가능", .04f);
        }
        Text(parent, font, "최대 네 무기 자동 공격 · 직업 혼합 가능 · 기본 무기는 계속 보유합니다.",
            new Vector2(.07f,.257f), new Vector2(.93f,.307f), 20);
    }
    private static void KeyboardMovement(RectTransform parent, TMP_FontAsset font)
    {
        // Equal key sizes at the reference resolution, with the familiar inverted-T layout.
        Keys(parent, font, .065f, false);
        Keys(parent, font, .565f, true);
        Text(parent, font, "또는", new Vector2(.43f,.37f), new Vector2(.57f,.60f), 19);
        Text(parent, font, "WASD", new Vector2(.05f,.06f), new Vector2(.44f,.20f), 22);
        Text(parent, font, "방향키", new Vector2(.56f,.06f), new Vector2(.95f,.20f), 22);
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
        var area = Rect("Joystick Area", parent, new Vector2(.32f,.25f), new Vector2(.68f,.79f));
        var pad = Rect("Joystick Diagram", area, Vector2.zero, Vector2.one);
        var aspect = pad.gameObject.AddComponent<AspectRatioFitter>();
        aspect.aspectRatio = 1f; aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        var ring = pad.gameObject.AddComponent<ControlsGuideGlyph>(); ring.Configure(ControlsGuideGlyph.Shape.Ring);
        ring.color = new Color(.25f,.6f,.7f);
        var knob = Rect("Thumb Position", pad, new Vector2(.43f,.43f), new Vector2(.88f,.88f));
        var disc = knob.gameObject.AddComponent<ControlsGuideGlyph>(); disc.Configure(ControlsGuideGlyph.Shape.Disc);
        disc.color = new Color(.4f,.9f,1f);
        Text(parent, font, MobileJoystick.FixedMode ? "왼쪽 고정 패드를 끌어 이동" : "왼쪽 빈 곳을 터치한 뒤 끌어 이동", new Vector2(.05f,.04f), new Vector2(.95f,.20f), 22);
    }
    private static void Action(RectTransform parent, TMP_FontAsset font, string key, string label, float bottom)
    {
        Key(parent, font, key, .04f, bottom, .26f, .19f, -1);
        Text(parent, font, label, new Vector2(.33f,bottom), new Vector2(.97f,bottom+.19f), 20);
    }
    private static void Key(RectTransform parent, TMP_FontAsset font, string key, float x, float y, float w, float h, int arrow)
    {
        var shadow = Rect("Key Shadow", parent, new Vector2(x,y-.018f), new Vector2(x+w,y+h-.018f));
        var shadowImage = shadow.gameObject.AddComponent<Image>(); shadowImage.color = new Color(.03f,.08f,.12f); shadowImage.raycastTarget = false;
        var rect = Rect("Key " + key, parent, new Vector2(x,y), new Vector2(x+w,y+h));
        var background = rect.gameObject.AddComponent<Image>(); background.color = new Color(.22f,.4f,.48f); background.raycastTarget = false;
        if (arrow < 0) Text(rect, font, key, new Vector2(.05f,.06f), new Vector2(.95f,.94f), 27);
        else
        {
            var glyphRect = Rect("Arrow", rect, new Vector2(.22f,.22f), new Vector2(.78f,.78f));
            glyphRect.localRotation = Quaternion.Euler(0,0,arrow);
            var glyph = glyphRect.gameObject.AddComponent<ControlsGuideGlyph>();
            glyph.Configure(ControlsGuideGlyph.Shape.Arrow); glyph.color = Color.white;
        }
    }
    private static RectTransform Box(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = Rect(name,parent,min,max);
        var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(.08f,.17f,.22f); image.raycastTarget = false;
        return rect;
    }
    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).GetComponent<RectTransform>();
        rect.SetParent(parent,false); rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
    }
    private static void Text(Transform parent, TMP_FontAsset font, string value, Vector2 min, Vector2 max, int size)
    {
        var text = Rect(value,parent,min,max).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font; text.text = value; text.fontSize = size; text.fontSizeMin = 14; text.fontSizeMax = size;
        text.enableAutoSizing = true; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false; text.color = Color.white;
    }
}
