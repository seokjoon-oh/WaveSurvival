using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Hybrid Endless Mode Leaderboard:
// - Saves & displays local TOP 10 immediately via PlayerPrefs.
// - When SupabaseUrl & SupabaseAnonKey are filled in, automatically syncs with Supabase PostgreSQL online TOP 10 (WebGL/PC/Mobile).
public static class EndlessLeaderboard
{
    // === 온라인 랭킹 연동 설정 (Supabase Project Settings -> API 에서 복사해 붙여넣으세요) ===
    public const string SupabaseUrl = "https://fbkxlwewffplwqcpsmcu.supabase.co";
    public const string SupabaseAnonKey = "sb_publishable_OsuPu9R_Eu2dLKWm5sHlCg_9iaFST_C";  // 여기에 복사한 sb_publishable_... 키 붙여넣기
    private const string TableName = "endless_leaderboard";

    private const string LocalListKey = "WaveSurvival.EndlessLeaderboard.V1";
    private const string NicknameKey = "WaveSurvival.PlayerNickname";
    private const string DeviceTagKey = "WaveSurvival.DeviceTag";

    public static bool IsOnlineConfigured =>
        !string.IsNullOrWhiteSpace(SupabaseUrl) && !string.IsNullOrWhiteSpace(SupabaseAnonKey);

    public static string SavedNickname
    {
        get => PlayerPrefs.GetString(NicknameKey, "모험가");
        set
        {
            string clean = SanitizeName(value);
            PlayerPrefs.SetString(NicknameKey, clean);
            PlayerPrefs.Save();
        }
    }

    public static string DeviceTag
    {
        get
        {
            string tag = PlayerPrefs.GetString(DeviceTagKey, "");
            if (tag.Length != 4)
            {
                tag = UnityEngine.Random.Range(1000, 10000).ToString();
                PlayerPrefs.SetString(DeviceTagKey, tag);
                PlayerPrefs.Save();
            }
            return tag;
        }
    }

    public static string FormatTaggedName(string raw) => SanitizeName(raw) + "#" + DeviceTag;

    [Serializable]
    public class Entry
    {
        public string player_name;
        public string class_name;
        public int endless_wave;
        public long total_damage;
        public int survival_seconds;
    }

    [Serializable]
    private class EntryListWrapper
    {
        public List<Entry> items = new List<Entry>();
    }

    public static string SanitizeName(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "모험가";
        string trimmed = raw.Trim().Replace("\n", "").Replace("\r", "").Replace("\"", "").Replace("\\", "").Replace("#", "");
        if (trimmed.Length == 0) return "모험가";
        return trimmed.Length > 7 ? trimmed.Substring(0, 7) : trimmed;
    }

    public static List<Entry> LoadLocal()
    {
        string json = PlayerPrefs.GetString(LocalListKey, "");
        if (string.IsNullOrEmpty(json)) return new List<Entry>();
        try
        {
            var wrap = JsonUtility.FromJson<EntryListWrapper>(json);
            if (wrap != null && wrap.items != null)
            {
                SortEntries(wrap.items);
                return wrap.items;
            }
        }
        catch { }
        return new List<Entry>();
    }

    private static void SaveLocal(Entry entry)
    {
        var list = LoadLocal();
        list.Add(entry);
        SortEntries(list);
        if (list.Count > 10) list.RemoveRange(10, list.Count - 10);
        var wrap = new EntryListWrapper { items = list };
        PlayerPrefs.SetString(LocalListKey, JsonUtility.ToJson(wrap));
        PlayerPrefs.Save();
    }

    private static void SortEntries(List<Entry> list)
    {
        list.Sort((a, b) =>
        {
            int cmp = b.endless_wave.CompareTo(a.endless_wave);
            if (cmp != 0) return cmp;
            cmp = b.total_damage.CompareTo(a.total_damage);
            return cmp != 0 ? cmp : b.survival_seconds.CompareTo(a.survival_seconds);
        });
    }

