using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Unified 3-Tab Discovery Codex:
// - Tab 0: Evolutions & Transcendents (20, lock/unlock persisted in PlayerPrefs)
// - Tab 1: Base Weapons (24, always unlocked with real weapon sprites)
// - Tab 2: 4th-Slot Passive Weapons (10) & Boss Rift Relics (6), lock/unlock persisted in PlayerPrefs
public static class EvolutionCodex
{
    private const string PrefKey = "WaveSurvival.EvolutionCodex.Unlocked";
    private const string PassivePrefKey = "WaveSurvival.Codex.Passives";
    private const string RelicPrefKey = "WaveSurvival.Codex.Relics";

    public readonly struct RecipeInfo
    {
        public readonly string EvolutionName;
        public readonly string RecipeText;
        public readonly string HintText;
        public readonly SurvivorClassKind IconKind;
        public readonly int IconChoice;
        public readonly bool IsTranscendent;

        public RecipeInfo(string name, string recipe, string hint, SurvivorClassKind iconKind, int iconChoice, bool isTranscendent = false)
        {
            EvolutionName = name;
            RecipeText = recipe;
            HintText = hint;
            IconKind = iconKind;
            IconChoice = iconChoice;
            IsTranscendent = isTranscendent;
        }
    }

    public static readonly RecipeInfo[] Recipes =
    {
        new RecipeInfo("운석 포격", "로켓 발사기 + 폭렬 마법", "폭발하는 화약 무기와 불꽃 마법이 만날 때", SurvivorClassKind.Gunner, 4),
        new RecipeInfo("역병 뇌전", "맹독궁 + 연쇄 번개", "독이 스민 화살과 연쇄 번개가 서로 얽힐 때", SurvivorClassKind.Archer, 4),
        new RecipeInfo("영혼 수확자", "사신의 낫 + 카타나", "죽음의 낫과 예리한 검술이 어우러질 때", SurvivorClassKind.Knight, 4),
        new RecipeInfo("폭풍 연발", "속사궁 + 기관총", "빠른 활시위와 연사 화기가 함께 몰아칠 때", SurvivorClassKind.Gunner, 3),
        new RecipeInfo("천공 관통포", "저격총 + 장궁", "장거리 저격 화기와 긴 활이 한 곳을 겨눌 때", SurvivorClassKind.Gunner, 2),
        new RecipeInfo("화염 대검", "대검 + 폭렬 마법", "거대한 양손검에 폭발하는 마력이 깃들 때", SurvivorClassKind.Knight, 2),
        new RecipeInfo("폭풍 산탄포", "샷건 + 산탄궁", "부채꼴 산탄과 다중 화살이 동시에 쏟아질 때", SurvivorClassKind.Gunner, 1),
        new RecipeInfo("성좌 레일건", "집중 마력탄 + 성좌 구체", "응축된 마력과 별빛 구체가 하나로 꿰뚫을 때", SurvivorClassKind.Mage, 5),
        new RecipeInfo("빙결 화염포", "화염탄 발사기 + 빙결궁", "타오르는 화염탄과 얼음 화살이 충돌할 때", SurvivorClassKind.Gunner, 5),
        new RecipeInfo("광전사의 도끼", "전투 도끼 + 레이피어", "무거운 도끼에 예리한 연격이 더해질 때", SurvivorClassKind.Knight, 5),
        new RecipeInfo("쌍권총 난사", "권총 + 기관총", "기본 권총과 연사 화기가 한 손에 쥐어질 때", SurvivorClassKind.Gunner, 0),
        new RecipeInfo("성광의 활", "활 + 집중 마력탄", "평범한 활시위에 응축된 마력이 깃들 때", SurvivorClassKind.Archer, 0),
        new RecipeInfo("비전 폭풍봉", "마법봉 + 마력 연사", "마법봉이 멈추지 않는 마력 폭풍을 부를 때", SurvivorClassKind.Mage, 0),
        new RecipeInfo("기사의 성검", "검 + 대검", "두 자루의 검이 하나의 성검으로 합쳐질 때", SurvivorClassKind.Knight, 2),
        new RecipeInfo("뇌전 산탄포", "샷건 + 연쇄 번개", "퍼져나가는 산탄에 번개가 휘감길 때", SurvivorClassKind.Gunner, 1),
        new RecipeInfo("빙결 사신낫", "사신의 낫 + 빙결궁", "회전하는 낫에 혹한의 서리가 서릴 때", SurvivorClassKind.Knight, 4),
        new RecipeInfo("공허 저격포", "저격총 + 성좌 구체", "장거리 저격 화기와 별빛 구체가 공명할 때", SurvivorClassKind.Gunner, 2),
        new RecipeInfo("용암 전투도끼", "화염탄 발사기 + 전투 도끼", "타오르는 화염탄과 무거운 도끼가 맞부딪힐 때", SurvivorClassKind.Knight, 5),
        new RecipeInfo("독침 세검", "맹독궁 + 레이피어", "독이 스민 화살촉과 예리한 세검이 하나 될 때", SurvivorClassKind.Knight, 3),
        new RecipeInfo("비전 발도검", "카타나 + 마력 연사", "예리한 검술과 몰아치는 마력 연사가 합쳐질 때", SurvivorClassKind.Knight, 1),
        new RecipeInfo("뇌전 쌍발총", "권총 + 연쇄 번개", "기본 권총에 연쇄 번개의 전격이 두를 때", SurvivorClassKind.Gunner, 0),
        new RecipeInfo("서리 유탄포", "로켓 발사기 + 빙결궁", "로켓 발사기에 혹한의 빙결 화살이 깃들 때", SurvivorClassKind.Gunner, 4),
        new RecipeInfo("맹독 폭우궁", "맹독궁 + 산탄궁", "맹독 화살과 산탄궁이 맹독 화살비를 쏟아낼 때", SurvivorClassKind.Archer, 4),
        new RecipeInfo("마검 아케인", "마법봉 + 검", "마법봉의 공허 마력과 검이 하나로 벼려질 때", SurvivorClassKind.Knight, 0),
        new RecipeInfo("종말의 화력포", "[초월] 권총+기관총+로켓+화염탄", "[총사 극의] 총사의 지정 4종 화기가 모두 Lv.6 이상 모일 때", SurvivorClassKind.Gunner, 4, true),
        new RecipeInfo("별빛 신기전", "[초월] 활+장궁+속사궁+빙결궁", "[궁수 극의] 궁수의 지정 4종 활이 모두 Lv.6 이상 모일 때", SurvivorClassKind.Archer, 5, true),
        new RecipeInfo("공허의 대현자", "[초월] 지팡이+집중마력탄+번개+성좌구체", "[마법사 극의] 마법사의 지정 4종 마법이 모두 Lv.6 이상 모일 때", SurvivorClassKind.Mage, 5, true),
        new RecipeInfo("파멸의 성검", "[초월] 검+대검+사신의 낫+전투도끼", "[검사 극의] 검사의 지정 4종 무기가 모두 Lv.6 이상 모일 때", SurvivorClassKind.Knight, 4, true),
        new RecipeInfo("창세의 원초병기", "[창세] 권총+활+마법봉+검 Lv.12+", "[히든 창세] 진화 없이 4직업 시작 무기가 모두 Lv.12에 이를 때...", SurvivorClassKind.Knight, 0, true),
    };

