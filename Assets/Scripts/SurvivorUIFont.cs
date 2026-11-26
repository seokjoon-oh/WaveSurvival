using TMPro;
using UnityEngine;

public static class SurvivorUIFont
{
    private static TMP_FontAsset shared;
    private static bool loaded;
    public static TMP_FontAsset Resolve(TMP_FontAsset previous)
    {
        if (!loaded)
        {
            loaded = true;
            shared = Resources.Load<TMP_FontAsset>("SurvivorUIFont");
            if (shared == null) Debug.LogWarning("한글 UI 폰트가 없습니다. Tools > WaveSurvival > Build Korean UI Font를 실행하세요.");
        }
        return shared != null ? shared : previous != null ? previous : TMP_Settings.defaultFontAsset;
    }
}