    public static string FormatTime(int seconds)
    {
        int s = Mathf.Max(0, seconds);
        return $"{s / 60:00}:{s % 60:00}";
    }

    public static string FormatDamage(long dmg)
    {
        if (dmg >= 100000000L) return (dmg / 100000000.0).ToString("0.0") + "억";
        if (dmg >= 10000L) return (dmg / 10000.0).ToString(dmg >= 1000000L ? "0" : "0.0") + "만";
        return dmg.ToString("N0");
    }

    public static void Submit(MonoBehaviour runner, string playerName, string className, int endlessWave, int survivalSeconds, Action<bool, string> onDone, long totalDamage = 0)
    {
        int wave = Mathf.Clamp(endlessWave, 1, 999);
        int secs = Mathf.Clamp(survivalSeconds, 1, 86400);
        long dmg = totalDamage < 0 ? 0 : totalDamage;
        string cleanName = SanitizeName(playerName);
        SavedNickname = cleanName;
        string taggedName = FormatTaggedName(cleanName);

        var entry = new Entry
        {
            player_name = taggedName,
            class_name = string.IsNullOrEmpty(className) ? "모험가" : className,
            endless_wave = wave,
            total_damage = dmg,
            survival_seconds = secs
        };
        SaveLocal(entry);

        if (!IsOnlineConfigured || runner == null)
        {
            onDone?.Invoke(true, "로컬 기록에 등록되었습니다!");
            return;
        }
        runner.StartCoroutine(SubmitOnlineRoutine(entry, onDone));
    }

    private static IEnumerator SubmitOnlineRoutine(Entry entry, Action<bool, string> onDone)
    {
        string url = SupabaseUrl.TrimEnd('/') + "/rest/v1/" + TableName;
        string body = JsonUtility.ToJson(entry);
        using (var req = new UnityWebRequest(url, "POST"))
        {
            byte[] bytes = Encoding.UTF8.GetBytes(body);
            req.uploadHandler = new UploadHandlerRaw(bytes);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("apikey", SupabaseAnonKey);
            if (SupabaseAnonKey.StartsWith("eyJ")) req.SetRequestHeader("Authorization", "Bearer " + SupabaseAnonKey);
            req.SetRequestHeader("Prefer", "return=minimal");
            req.timeout = 8;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
                onDone?.Invoke(true, "온라인 랭킹에 등록되었습니다!");
            else
                onDone?.Invoke(false, "로컬 저장 완료 (온라인 전송 실패)");
        }
    }

    public static void FetchTop(MonoBehaviour runner, Action<List<Entry>, bool> onDone)
    {
        if (!IsOnlineConfigured || runner == null)
        {
            onDone?.Invoke(LoadLocal(), false);
            return;
        }
        runner.StartCoroutine(FetchOnlineRoutine(onDone));
    }

    private static IEnumerator FetchOnlineRoutine(Action<List<Entry>, bool> onDone)
    {
        string url = SupabaseUrl.TrimEnd('/') + "/rest/v1/" + TableName +
            "?select=player_name,class_name,endless_wave,total_damage,survival_seconds&order=endless_wave.desc,total_damage.desc&limit=10";
        using (var req = UnityWebRequest.Get(url))
        {
            req.SetRequestHeader("apikey", SupabaseAnonKey);
            if (SupabaseAnonKey.StartsWith("eyJ")) req.SetRequestHeader("Authorization", "Bearer " + SupabaseAnonKey);
            req.timeout = 8;
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                string raw = req.downloadHandler.text;
                try
                {
                    var wrap = JsonUtility.FromJson<EntryListWrapper>("{\"items\":" + raw + "}");
                    var list = wrap != null && wrap.items != null ? wrap.items : new List<Entry>();
                    SortEntries(list);
                    onDone?.Invoke(list, true);
                    yield break;
                }
                catch { }
            }
            onDone?.Invoke(LoadLocal(), false);
        }
    }
}
