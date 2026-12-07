using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Phase 173: Anonymous full-run telemetry sent to Supabase `run_telemetry` table on Campaign/Endless finish.
// Reuses EndlessLeaderboard.SupabaseUrl & SupabaseAnonKey without modifying EndlessLeaderboard.cs.
public static class RunTelemetry
{
    private const string TableName = "run_telemetry";
    private static string lastSentSignature;

    [Serializable]
    private class Payload
    {
        public string device_tag;
        public string platform;
        public string class_name;
        public string mode;
        public int region;
        public int wave;
        public bool cleared;
        public int player_level;
        public int total_kills;
        public long total_damage;
        public int survival_seconds;
        public string build_tier;
        public string build_summary;
        public string app_version;
    }

    public static void ReportRun(MonoBehaviour host, PlayerAutoAttack attack, bool cleared, bool fromEndless, int endlessWave)
    {
        if (host == null || attack == null || !attack.IsConfigured || !EndlessLeaderboard.IsOnlineConfigured)
            return;

        int region = fromEndless ? 4 : (WaveSpawner.Active != null ? WaveSpawner.Active.RegionIndex + 1 : 1);
        int wave = fromEndless ? Mathf.Max(1, endlessWave) : (WaveSpawner.Active != null ? Mathf.Max(1, WaveSpawner.Active.LocalWave) : 1);
        string mode = fromEndless ? "endless" : "campaign";

        // Prevent accidental duplicate POST for the same run phase while allowing Campaign Clear -> Endless Finish.
        string sig = $"{attack.RunStartedAt:F2}|{mode}|{region}|{wave}|{cleared}";
        if (sig == lastSentSignature) return;
        lastSentSignature = sig;

        var xp = attack.GetComponent<PlayerExperience>();
        string buildSummary = EndlessLeaderboard.EncodeBuild(attack);
        if (attack.CurrentClass == SurvivorClassKind.Monk && MonkMartialArts.Active != null)
            buildSummary = MonkMartialArts.Active.EncodeBuildSummary(buildSummary);

        var data = new Payload
        {
            device_tag = EndlessLeaderboard.DeviceTag,
            platform = SurvivorDevice.IsMobile ? "mobile" : "pc",
            class_name = SurvivorClassDefinition.ClassName(attack.CurrentClass),
            mode = mode,
            region = region,
            wave = wave,
            cleared = cleared,
            player_level = xp != null ? Mathf.Max(1, xp.Level) : 1,
            total_kills = Mathf.Max(0, attack.TotalKills),
            total_damage = attack.TotalDamageDealt > 0L ? attack.TotalDamageDealt : 0L,
            survival_seconds = Mathf.Max(1, Mathf.RoundToInt(Time.time - attack.RunStartedAt)),
            build_tier = DetectBuildTier(attack),
            build_summary = buildSummary ?? "",
            app_version = string.IsNullOrEmpty(Application.version) ? "dev" : Application.version
        };

        host.StartCoroutine(PostRoutine(data));
    }

    private static string DetectBuildTier(PlayerAutoAttack attack)
    {
        if (attack.CurrentClass == SurvivorClassKind.Monk)
            return (MonkMartialArts.Active != null && MonkMartialArts.Active.IsAwakened) ? "monk_awakened" : "monk";
        if (attack.HasGenesisWeapon) return "genesis";
        if (attack.HasAnyTranscendent) return "transcendent";
        if (attack.IsBasicMasteryAwakened) return "basic_mastery";
        for (int i = 0; i < attack.WeaponCount; i++)
        {
            var w = attack.WeaponAt(i);
            if (w != null && w.Evolved) return "evolved";
        }
        return "base";
    }

    private static IEnumerator PostRoutine(Payload data)
    {
        string url = EndlessLeaderboard.SupabaseUrl.TrimEnd('/') + "/rest/v1/" + TableName;
        string json = JsonUtility.ToJson(data);
        byte[] body = Encoding.UTF8.GetBytes(json);

        using (var req = new UnityWebRequest(url, "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = 8;
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("apikey", EndlessLeaderboard.SupabaseAnonKey);
            req.SetRequestHeader("Authorization", "Bearer " + EndlessLeaderboard.SupabaseAnonKey);
            req.SetRequestHeader("Prefer", "return=minimal");
            yield return req.SendWebRequest();
        }
    }
}
