using System.Collections.Generic;
using UnityEngine;

// Four states: menu, first region (BattleLoop), second region (EmberFortress), Endless Mode (dedicated higher-tempo track).
[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public sealed class RegionMusic : MonoBehaviour
{
    [SerializeField] private AudioSource legacyMusic;
    [SerializeField] private AudioClip stageOneBattle;
    [SerializeField] private AudioClip endlessBattle;
    [SerializeField, Range(0, 1)] private float volume = .30f;
    private readonly AudioSource[] tracks = new AudioSource[9];
    private readonly List<AudioSource> replaced = new List<AudioSource>();
    private SurvivorFrontEnd frontEnd;
    private PlayerAutoAttack attack;

    // Preserved 3-arg signature for Phase 12 validation compatibility.
    public static int SelectTrack(bool titleOpen, bool configured, int region) => SelectTrack(titleOpen, configured, region, false);
    public static int SelectTrack(bool titleOpen, bool configured, int region, bool endless)
        => titleOpen || !configured ? 0 : endless ? 3 : region == 0 ? 1 : region == 1 ? 2 : 4;

    private void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { frontEnd = p.GetComponent<SurvivorFrontEnd>(); attack = p.GetComponent<PlayerAutoAttack>(); }
        AudioClip battle = stageOneBattle;
        var sources = Object.FindObjectsByType<AudioSource>();
        if (battle == null && legacyMusic != null) battle = legacyMusic.clip;
        if (battle == null) battle = Resources.Load<AudioClip>("Expedition/Music/BattleLoop");
        if (battle == null) foreach (var source in sources)
            if (source.clip != null && source.clip.name == "BattleLoop") { battle = source.clip; break; }
        if (battle == null) foreach (var clip in Resources.FindObjectsOfTypeAll<AudioClip>()) if (clip.name == "BattleLoop") { battle = clip; break; }
        if (battle == null)
        {
            battle = Resources.Load<AudioClip>("Expedition/Music/BattleFallback");
            Debug.LogWarning("BattleLoop를 찾지 못해 대체 전투곡을 사용합니다. Tools/WaveSurvival/Prepare BattleLoop Music을 실행하거나 RegionMusic의 Stage One Battle에 연결하세요.");
        }

        AudioClip moss = Resources.Load<AudioClip>("Expedition/Music/MossFortress");
        AudioClip ember = Resources.Load<AudioClip>("Expedition/Music/EmberFortress");
        AudioClip endlessClip = endlessBattle != null ? endlessBattle : Resources.Load<AudioClip>("Expedition/Music/EndlessRift");
        bool pitchedFallback = false;
        if (endlessClip == null)
        {
            var fallback = Resources.Load<AudioClip>("Expedition/Music/BattleFallback");
            endlessClip = (fallback != null && fallback != battle) ? fallback : ember;
            pitchedFallback = true;
        }

        AudioClip frost = Resources.Load<AudioClip>("Expedition/Music/Frosthold");
        if (frost == null) frost = ember;
        AudioClip bossGrandin = Resources.Load<AudioClip>("Expedition/Music/BossGrandin");
        AudioClip bossValak = Resources.Load<AudioClip>("Expedition/Music/BossValak");
        AudioClip bossBrokis = Resources.Load<AudioClip>("Expedition/Music/BossBrokis");
        AudioClip bossAzar = Resources.Load<AudioClip>("Expedition/Music/BossAzar");
        AudioClip[] clips = { moss, battle, ember, endlessClip, frost, bossGrandin, bossValak, bossBrokis, bossAzar };
        for (int i = 0; i < 9; i++)
        {
            var go = new GameObject("Managed Region Music " + i); go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>(); tracks[i] = source; source.playOnAwake = false;
            source.spatialBlend = 0; source.loop = true; source.volume = 0; source.clip = clips[i];
            if (i == 3 && pitchedFallback) source.pitch = 1.12f; // Distinct urgent tempo for Endless Rift.
        }
        foreach (var source in sources)
        {
            string label = source.gameObject.name.ToLowerInvariant();
            bool managed = source == legacyMusic || (source.clip != null && source.clip.name == "BattleLoop") || source.loop && (label.Contains("music") || label.Contains("bgm"));
            if (managed && source.enabled) { source.Stop(); source.enabled = false; replaced.Add(source); }
        }
    }

    private void Update()
    {
        if (tracks[0] == null) return;
        int region = ArenaFloorVisual.Active != null ? ArenaFloorVisual.Active.Region : 0;
        bool endless = WaveSpawner.Active != null && WaveSpawner.Active.IsEndlessMode;
        int selected = SelectTrack(frontEnd != null && frontEnd.IsTitleOpen, attack != null && attack.IsConfigured, region, endless);
        if (selected != 0)
        {
            bool bossActive = WaveSpawner.Active != null && WaveSpawner.Active.FinalBossIncoming;
            if (!bossActive)
            {
                var live = EnemyChase.Live;
                for (int k = 0; k < live.Count; k++)
                    if (live[k] != null && live[k].IsAlive && live[k].IsBoss) { bossActive = true; break; }
            }
            if (bossActive)
            {
                int bossIdx = endless ? 8 : region == 0 ? 5 : region == 1 ? 6 : 7;
                if (tracks[bossIdx] != null && tracks[bossIdx].clip != null) selected = bossIdx;
            }
        }
        var gm = GameManager.Instance; bool ended = gm != null && gm.IsGameOver;
        bool bgmOn = CombatFeedbackFX.BgmEnabled;
        bool dim = gm != null && (gm.IsPaused || gm.IsChoosingUpgrade);
        float level = (ended || !bgmOn) ? 0f : volume * (dim ? .35f : 1f);
        for (int i = 0; i < 9; i++)
        {
            var source = tracks[i]; float target = i == selected ? level : 0f;
            if (!bgmOn)
            {
                source.volume = 0f;
                if (source.isPlaying) source.Stop();
                continue;
            }
            if (target > 0 && !source.isPlaying && source.clip != null && source.enabled && source.gameObject.activeInHierarchy) source.Play();
            source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime * volume / 1.2f);
            if (target == 0 && source.volume <= 0 && source.isPlaying) source.Stop();
        }
    }

    private void OnDestroy() { foreach (var source in replaced) if (source != null) source.enabled = true; }
}
