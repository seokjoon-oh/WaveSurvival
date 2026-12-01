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
        get => PersistentStorage.GetString(NicknameKey, "모험가");
        set
        {
            string clean = SanitizeName(value);
            PersistentStorage.SetString(NicknameKey, clean);
        }
    }

    public static string DeviceTag
    {
        get
        {
            string tag = PersistentStorage.GetString(DeviceTagKey, "");
            if (tag.Length != 4)
            {
                tag = UnityEngine.Random.Range(1000, 10000).ToString();
                PersistentStorage.SetString(DeviceTagKey, tag);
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
        public string build_summary;
    }

    [Serializable]
    private class LegacyEntry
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

    public readonly struct BuildSlotInfo
    {
        public readonly bool IsPassive;
        public readonly SurvivorClassKind WeaponKind;
        public readonly int WeaponChoice;
        public readonly PassiveWeaponKind PassiveKind;
        public readonly string Name;
        public readonly int Rank;
        public readonly char Tier; // 'B' Base, 'E' Evolved, 'T' Transcendent, 'P' Passive
        public readonly long Damage;

        public BuildSlotInfo(bool isPassive, SurvivorClassKind wKind, int wChoice, PassiveWeaponKind pKind, string name, int rank, char tier, long damage = 0L)
        {
            IsPassive = isPassive;
            WeaponKind = wKind;
            WeaponChoice = wChoice;
            PassiveKind = pKind;
            Name = name;
            Rank = rank;
            Tier = tier;
            Damage = damage < 0L ? 0L : damage;
        }
    }

    public static string EncodeBuild(PlayerAutoAttack attack)
    {
        if (attack == null) return "";
        var parts = new List<string>(6);
        var xp = attack.GetComponent<PlayerExperience>();
        if (xp != null && xp.Level > 0) parts.Add($"L:{xp.Level}");
        var hp = attack.GetComponent<PlayerHealth>();
        var mv = attack.GetComponent<PlayerMovement>();
        var c = attack.CommonUpgrades;
        int maxHp = hp != null ? hp.MaxHealth : 0;
        int move10 = mv != null ? Mathf.RoundToInt(mv.MoveSpeed * 10f) : 0;
        int dmgBonus = c != null ? CombatNumbers.FromLegacy(c.Damage) : 0;
        int spdPct = c != null ? Mathf.RoundToInt(c.SpeedPower * 100f) : 0;
        int sizePct = c != null ? c.Size * 10 : 0;
        int chargePct = attack.Skills != null ? Mathf.RoundToInt(attack.Skills.ChargeMultiplier * 100f) : 100;
        parts.Add($"S:{maxHp}:{move10}:{dmgBonus}:{spdPct}:{sizePct}:{chargePct}");
        int count = Mathf.Min(4, attack.WeaponCount);
        int slotAdded = 0;
        for (int i = 0; i < count; i++)
        {
            var w = attack.WeaponAt(i);
            if (w == null) continue;
            char tier = w.Transcendent ? 'T' : w.Evolved ? 'E' : 'B';
            string safeName = SanitizeToken(w.Name);
            long dmg = attack.SlotDamage(i);
            parts.Add($"W:{(int)w.Kind}:{w.Choice}:{w.Rank}:{tier}:{safeName}:{dmg}");
            slotAdded++;
        }
        if (PassiveWeaponSystem.Active != null && PassiveWeaponSystem.Active.HasPassive && slotAdded < 4)
        {
            var p = PassiveWeaponSystem.Active;
            string safeName = SanitizeToken(PassiveWeaponSystem.NameOf(p.CurrentKind));
            parts.Add($"P:{(int)p.CurrentKind}:{p.Level}:{safeName}");
        }
        return string.Join("|", parts);
    }

    public static int DecodePlayerLevel(string buildSummary)
    {
        if (string.IsNullOrWhiteSpace(buildSummary)) return 0;
        string[] tokens = buildSummary.Split('|');
        for (int i = 0; i < tokens.Length; i++)
        {
            string tok = tokens[i];
            if (tok.StartsWith("L:") && int.TryParse(tok.Substring(2), out int lv) && lv > 0)
                return lv;
        }
        return 0;
    }

    public static string DecodeStatsLine(string buildSummary)
    {
        if (string.IsNullOrWhiteSpace(buildSummary)) return "";
        string[] tokens = buildSummary.Split('|');
        for (int i = 0; i < tokens.Length; i++)
        {
            string tok = tokens[i];
            if (!tok.StartsWith("S:")) continue;
            string[] f = tok.Split(':');
            if (f.Length < 7) continue;
            int.TryParse(f[1], out int hp);
            int.TryParse(f[2], out int move10);
            int.TryParse(f[3], out int dmgBonus);
            int.TryParse(f[4], out int spdPct);
            int.TryParse(f[5], out int sizePct);
            int.TryParse(f[6], out int chargePct);
            return $"체력 <color=#7FFFA0><b>{hp}</b></color>  ·  이속 <b>{move10 / 10f:0.0}</b>  ·  공격 <color=#FFD27D><b>+{CombatNumbers.Format(dmgBonus)}</b></color>  ·  공속 <b>+{spdPct}%</b>  ·  크기 <b>+{sizePct}%</b>  ·  궁충전 <b>{chargePct}%</b>";
        }
        return "";
    }

    public static List<BuildSlotInfo> DecodeBuild(string buildSummary)
    {
        var result = new List<BuildSlotInfo>(4);
        if (string.IsNullOrWhiteSpace(buildSummary)) return result;
        string[] tokens = buildSummary.Split('|');
        for (int i = 0; i < tokens.Length; i++)
        {
            string tok = tokens[i];
            if (string.IsNullOrWhiteSpace(tok)) continue;
            string[] f = tok.Split(':');
            if (f.Length >= 6 && f[0] == "W")
            {
                int k = 0, c = 0, r = 1;
                long dmg = 0L;
                int.TryParse(f[1], out k);
                int.TryParse(f[2], out c);
                int.TryParse(f[3], out r);
                if (f.Length >= 7) long.TryParse(f[6], out dmg);
                char tier = string.IsNullOrEmpty(f[4]) ? 'B' : f[4][0];
                string nm = f[5];
                k = Mathf.Clamp(k, 0, 3);
                c = Mathf.Clamp(c, 0, 5);
                result.Add(new BuildSlotInfo(false, (SurvivorClassKind)k, c, PassiveWeaponKind.RiftPulse, nm, Mathf.Max(1, r), tier, dmg));
            }
            else if (f.Length >= 4 && f[0] == "P")
            {
                int pk = 0, lv = 1;
                int.TryParse(f[1], out pk);
                int.TryParse(f[2], out lv);
                pk = Mathf.Clamp(pk, 0, PassiveWeaponSystem.TotalCount - 1);
                string nm = f[3];
                result.Add(new BuildSlotInfo(true, SurvivorClassKind.Gunner, 0, (PassiveWeaponKind)pk, nm, Mathf.Max(1, lv), 'P', 0L));
            }
        }
        return result;
    }

    private static string SanitizeToken(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "무기";
        return raw.Replace("|", "").Replace(":", "").Replace("\"", "").Replace("\\", "").Trim();
    }

    public static string SanitizeName(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "모험가";
        string trimmed = raw.Trim().Replace("\n", "").Replace("\r", "").Replace("\"", "").Replace("\\", "").Replace("#", "");
        if (trimmed.Length == 0) return "모험가";
        return trimmed.Length > 30 ? trimmed.Substring(0, 30) : trimmed;
    }

    public static List<Entry> LoadLocal()
    {
        string json = PersistentStorage.GetString(LocalListKey, "");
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
        PersistentStorage.SetString(LocalListKey, JsonUtility.ToJson(wrap));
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
        if (dmg < 0) dmg = 0;
        if (dmg >= 100000000L) return (dmg / 100000000.0).ToString("0.00") + "억";
        if (dmg >= 10000L) return (dmg / 10000.0).ToString(dmg >= 1000000L ? "0" : "0.0") + "만";
        return dmg.ToString("N0");
    }

    public static string FormatExactDamage(long dmg) => (dmg < 0 ? 0L : dmg).ToString("N0");

    public static void Submit(MonoBehaviour runner, string playerName, string className, int endlessWave, int survivalSeconds, Action<bool, string> onDone, long totalDamage = 0, string buildSummary = "")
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
            survival_seconds = secs,
            build_summary = buildSummary ?? ""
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
        using (var req = BuildPostRequest(url, body))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                onDone?.Invoke(true, "온라인 랭킹에 등록되었습니다!");
                yield break;
            }
            // Fallback if Supabase table hasn't added build_summary column yet (HTTP 400).
            if (req.responseCode == 400)
            {
                var legacy = new LegacyEntry
                {
                    player_name = entry.player_name,
                    class_name = entry.class_name,
                    endless_wave = entry.endless_wave,
                    total_damage = entry.total_damage,
                    survival_seconds = entry.survival_seconds
                };
                using (var retry = BuildPostRequest(url, JsonUtility.ToJson(legacy)))
                {
                    yield return retry.SendWebRequest();
                    if (retry.result == UnityWebRequest.Result.Success)
                    {
                        onDone?.Invoke(true, "온라인 랭킹에 등록되었습니다!");
                        yield break;
                    }
                }
            }
            onDone?.Invoke(false, "로컬 저장 완료 (온라인 전송 실패)");
        }
    }

    private static UnityWebRequest BuildPostRequest(string url, string jsonBody)
    {
        var req = new UnityWebRequest(url, "POST");
        byte[] bytes = Encoding.UTF8.GetBytes(jsonBody);
        req.uploadHandler = new UploadHandlerRaw(bytes);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("apikey", SupabaseAnonKey);
        if (SupabaseAnonKey.StartsWith("eyJ")) req.SetRequestHeader("Authorization", "Bearer " + SupabaseAnonKey);
        req.SetRequestHeader("Prefer", "return=minimal");
        req.timeout = 8;
        return req;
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
        string baseUrl = SupabaseUrl.TrimEnd('/') + "/rest/v1/" + TableName;
        string url = baseUrl + "?select=player_name,class_name,endless_wave,total_damage,survival_seconds,build_summary&order=endless_wave.desc,total_damage.desc&limit=10";
        using (var req = BuildGetRequest(url))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success && TryParseEntries(req.downloadHandler.text, out var list))
            {
                onDone?.Invoke(list, true);
                yield break;
            }
            if (req.responseCode == 400)
            {
                string legacyUrl = baseUrl + "?select=player_name,class_name,endless_wave,total_damage,survival_seconds&order=endless_wave.desc,total_damage.desc&limit=10";
                using (var retry = BuildGetRequest(legacyUrl))
                {
                    yield return retry.SendWebRequest();
                    if (retry.result == UnityWebRequest.Result.Success && TryParseEntries(retry.downloadHandler.text, out var legacyList))
                    {
                        onDone?.Invoke(legacyList, true);
                        yield break;
                    }
                }
            }
            onDone?.Invoke(LoadLocal(), false);
        }
    }

    private static UnityWebRequest BuildGetRequest(string url)
    {
        var req = UnityWebRequest.Get(url);
        req.SetRequestHeader("apikey", SupabaseAnonKey);
        if (SupabaseAnonKey.StartsWith("eyJ")) req.SetRequestHeader("Authorization", "Bearer " + SupabaseAnonKey);
        req.timeout = 8;
        return req;
    }

    private static bool TryParseEntries(string raw, out List<Entry> list)
    {
        list = null;
        if (string.IsNullOrEmpty(raw)) return false;
        try
        {
            var wrap = JsonUtility.FromJson<EntryListWrapper>("{\"items\":" + raw + "}");
            list = wrap != null && wrap.items != null ? wrap.items : new List<Entry>();
            SortEntries(list);
            return true;
        }
        catch { return false; }
    }
}
