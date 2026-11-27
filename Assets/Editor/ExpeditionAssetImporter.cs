#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
public class ExpeditionAssetImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/Expedition/"))return;
        var t=(TextureImporter)assetImporter;
        t.textureType=TextureImporterType.Default;t.alphaIsTransparency=true;
        t.npotScale=TextureImporterNPOTScale.None;t.mipmapEnabled=false;t.filterMode=FilterMode.Point;t.wrapMode=TextureWrapMode.Clamp;
        t.textureCompression=TextureImporterCompression.Uncompressed;t.maxTextureSize=2048;
    }
    [MenuItem("Tools/WaveSurvival/Refresh Expedition Art")]
    static void RefreshArt()
    {
        foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/Expedition"}))
            AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid),ImportAssetOptions.ForceUpdate);
        Debug.Log("Expedition art import refreshed.");
    }
}
#endif
