using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Discovery-based Weapon Evolution Codex:
// Shows mysterious hints ("???") until the player actually evolves that synergy weapon in a run,
// then permanently unlocks its name and exact recipe in PlayerPrefs.
public static class EvolutionCodex
{
    private const string PrefKey = "WaveSurvival.EvolutionCodex.Unlocked";

    public readonly struct RecipeInfo
    {
        public readonly string EvolutionName;
        public readonly string RecipeText;
        public readonly string HintText;
        public RecipeInfo(string name, string recipe, string hint)
        {
            EvolutionName = name;
            RecipeText = recipe;
            HintText = hint;
        }
    }

    public static readonly RecipeInfo[] Recipes =
    {
        new RecipeInfo("운석 포격", "로켓 발사기 + 폭렬 마법", "폭발하는 화약 무기와 불꽃 마법이 만날 때"),
        new RecipeInfo("역병 뇌전", "맹독궁 + 연쇄 번개", "독이 스민 화살과 연쇄 번개가 서로 얽힐 때"),
        new RecipeInfo("영혼 수확자", "사신의 낫 + 카타나", "죽음의 낫과 예리한 검술이 어우러질 때"),
        new RecipeInfo("폭풍 연발", "속사궁 + 기관총", "빠른 활시위와 연사 화기가 함께 몰아칠 때"),
        new RecipeInfo("천공 관통포", "저격총 + 장궁", "장거리 저격 화기와 긴 활이 한 곳을 겨눌 때"),
        new RecipeInfo("화염 대검", "대검 + 폭렬 마법", "거대한 양손검에 폭발하는 마력이 깃들 때"),
        new RecipeInfo("폭풍 산탄포", "샷건 + 산탄궁", "부채꼴 산탄과 다중 화살이 동시에 쏟아질 때"),
        new RecipeInfo("성좌 레일건", "집중 마력탄 + 성좌 구체", "응축된 마력과 별빛 구체가 하나로 꿰뚫을 때"),
        new RecipeInfo("빙결 화염포", "화염탄 발사기 + 빙결궁", "타오르는 화염탄과 얼음 화살이 충돌할 때"),
        new RecipeInfo("광전사의 도끼", "전투 도끼 + 레이피어", "무거운 도끼에 예리한 연격이 더해질 때"),
    };

    private static HashSet<string> unlocked;

    private static void EnsureLoaded()
    {
        if (unlocked != null) return;
        unlocked = new HashSet<string>();
        string raw = PlayerPrefs.GetString(PrefKey, "");
        if (string.IsNullOrEmpty(raw)) return;
        foreach (string item in raw.Split('|'))
            if (!string.IsNullOrEmpty(item)) unlocked.Add(item);
    }

    public static bool IsUnlocked(string evolutionName)
    {
        EnsureLoaded();
        return unlocked.Contains(evolutionName);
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

    public static void Unlock(string evolutionName)
    {
        if (string.IsNullOrEmpty(evolutionName)) return;
        EnsureLoaded();
        if (!unlocked.Add(evolutionName)) return;
        var sb = new StringBuilder();
        foreach (string s in unlocked)
        {
            if (sb.Length > 0) sb.Append('|');
            sb.Append(s);
        }
        PlayerPrefs.SetString(PrefKey, sb.ToString());
        PlayerPrefs.Save();
    }

    public static string BuildDisplayText()
    {
        EnsureLoaded();
        var sb = new StringBuilder();
        sb.AppendLine($"<color=#FFD27D><b>발견한 시너지 진화: {UnlockedCount} / {Recipes.Length}</b></color>");
        sb.AppendLine("<size=78%><color=#C8C0B4>조건: 조합 무기 2종을 함께 장착하고 Lv.5에 도달하면 진화 카드가 등장합니다.</color></size>\n");
        for (int i = 0; i < Recipes.Length; i++)
        {
            var r = Recipes[i];
            if (unlocked.Contains(r.EvolutionName))
                sb.AppendLine($"<color=#7FFFA0>★ <b>{r.EvolutionName}</b></color>   <color=#F2E8D5>{r.RecipeText}</color>");
            else
                sb.AppendLine($"<color=#9FA8B2><b>???</b></color>   <size=86%><color=#C8C0B4>힌트: {r.HintText}</color></size>");
        }
        return sb.ToString().TrimEnd();
    }
}
