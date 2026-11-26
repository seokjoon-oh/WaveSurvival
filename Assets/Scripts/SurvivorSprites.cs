using System;
using UnityEngine;

// Small procedural placeholder sprites; no downloaded art or separate texture import is needed.
public static class SurvivorSprites
{
    private static readonly Sprite[] weapons = new Sprite[4];
    private static Sprite arrow, magic, ring;
    private static readonly Color Wood = new Color(0.65f, 0.38f, 0.15f);
    private static readonly Color Gold = new Color(1f, 0.8f, 0.3f);
    private static readonly Color Cyan = new Color(0.3f, 0.9f, 1f);

    private static Sprite Create(int width, int height, Func<int, int, Color> pixel)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        var colors = new Color[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++) colors[y * width + x] = pixel(x, y);
        texture.SetPixels(colors);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * 0.5f, width);
    }

    public static Sprite Weapon(SurvivorClassKind kind)
    {
        int index = (int)kind;
        if (weapons[index] != null) return weapons[index];
        weapons[index] = Create(32, 32, (x, y) =>
        {
            if (kind == SurvivorClassKind.Knight)
            {
                if (x >= 12 && x <= 29 && Mathf.Abs(y - 16) <= Mathf.Min(3, 30 - x))
                    return y >= 16 ? Color.white : new Color(0.6f, 0.75f, 0.85f);
                if (x >= 10 && x <= 12 && y >= 9 && y <= 23) return Gold;
                if (x >= 3 && x <= 10 && y >= 14 && y <= 17) return Wood;
            }
            else if (kind == SurvivorClassKind.Gunner)
            {
                if (x >= 27 && x <= 30 && y >= 15 && y <= 19) return Gold;
                if (x >= 7 && x <= 27 && y >= 14 && y <= 21) return new Color(0.7f, 0.78f, 0.85f);
                if (x >= 8 && x <= 14 && y >= 6 && y <= 14) return Wood;
            }
            else if (kind == SurvivorClassKind.Archer)
            {
                if (x >= 23 && x <= 30 && Mathf.Abs(y - 16) <= (30 - x) * 0.65f) return Gold;
                if (x >= 3 && x <= 27 && Mathf.Abs(y - 16) <= 0.7f) return Color.white;
                float arc = Mathf.Sqrt((x - 7) * (x - 7) + (y - 16) * (y - 16));
                if (x >= 7 && Mathf.Abs(arc - 12f) <= 1.4f) return Wood;
                if (x == 7 && y >= 4 && y <= 28) return new Color(0.9f, 0.9f, 0.7f);
            }
            else
            {
                if (Mathf.Abs(x - 25) + Mathf.Abs(y - 16) <= 6) return Cyan;
                if (x >= 5 && x <= 22 && y >= 14 && y <= 17) return Wood;
                if (x >= 3 && x <= 6 && y >= 13 && y <= 18) return Gold;
            }
            return Color.clear;
        });
        return weapons[index];
    }

    public static Sprite Projectile(SurvivorClassKind kind)
    {
        if (kind == SurvivorClassKind.Archer)
        {
            if (arrow == null) arrow = Create(32, 16, (x, y) =>
            {
                if (x >= 23 && x <= 30 && Mathf.Abs(y - 8) <= (30 - x) * 0.7f) return Gold;
                if (x >= 3 && x <= 26 && y >= 7 && y <= 8) return new Color(0.95f, 0.88f, 0.65f);
                if (x >= 2 && x <= 7 && Mathf.Abs(y - 8) <= (8 - x) * 0.7f) return new Color(0.4f, 0.9f, 0.5f);
                return Color.clear;
            });
            return arrow;
        }
        if (magic == null) magic = Create(32, 32, (x, y) =>
        {
            float radius = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f));
            return radius <= 7f ? Color.white : radius <= 14f ? Cyan : Color.clear;
        });
        return magic;
    }

    public static Sprite Ring()
    {
        if (ring == null) ring = Create(64, 64, (x, y) =>
        {
            float radius = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
            return radius >= 28f && radius <= 31.5f ? Color.white : Color.clear;
        });
        return ring;
    }
}

