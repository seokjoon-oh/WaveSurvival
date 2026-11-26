using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class SurvivorUIFontBuilder
{
    private const string AssetPath = "Assets/Resources/SurvivorUIFont.asset";
    public static string RequiredCharacters()
    {
        var chars = new SortedSet<char>();
        for (int i = 32; i <= 126; i++) chars.Add((char)i);
        foreach (char c in "이동재장전마력회복전투준비성장가속균열의밤·×→") chars.Add(c);
        if (Directory.Exists("Assets/Scripts"))
            foreach (var file in Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories))
                foreach (char c in File.ReadAllText(file))
                    if ((c >= '\uAC00' && c <= '\uD7A3') || (c >= '\u3131' && c <= '\u318E')) chars.Add(c);
        return new string(chars.ToArray());
    }

    [MenuItem("Tools/WaveSurvival/Build Korean UI Font")]
    public static void BuildFont()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Play를 종료하고 실행하세요."); return; }
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
        var source = Selection.activeObject as Font;
        if (source == null && Selection.activeObject is TMP_FontAsset selected) source = selected.sourceFontFile;
        if (source == null && existing != null) source = existing.sourceFontFile;
        if (source == null)
            foreach (string guid in AssetDatabase.FindAssets("t:Font", new[] { "Assets" }))
            {
                var candidate = AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(guid));
                if (candidate != null && "한글이동재장전".All(c => candidate.HasCharacter(c))) { source = candidate; break; }
            }
        if (source == null || !"한글이동재장전".All(c => source.HasCharacter(c)))
        {
            Debug.LogError("한글을 지원하는 원본 TTF/OTF 파일을 Assets/Fonts에 넣고 Project에서 그 파일을 선택한 뒤 다시 실행하세요. SDF 그림만으로는 새 글자를 추가할 수 없습니다.");
            return;
        }
        if (existing != null && existing.sourceFontFile != source)
        {
            Debug.LogError("이미 생성된 SurvivorUIFont의 원본과 다릅니다. 기존 SurvivorUIFont를 선택해 갱신하거나, 해당 생성 에셋을 별도로 백업/삭제한 뒤 새 폰트로 생성하세요.");
            return;
        }
        Directory.CreateDirectory("Assets/Resources");
        AssetDatabase.Refresh();
        var font = existing != null ? existing : TMP_FontAsset.CreateFontAsset(source, 48, 5,
            GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
        if (font == null) { Debug.LogError("폰트 생성 실패: 원본 Font Import Settings의 Include Font Data를 확인하세요."); return; }
        font.name = "SurvivorUIFont";
        font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        font.isMultiAtlasTexturesEnabled = true;
        string missing;
        bool complete = font.TryAddCharacters(RequiredCharacters(), out missing);
        if (existing == null) AssetDatabase.CreateAsset(font, AssetPath);
        SaveAtlas(font);
        Selection.activeObject = font;
        EditorGUIUtility.PingObject(font);
        if (complete) Debug.Log("한글 UI 폰트 준비 완료. Play에서 확인 후 Web/Android를 새로 빌드하세요.", font);
        else Debug.LogError("폰트에 없는 글자가 있습니다: " + missing + " / 다른 한글 원본 폰트가 필요합니다.", font);
    }
    public static void SaveAtlas(TMP_FontAsset font)
    {
        string path = AssetDatabase.GetAssetPath(font);
        if (font.material != null && !AssetDatabase.Contains(font.material)) AssetDatabase.AddObjectToAsset(font.material, path);
        foreach (var texture in font.atlasTextures)
            if (texture != null && !AssetDatabase.Contains(texture)) AssetDatabase.AddObjectToAsset(texture, path);
        EditorUtility.SetDirty(font);
        if (font.material != null) EditorUtility.SetDirty(font.material);
        foreach (var texture in font.atlasTextures) if (texture != null) EditorUtility.SetDirty(texture);
        AssetDatabase.SaveAssets();
    }
}

// Fail early with a specific fix rather than shipping another unreadable build.
public sealed class SurvivorUIFontBuildCheck : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;
    public void OnPreprocessBuild(BuildReport report)
    {
        var font = Resources.Load<TMP_FontAsset>("SurvivorUIFont");
        if (font == null || font.sourceFontFile == null || font.atlasPopulationMode != AtlasPopulationMode.Dynamic)
            throw new BuildFailedException("Tools > WaveSurvival > Build Korean UI Font를 먼저 실행하세요. Dynamic 한글 원본 폰트가 필요합니다.");
        if (!font.HasCharacters(SurvivorUIFontBuilder.RequiredCharacters(), out uint[] missing, false, true))
            throw new BuildFailedException("UI 폰트에 필요한 글자가 빠졌습니다. Build Korean UI Font를 다시 실행하고 Console의 누락 글자를 확인하세요.");
        SurvivorUIFontBuilder.SaveAtlas(font);
    }
}
