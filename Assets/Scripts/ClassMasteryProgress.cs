using UnityEngine;

// Phase 156: Tracks per-class campaign clear (Stage 3) and best Endless wave locally via PersistentStorage.
public static class ClassMasteryProgress
{
    private static string ClearKey(SurvivorClassKind kind) => "WaveSurvival.ClassClear." + (int)kind;
    private static string EndlessKey(SurvivorClassKind kind) => "WaveSurvival.ClassBestEndless." + (int)kind;

    public static bool HasClearedCampaign(SurvivorClassKind kind)
        => PersistentStorage.GetString(ClearKey(kind), "0") == "1";

    public static int BestEndlessWave(SurvivorClassKind kind)
    {
        string raw = PersistentStorage.GetString(EndlessKey(kind), "0");
        return int.TryParse(raw, out int v) ? Mathf.Max(0, v) : 0;
    }

    public static void RecordCampaignClear(SurvivorClassKind kind)
    {
        PersistentStorage.SetString(ClearKey(kind), "1");
    }

    public static void RecordEndlessWave(SurvivorClassKind kind, int endlessWave)
    {
        if (endlessWave <= 0) return;
        int prev = BestEndlessWave(kind);
        if (endlessWave > prev)
            PersistentStorage.SetString(EndlessKey(kind), endlessWave.ToString());
    }

    public static string BadgeLine(SurvivorClassKind kind)
    {
        bool cleared = HasClearedCampaign(kind);
        int bestEw = BestEndlessWave(kind);
        if (cleared && bestEw > 0)
            return $"<color=#FFD27D>★ 3지역 정복 · 최고 무한 {bestEw}W</color>";
        if (cleared)
            return "<color=#FFD27D>★ 3지역 정복 완료</color>";
        if (bestEw > 0)
            return $"<color=#9BE8C4>최고 기록 · 무한 {bestEw}W</color>";
        return "<color=#8E9AA8>미클리어 · 도전 대기</color>";
    }
}
