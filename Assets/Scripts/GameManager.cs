using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
	public static GameManager Instance { get; private set; }

	[SerializeField] private PlayerHealth playerHealth;

	[SerializeField] private TMP_Text healthText;
	[SerializeField] private TMP_Text waveText;

	[SerializeField] private GameObject resultPanel;
	[SerializeField] private TMP_Text resultText;

	[SerializeField] private GameObject pausePanel;

	public bool IsGameOver { get; private set; }
	public bool IsPaused { get; private set; }

	public bool IsChoosingUpgrade { get; private set; }
	public bool IsChoosingClass { get; private set; }
    public bool IsWaitingMobileResume { get; private set; }
    public bool IsResumingCombat => IsWaitingMobileResume;
    public float ResumeRemaining => 0f;
    public int LastUpgradeSelectionFrame { get; private set; } = -1;
    public bool IsRevealingGamble { get; private set; }
    public bool IsChoosingEndlessNext { get; private set; }
    private GameObject endlessModalRoot;
    private TMP_Text endlessModalText;
    private TMP_Text endlessSafeBtnText;
    private TMP_Text endlessRiskBtnText;
    private EndlessHazardKind offeredRiskHazard = EndlessHazardKind.VoidMeteors;
    public void SetRiftReveal(bool active) { IsRevealingGamble = active && !IsGameOver; Time.timeScale = IsGameplayBlocked ? 0f : 1f; }
    public bool IsGameplayBlocked => RiftRelicSystem.IsOpen || IsChoosingEndlessNext || IsRevealingGamble || IsGameOver || IsPaused || IsChoosingUpgrade || IsChoosingClass || IsWaitingMobileResume;
    public bool CanResumeFromMobileTouch => IsWaitingMobileResume && !IsPaused && !IsGameOver && !IsChoosingUpgrade && !IsChoosingClass && !IsRevealingGamble && !IsChoosingEndlessNext && !RiftRelicSystem.IsOpen;
    public void ResumeFromMobileTouch()
    {
        if (!CanResumeFromMobileTouch) return;
        IsWaitingMobileResume = false;
        Time.timeScale = IsGameplayBlocked ? 0f : 1f;
    }
    public void BeginUpgradeResume()
    {
        LastUpgradeSelectionFrame = Time.frameCount;
        if (SurvivorDevice.IsMobile && !IsGameOver && !IsPaused && !IsChoosingUpgrade && !IsChoosingClass && !IsChoosingEndlessNext && !IsRevealingGamble && !RiftRelicSystem.IsOpen)
            IsWaitingMobileResume = true;
        Time.timeScale = IsGameplayBlocked ? 0f : 1f;
    }
	public TMP_Text HealthLabel => healthText;

	public void SetClassSelection(bool active)
	{
        IsChoosingClass = active && !IsGameOver;
		Time.timeScale = IsGameplayBlocked ? 0f : 1f;
	}

	public void SetUpgradeSelection(bool active)
	{
        LastUpgradeSelectionFrame = Time.frameCount;
        IsChoosingUpgrade = active && !IsGameOver;
        if (active) IsWaitingMobileResume = false;
        else if (SurvivorDevice.IsMobile && !IsGameOver && !IsPaused && !IsChoosingClass && !IsChoosingEndlessNext && !IsRevealingGamble && !RiftRelicSystem.IsOpen)
            IsWaitingMobileResume = true;
		Time.timeScale = IsGameplayBlocked ? 0f : 1f;
	}

    public void ConfigurePausePanel(GameObject panel)
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        pausePanel = panel;
        if (pausePanel != null) pausePanel.SetActive(IsPaused);
    }

	private void Awake()
	{
		if (Instance != null && Instance != this)
		{
			Destroy(gameObject);
			return;
		}

		Instance = this;

		Time.timeScale = 1f;
		IsGameOver = false;
		IsPaused = false;
		IsChoosingUpgrade = false;
		IsChoosingClass = false;
	}

	private void Start()
	{
		if (resultPanel != null) resultPanel.SetActive(false);
		if (pausePanel != null) pausePanel.SetActive(false);

		if (healthText != null) healthText.font = SurvivorUIFont.Resolve(healthText.font);
		if (waveText != null) waveText.font = SurvivorUIFont.Resolve(waveText.font);
		if (resultText != null) resultText.font = SurvivorUIFont.Resolve(resultText.font);
		RefreshHealthUI();
	}

	private bool wasFullScreen;

	private void Update()
	{
		bool isFullScreen = Screen.fullScreen;
		bool toggledFullScreen = wasFullScreen != isFullScreen;
		wasFullScreen = isFullScreen;

		if (IsGameOver || IsChoosingUpgrade || IsChoosingClass || IsRevealingGamble || IsChoosingEndlessNext) return;
		if (CanResumeFromMobileTouch)
		{
			if (Time.frameCount > LastUpgradeSelectionFrame + 1 && SurvivorInput.GetAnyTouchOrClickDown())
				ResumeFromMobileTouch();
		}

		if (toggledFullScreen && !IsPaused && !SurvivorDevice.IsMobile)
		{
			PauseGame();
			return;
		}

		if (SurvivorInput.GetKeyDown(KeyCode.Escape) || SurvivorInput.GetKeyDown(KeyCode.P))
		{
			if (IsPaused) ResumeGame();
			else PauseGame();
		}
	}

	public void PauseGame()
	{
		if (IsGameOver || IsPaused || IsChoosingUpgrade || IsChoosingClass || IsRevealingGamble) return;
		if (pausePanel == null) { Debug.LogWarning("GameManager: Assign Pause Panel."); return; }

		IsPaused = true;
		pausePanel.transform.SetAsLastSibling();
		pausePanel.SetActive(true);
		Time.timeScale = 0f;
	}

	public void ResumeGame()
	{
		if (IsGameOver || !IsPaused) return;
		IsPaused = false;
		if (pausePanel != null) pausePanel.SetActive(false);
		Time.timeScale = IsGameplayBlocked ? 0f : 1f;
	}

	public void RefreshHealthUI()
	{
		if (healthText == null || playerHealth == null) return;
        healthText.text = ""; healthText.enabled = false;
	}

    private string RegionTitle => ArenaFloorVisual.Active != null ? ArenaFloorVisual.Active.RegionName : "이끼 낀 성채";
    private void LayoutWaveLabel()
    {
        var r = waveText.rectTransform; r.anchorMin = new Vector2(.34f, .90f); r.anchorMax = new Vector2(.66f, .98f);
        r.offsetMin = r.offsetMax = Vector2.zero; waveText.alignment = TextAlignmentOptions.Center;
        waveText.enableAutoSizing = true; waveText.fontSizeMin = 16; waveText.fontSizeMax = 24;
    }

	public void SetWave(int currentWave, int totalWaves)
	{
		if (waveText != null)
		{
            LayoutWaveLabel();
            waveText.text = RegionTitle + $"\nWAVE {currentWave} / {totalWaves}" + (currentWave == totalWaves / 2 ? " · 중간보스" : currentWave == totalWaves ? " · 보스" : "");
		}
	}

	public void SetPreparing(int nextWave, int totalWaves)
	{
		if (waveText != null)
		{
			LayoutWaveLabel();
            waveText.text = RegionTitle + $"\n전투 준비 {nextWave} / {totalWaves}";
		}
	}

    public void SetEndlessWave(int waveNum, bool preparing)
    {
        if (waveText != null)
        {
            LayoutWaveLabel();
            waveText.text = "무한 균열\n" + (preparing ? $"준비 중 · WAVE {waveNum}" : $"ENDLESS WAVE {waveNum}");
        }
    }

	public void FinishGame(bool cleared)
	{
		if (IsGameOver) return;
		EndlessHazardDirector.ResetAll();
		RiftPathChoice.ClearActive();

		IsGameOver = true;
		IsPaused = false;
		IsChoosingUpgrade = false;
		IsChoosingClass = false;

		if (pausePanel != null) pausePanel.SetActive(false);

        bool fromEndless = WaveSpawner.Active != null && WaveSpawner.Active.IsEndlessMode && WaveSpawner.Active.EndlessWave > 0;
        int endlessWaveNum = WaveSpawner.Active != null ? WaveSpawner.Active.EndlessWave : 0;
		if (resultPanel != null) resultPanel.SetActive(false);

		if (resultText != null)
		{
            string header = cleared ? "<size=140%><color=#7FFFA0><b>CLEAR!</b></color></size>" : "<size=140%><color=#F08C84><b>GAME OVER</b></color></size>";
            var attack = playerHealth != null ? playerHealth.GetComponent<PlayerAutoAttack>() : Object.FindAnyObjectByType<PlayerAutoAttack>();
            string summary = "";
            if (attack != null && attack.IsConfigured)
            {
                float elapsed = Mathf.Max(0f, Time.time - attack.RunStartedAt);
                int mins = Mathf.FloorToInt(elapsed / 60f);
                int secs = Mathf.FloorToInt(elapsed % 60f);
                summary = $"\n<size=68%><color=#D8E0EC>직업: <b>{SurvivorClassDefinition.ClassName(attack.CurrentClass)}</b>  ·  생존 <b>{mins:00}:{secs:00}</b>  ·  처치 <b>{attack.TotalKills:#,0}</b>마리</color></size>";
            }
            resultText.enableAutoSizing = true;
            resultText.fontSizeMin = 15;
            resultText.fontSizeMax = 30;
            resultText.alignment = TextAlignmentOptions.Center;
            string epilogue = (cleared && !fromEndless) ? "\n<size=62%><color=#FFD27D>★ 봉인의 불씨를 지켜냈다 · 공허의 무한 균열 해금</color></size>" : "";
            resultText.text = header + summary + epilogue;
		}
		var telemetryAttack = playerHealth != null ? playerHealth.GetComponent<PlayerAutoAttack>() : Object.FindAnyObjectByType<PlayerAutoAttack>();
        RunTelemetry.ReportRun(this, telemetryAttack, cleared, fromEndless, endlessWaveNum);
		Time.timeScale = 0f;
        StartCoroutine(PlayFinishBannerRoutine(cleared, fromEndless, endlessWaveNum));
	}

    private System.Collections.IEnumerator PlayFinishBannerRoutine(bool cleared, bool fromEndless, int endlessWaveNum)
    {
        var root = new GameObject("Rift Finish Banner", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;
        var scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        var cg = root.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = true;

        var dim = new GameObject("Dim", typeof(RectTransform));
        dim.transform.SetParent(root.transform, false);
        var dr = (RectTransform)dim.transform;
        dr.anchorMin = Vector2.zero; dr.anchorMax = Vector2.one; dr.offsetMin = dr.offsetMax = Vector2.zero;
        var dimImg = dim.AddComponent<UnityEngine.UI.Image>();
        dimImg.color = cleared ? new Color(0.03f, 0.025f, 0.015f, 0.62f) : new Color(0.03f, 0.01f, 0.015f, 0.72f);

        var band = new GameObject("Band", typeof(RectTransform));
        band.transform.SetParent(root.transform, false);
        var br = (RectTransform)band.transform;
        br.anchorMin = new Vector2(0f, 0.36f); br.anchorMax = new Vector2(1f, 0.64f); br.offsetMin = br.offsetMax = Vector2.zero;
        var bandImg = band.AddComponent<UnityEngine.UI.Image>();
        bandImg.color = cleared ? new Color(0.08f, 0.065f, 0.03f, 0.90f) : new Color(0.07f, 0.02f, 0.03f, 0.92f);

        Color accent = cleared ? new Color(1f, 0.84f, 0.36f, 0.95f) : new Color(0.88f, 0.22f, 0.20f, 0.95f);
        RectTransform MakeLine(string name, float yAnchor)
        {
            var lg = new GameObject(name, typeof(RectTransform));
            lg.transform.SetParent(band.transform, false);
            var lr = (RectTransform)lg.transform;
            lr.anchorMin = new Vector2(0.5f, yAnchor);
            lr.anchorMax = new Vector2(0.5f, yAnchor);
            lr.sizeDelta = new Vector2(0f, 3f);
            var li = lg.AddComponent<UnityEngine.UI.Image>();
            li.color = accent;
            return lr;
        }
        var topLine = MakeLine("TopLine", 0.98f);
        var botLine = MakeLine("BotLine", 0.02f);

        var font = SurvivorUIFont.Resolve(resultText != null ? resultText.font : null);
        var mainGo = new GameObject("MainTitle", typeof(RectTransform));
        mainGo.transform.SetParent(band.transform, false);
        var mr = (RectTransform)mainGo.transform;
        mr.anchorMin = new Vector2(0.06f, 0.34f); mr.anchorMax = new Vector2(0.94f, 0.86f); mr.offsetMin = mr.offsetMax = Vector2.zero;
        var mainTxt = mainGo.AddComponent<TextMeshProUGUI>();
        mainTxt.font = font;
        mainTxt.fontSize = 54;
        mainTxt.enableAutoSizing = true; mainTxt.fontSizeMin = 28; mainTxt.fontSizeMax = 56;
        mainTxt.alignment = TextAlignmentOptions.Center;
        mainTxt.color = accent;
        mainTxt.text = !cleared ? "균열에 삼켜지다" : fromEndless ? "심연의 기록" : "봉인의 불씨를 지켜내다";
        SurvivorUITheme.ApplyTextShadow(mainTxt);

        var subGo = new GameObject("SubTitle", typeof(RectTransform));
        subGo.transform.SetParent(band.transform, false);
        var sr = (RectTransform)subGo.transform;
        sr.anchorMin = new Vector2(0.08f, 0.10f); sr.anchorMax = new Vector2(0.92f, 0.36f); sr.offsetMin = sr.offsetMax = Vector2.zero;
        var subTxt = subGo.AddComponent<TextMeshProUGUI>();
        subTxt.font = font;
        subTxt.fontSize = 18;
        subTxt.enableAutoSizing = true; subTxt.fontSizeMin = 12; subTxt.fontSizeMax = 18;
        subTxt.alignment = TextAlignmentOptions.Center;
        subTxt.color = cleared ? new Color(0.92f, 0.87f, 0.75f, 0.92f) : new Color(0.80f, 0.62f, 0.62f, 0.92f);
        subTxt.text = !cleared
            ? (fromEndless ? $"CONSUMED IN ENDLESS WAVE {endlessWaveNum}" : "CONSUMED BY THE RIFT")
            : (fromEndless ? $"CHRONICLE OF THE ABYSS · WAVE {endlessWaveNum}" : "THE RIFT CONQUERED");

        if (cleared) CombatFeedbackFX.PlayEvolutionFanfare();
        else PlayRiftDefeatTone();

        float elapsed = 0f;
        const float duration = 1.85f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(elapsed / duration);
            float fadeIn = Mathf.Clamp01(elapsed / 0.42f);
            float fadeOut = elapsed > 1.45f ? Mathf.Clamp01((duration - elapsed) / 0.40f) : 1f;
            cg.alpha = fadeIn * fadeOut;
            float lineW = Mathf.Lerp(0f, 980f, 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / 0.75f), 3f));
            topLine.sizeDelta = new Vector2(lineW, 3f);
            botLine.sizeDelta = new Vector2(lineW, 3f);
            mainTxt.characterSpacing = Mathf.Lerp(0f, 16f, p);
            subTxt.characterSpacing = Mathf.Lerp(2f, 10f, p);
            if (elapsed > 0.65f && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
                break;
            yield return null;
        }

        Destroy(root);
        if (cleared && !fromEndless)
        {
            bool epilogueDone = false;
            var epCanvas = new GameObject("Rift Ending Epilogue", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            var c = epCanvas.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 115;
            var sc = epCanvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            sc.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1280, 720);
            sc.matchWidthOrHeight = 0.5f;
            StoryPrologueUI.ShowEnding(epCanvas.transform, font, () => epilogueDone = true);
            while (!epilogueDone) yield return null;
            Destroy(epCanvas);
        }
        if (resultPanel != null)
        {
            resultPanel.SetActive(true);
            LayoutResultPanel(cleared && !fromEndless, fromEndless);
        }
    }

    private void PlayRiftDefeatTone()
    {
        var go = new GameObject("Rift Defeat SFX");
        var src = go.AddComponent<AudioSource>();
        src.spatialBlend = 0f;
        src.volume = 0.55f;
        const int sr = 22050;
        int samples = (int)(sr * 1.45f);
        var data = new float[samples];
        float phase1 = 0f, phase2 = 0f;
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / sr;
            float env = Mathf.Clamp01(t / 0.08f) * Mathf.Exp(-t * 2.2f);
            float f1 = Mathf.Lerp(78f, 44f, t / 1.45f);
            float f2 = Mathf.Lerp(116f, 65f, t / 1.45f);
            phase1 += 2f * Mathf.PI * f1 / sr;
            phase2 += 2f * Mathf.PI * f2 / sr;
            data[i] = (Mathf.Sin(phase1) * 0.65f + Mathf.Sin(phase2) * 0.35f) * env;
        }
        var clip = AudioClip.Create("RiftDefeat", samples, 1, sr, false);
        clip.SetData(data, 0);
        src.clip = clip;
        src.Play();
        Destroy(go, 1.6f);
    }

    private bool resultLayoutApplied;
    private GameObject dpsReportPanel;
    private UnityEngine.UI.Button endlessButton;
    private GameObject rankSubmitRow;
    private TMP_InputField rankNameInput;
    private UnityEngine.UI.Button rankSubmitBtn;
    private TMP_Text rankStatusLabel;
    private bool rankSubmitted;
    private void LayoutResultPanel(bool showEndless, bool showRankSubmit = false)
    {
        if (resultPanel == null) return;
        if (resultPanel.transform is RectTransform panelRect)
        {
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = new Vector2(-24f, -24f);
            panelRect.offsetMax = new Vector2(24f, 24f);
            panelRect.SetAsLastSibling();
        }
        if (!resultLayoutApplied)
        {
            resultLayoutApplied = true;
            var ownCanvas = resultPanel.GetComponent<Canvas>();
            if (ownCanvas == null) ownCanvas = resultPanel.AddComponent<Canvas>();
            ownCanvas.overrideSorting = true;
            ownCanvas.sortingOrder = 72;
            if (resultPanel.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
                resultPanel.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var panelImg = resultPanel.GetComponent<UnityEngine.UI.Image>();
            if (panelImg != null) { panelImg.sprite = null; panelImg.color = new Color(0.04f, 0.035f, 0.05f, 0.96f); }
            if (resultText != null)
            {
                var r = resultText.rectTransform;
                r.anchorMin = new Vector2(0.14f, 0.79f);
                r.anchorMax = new Vector2(0.86f, 0.95f);
                r.offsetMin = r.offsetMax = Vector2.zero;
            }
            var go = new GameObject("Continue Endless Button", typeof(RectTransform));
            go.transform.SetParent(resultPanel.transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0.52f, 0.16f);
            rect.anchorMax = new Vector2(0.80f, 0.29f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var img = go.AddComponent<UnityEngine.UI.Image>();
            SurvivorUITheme.ApplyButton(img, SurvivorUITheme.ButtonGreen);
            endlessButton = go.AddComponent<UnityEngine.UI.Button>();
            endlessButton.targetGraphic = img;
            endlessButton.onClick.AddListener(ContinueEndlessMode);
            var lblGo = new GameObject("Label", typeof(RectTransform));
            lblGo.transform.SetParent(go.transform, false);
            var lr = (RectTransform)lblGo.transform;
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = lr.offsetMax = Vector2.zero;
            var lbl = lblGo.AddComponent<TextMeshProUGUI>();
            lbl.font = SurvivorUIFont.Resolve(resultText != null ? resultText.font : null);
            lbl.text = "무한 모드 계속하기";
            lbl.fontSize = 24; lbl.enableAutoSizing = true; lbl.fontSizeMin = 15; lbl.fontSizeMax = 24;
            lbl.alignment = TextAlignmentOptions.Center; lbl.color = Color.white; lbl.raycastTarget = false;
        }
        var restartBtn = resultPanel.GetComponentInChildren<UnityEngine.UI.Button>(true);
        if (restartBtn != null && restartBtn != endlessButton && restartBtn.transform is RectTransform btnRect)
        {
            btnRect.anchorMin = showEndless ? new Vector2(0.20f, 0.16f) : new Vector2(0.36f, 0.16f);
            btnRect.anchorMax = showEndless ? new Vector2(0.48f, 0.29f) : new Vector2(0.64f, 0.29f);
            btnRect.offsetMin = btnRect.offsetMax = Vector2.zero;
            var rImg = restartBtn.GetComponent<UnityEngine.UI.Image>();
            if (rImg != null) SurvivorUITheme.ApplyButton(rImg, SurvivorUITheme.ButtonIron);
            var rTxt = restartBtn.GetComponentInChildren<TMP_Text>(true);
            if (rTxt != null) { rTxt.font = SurvivorUIFont.Resolve(resultText != null ? resultText.font : rTxt.font); rTxt.color = Color.white; SurvivorUITheme.ApplyTextShadow(rTxt); }
        }
        if (endlessButton != null) endlessButton.gameObject.SetActive(showEndless);
        var atkForDps = playerHealth != null ? playerHealth.GetComponent<PlayerAutoAttack>() : Object.FindAnyObjectByType<PlayerAutoAttack>();
        dpsReportPanel = RunDpsReportUI.BuildOrRefresh(resultPanel.transform, dpsReportPanel, atkForDps, resultText != null ? resultText.font : null);
        EnsureRankSubmitUI();
        if (rankSubmitRow != null)
        {
            rankSubmitRow.SetActive(showRankSubmit);
            if (showRankSubmit)
            {
                rankSubmitted = false;
                string savedNick = PlayerPrefs.GetString("WaveSurvival.PlayerNickname", "");
                bool hasCustomNick = !string.IsNullOrWhiteSpace(savedNick) && savedNick != "모험가";
                if (rankNameInput != null)
                {
                    rankNameInput.text = hasCustomNick ? savedNick : "";
                    rankNameInput.gameObject.SetActive(!hasCustomNick);
                }
                if (rankSubmitBtn != null)
                {
                    rankSubmitBtn.interactable = true;
                    rankSubmitBtn.gameObject.SetActive(!hasCustomNick);
                }
                int ew = WaveSpawner.Active != null ? WaveSpawner.Active.EndlessWave : 1;
                if (hasCustomNick)
                {
                    if (rankStatusLabel != null) rankStatusLabel.text = "<color=#C8C0B4>무한 모드 기록을 랭킹에 자동 등록 중...</color>";
                    OnClickSubmitRank();
                }
                else
                {
                    if (rankStatusLabel != null) rankStatusLabel.text = $"<color=#FFD27D>무한 균열 WAVE {ew} 기록을 랭킹에 남기세요!</color>";
                }
            }
        }
    }

    private void EnsureRankSubmitUI()
    {
        if (rankSubmitRow != null || resultPanel == null) return;
        var uiFont = SurvivorUIFont.Resolve(resultText != null ? resultText.font : null);
        rankSubmitRow = new GameObject("Rank Submit Row", typeof(RectTransform));
        rankSubmitRow.transform.SetParent(resultPanel.transform, false);
        var rr = (RectTransform)rankSubmitRow.transform;
        rr.anchorMin = new Vector2(0.22f, 0.305f);
        rr.anchorMax = new Vector2(0.78f, 0.415f);
        rr.offsetMin = rr.offsetMax = Vector2.zero;

        // Status text above input
        var stGo = new GameObject("Rank Status", typeof(RectTransform));
        stGo.transform.SetParent(rankSubmitRow.transform, false);
        var str = (RectTransform)stGo.transform;
        str.anchorMin = new Vector2(0f, 0.62f); str.anchorMax = new Vector2(1f, 1f); str.offsetMin = str.offsetMax = Vector2.zero;
        rankStatusLabel = stGo.AddComponent<TextMeshProUGUI>();
        rankStatusLabel.font = uiFont; rankStatusLabel.fontSize = 18; rankStatusLabel.alignment = TextAlignmentOptions.Center;
        rankStatusLabel.raycastTarget = false; SurvivorUITheme.ApplyTextShadow(rankStatusLabel);

        // Nickname InputField
        var inGo = new GameObject("Nickname Input", typeof(RectTransform));
        inGo.transform.SetParent(rankSubmitRow.transform, false);
        var ir = (RectTransform)inGo.transform;
        ir.anchorMin = new Vector2(0.06f, 0.04f); ir.anchorMax = new Vector2(0.62f, 0.58f); ir.offsetMin = ir.offsetMax = Vector2.zero;
        var inBg = inGo.AddComponent<UnityEngine.UI.Image>();
        SurvivorUITheme.ApplyPanel(inBg, SurvivorUITheme.StonePanel);

        var vpGo = new GameObject("Viewport", typeof(RectTransform));
        vpGo.transform.SetParent(inGo.transform, false);
        var vpr = (RectTransform)vpGo.transform;
        vpr.anchorMin = new Vector2(0.05f, 0.08f); vpr.anchorMax = new Vector2(0.95f, 0.92f); vpr.offsetMin = vpr.offsetMax = Vector2.zero;
        vpGo.AddComponent<UnityEngine.UI.RectMask2D>();

        var phGo = new GameObject("Placeholder", typeof(RectTransform));
        phGo.transform.SetParent(vpGo.transform, false);
        var phr = (RectTransform)phGo.transform; phr.anchorMin = Vector2.zero; phr.anchorMax = Vector2.one; phr.offsetMin = phr.offsetMax = Vector2.zero;
        var ph = phGo.AddComponent<TextMeshProUGUI>();
        ph.font = uiFont; ph.fontSize = 20; ph.text = $"닉네임 (최대 7자 · #{EndlessLeaderboard.DeviceTag})"; ph.color = new Color(0.65f, 0.62f, 0.58f, 0.8f); ph.alignment = TextAlignmentOptions.MidlineLeft;

        var txGo = new GameObject("Text", typeof(RectTransform));
        txGo.transform.SetParent(vpGo.transform, false);
        var txr = (RectTransform)txGo.transform; txr.anchorMin = Vector2.zero; txr.anchorMax = Vector2.one; txr.offsetMin = txr.offsetMax = Vector2.zero;
        var tx = txGo.AddComponent<TextMeshProUGUI>();
        tx.font = uiFont; tx.fontSize = 20; tx.color = Color.white; tx.alignment = TextAlignmentOptions.MidlineLeft;

        rankNameInput = inGo.AddComponent<TMP_InputField>();
        rankNameInput.textViewport = vpr;
        rankNameInput.textComponent = tx;
        rankNameInput.placeholder = ph;
        rankNameInput.fontAsset = uiFont;
        rankNameInput.customCaretColor = true;
        rankNameInput.caretColor = Color.white;
        rankNameInput.caretWidth = 2;
        rankNameInput.caretBlinkRate = 0.85f;
        rankNameInput.selectionColor = new Color(0.35f, 0.72f, 1f, 0.35f);
        rankNameInput.characterLimit = 7;
        rankNameInput.enabled = false;
        rankNameInput.enabled = true;
        rankNameInput.onSelect.AddListener(_ => { if (inBg != null) inBg.color = new Color(0.20f, 0.17f, 0.12f, 0.98f); });
        rankNameInput.onDeselect.AddListener(_ => { if (inBg != null) inBg.color = SurvivorUITheme.StonePanel; });
#if UNITY_WEBGL && !UNITY_EDITOR
        rankNameInput.interactable = false;
        var clickCover = new GameObject("WebRankNickClickCover", typeof(RectTransform));
        clickCover.transform.SetParent(inGo.transform, false);
        var ccr = (RectTransform)clickCover.transform;
        ccr.anchorMin = Vector2.zero; ccr.anchorMax = Vector2.one; ccr.offsetMin = ccr.offsetMax = Vector2.zero;
        var coverImg = clickCover.AddComponent<UnityEngine.UI.Image>();
        coverImg.color = new Color(0f, 0f, 0f, 0f);
        var coverBtn = clickCover.AddComponent<UnityEngine.UI.Button>();
        var coverNav = coverBtn.navigation; coverNav.mode = UnityEngine.UI.Navigation.Mode.None; coverBtn.navigation = coverNav;
        coverBtn.onClick.AddListener(() =>
        {
            var corners = new Vector3[4];
            ir.GetWorldCorners(corners);
            float sw = Mathf.Max(1f, Screen.width);
            float sh = Mathf.Max(1f, Screen.height);
            float xNorm = Mathf.Clamp01(corners[0].x / sw);
            float wNorm = Mathf.Clamp01((corners[2].x - corners[0].x) / sw);
            float yTopNorm = Mathf.Clamp01(1f - corners[2].y / sh);
            float hNorm = Mathf.Clamp01((corners[2].y - corners[0].y) / sh);
            string cur = rankNameInput != null ? (rankNameInput.text ?? "") : "";
            PersistentStorage.OpenWebNicknameInline(gameObject.name, nameof(OnWebRankNicknameSubmitted), cur, xNorm, yTopNorm, wNorm, hNorm);
        });
#endif

        // Submit button
        var bGo = new GameObject("Submit Rank Button", typeof(RectTransform));
        bGo.transform.SetParent(rankSubmitRow.transform, false);
        var br = (RectTransform)bGo.transform;
        br.anchorMin = new Vector2(0.65f, 0.04f); br.anchorMax = new Vector2(0.94f, 0.58f); br.offsetMin = br.offsetMax = Vector2.zero;
        var bImg = bGo.AddComponent<UnityEngine.UI.Image>();
        SurvivorUITheme.ApplyButton(bImg, SurvivorUITheme.ButtonGold);
        rankSubmitBtn = bGo.AddComponent<UnityEngine.UI.Button>();
        rankSubmitBtn.targetGraphic = bImg;
        rankSubmitBtn.onClick.AddListener(OnClickSubmitRank);
        var blGo = new GameObject("Label", typeof(RectTransform));
        blGo.transform.SetParent(bGo.transform, false);
        var blr = (RectTransform)blGo.transform; blr.anchorMin = Vector2.zero; blr.anchorMax = Vector2.one; blr.offsetMin = blr.offsetMax = Vector2.zero;
        var bl = blGo.AddComponent<TextMeshProUGUI>();
        bl.font = uiFont; bl.fontSize = 20; bl.text = "랭킹 등록"; bl.color = Color.white; bl.alignment = TextAlignmentOptions.Center; bl.raycastTarget = false;
        SurvivorUITheme.ApplyTextShadow(bl);
    }

    public void OnWebRankNicknameSubmitted(string entered)
    {
        PersistentStorage.RestoreWebKeyboardCapture();
        if (entered == "__CANCEL__") return;
        string clean = EndlessLeaderboard.SanitizeName(entered);
        if (clean.Length > 7) clean = clean.Substring(0, 7);
        if (rankNameInput != null) rankNameInput.SetTextWithoutNotify(clean);
        if (!string.IsNullOrWhiteSpace(clean)) EndlessLeaderboard.SavedNickname = clean;
    }

    private void OnClickSubmitRank()
    {
        if (rankSubmitted) return;
        rankSubmitted = true;
        if (rankSubmitBtn != null) rankSubmitBtn.interactable = false;
        if (rankStatusLabel != null) rankStatusLabel.text = "<color=#C8C0B4>기록 등록 중...</color>";
        var attack = playerHealth != null ? playerHealth.GetComponent<PlayerAutoAttack>() : Object.FindAnyObjectByType<PlayerAutoAttack>();
        string cls = attack != null ? SurvivorClassDefinition.ClassName(attack.CurrentClass) : "모험가";
        int ew = WaveSpawner.Active != null ? WaveSpawner.Active.EndlessWave : 1;
        int secs = attack != null ? Mathf.Max(1, Mathf.RoundToInt(Time.time - attack.RunStartedAt)) : 1;
        string nick = (rankNameInput != null && !string.IsNullOrWhiteSpace(rankNameInput.text)) ? rankNameInput.text : EndlessLeaderboard.SavedNickname;
        long totalDmg = attack != null ? attack.TotalDamageDealt : 0L;
        string buildSummary = EndlessLeaderboard.EncodeBuild(attack);
        if (attack != null && attack.CurrentClass == SurvivorClassKind.Monk && MonkMartialArts.Active != null)
            buildSummary = MonkMartialArts.Active.EncodeBuildSummary(buildSummary);
        string tagged = EndlessLeaderboard.FormatTaggedName(nick);
        EndlessLeaderboard.Submit(this, nick, cls, ew, secs, (ok, msg) =>
        {
            if (rankStatusLabel != null)
                rankStatusLabel.text = ok
                    ? $"<color=#7FFFA0>★ {tagged} · 무한 {ew}웨이브 기록이 등록되었습니다!</color>"
                    : "<color=#F0A29B>" + msg + "</color>";
        }, totalDmg, buildSummary);
    }

    public void ShowEndlessDecision(int completedEndlessWave)
    {
        if (IsGameOver) return;
        EnsureEndlessModal();
        IsChoosingEndlessNext = true;
        Time.timeScale = 0f;
        int nextW = completedEndlessWave + 1;
        offeredRiskHazard = EndlessHazardDirector.RollRiskHazard(offeredRiskHazard);
        string bossInfo = nextW >= 6 ? "보스 3마리 동시 출현" : nextW >= 3 ? "보스 2마리 동시 출현" : "공허 보스 등장";
        endlessModalText.text = $"<size=132%><color=#FFD27D><b>무한 균열 WAVE {completedEndlessWave} 완료!</b></color></size>\n" +
            $"<size=80%><color=#D8CFC0>WAVE {nextW} 예고: 모든 적·보스 체력 2배 상승 · {bossInfo}</color></size>";
        if (endlessSafeBtnText != null)
            endlessSafeBtnText.text = $"<b>안정 도전 · WAVE {nextW}</b>\n<size=78%>{EndlessHazardDirector.HazardSummary(EndlessHazardKind.None)}</size>";
        if (endlessRiskBtnText != null)
            endlessRiskBtnText.text = $"<color=#E6B8FF><b>위험 도전 · {EndlessHazardDirector.HazardTitle(offeredRiskHazard)}</b></color>\n<size=78%>{EndlessHazardDirector.HazardSummary(offeredRiskHazard)}</size>";
        endlessModalRoot.SetActive(true);
    }

    private void EnsureEndlessModal()
    {
        if (endlessModalRoot != null) return;
        endlessModalRoot = new GameObject("Endless Decision Canvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        var c = endlessModalRoot.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 68;
        var sc = endlessModalRoot.GetComponent<UnityEngine.UI.CanvasScaler>(); sc.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1280f, 720f); sc.matchWidthOrHeight = 0.5f;

        var dim = new GameObject("Dim", typeof(RectTransform)); dim.transform.SetParent(endlessModalRoot.transform, false);
        var dr = (RectTransform)dim.transform; dr.anchorMin = Vector2.zero; dr.anchorMax = Vector2.one; dr.offsetMin = dr.offsetMax = Vector2.zero;
        dim.AddComponent<UnityEngine.UI.Image>().color = new Color(0f, 0f, 0f, 0.80f);

        var card = new GameObject("Card", typeof(RectTransform)); card.transform.SetParent(endlessModalRoot.transform, false);
        var cr = (RectTransform)card.transform; cr.anchorMin = new Vector2(0.14f, 0.20f); cr.anchorMax = new Vector2(0.86f, 0.80f); cr.offsetMin = cr.offsetMax = Vector2.zero;
        var cardImg = card.AddComponent<UnityEngine.UI.Image>();
        SurvivorUITheme.ApplyCard(cardImg, SurvivorUITheme.StonePanel);

        var txtGo = new GameObject("Prompt", typeof(RectTransform)); txtGo.transform.SetParent(card.transform, false);
        var tr = (RectTransform)txtGo.transform; tr.anchorMin = new Vector2(0.05f, 0.72f); tr.anchorMax = new Vector2(0.95f, 0.94f); tr.offsetMin = tr.offsetMax = Vector2.zero;
        endlessModalText = txtGo.AddComponent<TextMeshProUGUI>();
        endlessModalText.font = SurvivorUIFont.Resolve(resultText != null ? resultText.font : null);
        endlessModalText.fontSize = 22; endlessModalText.enableAutoSizing = true; endlessModalText.fontSizeMin = 15; endlessModalText.fontSizeMax = 24;
        endlessModalText.alignment = TextAlignmentOptions.Center; endlessModalText.raycastTarget = false;
        SurvivorUITheme.ApplyTextShadow(endlessModalText);

        endlessSafeBtnText = MakeEndlessBtnWithLabel(card.transform, "안정 도전", new Vector2(0.05f, 0.28f), new Vector2(0.485f, 0.69f), SurvivorUITheme.ButtonGreen, () =>
        {
            IsChoosingEndlessNext = false;
            endlessModalRoot.SetActive(false);
            Time.timeScale = 1f;
            EndlessHazardDirector.BeginWaveHazard(EndlessHazardKind.None);
            if (WaveSpawner.Active != null) WaveSpawner.Active.StartNextWaveFromEndlessModal();
        });
        endlessRiskBtnText = MakeEndlessBtnWithLabel(card.transform, "위험 도전", new Vector2(0.515f, 0.28f), new Vector2(0.95f, 0.69f), SurvivorUITheme.CardGamble, () =>
        {
            IsChoosingEndlessNext = false;
            endlessModalRoot.SetActive(false);
            Time.timeScale = 1f;
            EndlessHazardDirector.BeginWaveHazard(offeredRiskHazard);
            if (WaveSpawner.Active != null) WaveSpawner.Active.StartNextWaveFromEndlessModal();
        });
        MakeEndlessBtn(card.transform, "여기서 종료 (랭킹 정산)", new Vector2(0.30f, 0.07f), new Vector2(0.70f, 0.22f), SurvivorUITheme.ButtonCrimson, () =>
        {
            IsChoosingEndlessNext = false;
            endlessModalRoot.SetActive(false);
            FinishGame(true);
        });
        MobileSafeArea.Attach(c);
        endlessModalRoot.SetActive(false);
    }

    private TMP_Text MakeEndlessBtnWithLabel(Transform parent, string labelText, Vector2 min, Vector2 max, Color tint, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(labelText, typeof(RectTransform)); go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform; r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        var img = go.AddComponent<UnityEngine.UI.Image>(); SurvivorUITheme.ApplyButton(img, tint);
        var btn = go.AddComponent<UnityEngine.UI.Button>(); btn.targetGraphic = img; btn.onClick.AddListener(onClick);
        var lgo = new GameObject("Label", typeof(RectTransform)); lgo.transform.SetParent(go.transform, false);
        var lr = (RectTransform)lgo.transform; lr.anchorMin = new Vector2(0.05f, 0.06f); lr.anchorMax = new Vector2(0.95f, 0.94f); lr.offsetMin = lr.offsetMax = Vector2.zero;
        var t = lgo.AddComponent<TextMeshProUGUI>();
        t.font = SurvivorUIFont.Resolve(resultText != null ? resultText.font : null);
        t.text = labelText; t.alignment = TextAlignmentOptions.Center; t.enableAutoSizing = true; t.fontSizeMin = 13; t.fontSizeMax = 20; t.raycastTarget = false;
        t.lineSpacing = 8f;
        SurvivorUITheme.ApplyTextShadow(t);
        return t;
    }

    private void MakeEndlessBtn(Transform parent, string labelText, Vector2 min, Vector2 max, Color tint, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(labelText, typeof(RectTransform)); go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform; r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        var img = go.AddComponent<UnityEngine.UI.Image>(); SurvivorUITheme.ApplyButton(img, tint);
        var btn = go.AddComponent<UnityEngine.UI.Button>(); btn.targetGraphic = img; btn.onClick.AddListener(onClick);
        var lgo = new GameObject("Label", typeof(RectTransform)); lgo.transform.SetParent(go.transform, false);
        var lr = (RectTransform)lgo.transform; lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = lr.offsetMax = Vector2.zero;
        var t = lgo.AddComponent<TextMeshProUGUI>();
        t.font = SurvivorUIFont.Resolve(resultText != null ? resultText.font : null);
        t.text = labelText; t.fontSize = 21; t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = 21;
        t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        SurvivorUITheme.ApplyTextShadow(t);
    }

    public void ContinueEndlessMode()
    {
        if (!IsGameOver || WaveSpawner.Active == null) return;
        IsGameOver = false;
        if (resultPanel != null) resultPanel.SetActive(false);
        Time.timeScale = 1f;
        WaveSpawner.Active.BeginEndlessMode();
    }

	public void RestartGame()
	{
		Time.timeScale = 1f;
		EndlessHazardDirector.ResetAll();
		RiftPathChoice.ClearActive();
		ExpeditionEnemyMotor.ResetGlobalLocks();
		PlayerFrostStatus.ResetAll();
		ObjectPool.ClearAll();
		SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
	}

	private void OnDestroy()
	{
		if (Instance == this) Instance = null;
		if (endlessModalRoot != null) Destroy(endlessModalRoot);
	}
}
