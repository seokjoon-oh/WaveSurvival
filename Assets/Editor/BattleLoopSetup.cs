#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Make the existing BattleLoop a build dependency, including when it lived outside Resources.
[InitializeOnLoad]
public static class BattleLoopSetup
{
    static BattleLoopSetup(){EditorApplication.delayCall+=AutoPrepare;}
    private static void AutoPrepare(){if(!EditorApplication.isPlayingOrWillChangePlaymode)Prepare(false);}
    [MenuItem("Tools/WaveSurvival/Prepare BattleLoop Music")]
    public static void PrepareMenu(){Prepare(true);}
    private static void Prepare(bool report)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        const string folder="Assets/Resources/Expedition/Music";
        foreach(string guid in AssetDatabase.FindAssets("BattleLoop t:AudioClip"))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid);
            if(Path.GetFileNameWithoutExtension(path)!="BattleLoop")continue;
            string target=folder+"/BattleLoop"+Path.GetExtension(path);
            if(path==target||AssetDatabase.LoadAssetAtPath<AudioClip>(target)!=null)
            {if(report)Debug.Log("BattleLoop 준비 완료: "+target);return;}
            Directory.CreateDirectory(folder);AssetDatabase.Refresh();
            if(AssetDatabase.CopyAsset(path,target)){AssetDatabase.ImportAsset(target);if(report)Debug.Log("BattleLoop 전투곡 연결 완료: "+target);}
            else Debug.LogWarning("BattleLoop 복사 실패. RegionMusic의 Stage One Battle 필드에 원본 클립을 연결하세요.");
            return;
        }
        if(report)Debug.LogWarning("프로젝트에서 BattleLoop 오디오를 찾지 못했습니다. 기존 파일을 먼저 넣어 주세요. 대체곡은 자동 제공됩니다.");
    }
}
#endif
