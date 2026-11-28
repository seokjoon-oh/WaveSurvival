using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Cohesive dark-fantasy pixel-art 9-slice UI theme (stone, tarnished gold, parchment).
// Replaces flat solid-color rectangles with crisp point-filtered RPG frames and tactile buttons.
public static class SurvivorUITheme
{
    public static readonly Color Backdrop = new Color(0.045f, 0.038f, 0.055f, 1f);
    public static readonly Color StonePanel = new Color(0.10f, 0.09f, 0.12f, 0.96f);
    public static readonly Color CardCommon = new Color(0.13f, 0.17f, 0.16f, 1f);
    public static readonly Color CardWeapon = new Color(0.14f, 0.13f, 0.19f, 1f);
    public static readonly Color CardAcquire = new Color(0.22f, 0.16f, 0.11f, 1f);
    public static readonly Color CardEvolve = new Color(0.11f, 0.22f, 0.20f, 1f);
    public static readonly Color CardGamble = new Color(0.19f, 0.11f, 0.24f, 1f);
    public static readonly Color ButtonIron = new Color(0.18f, 0.16f, 0.20f, 1f);
    public static readonly Color ButtonGold = new Color(0.32f, 0.24f, 0.13f, 1f);
    public static readonly Color ButtonGreen = new Color(0.15f, 0.30f, 0.20f, 1f);
    public static readonly Color ButtonCrimson = new Color(0.28f, 0.14f, 0.15f, 1f);
    public static readonly Color Parchment = new Color(0.95f, 0.91f, 0.82f, 1f);
    public static readonly Color AntiqueGold = new Color(0.86f, 0.72f, 0.42f, 1f);

    private static Sprite panelFrame, cardFrame, buttonFrame;

    public static Sprite PanelFrame => panelFrame != null ? panelFrame : (panelFrame = BuildNineSlice(
        new Color32(18, 15, 22, 255),      // outer 1px dark rim
        new Color32(138, 114, 74, 255),    // tarnished gold border
        new Color32(46, 39, 34, 255),      // inner bevel shadow
        new Color32(255, 255, 255, 255),   // tintable center
        new Color32(198, 168, 108, 255))); // bright corner rivet

    public static Sprite CardFrame => cardFrame != null ? cardFrame : (cardFrame = BuildNineSlice(
        new Color32(12, 10, 16, 255),      // outer 1px shadow
        new Color32(166, 136, 84, 255),    // warm gold frame
        new Color32(62, 52, 42, 255),      // inner trim
        new Color32(255, 255, 255, 255),   // tintable center
        new Color32(232, 198, 128, 255))); // gold corner gem

    public static Sprite ButtonFrame => buttonFrame != null ? buttonFrame : (buttonFrame = BuildButtonNineSlice());

    private static Sprite BuildNineSlice(Color32 outer, Color32 border, Color32 inner, Color32 fill, Color32 corner)
    {
        const int size = 16;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[size * size];

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Color32 c = fill;
            bool edge0 = x == 0 || y == 0 || x == size - 1 || y == size - 1;
            bool edge1 = x == 1 || y == 1 || x == size - 2 || y == size - 2;
            bool edge2 = x == 2 || y == 2 || x == size - 3 || y == size - 3;
            bool isCorner = (x <= 1 || x >= size - 2) && (y <= 1 || y >= size - 2);
            bool isRivet = (x == 1 || x == size - 2) && (y == 1 || y == size - 2);
            bool isCut = (x == 0 || x == size - 1) && (y == 0 || y == size - 1);

            if (isCut) c = new Color32(0, 0, 0, 0);
            else if (isRivet) c = corner;
            else if (edge0 || isCorner) c = outer;
            else if (edge1) c = border;
            else if (edge2) c = inner;
            px[y * size + x] = c;
        }

        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, 16f, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
    }

    private static Sprite BuildButtonNineSlice()
    {
        const int size = 16;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[size * size];

        var outline = new Color32(14, 12, 18, 255);
        var topHilite = new Color32(226, 200, 146, 255);
        var sideBorder = new Color32(150, 124, 78, 255);
        var botShadow = new Color32(72, 58, 42, 255);
        var fill = new Color32(255, 255, 255, 255);

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Color32 c = fill;
            bool isCut = (x == 0 || x == size - 1) && (y == 0 || y == size - 1);
            if (isCut) c = new Color32(0, 0, 0, 0);
            else if (x == 0 || y == 0 || x == size - 1 || y == size - 1) c = outline;
            else if (y == size - 2) c = topHilite;
            else if (y == 1) c = botShadow;
            else if (x == 1 || x == size - 2) c = sideBorder;
            px[y * size + x] = c;
        }

        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, 16f, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
    }

    public static void ApplyPanel(Image img, Color tint)
    {
        if (img == null) return;
        img.sprite = PanelFrame;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 2.0f;
        img.color = tint;
    }

    public static void ApplyCard(Image img, Color tint)
    {
        if (img == null) return;
        img.sprite = CardFrame;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 2.0f;
        img.color = tint;
    }

    public static void ApplyButton(Image img, Color tint)
    {
        if (img == null) return;
        img.sprite = ButtonFrame;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 2.0f;
        img.color = tint;
    }

    public static void ApplyTextShadow(TMP_Text label, bool warmParchment = true)
    {
        if (label == null) return;
        if (warmParchment) label.color = Parchment;
        if (label.GetComponent<Shadow>() == null)
        {
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
        }
    }
}
