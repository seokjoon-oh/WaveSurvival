using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

// Cross-deployment persistent storage for WebGL (itch.io & GitHub Pages) + Standalone/Editor.
// On WebGL, Unity's PlayerPrefs (IDBFS) is scoped to the URL pathname (/html/<upload_id>/),
// so itch.io updates wipe PlayerPrefs. Mirroring to window.localStorage (origin-scoped)
// keeps Codex unlocks, nickname, and device tag intact across every itch.io re-upload.
public static class PersistentStorage
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern string WS_StorageGet(string key);

    [DllImport("__Internal")]
    private static extern void WS_StorageSet(string key, string value);

    [DllImport("__Internal")]
    private static extern string WS_PromptText(string message, string defaultValue);

    [DllImport("__Internal")]
    private static extern void WS_OpenNicknameModal(string goName, string methodName, string currentValue, float xNorm, float yTopNorm, float wNorm, float hNorm);
#endif

    public static void OpenWebNicknameInline(string gameObjectName, string methodName, string currentValue, float xNorm, float yTopNorm, float wNorm, float hNorm)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLInput.captureAllKeyboardInput = false;
        try { WS_OpenNicknameModal(gameObjectName ?? "", methodName ?? "", currentValue ?? "", xNorm, yTopNorm, wNorm, hNorm); } catch { WebGLInput.captureAllKeyboardInput = true; }
#endif
    }

    public static void RestoreWebKeyboardCapture()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLInput.captureAllKeyboardInput = true;
#endif
    }

    public static bool TryPromptWebText(string message, string defaultValue, out string result)
    {
        result = defaultValue;
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            string raw = WS_PromptText(message ?? "", defaultValue ?? "");
            if (raw != null && raw != "__CANCEL__")
            {
                result = raw;
                return true;
            }
        }
        catch { }
#endif
        return false;
    }

    public static string GetString(string key, string defaultValue = "")
    {
        if (string.IsNullOrEmpty(key)) return defaultValue;
        string prefVal = PlayerPrefs.GetString(key, "");
#if UNITY_WEBGL && !UNITY_EDITOR
        string webVal = "";
        try { webVal = WS_StorageGet(key) ?? ""; } catch { webVal = ""; }
        if (!string.IsNullOrEmpty(webVal))
        {
            if (prefVal != webVal)
            {
                try { PlayerPrefs.SetString(key, webVal); PlayerPrefs.Save(); } catch { }
            }
            return webVal;
        }
        if (!string.IsNullOrEmpty(prefVal))
        {
            // One-time migration from existing PlayerPrefs (e.g. GitHub Pages) into localStorage.
            try { WS_StorageSet(key, prefVal); } catch { }
            return prefVal;
        }
        return defaultValue;
#else
        return string.IsNullOrEmpty(prefVal) ? defaultValue : prefVal;
#endif
    }

    public static void SetString(string key, string value)
    {
        if (string.IsNullOrEmpty(key)) return;
        string safe = value ?? "";
        try { PlayerPrefs.SetString(key, safe); PlayerPrefs.Save(); } catch { }
#if UNITY_WEBGL && !UNITY_EDITOR
        try { WS_StorageSet(key, safe); } catch { }
#endif
    }

    // Union-merges pipe-delimited values from both PlayerPrefs and WebGL localStorage
    // so no previously unlocked Codex item is ever lost during migration.
    public static HashSet<string> LoadMergedStringSet(string key)
    {
        var set = new HashSet<string>();
        AddPipeItems(set, PlayerPrefs.GetString(key, ""));
#if UNITY_WEBGL && !UNITY_EDITOR
        try { AddPipeItems(set, WS_StorageGet(key) ?? ""); } catch { }
#endif
        if (set.Count > 0) SaveStringSet(key, set);
        return set;
    }

    public static HashSet<int> LoadMergedIntSet(string key)
    {
        var set = new HashSet<int>();
        AddPipeInts(set, PlayerPrefs.GetString(key, ""));
#if UNITY_WEBGL && !UNITY_EDITOR
        try { AddPipeInts(set, WS_StorageGet(key) ?? ""); } catch { }
#endif
        if (set.Count > 0) SaveIntSet(key, set);
        return set;
    }

    public static void SaveStringSet(string key, HashSet<string> set)
    {
        var sb = new StringBuilder();
        foreach (string s in set)
        {
            if (string.IsNullOrEmpty(s)) continue;
            if (sb.Length > 0) sb.Append('|');
            sb.Append(s);
        }
        SetString(key, sb.ToString());
    }

    public static void SaveIntSet(string key, HashSet<int> set)
    {
        var sb = new StringBuilder();
        foreach (int id in set)
        {
            if (sb.Length > 0) sb.Append('|');
            sb.Append(id);
        }
        SetString(key, sb.ToString());
    }

    private static void AddPipeItems(HashSet<string> set, string raw)
    {
        if (string.IsNullOrEmpty(raw)) return;
        foreach (string item in raw.Split('|'))
            if (!string.IsNullOrEmpty(item)) set.Add(item);
    }

    private static void AddPipeInts(HashSet<int> set, string raw)
    {
        if (string.IsNullOrEmpty(raw)) return;
        foreach (string item in raw.Split('|'))
            if (int.TryParse(item, out int id)) set.Add(id);
    }
}