    private static HashSet<string> unlocked;
    private static HashSet<int> unlockedPassives;
    private static HashSet<int> unlockedRelics;
    private static Sprite relicBadgeSprite;
    private static Sprite genesisEmblemSprite;

    private const string TranscendResetKey = "WS_TranscendRecipeV2_Reset";

    private static void EnsureLoaded()
    {
        if (unlocked == null)
        {
            unlocked = PersistentStorage.LoadMergedStringSet(PrefKey);
            if (string.IsNullOrEmpty(PersistentStorage.GetString(TranscendResetKey, "")))
            {
                bool changed = false;
                for (int i = 0; i < Recipes.Length; i++)
                    if (Recipes[i].IsTranscendent && unlocked.Remove(Recipes[i].EvolutionName))
                        changed = true;
                if (changed) SaveStringSet(PrefKey, unlocked);
                PersistentStorage.SetString(TranscendResetKey, "1");
            }
        }
        if (unlockedPassives == null) unlockedPassives = PersistentStorage.LoadMergedIntSet(PassivePrefKey);
        if (unlockedRelics == null) unlockedRelics = PersistentStorage.LoadMergedIntSet(RelicPrefKey);
    }

    public static bool IsUnlocked(string evolutionName)
    {
        EnsureLoaded();
        return unlocked.Contains(evolutionName);
    }

    public static bool IsPassiveUnlocked(PassiveWeaponKind kind)
    {
        EnsureLoaded();
        return unlockedPassives.Contains((int)kind);
    }

    public static bool IsRelicUnlocked(RiftRelicKind kind)
    {
        EnsureLoaded();
        return unlockedRelics.Contains((int)kind);
    }

    public static int UnlockedCount
    {
        get
        {
            EnsureLoaded();
            int n = 0;
            for (int i = 0; i < Recipes.Length; i++)
                if (unlocked.Contains(Recipes[i].EvolutionName)) n++;
            return n;
        }
    }

    public static int UnlockedPassiveCount
    {
        get
        {
            EnsureLoaded();
            int n = 0;
            for (int i = 0; i < PassiveWeaponSystem.TotalCount; i++)
                if (unlockedPassives.Contains(i)) n++;
            return n;
        }
    }

    public static int UnlockedRelicCount
    {
        get
        {
            EnsureLoaded();
            int n = 0;
            for (int i = 0; i < RiftRelicSystem.TotalCount; i++)
                if (unlockedRelics.Contains(i)) n++;
            return n;
        }
    }

    public static int TotalDiscoverableCount => Recipes.Length + PassiveWeaponSystem.TotalCount + RiftRelicSystem.TotalCount;
    public static int TotalUnlockedCount => UnlockedCount + UnlockedPassiveCount + UnlockedRelicCount;

    public static void Unlock(string evolutionName)
    {
        if (string.IsNullOrEmpty(evolutionName)) return;
        EnsureLoaded();
        if (!unlocked.Add(evolutionName)) return;
        SaveStringSet(PrefKey, unlocked);
        AchievementSystem.CheckCodexMilestones();
    }

    public static void UnlockPassive(PassiveWeaponKind kind)
    {
        EnsureLoaded();
        if (!unlockedPassives.Add((int)kind)) return;
        SaveIntSet(PassivePrefKey, unlockedPassives);
        AchievementSystem.CheckCodexMilestones();
    }

