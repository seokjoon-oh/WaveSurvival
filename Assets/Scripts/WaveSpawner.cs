using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class WaveSpawner : MonoBehaviour
{
    public static WaveSpawner Active { get; private set; }

	[SerializeField] private EnemyChase enemyPrefab;
	[SerializeField] private Transform player;

	[SerializeField] private EnemyChase fastEnemyPrefab;
	[SerializeField] private EnemyChase heavyEnemyPrefab;
	[SerializeField] private EnemyChase eliteEnemyPrefab;
	[SerializeField] private EnemyChase bossPrefab;

	// N: 기본, F: 빠른 적, H: 중장형, E: 정예. 한 글자당 한 마리.
	[Tooltip("한 줄이 한 웨이브입니다. N/F/D/H/E/U/V/J/M/B를 등장 순서대로 입력하세요.")]
	[SerializeField]
	private string[] wavePatterns =
	{
		"NNN",
		"NFNFN",
		"NFNFNFN",
		"NNHFNFNHFN",
		"NFHNFHNFHNFNFN",
		"NFHFNHNFHFNHNFHFNE",
	};

	[System.Serializable]
    public class WaveTuning
    {
        public string pattern;
        [Min(0.1f)] public float interval;
        [Min(1)] public int normalHealth;
        [Min(0.1f)] public float speedMultiplier;
        public WaveTuning(string pattern, float interval, int health, float speed)
        { this.pattern = pattern; this.interval = interval; normalHealth = health; speedMultiplier = speed; }
    }

    [Header("New wave balance (runtime only; keeps legacy settings)")]
    [SerializeField] private bool useRecommendedWaves = true;
    [SerializeField] private WaveTuning[] recommendedWaves = DefaultWaves();
    [SerializeField, Min(1)] private int finalBossHealth = 180;
    [Header("Preparation UI")]
    [SerializeField] private bool tidyPreparationUI = true;

    private static WaveTuning[] DefaultWaves()
    {
        return new[] {
            new WaveTuning("NNNNNNNN", 0.65f, 3, 1f),
            new WaveTuning(Repeat("NNNF", 4) + "NN", 0.60f, 5, 1f),
            new WaveTuning(Repeat("NNFNH", 5) + "NNF", 0.52f, 8, 1.03f),
            new WaveTuning(Repeat("NNFHF", 7) + "NNNNE", 0.46f, 11, 1.06f),
            new WaveTuning(Repeat("NNFHF", 10) + "EE", 0.40f, 15, 1.09f),
            new WaveTuning("B" + Repeat("NNFH", 8) + "EEE", 0.50f, 20, 1.12f)
        };
    }
    private static string Repeat(string text, int count)
    {
        var result = new System.Text.StringBuilder();
        for (int i = 0; i < count; i++) result.Append(text);
        return result.ToString();
    }
    [ContextMenu("Balance/Restore Recommended Waves (Edit Mode)")]
    private void RestoreRecommendedWaves()
    {
        if (Application.isPlaying) return;
        recommendedWaves = DefaultWaves();
        finalBossHealth = 180;
    }
    [SerializeField] private bool useTwoRegionCampaign = true;
    private int regionIndex;
    public bool CampaignEnabled => useTwoRegionCampaign;
    public int RegionIndex => regionIndex;
    public int LocalWave => currentWave;
    private WaveTuning[] campaign;
    private WaveTuning Tuning(int i) => useTwoRegionCampaign ? campaign[i] : recommendedWaves[i];
    public const int CampaignWaveCount = 8;
    public const int CampaignMidbossWave = 4;
    public const int BossHealthMultiplier = 4;
    public static int CampaignBossHealth(char kind, int region, int baseBossHealth)
    {
        int baseline = kind == 'M'
            ? (region == 0 ? 100 : region == 1 ? 260 : 740)
            : (region == 0 ? baseBossHealth : region == 1 ? baseBossHealth * 3 : baseBossHealth * 7);
        return baseline * BossHealthMultiplier;
    }
    private const int MaxConcurrentAlive = 80;
    private static WaveTuning[] Campaign(int region)
    {
        if (region == 0) return new[] {
            // Phase 109: Tighter Stage 1 mob HP (+20~25%) & brisker movement speed.
            new WaveTuning(Repeat("NNNF", 6), .38f, 6, 1.04f),
            new WaveTuning(Repeat("NNFD", 8), .38f, 12, 1.06f),
            new WaveTuning(Repeat("NNFDH", 8), .36f, 28, 1.08f),
            new WaveTuning("M" + Repeat("NNFD", 10), .36f, 35, 1.09f),
            new WaveTuning(Repeat("NNFDH", 13) + "EE", .32f, 50, 1.12f),
            new WaveTuning(Repeat("NFDFH", 16) + "EEE", .30f, 78, 1.14f),
            new WaveTuning(Repeat("NNFDE", 18), .28f, 92, 1.16f),
            new WaveTuning("B" + Repeat("NNFD", 14) + "EE", .36f, 100, 1.17f) };
        if (region == 1) return new[] {
            // U: return-blade duelist, V: flank hound, J: landing brute. Phase 109: Stage 2 mob HP (+20%) & speed boost.
            new WaveTuning(Repeat("NFUVH", 13), .34f, 160, 1.15f),
            new WaveTuning(Repeat("NDUVJ", 14) + "NNE", .32f, 176, 1.17f),
            new WaveTuning(Repeat("NFUVJ", 16) + "EE", .30f, 192, 1.18f),
            new WaveTuning("M" + Repeat("NUVJ", 16), .34f, 210, 1.18f),
            new WaveTuning(Repeat("NDUVJ", 19) + "EE", .28f, 310, 1.20f),
            new WaveTuning(Repeat("UVJNH", 21) + "EE", .26f, 345, 1.20f),
            new WaveTuning(Repeat("DNUVJ", 23) + "EEE", .25f, 368, 1.21f),
            new WaveTuning("B" + Repeat("NUVJ", 17) + "E", .34f, 390, 1.21f) };
        // Stage 3 (Frosthold, region == 2): Frost Hounds (N/F/D/U/V), Icicle Mages (E), Frost Giants (H), Ice Shard Wisps (J)
        return new[] {
            new WaveTuning(Repeat("NFDVH", 14), .32f, 650, 1.20f),
            new WaveTuning(Repeat("NDUVJ", 15) + "EE", .30f, 750, 1.21f),
            new WaveTuning(Repeat("NFUVH", 17) + "EE", .29f, 860, 1.22f),
            new WaveTuning("M" + Repeat("NUVJH", 16), .32f, 970, 1.22f),
            new WaveTuning(Repeat("NDUVJ", 20) + "EEE", .27f, 1100, 1.24f),
            new WaveTuning(Repeat("UVJNH", 22) + "EEE", .26f, 1220, 1.25f),
            new WaveTuning(Repeat("DNUVJ", 24) + "EEEE", .25f, 1340, 1.26f),
            new WaveTuning("B" + Repeat("NUVJH", 17) + "EE", .32f, 1450, 1.26f) };
    }
    private int totalWaves => useTwoRegionCampaign ? CampaignWaveCount : useRecommendedWaves
        ? (recommendedWaves == null ? 0 : recommendedWaves.Length)
        : (wavePatterns == null ? 0 : wavePatterns.Length);
    private string Pattern(int index) => useTwoRegionCampaign ? campaign[index].pattern : useRecommendedWaves
        ? recommendedWaves[index].pattern : wavePatterns[index];

    private void Awake()
    {
        Active = this;
        campaign = Campaign(0);
        if (GetComponent<CombatTrialDirector>() == null) gameObject.AddComponent<CombatTrialDirector>();
        if (GetComponent<RegionMusic>() == null) gameObject.AddComponent<RegionMusic>();
        if (GetComponent<ExpeditionEvents>() == null) gameObject.AddComponent<ExpeditionEvents>();
        if (GetComponent<EnemyCrowdSeparation>() == null)
            gameObject.AddComponent<EnemyCrowdSeparation>();
    }

    private void OnDestroy()
    {
        if (Active == this) Active = null;
    }

	[SerializeField] private float spawnInterval = 1f;
	[SerializeField] private float spawnRadius = 5f;
	[SerializeField] private bool spawnOutsideCamera = true;
	[SerializeField, Min(0.5f)] private float screenSpawnMargin = 2f;
	[SerializeField] private bool showTurretHints = false;
	private Camera viewCamera;
    private TMP_Text startWaveLabel;

	[SerializeField] private Button startWaveButton;
	[SerializeField] private TMP_Text buildHintText;

	private readonly List<EnemyChase> aliveEnemies = new List<EnemyChase>();

	private int currentWave;
    private bool isEndlessMode;
    private int endlessWave;
    private int endlessBossSpawnIndex;
    private float autoStartTimer;
    public bool IsEndlessMode => isEndlessMode;
    public int EndlessWave => endlessWave;
    private int endlessMutation = -1;
    public string ActiveEndlessMutationName => endlessMutation switch
    {
        0 => "광폭의 균열",
        1 => "강철의 균열",
        2 => "정예 습격",
        3 => "쌍둥이 수호자",
        4 => "공허의 축복",
        _ => ""
    };
    public string ActiveEndlessMutationDesc => endlessMutation switch
    {
        0 => "적 이속 +22% · 경험치 +30%",
        1 => "적 체력 +25% · 경험치 +40%",
        2 => "정예·사냥꾼 대거 등장 · 경험치 +35%",
        3 => "중간보스 2마리 동시 출현 · 경험치 +50%",
        4 => "적 체력 -10% · 이속 +15% · 경험치 +40%",
        _ => ""
    };
	private float waveStartedAt;
	private int waveStartDamageCount;
	private int runStartDamageCount;
    private int stage3BossStartFreezeCount;
    private int stage3BossStartPillarExplodes;
	private bool isPreparing;
    private bool isCombatActive;
    public bool FinalBossIncoming { get; private set; }
    public bool IsCombatActive => isInitialized && isCombatActive && !IsFinished;
	private bool isInitialized;
	private bool finishUIHandled;

	private bool IsFinished =>
		GameManager.Instance != null &&
		GameManager.Instance.IsGameOver;

	public bool IsPreparing =>
		isInitialized && isPreparing && !IsFinished;

	private void Start()
	{
        var arenaBounds = WorldBounds2D.Active != null ? WorldBounds2D.Active : Object.FindAnyObjectByType<WorldBounds2D>();
        if (arenaBounds != null && arenaBounds.GetComponent<ArenaFloorVisual>() == null)
            arenaBounds.gameObject.AddComponent<ArenaFloorVisual>();

		if (enemyPrefab == null || player == null || GameManager.Instance == null || startWaveButton == null)
		{
			Debug.LogError("WaveSpawner: Check Enemy Prefab, Player, GameManager and Start Wave Button.");
			if (startWaveButton != null) startWaveButton.gameObject.SetActive(false);
			enabled = false;
			return;
		}

		if (!ValidatePatterns() ||
            (!useRecommendedWaves && spawnInterval <= 0f) ||
            (!spawnOutsideCamera && spawnRadius <= 0f))
		{
			Debug.LogError("WaveSpawner: Check wave counts and spawn settings.");
			startWaveButton.gameObject.SetActive(false);
			enabled = false;
			return;
		}

		viewCamera = Camera.main;
		if (spawnOutsideCamera && (viewCamera == null || !viewCamera.orthographic))
		{
			Debug.LogError("WaveSpawner: 화면 밖 생성을 사용하려면 MainCamera 태그의 Orthographic 카메라가 필요합니다.", this);
			startWaveButton.gameObject.SetActive(false);
			enabled = false;
			return;
		}
		currentWave = 0;
        LayoutPreparationUI();
		isInitialized = true;
		EnterPreparation();
	}

	private void Update()
	{
#if UNITY_EDITOR
        if (isInitialized && GameManager.Instance != null && !GameManager.Instance.IsGameplayBlocked)
        {
            if (SurvivorInput.GetKeyDown(KeyCode.F1)) EditorSpawnBoss(0, 'M', false);
            if (SurvivorInput.GetKeyDown(KeyCode.F2)) EditorSpawnBoss(0, 'B', false);
            if (SurvivorInput.GetKeyDown(KeyCode.F3)) EditorSpawnBoss(1, 'M', false);
            if (SurvivorInput.GetKeyDown(KeyCode.F4)) EditorSpawnBoss(1, 'B', false);
            if (SurvivorInput.GetKeyDown(KeyCode.F5)) EditorSpawnBoss(2, 'M', false);
            if (SurvivorInput.GetKeyDown(KeyCode.F6)) EditorSpawnBoss(2, 'B', false);
            if (SurvivorInput.GetKeyDown(KeyCode.F7)) EditorSpawnBoss(3, 'B', true);
            if (SurvivorInput.GetKeyDown(KeyCode.F6) && player != null)
            {
                var pxp = player.GetComponent<PlayerExperience>();
                if (pxp != null) pxp.GrantReward("에디터 테스트 레벨업", 5);
            }
            if (SurvivorInput.GetKeyDown(KeyCode.F9)) { EditorJumpToEndless(); return; }
            if (SurvivorInput.GetKeyDown(KeyCode.F10)) EditorClearWaveEnemies();
            if (SurvivorInput.GetKeyDown(KeyCode.F8)) FieldShrine.TrySpawn(player, regionIndex);
        }
#endif
        if (isInitialized) RefreshPreparationUI();
        var gm = GameManager.Instance;
        if (IsPreparing && gm != null && !gm.IsGameplayBlocked && gm.LastUpgradeSelectionFrame != Time.frameCount)
        {
            if (SurvivorInput.GetKeyDown(KeyCode.Space))
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                StartNextWave();
            }
            else if (autoStartTimer > 0f)
            {
                autoStartTimer -= Time.deltaTime;
                if (startWaveLabel != null)
                    startWaveLabel.text = $"전투 시작 ({Mathf.CeilToInt(Mathf.Max(0f, autoStartTimer))}초)";
                if (autoStartTimer <= 0f) StartNextWave();
            }
        }
		if (!isInitialized || !IsFinished || finishUIHandled) return;

		finishUIHandled = true;
		isPreparing = false;
        isCombatActive = false;

		StopAllCoroutines();
        FinalBossIncoming = false;

		startWaveButton.interactable = false;
		startWaveButton.gameObject.SetActive(false);

		if (buildHintText != null) buildHintText.text = "";
	}

    private void LayoutPreparationUI()
    {
        startWaveLabel = startWaveButton.GetComponentInChildren<TMP_Text>(true);
        var navigation = startWaveButton.navigation;
        navigation.mode = Navigation.Mode.None; startWaveButton.navigation = navigation;
        if (!tidyPreparationUI) return;
        var rect = startWaveButton.transform as RectTransform;
        if (rect != null)
        {
            rect.anchorMin = new Vector2(0.40f, 0.18f);
            rect.anchorMax = new Vector2(0.60f, 0.26f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }
        var label = startWaveButton.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.font = SurvivorUIFont.Resolve(label.font);
            label.text = "전투 시작";
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 30f;
        }
    }

    private void RefreshPreparationUI()
    {
        bool visible = IsPreparing && GameManager.Instance != null && !GameManager.Instance.IsGameplayBlocked && !(isEndlessMode && endlessWave > 0);
        if (startWaveButton.gameObject.activeSelf != visible)
            startWaveButton.gameObject.SetActive(visible);
        startWaveButton.interactable = visible;
        if (startWaveLabel != null && autoStartTimer <= 0f) startWaveLabel.text = "전투 시작";
        if (buildHintText != null && buildHintText.gameObject != startWaveButton.gameObject)
            buildHintText.gameObject.SetActive(visible && showTurretHints);
    }

	private void EnterPreparation()
	{
		if (IsFinished) return;
		isPreparing = true;
        isCombatActive = false;
        if (isEndlessMode && endlessWave > 0)
        {
            if (PlayerAutoAttack.ActiveInstance != null)
                ClassMasteryProgress.RecordEndlessWave(PlayerAutoAttack.ActiveInstance.CurrentClass, endlessWave);
            if (endlessWave >= 1) AchievementSystem.Unlock("endless_w1");
            if (endlessWave >= 3) AchievementSystem.Unlock("endless_w3");
            if (endlessWave >= 6) AchievementSystem.Unlock("endless_w6");
            if (endlessWave >= 10) AchievementSystem.Unlock("endless_w10");
            if (endlessWave >= 3 && player != null)
            {
                var g = player.GetComponent<RiftGamble>();
                if (g != null && g.Owned) AchievementSystem.Unlock("gamble_endless3");
            }
            if (PlayerHealth.DamageTakenCount == waveStartDamageCount) AchievementSystem.Unlock("no_hit_boss");
            autoStartTimer = -1f;
            GameManager.Instance.SetEndlessWave(endlessWave + 1, true);
            var ph = player != null ? player.GetComponent<PlayerHealth>() : null;
            int bonusUps = EndlessHazardDirector.GrantSurvivalRewardAndClear(ph);
            if (bonusUps > 0) StartCoroutine(WaitUpgradesThenShowEndlessDecision(endlessWave));
            else GameManager.Instance.ShowEndlessDecision(endlessWave);
        }
        else
        {
            autoStartTimer = 3.0f;
            if (isEndlessMode) GameManager.Instance.SetEndlessWave(endlessWave + 1, true);
            else GameManager.Instance.SetPreparing(currentWave + 1, totalWaves);
        }
        RefreshPreparationUI();
		RefreshTurretHint();
	}

    private System.Collections.IEnumerator WaitUpgradesThenShowEndlessDecision(int completedWave)
    {
        yield return null;
        while (!IsFinished && GameManager.Instance != null && !GameManager.Instance.IsGameOver)
        {
            bool pending = PlayerExperience.Active != null && PlayerExperience.Active.PendingUpgrades > 0;
            if (!pending && !GameManager.Instance.IsChoosingUpgrade && !RiftRelicSystem.IsOpen && !GameManager.Instance.IsRevealingGamble) break;
            yield return null;
        }
        if (!IsFinished && GameManager.Instance != null && !GameManager.Instance.IsGameOver)
            GameManager.Instance.ShowEndlessDecision(completedWave);
    }

	public void RefreshTurretHint(string notice = "")
	{
		if (!showTurretHints) { if (buildHintText != null) buildHintText.text = ""; return; }
		if (!IsPreparing || buildHintText == null || player == null) return;
		TurretBuilder builder = player.GetComponent<TurretBuilder>();
		if (builder == null) return;
		string action = builder.StoredTurrets > 0 ? "T키: 현재 위치에 설치" : "상점에서 구매 가능";
		if (!string.IsNullOrEmpty(notice)) action = notice;
		buildHintText.text = $"설치가능한 포탑: {builder.StoredTurrets}개 | {action}";
	}

    private bool waitingEndlessLaunch;

    // Phase 164: Guaranteed non-softlocking launch from Endless Decision modal.
    public void StartNextWaveFromEndlessModal()
    {
        if (IsFinished || !isPreparing || waitingEndlessLaunch) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)
        {
            StartCoroutine(LaunchEndlessWaveWhenUnblocked());
            return;
        }
        StartNextWaveInternal(true);
    }

    private System.Collections.IEnumerator LaunchEndlessWaveWhenUnblocked()
    {
        waitingEndlessLaunch = true;
        while (!IsFinished && isPreparing && GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)
            yield return null;
        waitingEndlessLaunch = false;
        if (!IsFinished && isPreparing) StartNextWaveInternal(true);
    }

	public void StartNextWave()
	{
		if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
		if (!IsPreparing || (!isEndlessMode && currentWave >= totalWaves) ||
            (GameManager.Instance != null && GameManager.Instance.LastUpgradeSelectionFrame == Time.frameCount)) return;
        StartNextWaveInternal(false);
	}

	private void StartNextWaveInternal(bool fromEndlessModal)
	{
		if (!IsPreparing || (!isEndlessMode && currentWave >= totalWaves)) return;
		if (!fromEndlessModal && spawnOutsideCamera && !TryOffscreenSpawn(out _))
		{
			Debug.LogError("WaveSpawner: 화면 밖 생성 공간이 없습니다. World Bounds의 Size를 키워 주세요.", this);
			return;
		}

		isPreparing = false;
        isCombatActive = false;
		startWaveButton.interactable = false;
		startWaveButton.gameObject.SetActive(false);
		if (buildHintText != null) buildHintText.text = "";

		if (isEndlessMode)
        {
            endlessWave++;
            waveStartedAt = Time.time;
            waveStartDamageCount = PlayerHealth.DamageTakenCount;
            GameManager.Instance.SetEndlessWave(endlessWave, false);
        }
        else
        {
            currentWave++;
            waveStartedAt = Time.time;
            waveStartDamageCount = PlayerHealth.DamageTakenCount;
            if (regionIndex == 0 && currentWave == 1) runStartDamageCount = PlayerHealth.DamageTakenCount;
            stage3BossStartFreezeCount = PlayerFrostStatus.FreezeCount;
            stage3BossStartPillarExplodes = IciclePillarHazard.ExplodedCount;
            GameManager.Instance.SetWave(currentWave, totalWaves);
        }
		StartCoroutine(RunWave());
	}

	private IEnumerator RunWave()
	{
		var gamble = player != null ? player.GetComponent<RiftGamble>() : null;
        if (gamble != null) yield return gamble.RevealForWave(isEndlessMode ? 3000 + endlessWave : regionIndex * 100 + currentWave);
        if (IsFinished) yield break;
        if (!isEndlessMode && useTwoRegionCampaign && RiftPathChoice.ShouldOffer(currentWave))
        {
            RiftPathChoice.ClearActive();
            yield return RiftPathChoice.OfferForStage(player, regionIndex);
        }
        if (IsFinished) yield break;
        CombatFeedbackFX.EnsureBgm();
        isCombatActive = true; waveStartedAt = Time.time;
        if (isEndlessMode)
        {
            int nextMut = Random.Range(0, 5);
            if (nextMut == endlessMutation) nextMut = (nextMut + 1 + Random.Range(0, 4)) % 5;
            endlessMutation = nextMut;
            if (player != null)
                KnightRecoveryEffect.Show(player, 2, $"무한 W{endlessWave} 변이: {ActiveEndlessMutationName} ({ActiveEndlessMutationDesc})");
        }
        else endlessMutation = -1;

        string pattern;
        if (isEndlessMode)
        {
            endlessBossSpawnIndex = 0;
            string bossToken = endlessWave >= 9 ? "BBBB"
                : endlessWave >= 6 ? "BBB"
                : endlessWave >= 3 ? "BB"
                : (endlessMutation == 3 ? "MM" : (endlessWave == 2 ? "B" : "M"));
            string mobBlock = endlessMutation == 2
                ? Repeat("EJUVJ", Mathf.Min(28, 12 + endlessWave * 2)) + "EEEEEE"
                : Repeat("NDUVJ", Mathf.Min(34, 15 + endlessWave * 3)) + "EEEE";
            pattern = bossToken + mobBlock;
        }
        else pattern = Pattern(currentWave - 1);
        if (!isEndlessMode) pattern = RiftPathChoice.ModifyWavePattern(pattern, currentWave);
        if (useTwoRegionCampaign || isEndlessMode) pattern = CombatFeedbackPolicy.SeparateCampaignBosses(pattern);
        if (!isEndlessMode && RiftPathChoice.GuaranteesShrineForWave(currentWave)) FieldShrine.TrySpawn(player, regionIndex);
        if (player != null && (isEndlessMode || currentWave == 3 || currentWave == 5 || currentWave == 7))
            FieldShrine.TrySpawn(player, regionIndex);
		int enemyCount = pattern.Length;
		Debug.Log($"Wave {currentWave}: {enemyCount} enemies ({pattern})");

		// Phase 200: Plan 1-2 Vampire Survivors-style formation spawn milestones inside the non-boss portion of the wave.
		int vanguardEnd = enemyCount;
		for (int k = 0; k < enemyCount; k++)
		{
			if (pattern[k] == 'B' || pattern[k] == 'M') { vanguardEnd = k; break; }
		}
		int formAt1 = -1, formAt2 = -1;
		if (player != null && vanguardEnd >= 16 && (isEndlessMode || currentWave >= 2))
		{
			formAt1 = Mathf.Clamp(Mathf.RoundToInt(vanguardEnd * 0.36f), 4, vanguardEnd - 10);
			if (vanguardEnd >= 30 && (isEndlessMode || regionIndex >= 1 || currentWave >= 5))
				formAt2 = Mathf.Clamp(Mathf.RoundToInt(vanguardEnd * 0.72f), formAt1 + 12, vanguardEnd - 8);
		}
		int formCycle = (regionIndex * 7 + currentWave + endlessWave) % 3;

		for (int i = 0; i < enemyCount; i++)
		{
			if (IsFinished) yield break;
			while (!IsFinished && GameManager.Instance.IsGameplayBlocked) yield return null;
			if (IsFinished) yield break;

            // Trigger vanguard clear & boss warning only on the first boss so multi-boss waves ("BM"/"BMM") enter simultaneously.
            bool prevIsBoss = i > 0 && (pattern[i - 1] == 'B' || pattern[i - 1] == 'M');
            if (useTwoRegionCampaign && !prevIsBoss && (pattern[i] == 'B' || pattern[i] == 'M'))
            {
                while (!IsFinished)
                {
                    aliveEnemies.RemoveAll(e => e == null || !e.IsAlive);
                    if (!GameManager.Instance.IsGameplayBlocked && aliveEnemies.Count == 0) break;
                    yield return null;
                }
                if (IsFinished) yield break;
                EnemyProjectile.ClearAllActive();
        FieldShrine.ClearAll();
                var beforeBossXp = player.GetComponent<PlayerExperience>();
                if (beforeBossXp != null)
                {
                    beforeBossXp.SetWaveCollection(true); ExperienceGem.AttractAll(beforeBossXp);
                    float gemWait = 3.5f;
                    while (!IsFinished && gemWait > 0f && ExperienceGem.HasUncollected(beforeBossXp))
                    {
                        if (!GameManager.Instance.IsGameplayBlocked) gemWait -= Time.deltaTime;
                        yield return null;
                    }
                    beforeBossXp.SetWaveCollection(false);
                    while (!IsFinished && (beforeBossXp.PendingUpgrades > 0 || GameManager.Instance.IsGameplayBlocked)) yield return null;
                }
                if (IsFinished) yield break;
                FinalBossIncoming = true;
                CombatFeedbackFX.PlayBossWarning();
                BossIntroBanner.Show(pattern[i], regionIndex, isEndlessMode);
                float intro = 2f;
                while (!IsFinished && intro > 0f)
                {
                    if (!GameManager.Instance.IsGameplayBlocked) intro -= Time.deltaTime;
                    yield return null;
                }
                FinalBossIncoming = false;
                if (IsFinished) yield break;
            }

            // Keep simultaneous live enemy count within WebGL/mobile safety cap.
            while (!IsFinished && pattern[i] != 'B' && pattern[i] != 'M')
            {
                aliveEnemies.RemoveAll(e => e == null || !e.IsAlive);
                if (aliveEnemies.Count < MaxConcurrentAlive) break;
                yield return null;
            }
            if (IsFinished) yield break;

            // Phase 200c: Spawn a bonus Vampire Survivors-style formation pack WITHOUT reducing the wave's base pattern.
            if ((i == formAt1 || i == formAt2) && pattern[i] != 'B' && pattern[i] != 'M')
            {
                if (i == formAt1) formAt1 = -1; else formAt2 = -1;
                SpawnBonusFormationPack(formCycle++);
            }

            // Burst pack spawning for denser horde rush in R1 late (2), R2 (2), and Endless (3).
            int burst = (pattern[i] == 'B' || pattern[i] == 'M') ? 1
                : isEndlessMode ? 3
                : (regionIndex >= 1 || currentWave >= 5) ? 2 : 1;
            int spawnedInBurst = 0;
            while (spawnedInBurst < burst)
            {
                if (!SpawnEnemy(PrefabFor(pattern[i]), pattern[i]))
                {
                    Debug.LogError("WaveSpawner: 생성 실패로 진행을 중단했습니다. Play를 종료하고 맵/카메라 크기를 확인하세요.", this);
                    yield break;
                }
                spawnedInBurst++;
                if (spawnedInBurst < burst && i + 1 < enemyCount && pattern[i + 1] != 'B' && pattern[i + 1] != 'M')
                {
                    aliveEnemies.RemoveAll(e => e == null || !e.IsAlive);
                    if (aliveEnemies.Count >= MaxConcurrentAlive) break;
                    i++;
                }
                else break;
            }

			if (i + 1 < enemyCount)
            {
                float interval = isEndlessMode
                    ? Mathf.Max(0.28f, 0.46f - endlessWave * 0.02f)
                    : (useTwoRegionCampaign || useRecommendedWaves) ? Tuning(currentWave - 1).interval * (spawnedInBurst > 1 ? 1.40f : 1f) :
                    spawnInterval * Mathf.Lerp(1f, 0.55f, (currentWave - 1f) / Mathf.Max(1, totalWaves - 1));
                yield return new WaitForSeconds(interval);
            }
		}

		while (!IsFinished)
		{
			if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)
			{
				yield return null;
				continue;
			}

			aliveEnemies.RemoveAll(enemy => enemy == null);
			if (aliveEnemies.Count == 0 && (GetComponent<CombatTrialDirector>() == null || !GetComponent<CombatTrialDirector>().IsActive))
				break;
			yield return null;
		}

		if (IsFinished) yield break;

		Debug.Log($"Wave {currentWave} completed / active play {Time.time - waveStartedAt:0.0}s");
        isCombatActive = false;
        EnemyProjectile.ClearAllActive();
        ExpeditionEnemyMotor.ResetGlobalLocks();
        BossHazardZone.ClearAll();
        DeathNovaHazard.ClearAll();
        IcePatchZone.ClearAll();
        IciclePillarHazard.ClearAll();
        FrostWeatherFX.ClearBlizzard();
        FieldShrine.ClearAll();

        var xp = player != null ? player.GetComponent<PlayerExperience>() : null;
        if (xp != null)
        {
            xp.SetWaveCollection(true);
            ExperienceGem.AttractAll(xp);
            float endGemWait = 3.5f;
            while (!IsFinished && endGemWait > 0f && ExperienceGem.HasUncollected(xp))
            {
                if (!GameManager.Instance.IsGameplayBlocked) endGemWait -= Time.deltaTime;
                yield return null;
            }
            if (gamble != null) gamble.ClearWave();
            if (!isEndlessMode && currentWave >= totalWaves) RiftPathChoice.GrantStageClearReward(player);
            xp.SetWaveCollection(false);
            while (!IsFinished && (xp.PendingUpgrades > 0 || GameManager.Instance.IsGameplayBlocked)) yield return null;
        }
        if (xp == null && gamble != null) gamble.ClearWave();
        while (!IsFinished && BossTreasureChest.HasActive) yield return null;
        if (xp != null)
            while (!IsFinished && (xp.PendingUpgrades > 0 || GameManager.Instance.IsGameplayBlocked)) yield return null;
        if (!IsFinished && !isEndlessMode && (currentWave == CampaignMidbossWave || currentWave == CampaignWaveCount) && RiftRelicSystem.TryOpenOffer(player))
            while (!IsFinished && RiftRelicSystem.IsOpen) yield return null;
        if (IsFinished) yield break;

		if (!isEndlessMode && currentWave >= totalWaves)
		{
            if (useTwoRegionCampaign && regionIndex == 0)
            {
                regionIndex = 1; currentWave = 0; campaign = Campaign(1);
                if (ArenaFloorVisual.Active != null) ArenaFloorVisual.Active.Build(1);
                if (player != null && WorldBounds2D.Active != null)
                {
                    var center = WorldBounds2D.Active.Center;
                    player.position = new Vector3(center.x, center.y, player.position.z);
                    var hp = player.GetComponent<PlayerHealth>(); if (hp != null) hp.Heal(2);
                }
                AchievementSystem.Unlock("clear_stage1");
                if (PlayerHealth.DamageTakenCount == waveStartDamageCount) AchievementSystem.Unlock("no_hit_boss");
                if (viewCamera != null && player != null)
                    viewCamera.transform.position = new Vector3(player.position.x, player.position.y, viewCamera.transform.position.z);
                EnterPreparation(); yield break;
            }
            if (useTwoRegionCampaign && regionIndex == 1)
            {
                regionIndex = 2; currentWave = 0; campaign = Campaign(2);
                PlayerFrostStatus.ResetAll();
        RiftPathChoice.ClearActive();
                if (ArenaFloorVisual.Active != null) ArenaFloorVisual.Active.Build(2);
                if (player != null && WorldBounds2D.Active != null)
                {
                    var center = WorldBounds2D.Active.Center;
                    player.position = new Vector3(center.x, center.y, player.position.z);
                    var hp = player.GetComponent<PlayerHealth>(); if (hp != null) hp.Heal(2);
                }
                AchievementSystem.Unlock("clear_stage2");
                if (PlayerHealth.DamageTakenCount == waveStartDamageCount) AchievementSystem.Unlock("no_hit_boss");
                if (viewCamera != null && player != null)
                    viewCamera.transform.position = new Vector3(player.position.x, player.position.y, viewCamera.transform.position.z);
                EnterPreparation(); yield break;
            }
            AchievementSystem.Unlock("clear_stage3");
            if (PlayerAutoAttack.ActiveInstance != null)
            {
                ClassMasteryProgress.RecordCampaignClear(PlayerAutoAttack.ActiveInstance.CurrentClass);
                if (PlayerAutoAttack.ActiveInstance.CurrentClass == SurvivorClassKind.Monk) AchievementSystem.Unlock("monk_clear_stage3");
            }
            if (PlayerFrostStatus.FreezeCount == stage3BossStartFreezeCount) AchievementSystem.Unlock("frost_no_freeze");
            if (IciclePillarHazard.ExplodedCount == stage3BossStartPillarExplodes) AchievementSystem.Unlock("frost_pillar_breaker");
            if (PlayerHealth.DamageTakenCount == waveStartDamageCount) AchievementSystem.Unlock("no_hit_boss");
            if (PlayerHealth.DamageTakenCount == runStartDamageCount) AchievementSystem.Unlock("no_hit_campaign");
            GameManager.Instance.FinishGame(true);
            yield break;
		}

		EnterPreparation();
	}

	private EnemyChase PrefabFor(char kind)
	{
		switch (kind)
		{
			case 'N': return enemyPrefab;
			case 'F': return fastEnemyPrefab;
            case 'U': case 'V': case 'D': return fastEnemyPrefab != null ? fastEnemyPrefab : enemyPrefab;
            case 'J': return heavyEnemyPrefab != null ? heavyEnemyPrefab : enemyPrefab;
			case 'H': return heavyEnemyPrefab;
			case 'E': return eliteEnemyPrefab;
			case 'B': return bossPrefab;
            case 'M': return heavyEnemyPrefab != null ? heavyEnemyPrefab : enemyPrefab;
			default: return null;
		}
	}

	private bool ValidatePatterns()
	{
		if (totalWaves == 0) return false;
		for (int i = 0; i < totalWaves; i++)
		{
			if ((useTwoRegionCampaign || useRecommendedWaves) && (Tuning(i) == null ||
                Tuning(i).interval < 0.1f || Tuning(i).normalHealth < 1 || Tuning(i).speedMultiplier <= 0f)) return false;
            string pattern = Pattern(i);
			if (string.IsNullOrWhiteSpace(pattern)) { Debug.LogError($"웨이브 {i + 1}: 등장 순서가 비어 있습니다.", this); return false; }
			foreach (char kind in pattern)
			{
				if (PrefabFor(kind) == null) { Debug.LogError($"웨이브 {i + 1}: '{kind}' 기호와 해당 프리팹 연결을 확인하세요.", this); return false; }
			}
		}
		return true;
	}

	// Phase 200c: Spawns a bonus formation pack (Ring / Fast Swarm / Pincer) on top of normal wave spawns.
	// Wide spacing prevents one-shot AoE deletion, and minimal XP (1) avoids over-leveling.
	private int SpawnBonusFormationPack(int cycle)
	{
		if (player == null) return 0;
		aliveEnemies.RemoveAll(e => e == null || !e.IsAlive);
		int avail = MaxConcurrentAlive - aliveEnemies.Count;
		int maxWant = isEndlessMode ? 12 : (regionIndex >= 1 || currentWave >= 5) ? 10 : 8;
		int count = Mathf.Min(maxWant, avail);
		if (count < 6) return 0;

		int formKind = Mathf.Abs(cycle) % 3; // 0: Ring Surround, 1: Fast Swarm Rush, 2: Pincer Wall
		Vector3 center = player.position;
		float baseAngle = Random.Range(0f, Mathf.PI * 2f);
		int spawned = 0;
		Vector3 SafeFormationPos(Vector3 raw)
		{
			Vector3 p = WorldBounds2D.Active != null ? WorldBounds2D.Active.Clamp(raw, 1.6f) : raw;
			Vector2 diff = (Vector2)(p - center);
			if (diff.sqrMagnitude < 5.2f * 5.2f)
			{
				Vector2 toArena = WorldBounds2D.Active != null ? ((Vector2)WorldBounds2D.Active.Center - (Vector2)center) : -diff;
				Vector2 dir = toArena.sqrMagnitude > 0.01f ? toArena.normalized : Vector2.right;
				float jitter = Random.Range(-0.65f, 0.65f);
				float cs = Mathf.Cos(jitter), sn = Mathf.Sin(jitter);
				Vector2 rot = new Vector2(dir.x * cs - dir.y * sn, dir.x * sn + dir.y * cs);
				p = center + (Vector3)(rot * 7.8f);
				if (WorldBounds2D.Active != null) p = WorldBounds2D.Active.Clamp(p, 1.6f);
			}
			return p;
		}

		if (formKind == 0)
		{
			// 360-deg ring (tanky 'H' every 3rd slot) with a fair 40-deg escape gap.
			float radius = 8.4f;
			float arcSpan = 320f * Mathf.Deg2Rad;
			for (int k = 0; k < count; k++)
			{
				char kind = (k % 3 == 0 && heavyEnemyPrefab != null) ? 'H' : 'N';
				float t = count > 1 ? (float)k / (count - 1) : 0f;
				float ang = baseAngle + t * arcSpan;
				Vector3 pos = SafeFormationPos(center + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * radius);
				if (SpawnEnemy(PrefabFor(kind), kind, pos, true) != null) spawned++;
			}
		}
		else if (formKind == 1)
		{
			// Wide 2-row fast swarm ('F') surging from one flank.
			Vector2 fwd = new Vector2(Mathf.Cos(baseAngle), Mathf.Sin(baseAngle));
			Vector2 perp = new Vector2(-fwd.y, fwd.x);
			float dist = 8.6f;
			for (int k = 0; k < count; k++)
			{
				char kind = fastEnemyPrefab != null ? 'F' : 'N';
				int row = k % 2;
				int col = k / 2;
				int cols = Mathf.Max(1, (count + 1) / 2);
				float lateral = cols > 1 ? Mathf.Lerp(-5.6f, 5.6f, (float)col / (cols - 1)) : 0f;
				float depth = dist + row * 1.60f + (col % 2 == 0 ? 0f : 0.45f);
				Vector3 pos = SafeFormationPos(center + (Vector3)(fwd * depth + perp * lateral));
				if (SpawnEnemy(PrefabFor(kind), kind, pos, true) != null) spawned++;
			}
		}
		else
		{
			// Wide opposing two-sided pincer wall ('N' + 'F' mixed).
			bool horiz = Random.value < 0.5f;
			Vector2 axis = horiz ? Vector2.right : Vector2.up;
			Vector2 perp = horiz ? Vector2.up : Vector2.right;
			float dist = 8.6f;
			int half = count / 2;
			for (int k = 0; k < count; k++)
			{
				char kind = (k % 2 == 1 && fastEnemyPrefab != null) ? 'F' : 'N';
				bool sideA = k < half;
				int idx = sideA ? k : (k - half);
				int sideCount = sideA ? half : (count - half);
				float lateral = sideCount > 1 ? Mathf.Lerp(-5.0f, 5.0f, (float)idx / (sideCount - 1)) : 0f;
				Vector3 pos = SafeFormationPos(center + (Vector3)(axis * (sideA ? dist : -dist) + perp * lateral));
				if (SpawnEnemy(PrefabFor(kind), kind, pos, true) != null) spawned++;
			}
		}
		return spawned;
	}

	private EnemyChase SpawnEnemy(EnemyChase prefab, char kind, Vector3? explicitPosition = null, bool bonusFormation = false)
	{
		Vector3 spawnPosition;
		if (explicitPosition.HasValue)
		{
			spawnPosition = explicitPosition.Value;
		}
		else if (spawnOutsideCamera && viewCamera != null && viewCamera.orthographic)
		{
			if (!TryOffscreenSpawn(out spawnPosition))
			{
				float fallbackAng = Random.Range(0f, Mathf.PI * 2f);
				spawnPosition = player != null
					? player.position + new Vector3(Mathf.Cos(fallbackAng), Mathf.Sin(fallbackAng), 0f) * spawnRadius
					: Vector3.zero;
				if (WorldBounds2D.Active != null) spawnPosition = WorldBounds2D.Active.Clamp(spawnPosition, 1.5f);
			}
		}
		else
		{
			float angle = Random.Range(0f, Mathf.PI * 2f);
			spawnPosition = player.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * spawnRadius;
		}
        if (!TerrainCollision.IsFree(spawnPosition, 1.1f))
        {
            bool found = false;
            Vector3 anchor = explicitPosition ?? player.position;
            float rad = explicitPosition.HasValue ? 2.4f : spawnRadius;
            for (int k = 0; k < 32; k++)
            {
                float angle = k * Mathf.PI * 2 / 32;
                var candidate = anchor + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * rad;
                if (TerrainCollision.IsFree(candidate, 1.1f)) { spawnPosition = candidate; found = true; break; }
            }
            if (!found)
            {
                Vector2 nf = TerrainCollision.NearestFree(anchor, 1.1f);
                if (TerrainCollision.IsFree(nf, 1.1f))
                {
                    spawnPosition = new Vector3(nf.x, nf.y, 0f);
                }
                else
                {
                    var arena = ArenaFloorVisual.Active;
                    Vector2 c = arena != null ? (arena.WalkMin + arena.WalkMax) * 0.5f : Vector2.zero;
                    spawnPosition = new Vector3(c.x, c.y, 0f);
                }
            }
        }
        EnemyChase enemy = Instantiate(prefab, spawnPosition, Quaternion.identity);
        int encounterRegion = regionIndex;
        if (isEndlessMode && (kind == 'B' || kind == 'M'))
        {
            // Progressive Endless Boss Rush:
            // W3: Azar(3)+Grandin(0), W4: Azar(3)+Valak(1), W5: Azar(3)+Brokis(2)
            // W6~8: Azar(3) + rotating pair, W9+: All 4 bosses (Azar+Grandin+Valak+Brokis)
            if (endlessBossSpawnIndex == 0) encounterRegion = 3;
            else if (endlessWave >= 9) encounterRegion = (endlessBossSpawnIndex - 1) % 3;
            else
            {
                int firstPartner = Mathf.Max(0, endlessWave - 3) % 3;
                encounterRegion = (firstPartner + (endlessBossSpawnIndex - 1)) % 3;
            }
            endlessBossSpawnIndex++;
        }
        enemy.ConfigureEncounter(kind, encounterRegion, useTwoRegionCampaign);
        if (useTwoRegionCampaign || useRecommendedWaves)
        {
            WaveTuning tuning = Tuning(Mathf.Clamp(currentWave - 1, 0, totalWaves - 1));
            float healthScale = kind == 'J' ? 1.8f : kind == 'U' ? 1.35f : kind == 'V' ? 1.1f : kind == 'D' ? 1.2f : kind == 'F' ? 1f : kind == 'H' ? 2f : kind == 'E' ? 4f : 1f;
            int baseHp = kind == 'B' ? CampaignBossHealth('B', regionIndex, finalBossHealth) : kind == 'M' ? CampaignBossHealth('M', regionIndex, finalBossHealth) : Mathf.CeilToInt(tuning.normalHealth * healthScale);
            double endlessScale = isEndlessMode ? System.Math.Pow(2.0, System.Math.Max(0, endlessWave - 1)) * 1.42 : 1.0;
            double r2LateBoost = (!isEndlessMode && regionIndex == 1)
                ? ((currentWave >= 6 || kind == 'B') ? 1.25 : 1.15)
                : 1.0;
            double difficultyScale = (kind == 'B' ? (regionIndex == 0 ? 3.75 : regionIndex == 1 ? 8.33 : 16.9)
                : kind == 'M' ? (regionIndex == 0 ? 2.50 : regionIndex == 1 ? 7.21 : 11.8)
                : (regionIndex >= 2 ? 4.20 : regionIndex == 1 ? 2.65 : 1.65)) * endlessScale * r2LateBoost;
            double rawHealth = baseHp * difficultyScale * (!isEndlessMode ? RiftPathChoice.HealthScale : 1.0);
            long health = rawHealth >= (double)(long.MaxValue / CombatNumbers.Scale)
                ? (long.MaxValue / CombatNumbers.Scale)
                : System.Math.Max(1L, (long)System.Math.Ceiling(rawHealth));
            int reward = kind == 'B' ? 30 : kind == 'M' ? 18 : kind == 'E' ? 8 : kind == 'H' ? 3 : (kind == 'D' || kind == 'U' || kind == 'J') ? 3 : (kind == 'F' || kind == 'V') ? 2 : 1;
            float speedScale = (kind == 'B' ? 1f : tuning.speedMultiplier) * (!isEndlessMode ? RiftPathChoice.SpeedScale : 1f);
            if (useTwoRegionCampaign)
            {
                if (kind == 'B' || kind == 'M')
                    speedScale *= isEndlessMode ? 1.40f : regionIndex >= 2 ? 1.36f : regionIndex == 1 ? 1.28f : 1.18f;
                else
                {
                    speedScale *= isEndlessMode ? 1.50f : regionIndex >= 2 ? 1.48f : regionIndex == 1 ? 1.40f : 1.28f;
                    if (kind == 'F' || kind == 'V') speedScale *= 1.22f;
                    else if (kind == 'D') speedScale *= 1.15f;
                }
            }
            if (isEndlessMode)
            {
                speedScale *= Mathf.Min(1.65f, 1f + 0.06f * endlessWave) * EndlessHazardDirector.EnemySpeedScale;
                if (endlessMutation == 0) { speedScale *= 1.22f; reward = Mathf.CeilToInt(reward * 1.30f); }
                else if (endlessMutation == 1) { health = (long)System.Math.Ceiling(health * 1.25); reward = Mathf.CeilToInt(reward * 1.40f); }
                else if (endlessMutation == 2) { reward = Mathf.CeilToInt(reward * 1.35f); }
                else if (endlessMutation == 3) { reward = Mathf.CeilToInt(reward * 1.50f); }
                else if (endlessMutation == 4) { health = System.Math.Max(1L, (long)System.Math.Ceiling(health * 0.90)); speedScale *= 1.15f; reward = Mathf.CeilToInt(reward * 1.40f); }
            }
            if (bonusFormation) reward = 1;
            enemy.ApplyWaveStats(health, speedScale, reward);
        }
        if (kind == 'H' || kind == 'E')
        {
            if (enemy.GetComponent<ArenaBoss>() == null && enemy.GetComponent<BatLunge>() == null)
            {
                var patternMotor = enemy.GetComponent<EnemyCombatPattern>();
                if (patternMotor == null) patternMotor = enemy.gameObject.AddComponent<EnemyCombatPattern>();
                patternMotor.Configure(kind == 'H' ? EnemyCombatPattern.Role.Heavy : EnemyCombatPattern.Role.Elite);
            }
        }
        if (useTwoRegionCampaign)
        {
            int artRegion = isEndlessMode ? ((kind == 'B' || kind == 'M') ? encounterRegion : (Random.value < 0.55f ? 3 : Random.Range(0, 3))) : regionIndex;
            ExpeditionArt.Enemy(enemy, artRegion, kind);
            var motor = enemy.GetComponent<ExpeditionEnemyMotor>();
            if (motor == null) motor = enemy.gameObject.AddComponent<ExpeditionEnemyMotor>();
            motor.Configure(kind, encounterRegion);
            if (enemy.GetComponent<TerrainMotionGuard>() == null) enemy.gameObject.AddComponent<TerrainMotionGuard>();
        }
		aliveEnemies.Add(enemy);
		return enemy;
	}

    public EnemyChase SpawnBossMinion(char kind, Vector3 nearPosition)
    {
        if (!IsCombatActive) return null;
        var prefab = PrefabFor(kind);
        if (prefab == null) return null;
        float a = Random.Range(0f, Mathf.PI * 2f);
        Vector3 spot = nearPosition + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 2.4f;
        var e = SpawnEnemy(prefab, kind, spot);
        if (e != null) e.ConfigureEncounter(kind, regionIndex, false);
        return e;
    }

    public EnemyChase SpawnIciclePillarHost(Vector3 position, int hp)
    {
        if (IsFinished) return null;
        var prefab = heavyEnemyPrefab != null ? heavyEnemyPrefab : enemyPrefab;
        if (prefab == null) return null;
        EnemyChase pillar = Instantiate(prefab, position, Quaternion.identity);
        pillar.ConfigureEncounter('P', 2, false);
        pillar.ApplyWaveStats(Mathf.Max(100, hp), 0f, 2);
        return pillar;
    }

    public void BeginEndlessMode()
    {
        finishUIHandled = false;
        isEndlessMode = true;
        endlessWave = 0;
        regionIndex = 3;
        currentWave = totalWaves;
        PlayerFrostStatus.ResetAll();
        if (ArenaFloorVisual.Active != null) ArenaFloorVisual.Active.Build(3);
        if (player != null)
        {
            if (WorldBounds2D.Active != null)
            {
                var center = WorldBounds2D.Active.Center;
                player.position = new Vector3(center.x, center.y, player.position.z);
                if (viewCamera != null)
                    viewCamera.transform.position = new Vector3(player.position.x, player.position.y, viewCamera.transform.position.z);
            }
            var hp = player.GetComponent<PlayerHealth>();
            if (hp != null) hp.Heal(hp.MaxHealth);
        }
        EnterPreparation();
    }

