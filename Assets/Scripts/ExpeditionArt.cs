using System.Collections.Generic;
using UnityEngine;

public static class ExpeditionArt
{
    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    public static Sprite Cell(string atlas, int columns, int rows, int column, int topRow, float worldSize)
    {
        string key = atlas + column + ":" + topRow + ":" + worldSize;
        if (cache.TryGetValue(key, out var sprite) && sprite != null) return sprite;
        var texture = Resources.Load<Texture2D>("Expedition/" + atlas);
        if (texture == null) { Debug.LogError("Missing Expedition/" + atlas); return null; }
        texture.filterMode = FilterMode.Point; texture.wrapMode = TextureWrapMode.Clamp;
        // Odd atlas dimensions are handled with integer boundaries, without sampling the adjacent cell.
        int x0 = column * texture.width / columns, x1 = (column + 1) * texture.width / columns;
        int y0 = (rows - 1 - topRow) * texture.height / rows, y1 = (rows - topRow) * texture.height / rows;
        sprite = Sprite.Create(texture, new Rect(x0, y0, x1-x0, y1-y0), Vector2.one*.5f,
            (y1-y0) / worldSize, 0, SpriteMeshType.FullRect);
        sprite.name = key; cache[key] = sprite; return sprite;
    }
    public static string BossSheetName(int region, char role, bool endlessLook)
    {
        if (endlessLook || region >= 3) return "BossSheet_Endless";
        if (region == 2) return role == 'M' ? "BossSheet_R3Mid" : "BossSheet_R3Boss";
        if (region == 0) return role == 'M' ? "BossSheet_R1Mid" : "BossSheet_R1Boss";
        return role == 'M' ? "BossSheet_R2Mid" : "BossSheet_R2Boss";
    }

    public static Sprite BossFrame(string sheetName, int dir8, int col, float worldSize)
    {
        if (string.IsNullOrEmpty(sheetName)) return null;
        int row = ((dir8 % 8) + 8) % 8;
        int c = Mathf.Clamp(col, 0, 15);
        return Cell(sheetName, 16, 8, c, row, worldSize);
    }

    public static Sprite BossPortrait(int region, char role, bool endless)
    {
        string sheet = BossSheetName(region, role, endless || region >= 3);
        return BossFrame(sheet, 0, 8, 1f);
    }

    public static void Enemy(EnemyChase enemy, int region, char role)
    {
        var bodyTransform = enemy.transform.Find("Visual/Body");
        var body = bodyTransform != null ? bodyTransform.GetComponent<SpriteRenderer>() : enemy.GetComponent<SpriteRenderer>();
        if (body == null) return;
        Color tint = Color.white;
        Sprite walkB = null;
        if (role == 'B' || role == 'M')
        {
            bool endlessLook = region >= 3;
            string sheet = BossSheetName(region, role, endlessLook);
            float bSize = role == 'B' ? 2.95f : 2.35f;
            var sp = BossFrame(sheet, 1, 8, bSize);
            if (sp != null)
            {
                body.sprite = sp;
                body.flipX = false;
                var parentScaleB = body.transform.parent != null ? body.transform.parent.lossyScale : Vector3.one;
                body.transform.localScale = new Vector3(1f / Mathf.Max(.001f, Mathf.Abs(parentScaleB.x)), 1f / Mathf.Max(.001f, Mathf.Abs(parentScaleB.y)), 1f);
                body.color = Color.white; body.sortingOrder = 12;
                var animB = body.GetComponent<Animator>(); if (animB != null) animB.enabled = false;
                var sfa = enemy.GetComponent<SpriteFrameAnimator>(); if (sfa != null) sfa.enabled = false;
                var motor = enemy.GetComponent<ExpeditionEnemyMotor>();
                if (motor != null) motor.SetBossSheet(sheet, bSize);
                foreach (var sr in enemy.GetComponentsInChildren<SpriteRenderer>()) if (sr != body) sr.enabled = false;
                return;
            }
        }
        if (region == 2)
        {
            // Dedicated Stage 3 Frosthold monsters (4-column FrostEnemyAtlas: 0=Hound, 1=Mage, 2=Giant, 3=ShardWisp).
            int col = role == 'H' ? 2 : role == 'J' ? 3 : role == 'E' ? 1 : 0;
            float size = role == 'H' ? 1.85f : role == 'J' ? 1.78f : role == 'E' ? 1.65f : (role == 'D' || role == 'U' || role == 'V') ? 1.58f : 1.42f;
            body.sprite = Cell("FrostEnemyAtlas", 4, 1, col, 0, size);
            walkB = Cell("FrostEnemyWalkB", 4, 1, col, 0, size);
            if (role == 'U' || role == 'V') tint = new Color(0.84f, 0.96f, 1.0f, 1f);
        }
        else if (region >= 3)
        {
            // Dedicated Endless Void Rift monsters (4-column EndlessEnemyAtlas).
            int col = role == 'B' ? 3
                : role == 'M' || role == 'H' || role == 'J' ? 2
                : role == 'E' || role == 'V' || role == 'U' ? 1
                : 0;
            float size = role == 'B' ? 3.15f : role == 'M' ? 2.35f : role == 'J' ? 2.0f : role == 'H' ? 1.75f : role == 'D' || role == 'E' || role == 'U' || role == 'V' ? 1.65f : 1.38f;
            body.sprite = Cell("EndlessEnemyAtlas", 4, 1, col, 0, size);
            walkB = Cell("EndlessEnemyWalkB", 4, 1, col, 0, size);
            if (role == 'F' || role == 'D') tint = new Color(0.76f, 0.96f, 1.0f, 1f);
            else if (role == 'U' || role == 'J') tint = new Color(1.0f, 0.80f, 1.0f, 1f);
        }
        else
        {
            int col = role == 'B' ? 3 : role == 'M' || role == 'H' ? 2 : role == 'F' || role == 'E' ? 1 : 0;
            if (region == 1 && role == 'F') col = 0;
            if (region == 1 && role == 'N') col = 1;
            float size = role == 'B' ? 3.0f : role == 'M' ? 2.3f : role == 'H' ? 1.7f : 1.35f;
            if (role == 'U' || role == 'V' || role == 'J')
            {
                body.sprite = Cell("EmberHuntersAtlas", 2, 2, role == 'V' ? 1 : 0, role == 'J' ? 1 : 0, role == 'J' ? 2.0f : 1.65f);
                walkB = Cell("EmberHuntersWalkB", 2, 2, role == 'V' ? 1 : 0, role == 'J' ? 1 : 0, role == 'J' ? 2.0f : 1.65f);
            }
            else if (role == 'D' || role == 'E')
            {
                body.sprite = Cell("PatternEnemyAtlas", 2, 2, region, role == 'D' ? 0 : 1, 1.65f);
                walkB = Cell("PatternEnemyWalkB", 2, 2, region, role == 'D' ? 0 : 1, 1.65f);
            }
            else
            {
                body.sprite = Cell("EnemyAtlas", 4, 2, col, region, size);
                walkB = Cell("EnemyAtlasWalkB", 4, 2, col, region, size);
            }
        }
        if (walkB != null)
        {
            var anim = enemy.GetComponent<SpriteFrameAnimator>();
            if (anim == null) anim = enemy.gameObject.AddComponent<SpriteFrameAnimator>();
            float stepSec = (role == 'F' || role == 'V') ? 0.14f : (role == 'B' || role == 'M') ? 0.24f : 0.19f;
            bool alwaysLoop = (region == 0 && role == 'F') || role == 'B' || role == 'M';
            anim.Configure(body, body.sprite, walkB, stepSec, alwaysLoop);
        }
        var parentScale = body.transform.parent != null ? body.transform.parent.lossyScale : Vector3.one;
        body.transform.localScale = new Vector3(1f/Mathf.Max(.001f,Mathf.Abs(parentScale.x)),1f/Mathf.Max(.001f,Mathf.Abs(parentScale.y)),1f);
        body.color = tint; body.sortingOrder = 12;
        var animator = body.GetComponent<Animator>(); if (animator != null) animator.enabled = false;
        foreach (var sr in enemy.GetComponentsInChildren<SpriteRenderer>()) if (sr != body) sr.enabled = false;
    }
    public static string HeroSheetName(SurvivorClassKind kind)
    {
        switch (kind)
        {
            case SurvivorClassKind.Archer: return "HeroSheet_Archer";
            case SurvivorClassKind.Mage: return "HeroSheet_Mage";
            case SurvivorClassKind.Knight: return "HeroSheet_Knight";
            case SurvivorClassKind.Monk: return "HeroSheet_Monk";
            default: return "HeroSheet_Gunner";
        }
    }