    public static void UnlockRelic(RiftRelicKind kind)
    {
        EnsureLoaded();
        if (!unlockedRelics.Add((int)kind)) return;
        SaveIntSet(RelicPrefKey, unlockedRelics);
        AchievementSystem.CheckCodexMilestones();
    }

    private static void SaveStringSet(string key, HashSet<string> set) => PersistentStorage.SaveStringSet(key, set);

    private static void SaveIntSet(string key, HashSet<int> set) => PersistentStorage.SaveIntSet(key, set);

    public static Sprite SpriteForEvolution(string evolutionName)
    {
        if (string.IsNullOrEmpty(evolutionName)) return null;
        switch (evolutionName)
        {
            case "종말의 화력포": return ExpeditionArt.Cell("TranscendentWeaponAtlas", 2, 2, 0, 0, 1f);
            case "별빛 신기전": return ExpeditionArt.Cell("TranscendentWeaponAtlas", 2, 2, 1, 0, 1f);
            case "공허의 대현자": return ExpeditionArt.Cell("TranscendentWeaponAtlas", 2, 2, 0, 1, 1f);
            case "파멸의 성검": return ExpeditionArt.Cell("TranscendentWeaponAtlas", 2, 2, 1, 1, 1f);
            case "창세의 원초병기": return GenesisEmblemSprite();
            case "공허 저격포": return ExpeditionArt.Cell("EvolvedWeaponAtlas2", 2, 2, 0, 0, 1f);
            case "용암 전투도끼": return ExpeditionArt.Cell("EvolvedWeaponAtlas2", 2, 2, 1, 0, 1f);
            case "독침 세검": return ExpeditionArt.Cell("EvolvedWeaponAtlas2", 2, 2, 0, 1, 1f);
            case "비전 발도검": return ExpeditionArt.Cell("EvolvedWeaponAtlas2", 2, 2, 1, 1, 1f);
            case "뇌전 쌍발총": return ExpeditionArt.Cell("EvolvedWeaponAtlas3", 2, 2, 0, 0, 1f);
            case "서리 유탄포": return ExpeditionArt.Cell("EvolvedWeaponAtlas3", 2, 2, 1, 0, 1f);
            case "맹독 폭우궁": return ExpeditionArt.Cell("EvolvedWeaponAtlas3", 2, 2, 0, 1, 1f);
            case "마검 아케인": return ExpeditionArt.Cell("EvolvedWeaponAtlas3", 2, 2, 1, 1, 1f);
        }
        for (int i = 0; i < 16 && i < Recipes.Length; i++)
        {
            if (Recipes[i].EvolutionName == evolutionName)
                return ExpeditionArt.Cell("EvolvedWeaponAtlas", 4, 4, i % 4, i / 4, 1f);
        }
        return null;
    }