#if UNITY_EDITOR
    private void EditorJumpToEndless()
    {
        StopAllCoroutines();
        for (int i = aliveEnemies.Count - 1; i >= 0; i--)
            if (aliveEnemies[i] != null) Destroy(aliveEnemies[i].gameObject);
        aliveEnemies.Clear();
        FieldShrine.ClearAll();
        isCombatActive = false;
        FinalBossIncoming = false;
        BeginEndlessMode();
        StartNextWave();
        Debug.Log("[Editor Test] 무한 모드(공허의 균열)로 즉시 진입했습니다. (F8: 성소 소환 / F10: 현재 웨이브 적 정리)");
    }

    private void EditorSpawnBoss(int targetRegion, char role, bool endlessLook)
    {
        if (player == null) return;
        int prevRegion = regionIndex;
        bool prevEndless = isEndlessMode;
        regionIndex = targetRegion;
        if (endlessLook) { isEndlessMode = true; if (endlessWave < 1) endlessWave = 1; }
        Vector3 pos = player.position + Vector3.right * 6.5f;
        var boss = SpawnEnemy(PrefabFor(role), role, pos);
        if (boss != null && endlessLook)
            ExpeditionArt.Enemy(boss, 3, role);
        regionIndex = prevRegion;
        isEndlessMode = prevEndless;
        string label = endlessLook ? "공허 보스" : (targetRegion == 0 ? "1지역 " : targetRegion == 1 ? "2지역 " : "3지역 ") + (role == 'B' ? "보스" : "중간보스");
        KnightRecoveryEffect.Show(player, 2, $"[테스트 소환] {label}");
    }

    private void EditorClearWaveEnemies()
    {
        for (int i = aliveEnemies.Count - 1; i >= 0; i--)
            if (aliveEnemies[i] != null) aliveEnemies[i].TakeDamage(999999999);
        Debug.Log("[Editor Test] 현재 웨이브 적을 모두 정리했습니다.");
    }
