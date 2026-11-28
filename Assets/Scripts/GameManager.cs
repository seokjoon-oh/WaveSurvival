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
    // Kept as an API adapter for existing scripts; selection now resumes immediately.
    public bool IsResumingCombat => false;
    public float ResumeRemaining => 0f;
    public int LastUpgradeSelectionFrame { get; private set; } = -1;
    public bool IsRevealingGamble { get; private set; }
    public void SetRiftReveal(bool active) { IsRevealingGamble = active && !IsGameOver; Time.timeScale = IsGameplayBlocked ? 0f : 1f; }
    public bool IsGameplayBlocked => IsRevealingGamble || IsGameOver || IsPaused || IsChoosingUpgrade || IsChoosingClass;
    public void BeginUpgradeResume() { Time.timeScale = IsGameplayBlocked ? 0f : 1f; }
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

	private void Update()
	{
		if (IsGameOver || IsChoosingUpgrade || IsChoosingClass || IsRevealingGamble) return;

		if (SurvivorInput.GetKeyDown(KeyCode.Escape))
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

	public void FinishGame(bool cleared)
	{
		if (IsGameOver) return;

		IsGameOver = true;
		IsPaused = false;
		IsChoosingUpgrade = false;
		IsChoosingClass = false;

		if (pausePanel != null) pausePanel.SetActive(false);

		if (resultPanel != null)
		{
            resultPanel.SetActive(true);
            LayoutResultPanel();
		}

		if (resultText != null)
		{
            string header = cleared ? "<size=140%><color=#7FFFA0><b>CLEAR!</b></color></size>" : "<size=140%><color=#F08C84><b>GAME OVER</b></color></size>";
            var attack = playerHealth != null ? playerHealth.GetComponent<PlayerAutoAttack>() : Object.FindAnyObjectByType<PlayerAutoAttack>();
            string summary = attack != null && attack.IsConfigured ? "\n\n<size=78%>" + attack.BuildRunSummaryReport() + "</size>" : "";
            resultText.enableAutoSizing = true;
            resultText.fontSizeMin = 16;
            resultText.fontSizeMax = 28;
            resultText.alignment = TextAlignmentOptions.Center;
            resultText.text = header + summary;
		}
		Time.timeScale = 0f;
	}

    private bool resultLayoutApplied;
    private void LayoutResultPanel()
    {
        if (resultLayoutApplied || resultPanel == null) return;
        resultLayoutApplied = true;
        var panelImg = resultPanel.GetComponent<UnityEngine.UI.Image>();
        if (panelImg != null) panelImg.color = new Color(0.02f, 0.035f, 0.055f, 0.90f);
        if (resultText != null)
        {
            var r = resultText.rectTransform;
            r.anchorMin = new Vector2(0.18f, 0.36f);
            r.anchorMax = new Vector2(0.82f, 0.88f);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
        var restartBtn = resultPanel.GetComponentInChildren<UnityEngine.UI.Button>(true);
        if (restartBtn != null && restartBtn.transform is RectTransform btnRect)
        {
            btnRect.anchorMin = new Vector2(0.36f, 0.16f);
            btnRect.anchorMax = new Vector2(0.64f, 0.29f);
            btnRect.offsetMin = btnRect.offsetMax = Vector2.zero;
        }
    }

	public void RestartGame()
	{
		Time.timeScale = 1f;
		ObjectPool.ClearAll();
		SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
	}

	private void OnDestroy()
	{
		if (Instance == this) Instance = null;
	}
}
