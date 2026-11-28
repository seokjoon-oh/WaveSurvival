#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class ExpeditionAssetImporter : AssetPostprocessor
{
    private const string Root = "Assets/Resources/Expedition/";
    private const string WeaponAtlasPath = Root + "WeaponExpansionAtlas.png";

    private static void Configure(TextureImporter texture)
    {
        texture.textureType = TextureImporterType.Default;
        // Texture type and texture shape are independent. A Cubemap cannot be loaded as Texture2D.
        texture.textureShape = TextureImporterShape.Texture2D;
        texture.alphaIsTransparency = true;
        texture.npotScale = TextureImporterNPOTScale.None;
        texture.mipmapEnabled = false;
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.textureCompression = TextureImporterCompression.Uncompressed;
        texture.maxTextureSize = 2048;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root, System.StringComparison.Ordinal)) return;
        Configure((TextureImporter)assetImporter);
    }

    [MenuItem("Tools/WaveSurvival/Refresh Expedition Art")]
    static void RefreshArt()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        { Debug.LogWarning("Stop Play mode before refreshing Expedition art."); return; }
        // Do not filter by t:Texture2D: that excludes the Cubemaps we need to repair.
        int count = 0;
        foreach (var path in AssetDatabase.GetAllAssetPaths())
        {
            if (!path.StartsWith(Root, System.StringComparison.Ordinal)) continue;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            Configure(importer);
            importer.SaveAndReimport();
            count++;
        }
        Debug.Log("Expedition art refreshed as Texture2D: " + count + " textures.");
    }

    [MenuItem("Tools/WaveSurvival/Repair Phase 14 Weapon Atlas")]
    public static void RepairWeaponAtlas()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        { Debug.LogWarning("Stop Play mode before repairing the weapon atlas."); return; }
        AssetDatabase.ImportAsset(WeaponAtlasPath,
            ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(WeaponAtlasPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("Weapon atlas PNG is missing or could not be imported: " + WeaponAtlasPath);
            return;
        }
        Configure(importer);
        importer.SaveAndReimport();
        var texture = Resources.Load<Texture2D>("Expedition/WeaponExpansionAtlas");
        if (texture == null)
        {
            var actual = AssetDatabase.LoadMainAssetAtPath(WeaponAtlasPath);
            Debug.LogError("Weapon atlas resource is still unavailable. Imported type: " +
                (actual != null ? actual.GetType().Name : "null") + ". Path: " + WeaponAtlasPath);
            return;
        }
        Debug.Log("Phase 14 weapon atlas repaired: Texture2D " + texture.width + " x " + texture.height, texture);
    }
}
#endif