#endif

    public EnemyChase SpawnTrialEnemy(char kind = 'D')
    {
        if (!IsCombatActive) return null;
        var e = SpawnEnemy(PrefabFor(kind), kind);
        if (e != null) e.ConfigureEncounter(kind, regionIndex, false);
        return e;
    }

	private bool TryOffscreenSpawn(out Vector3 position)
	{
		float halfH = viewCamera.orthographicSize;
		float halfW = halfH * viewCamera.aspect;
		Vector2 center = viewCamera.transform.position;
		float left = center.x - halfW - screenSpawnMargin;
		float right = center.x + halfW + screenSpawnMargin;
		float bottom = center.y - halfH - screenSpawnMargin;
		float top = center.y + halfH + screenSpawnMargin;
		WorldBounds2D world = WorldBounds2D.Active;
		int firstSide = Random.Range(0, 4);
		for (int attempt = 0; attempt < 4; attempt++)
		{
			int side = (firstSide + attempt) % 4;
			bool vertical = side < 2;
			float fixedValue = side == 0 ? left : side == 1 ? right : side == 2 ? bottom : top;
			float low = vertical ? bottom : left;
			float high = vertical ? top : right;
			if (world != null)
			{
				Vector2 min = (ArenaFloorVisual.Active != null ? ArenaFloorVisual.Active.WalkMin : world.Min) + Vector2.one * 1.15f;
				Vector2 max = (ArenaFloorVisual.Active != null ? ArenaFloorVisual.Active.WalkMax : world.Max) - Vector2.one * 1.15f;
				float fixedMin = vertical ? min.x : min.y;
				float fixedMax = vertical ? max.x : max.y;
				if (fixedValue < fixedMin || fixedValue > fixedMax) continue;
				low = Mathf.Max(low, vertical ? min.y : min.x);
				high = Mathf.Min(high, vertical ? max.y : max.x);
			}
			if (low > high) continue;
            int firstSample = Random.Range(0, 16);
            for (int sample = 0; sample < 16; sample++)
            {
                float other = Mathf.Lerp(low, high, ((sample + firstSample) % 16 + .5f) / 16f);
                position = vertical ? new Vector3(fixedValue, other, player.position.z) : new Vector3(other, fixedValue, player.position.z);
                if (TerrainCollision.IsFree(position, 1.1f)) return true;
            }
		}
		position = player.position;
		return false;
	}
}