    public static string HeroOutlineSheetName(SurvivorClassKind kind)
    {
        switch (kind)
        {
            case SurvivorClassKind.Archer: return "HeroOutline_Archer";
            case SurvivorClassKind.Mage: return "HeroOutline_Mage";
            case SurvivorClassKind.Knight: return "HeroOutline_Knight";
            case SurvivorClassKind.Monk: return "HeroOutline_Monk";
            default: return "HeroOutline_Gunner";
        }
    }

    public static Sprite HeroFrame(SurvivorClassKind kind, int dir8, bool walking, int frame)
    {
        int row = ((dir8 % 8) + 8) % 8;
        int col = walking ? 4 + (((frame % 8) + 8) % 8) : (((frame % 4) + 4) % 4);
        return Cell(HeroSheetName(kind), 12, 8, col, row, 2.05f);
    }

    public static Sprite HeroOutlineFrame(SurvivorClassKind kind, int dir8, bool walking, int frame)
    {
        int row = ((dir8 % 8) + 8) % 8;
        int col = walking ? 4 + (((frame % 8) + 8) % 8) : (((frame % 4) + 4) % 4);
        return Cell(HeroOutlineSheetName(kind), 12, 8, col, row, 2.05f);
    }

    public static void Player(Transform owner, SurvivorClassKind kind)
    {
        var t = owner.Find("Visual/Body");
        var body = t != null ? t.GetComponent<SpriteRenderer>() : owner.GetComponent<SpriteRenderer>();
        if (body == null) return;
        body.sprite = HeroFrame(kind, 1, false, 0); body.color = Color.white; body.flipX = false;
        var parentScale = body.transform.parent != null ? body.transform.parent.lossyScale : Vector3.one;
        body.transform.localScale = new Vector3(1f/Mathf.Max(.001f,Mathf.Abs(parentScale.x)),1f/Mathf.Max(.001f,Mathf.Abs(parentScale.y)),1f);
        body.sortingOrder = 15;
        var rootAnimator=owner.GetComponent<Animator>(); if(rootAnimator!=null)rootAnimator.enabled=false;
        var visualRoot = owner.Find("Visual");
        if (visualRoot != null)
        {
            foreach(var old in visualRoot.GetComponentsInChildren<SpriteRenderer>(true))
                if(old != body) old.enabled = false;
            foreach(var animator in visualRoot.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            var rootRenderer=owner.GetComponent<SpriteRenderer>();
            if(rootRenderer!=null && rootRenderer!=body) rootRenderer.enabled=false;
        }
    }
}