    private static Sprite GenesisEmblemSprite()
    {
        if (genesisEmblemSprite != null) return genesisEmblemSprite;
        var texRes = Resources.Load<Texture2D>("GenesisRelicWeapon");
        if (texRes != null)
        {
            texRes.filterMode = FilterMode.Point;
            genesisEmblemSprite = Sprite.Create(texRes, new Rect(0, 0, texRes.width, texRes.height), Vector2.one * 0.5f, texRes.width * 0.5f);
            return genesisEmblemSprite;
        }
        const int sz = 64;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[sz * sz];
        float c = (sz - 1) * 0.5f;
        Color32 gold = new Color32(255, 224, 118, 255);
        Color32 plat = new Color32(255, 250, 232, 255);
        Color32 crimson = new Color32(255, 96, 72, 255);
        Color32 cyan = new Color32(92, 246, 222, 255);
        Color32 violet = new Color32(210, 116, 255, 255);
        Color32 dark = new Color32(36, 24, 52, 210);

        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = x - c, dy = y - c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ax = Mathf.Abs(dx), ay = Mathf.Abs(dy);
                Color32 col = new Color32(0, 0, 0, 0);

                // Outer golden halo ring
                if (r >= 24.5f && r <= 27.5f) col = gold;
                else if (r < 24.5f && ax + ay <= 22f) col = dark;

                // 4-pointed platinum-gold radiant star cross
                float star = Mathf.Min(ax, ay) * 2.6f + Mathf.Max(ax, ay);
                if (star <= 27f) col = star <= 11f ? plat : gold;

                // 4 elemental class gems at N (Violet), E (Crimson), S (Gold), W (Cyan)
                if (Vector2.Distance(new Vector2(x, y), new Vector2(c, c + 19f)) <= 4.2f) col = violet;
                if (Vector2.Distance(new Vector2(x, y), new Vector2(c + 19f, c)) <= 4.2f) col = crimson;
                if (Vector2.Distance(new Vector2(x, y), new Vector2(c, c - 19f)) <= 4.2f) col = gold;
                if (Vector2.Distance(new Vector2(x, y), new Vector2(c - 19f, c)) <= 4.2f) col = cyan;

                // Bright core diamond
                if (ax + ay <= 6.5f) col = plat;
                px[y * sz + x] = col;
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        genesisEmblemSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), Vector2.one * 0.5f, 32f);
        return genesisEmblemSprite;
    }

    public static Color RelicColor(RiftRelicKind kind)
    {
        switch (kind)
        {
            case RiftRelicKind.VampiricRing: return new Color(0.95f, 0.28f, 0.42f);
            case RiftRelicKind.CorpseBomb: return new Color(1f, 0.52f, 0.18f);
            case RiftRelicKind.FrostCloak: return new Color(0.45f, 0.90f, 1f);
            case RiftRelicKind.WarBanner: return new Color(1f, 0.80f, 0.28f);
            case RiftRelicKind.WindBoots: return new Color(0.48f, 0.96f, 0.68f);
            case RiftRelicKind.ArcaneHeart: return new Color(0.78f, 0.54f, 1f);
            case RiftRelicKind.RicochetSigil: return new Color(1f, 0.88f, 0.36f);
            case RiftRelicKind.SplitCore: return new Color(0.42f, 1f, 0.56f);
            default: return new Color(0.55f, 0.84f, 1f);
        }
    }

    public static Sprite RelicIconSprite
    {
        get
        {
            if (relicBadgeSprite != null) return relicBadgeSprite;
            const int s = 24;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = Mathf.Abs(x - c) / c;
                float dy = Mathf.Abs(y - c) / c;
                float d = dx + dy;
                if (d <= 0.88f)
                {
                    float core = 1f - Mathf.Clamp01(d / 0.88f);
                    Color col = d > 0.72f ? new Color(1f, 0.95f, 0.78f, 1f) : Color.Lerp(new Color(0.85f, 0.85f, 0.92f, 1f), Color.white, core);
                    tex.SetPixel(x, y, col);
                }
                else tex.SetPixel(x, y, Color.clear);
            }
            tex.Apply();
            relicBadgeSprite = Sprite.Create(tex, new Rect(0, 0, s, s), Vector2.one * 0.5f, s);
            return relicBadgeSprite;
        }
    }

    public static string EffectSummary(string evolutionName)
    {
        switch (evolutionName)
        {
            case "운석 포격": return "초고위력 대형 운석 · 폭발 +0.9 · 보스 +15%";
            case "역병 뇌전": return "중독·연쇄 번개 연계 방전 (단독 공명 불가)";
            case "영혼 수확자": return "360° 회전 낫 · 처치 회복(10초 쿨)";
            case "폭풍 연발": return "발사체 +2 초고속 관통 연사";
            case "천공 관통포": return "고속 저격 관통 +7 · 보스 +32%";
            case "화염 대검": return "초중량 화염 일격 · 매 타격 화염 대폭발";
            case "폭풍 산탄포": return "발사체 +3 · 강한 밀치기 산탄";
            case "성좌 레일건": return "초고위력 관통 +3 · 폭발 +0.75 · 보스 +18%";
            case "빙결 화염포": return "관통·폭발 +0.75 · 밀치기 (단독 공명 불가)";
            case "광전사의 도끼": return "공속 대폭 증가 · 360° 회전 · 처치 회복(10초 쿨)";
            case "쌍권총 난사": return "발사체 +2 · 초고속 탄막 난사";
            case "성광의 활": return "관통 +2 · 마력 폭발 · 보스 +15% · 처치 회복(8초 쿨)";
            case "비전 폭풍봉": return "발사체 +2 · 초고속 마력 폭발 연사";
            case "기사의 성검": return "초중량 성검 일격 · 사거리 ×1.3 · 황금 대폭발";
            case "뇌전 산탄포": return "발사체 +2 · 적중 시 연쇄 번개 방전";
            case "빙결 사신낫": return "360° 서리 낫 · 강한 밀치기 · 처치 회복(10초 쿨)";
            case "공허 저격포": return "초고위력 저격 관통 +4 · 폭발 +0.85 · 보스 +20%";
            case "용암 전투도끼": return "초중량 360° 도끼 일격 · 매 타격 용암 폭발";
            case "독침 세검": return "초고속 360° 찌르기 · 맹독 확산 · 처치 회복(10초 쿨)";
            case "비전 발도검": return "사거리 ×1.35 · 초고속 마력 검기 폭발 베기";
            case "뇌전 쌍발총": return "[번개] 초고속 2연사 · 명중 시 연쇄 번개 전이";
            case "서리 유탄포": return "[빙결] 고관통 장거리 포격 · 착탄 시 서리 광역 폭발";
            case "맹독 폭우궁": return "[독] 부채꼴 다중 화살 난사 · 명중 대상 중독 도트";
            case "마검 아케인": return "[공허] 빠른 공속 · 관통 공허 폭발 · 처치 회복(8초 쿨)";
            case "종말의 화력포": return "[초월] +4발 로켓 탄막 · 대형 화염 폭발 · 보스 +40%";
            case "별빛 신기전": return "[초월] +4발 관통 별빛 화살 · 서리 폭발 · 보스 +45%";
            case "공허의 대현자": return "[초월] 초대형 성좌 폭발 + 연쇄 번개 · 보스 +40%";
            case "파멸의 성검": return "[초월] 360° 초광역 검기 + 4방향 폭발 + 회복(10초 쿨)";
            case "창세의 원초병기": return "[창세] 4직업 교대 공명 · 4타 창세공명 · 보스 +75%";
            default: return "피해 +600 · 공속 대폭 상승 · 크기 +35%p";
        }
    }

    public static string BuildHeaderText()
    {
        EnsureLoaded();
        return $"<color=#FFD27D><b>발견한 진화 · 초월: {UnlockedCount} / {Recipes.Length}</b></color>   <size=76%><color=#C8C0B4>2종 진화(Lv.5+Lv.3) · 직업 초월(지정 4종 모두 Lv.6+)</color></size>";
    }

    public static string BuildColumnText(int start, int count)
    {
        EnsureLoaded();
        var sb = new StringBuilder();
        int end = Mathf.Min(Recipes.Length, start + count);
        for (int i = start; i < end; i++)
        {
            var r = Recipes[i];
            if (unlocked.Contains(r.EvolutionName))
                sb.AppendLine($"<color=#7FFFA0>★ <b>{r.EvolutionName}</b></color> <color=#F2E8D5>{r.RecipeText}</color> <size=80%><color=#FFD27D>({EffectSummary(r.EvolutionName)})</color></size>");
            else
                sb.AppendLine($"<color=#9FA8B2><b>???</b></color>  <size=86%><color=#C8C0B4>{r.HintText}</color></size>");
        }
        return sb.ToString().TrimEnd();
    }

    public static string BuildDisplayText()
    {
        return BuildHeaderText() + "\n\n" + BuildColumnText(0, Recipes.Length);
    }

    // === Unified 3-Tab Scrollable Visual Codex UI Builder (reused by Title, Pause, and Level-Up) ===
    public static void BuildTabbedCodexUI(Transform container, TMP_FontAsset font, int initialTab = 0)
    {
        EnsureLoaded();
        for (int i = container.childCount - 1; i >= 0; i--)
            Object.Destroy(container.GetChild(i).gameObject);

        var tabImages = new Image[4];
        var subHeader = MakeText(MakeRect("Sub Header", container, new Vector2(0.025f, 0.805f), new Vector2(0.975f, 0.875f)), font, 17, TextAlignmentOptions.MidlineLeft, 12);

        // ScrollRect container (supports mouse wheel, mouse drag, and mobile touch drag)
        var scrollGo = MakeRect("Codex ScrollView", container, new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.795f));
        var scrollBg = scrollGo.gameObject.AddComponent<Image>();
        scrollBg.color = new Color(0.04f, 0.05f, 0.08f, 0.45f);
        scrollBg.raycastTarget = true;
        var scrollRect = scrollGo.gameObject.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;
        scrollRect.elasticity = 0.08f;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.12f;
        scrollRect.scrollSensitivity = 42f;

        var viewport = MakeRect("Viewport", scrollGo, new Vector2(0f, 0f), new Vector2(0.982f, 1f));
        viewport.gameObject.AddComponent<RectMask2D>();
        var vpImg = viewport.gameObject.AddComponent<Image>();
        vpImg.color = new Color(0f, 0f, 0f, 0.005f);
        vpImg.raycastTarget = true;

        var content = MakeRect("Content", viewport, new Vector2(0f, 1f), new Vector2(1f, 1f));
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;

        // Subtle right-side vertical scrollbar
        var sbTrack = MakeRect("Scrollbar", scrollGo, new Vector2(0.986f, 0.01f), new Vector2(0.998f, 0.99f));
        var sbTrackImg = sbTrack.gameObject.AddComponent<Image>();
        sbTrackImg.color = new Color(0.10f, 0.12f, 0.16f, 0.85f);
        var sbHandleArea = MakeRect("HandleArea", sbTrack, Vector2.zero, Vector2.one);
        var sbHandle = MakeRect("Handle", sbHandleArea, Vector2.zero, Vector2.one);
        var sbHandleImg = sbHandle.gameObject.AddComponent<Image>();
        sbHandleImg.color = new Color(0.68f, 0.56f, 0.30f, 0.92f);
        var scrollbar = sbTrack.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = sbHandle;
        scrollbar.targetGraphic = sbHandleImg;

        scrollRect.viewport = viewport;
        scrollRect.content = content;
        scrollRect.verticalScrollbar = scrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

        string[] tabTitles =
        {
            $"진화 · 초월 ({UnlockedCount}/{Recipes.Length})",
            "기본 무기 (24)",
            $"패시브 · 유물 ({UnlockedPassiveCount + UnlockedRelicCount}/{PassiveWeaponSystem.TotalCount + RiftRelicSystem.TotalCount})",
            $"도전과제 ({AchievementSystem.UnlockedCount}/{AchievementSystem.TotalCount})"
        };

        void SelectTab(int idx)
        {
            for (int t = 0; t < 4; t++)
                if (tabImages[t] != null)
                    tabImages[t].color = t == idx ? new Color(0.32f, 0.25f, 0.14f, 0.98f) : new Color(0.13f, 0.15f, 0.18f, 0.95f);

            for (int c = content.childCount - 1; c >= 0; c--)
                Object.Destroy(content.GetChild(c).gameObject);

            if (idx == 0)
            {
                subHeader.text = BuildHeaderText() + "   <size=74%><color=#9EB4C8>(드래그 · 휠 스크롤)</color></size>";
                BuildEvolutionTab(content, font);
            }
            else if (idx == 1)
            {
                subHeader.text = "<color=#FFD27D><b>기본 무기 도감 (24종)</b></color>   <size=78%><color=#C8C0B4>직업별 기본 1종 + 추가 5종 · 모든 무기 교차 습득 가능 (드래그 · 휠 스크롤)</color></size>";
                BuildBaseWeaponTab(content, font);
            }
            else if (idx == 2)
            {
                subHeader.text = $"<color=#FFD27D><b>발견한 패시브 · 유물: {UnlockedPassiveCount + UnlockedRelicCount} / {PassiveWeaponSystem.TotalCount + RiftRelicSystem.TotalCount}</b></color>   <size=78%><color=#C8C0B4>패시브(3진화 후 4번 슬롯) · 유물(보스 처치) (드래그 · 휠 스크롤)</color></size>";
                BuildPassiveRelicTab(content, font);
            }
            else
            {
                subHeader.text = $"<color=#FFD27D><b>달성한 도전과제: {AchievementSystem.UnlockedCount} / {AchievementSystem.TotalCount}</b></color>   <size=78%><color=#C8C0B4>모든 도전과제는 달성 시 아이콘과 조건이 공개됩니다 (드래그 · 휠 스크롤)</color></size>";
                BuildAchievementTab(content, font);
            }
            content.anchoredPosition = Vector2.zero;
            scrollRect.verticalNormalizedPosition = 1f;
        }

        for (int t = 0; t < 4; t++)
        {
            int tabIdx = t;
            float x0 = 0.02f + t * 0.244f;
            float x1 = x0 + 0.232f;
            var btnRect = MakeRect("Tab_" + t, container, new Vector2(x0, 0.885f), new Vector2(x1, 0.975f));
            var img = btnRect.gameObject.AddComponent<Image>();
            img.color = new Color(0.13f, 0.15f, 0.18f, 0.95f);
            img.raycastTarget = true;
            var ol = btnRect.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.62f, 0.50f, 0.28f, 0.85f);
            ol.effectDistance = new Vector2(1, -1);
            var btn = btnRect.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            btn.onClick.AddListener(() => SelectTab(tabIdx));
            tabImages[t] = img;
            var lbl = MakeText(MakeRect("Label", btnRect, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f)), font, 18, TextAlignmentOptions.Center, 13);
            lbl.text = tabTitles[t];
        }

        SelectTab(Mathf.Clamp(initialTab, 0, 3));
    }

    private const float CardHeight = 76f;
    private const float CardGap = 8f;

    private static void BuildEvolutionTab(RectTransform content, TMP_FontAsset font)
    {
        int rows = (Recipes.Length + 1) / 2;
        content.sizeDelta = new Vector2(0f, rows * (CardHeight + CardGap) + 12f);
        for (int i = 0; i < Recipes.Length; i++)
        {
            var r = Recipes[i];
            int col = i % 2;
            int row = i / 2;
            float x0 = col == 0 ? 0.004f : 0.506f;
            float x1 = col == 0 ? 0.494f : 0.996f;
            float yTop = -(6f + row * (CardHeight + CardGap));

            var def = WeaponDatabase.Get(r.IconKind, r.IconChoice);
            Sprite customSp = SpriteForEvolution(r.EvolutionName) ?? (def != null ? def.Sprite : null);
            bool open = unlocked.Contains(r.EvolutionName);
            Color tint = !open ? new Color(0.14f, 0.16f, 0.20f, 0.85f) : Color.white;

            string text = open
                ? (r.IsTranscendent
                    ? $"<color=#FFD27D><b>★ {r.EvolutionName}</b></color>  <size=86%><color=#F2E8D5>{r.RecipeText}</color></size>\n<size=84%><color=#A9F7C7>{EffectSummary(r.EvolutionName)}</color></size>"
                    : $"<color=#7FFFA0><b>★ {r.EvolutionName}</b></color>  <size=86%><color=#F2E8D5>{r.RecipeText}</color></size>\n<size=84%><color=#FFD27D>{EffectSummary(r.EvolutionName)}</color></size>")
                : $"<color=#9FA8B2><b>???</b></color>\n<size=88%><color=#C8C0B4>{r.HintText}</color></size>";

            AddScrollCard(content, font, x0, x1, yTop, CardHeight, customSp, tint, text, open, r.IsTranscendent && open);
        }
    }

    private static void BuildBaseWeaponTab(RectTransform content, TMP_FontAsset font)
    {
        var ordered = new List<WeaponDefinition>(24);
        for (int k = 0; k < 4; k++)
            for (int c = 0; c < 6; c++)
            {
                var d = WeaponDatabase.Get((SurvivorClassKind)k, c);
                if (d != null) ordered.Add(d);
            }

        int rows = (ordered.Count + 1) / 2;
        content.sizeDelta = new Vector2(0f, rows * (CardHeight + CardGap) + 12f);
        for (int i = 0; i < ordered.Count; i++)
        {
            var d = ordered[i];
            int col = i % 2;
            int row = i / 2;
            float x0 = col == 0 ? 0.004f : 0.506f;
            float x1 = col == 0 ? 0.494f : 0.996f;
            float yTop = -(6f + row * (CardHeight + CardGap));

            string clsName = SurvivorClassDefinition.ClassName(d.Kind);
            string clsHex = d.Kind == SurvivorClassKind.Gunner ? "#FF9C6E"
                : d.Kind == SurvivorClassKind.Archer ? "#8CF0A4"
                : d.Kind == SurvivorClassKind.Mage ? "#C996FF"
                : "#7CCBFF";
            string starterTag = d.Choice == 0 ? " <size=84%><color=#FFD27D>[기본]</color></size>" : "";
            string desc = string.IsNullOrEmpty(d.Description) ? "" : d.Description.Replace("\n", " · ");
            string text = $"<color={clsHex}><b>[{clsName}]</b></color> <b>{d.Name}</b>{starterTag}\n<size=84%><color=#D8CFC0>{desc}</color></size>";

            AddScrollCard(content, font, x0, x1, yTop, CardHeight, d.Sprite, Color.white, text, true, false);
        }
    }

    private static void BuildPassiveRelicTab(RectTransform content, TMP_FontAsset font)
    {
        int pCount = PassiveWeaponSystem.TotalCount;
        int pRows = (pCount + 1) / 2;
        int rCount = RiftRelicSystem.TotalCount;
        int rRows = (rCount + 1) / 2;
        float secH = 34f;
        float totalH = secH + pRows * (CardHeight + CardGap) + 14f + secH + rRows * (CardHeight + CardGap) + 12f;
        content.sizeDelta = new Vector2(0f, totalH);

        float cursorY = -4f;
        AddSectionBanner(content, font, cursorY, secH, $"<color=#D3A4FF><b>4번 슬롯 패시브 무기 ({UnlockedPassiveCount}/{pCount})</b></color>   <size=82%><color=#C8C0B4>진화·초월 3개 완성 후 4번 슬롯 해금 · 최대 Lv.5</color></size>");
        cursorY -= secH + 4f;

        for (int i = 0; i < pCount; i++)
        {
            var kind = (PassiveWeaponKind)i;
            bool open = unlockedPassives.Contains(i);
            int col = i % 2;
            int row = i / 2;
            float x0 = col == 0 ? 0.004f : 0.506f;
            float x1 = col == 0 ? 0.494f : 0.996f;
            float yTop = cursorY - row * (CardHeight + CardGap);

            Color colTint = open ? PassiveWeaponSystem.ColorOf(kind) : new Color(0.18f, 0.20f, 0.24f, 0.85f);
            string rarityTag = PassiveWeaponSystem.IsRare(kind) ? "<color=#FFD27D>[희귀]</color>" : "<color=#9EC8FF>[일반]</color>";
            string text = open
                ? $"{rarityTag} <b>{PassiveWeaponSystem.NameOf(kind)}</b>\n<size=84%><color=#D8CFC0>Lv.1: {PassiveWeaponSystem.SummaryOf(kind, 1)} (최대 Lv.5)</color></size>"
                : $"<color=#9FA8B2><b>???</b></color> {rarityTag}\n<size=84%><color=#B6BEC8>진화 3개 완성 후 4번 슬롯에서 획득 시 해금</color></size>";

            AddScrollCard(content, font, x0, x1, yTop, CardHeight, PassiveWeaponSystem.IconSprite, colTint, text, open, open && PassiveWeaponSystem.IsRare(kind));
        }

        cursorY -= pRows * (CardHeight + CardGap) + 12f;
        AddSectionBanner(content, font, cursorY, secH, $"<color=#FFD27D><b>보스 균열 유물 ({UnlockedRelicCount}/{rCount})</b></color>   <size=82%><color=#C8C0B4>중간보스 · 보스 처치 시 3지선다 획득</color></size>");
        cursorY -= secH + 4f;

        for (int i = 0; i < rCount; i++)
        {
            var kind = (RiftRelicKind)i;
            bool open = unlockedRelics.Contains(i);
            int col = i % 2;
            int row = i / 2;
            float x0 = col == 0 ? 0.004f : 0.506f;
            float x1 = col == 0 ? 0.494f : 0.996f;
            float yTop = cursorY - row * (CardHeight + CardGap);

            Color colTint = open ? RelicColor(kind) : new Color(0.18f, 0.20f, 0.24f, 0.85f);
            string desc = RiftRelicSystem.DescOf(kind).Replace("\n", " · ");
            string text = open
                ? $"<color=#FFD27D><b>◆ {RiftRelicSystem.NameOf(kind)}</b></color>\n<size=86%><color=#F2E8D5>{desc}</color></size>"
                : "<color=#9FA8B2><b>???</b></color>\n<size=86%><color=#B6BEC8>중간보스 또는 보스 처치 후 유물 선택 시 해금</color></size>";

            AddScrollCard(content, font, x0, x1, yTop, CardHeight, RelicIconSprite, colTint, text, open, false);
        }
    }

    private static void AddSectionBanner(RectTransform content, TMP_FontAsset font, float yTop, float height, string richText)
    {
        var go = new GameObject("SectionBanner", typeof(RectTransform));
        go.transform.SetParent(content, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = new Vector2(0.006f, 1f);
        r.anchorMax = new Vector2(0.994f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.anchoredPosition = new Vector2(0f, yTop);
        r.sizeDelta = new Vector2(0f, height);
        var t = MakeText(MakeRect("Text", r, new Vector2(0.01f, 0f), new Vector2(0.99f, 1f)), font, 17, TextAlignmentOptions.MidlineLeft, 12);
        t.text = richText;
    }

    private static void AddScrollCard(RectTransform content, TMP_FontAsset font, float x0, float x1, float yTop, float height, Sprite icon, Color iconTint, string richText, bool unlockedState, bool goldBorder)
    {
        var go = new GameObject("CodexCard", typeof(RectTransform));
        go.transform.SetParent(content, false);
        var rowRect = (RectTransform)go.transform;
        rowRect.anchorMin = new Vector2(x0, 1f);
        rowRect.anchorMax = new Vector2(x1, 1f);
        rowRect.pivot = new Vector2(0.5f, 1f);
        rowRect.anchoredPosition = new Vector2(0f, yTop);
        rowRect.sizeDelta = new Vector2(0f, height);

        var bg = rowRect.gameObject.AddComponent<Image>();
        bg.color = unlockedState
            ? (goldBorder ? new Color(0.20f, 0.16f, 0.09f, 0.94f) : new Color(0.11f, 0.13f, 0.17f, 0.90f))
            : new Color(0.08f, 0.09f, 0.12f, 0.78f);
        bg.raycastTarget = false;

        if (goldBorder)
        {
            var ol = rowRect.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.88f, 0.72f, 0.28f, 0.75f);
            ol.effectDistance = new Vector2(1, -1);
        }

        var iconFrame = MakeRect("IconFrame", rowRect, new Vector2(0.015f, 0.10f), new Vector2(0.145f, 0.90f));
        var frameImg = iconFrame.gameObject.AddComponent<Image>();
        frameImg.color = new Color(0.05f, 0.06f, 0.09f, 0.92f);
        frameImg.raycastTarget = false;

        if (icon != null)
        {
            var iconRect = MakeRect("Icon", iconFrame, new Vector2(0.07f, 0.07f), new Vector2(0.93f, 0.93f));
            var iconImg = iconRect.gameObject.AddComponent<Image>();
            iconImg.sprite = icon;
            iconImg.color = iconTint;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
        }

        var label = MakeText(MakeRect("Text", rowRect, new Vector2(0.165f, 0.06f), new Vector2(0.98f, 0.94f)), font, 17, TextAlignmentOptions.MidlineLeft, 10);
        label.text = richText;
        label.overflowMode = TextOverflowModes.Ellipsis;
    }

    private static RectTransform MakeRect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    private static TMP_Text MakeText(RectTransform rect, TMP_FontAsset font, float size, TextAlignmentOptions align, float minSize)
    {
        var t = rect.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font; t.fontSize = size; t.alignment = align;
        t.color = Color.white; t.raycastTarget = false;
        t.enableAutoSizing = true; t.fontSizeMin = minSize; t.fontSizeMax = size;
        return t;
    }

    private static void BuildAchievementTab(RectTransform content, TMP_FontAsset font)
    {
        var list = AchievementSystem.All;
        int rows = (list.Length + 1) / 2;
        content.sizeDelta = new Vector2(0f, rows * (CardHeight + CardGap) + 12f);
        for (int i = 0; i < list.Length; i++)
        {
            var a = list[i];
            int col = i % 2;
            int row = i / 2;
            float x0 = col == 0 ? 0.004f : 0.506f;
            float x1 = col == 0 ? 0.494f : 0.996f;
            float yTop = -(6f + row * (CardHeight + CardGap));
            bool done = AchievementSystem.IsUnlocked(a.Id);

            var cardGo = new GameObject("Ach_" + i, typeof(RectTransform));
            cardGo.transform.SetParent(content, false);
            var cr = (RectTransform)cardGo.transform;
            cr.anchorMin = new Vector2(x0, 1f);
            cr.anchorMax = new Vector2(x1, 1f);
            cr.pivot = new Vector2(0.5f, 1f);
            cr.offsetMin = new Vector2(0f, yTop - CardHeight);
            cr.offsetMax = new Vector2(0f, yTop);

            var bg = cardGo.AddComponent<Image>();
            bg.color = done ? new Color(0.18f, 0.15f, 0.09f, 0.96f) : new Color(0.11f, 0.12f, 0.15f, 0.92f);
            bg.raycastTarget = false;
            var ol = cardGo.AddComponent<Outline>();
            ol.effectColor = done ? new Color(0.95f, 0.78f, 0.28f, 0.92f) : new Color(0.32f, 0.35f, 0.40f, 0.60f);
            ol.effectDistance = new Vector2(1.2f, -1.2f);

            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(cr, false);
            var ir = (RectTransform)iconGo.transform;
            ir.anchorMin = new Vector2(0.02f, 0.10f);
            ir.anchorMax = new Vector2(0.165f, 0.90f);
            ir.offsetMin = ir.offsetMax = Vector2.zero;
            var iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = AchievementSystem.IconFor(i);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconImg.color = done ? Color.white : new Color(0.12f, 0.13f, 0.17f, 0.88f);

            var txt = MakeText(MakeRect("Text", cr, new Vector2(0.185f, 0.08f), new Vector2(0.97f, 0.92f)), font, 14, TextAlignmentOptions.Left, 11);
            if (done)
                txt.text = $"<color=#FFD27D><b>★ {a.Title}</b></color>  <size=82%><color=#7FFFA0>[달성 완료]</color></size>\n<size=84%><color=#E8E2D5>{a.Description}</color></size>";
            else
                txt.text = "<color=#9AA4B2><b>???</b></color>\n<size=84%><color=#78808C>조건을 달성하면 아이콘과 내용이 해금됩니다.</color></size>";
        }
    }
}
