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
	[SerializeField, Range(0f, 2f)] private float upgradeResumeSeconds = 0.7f;
    private float resumeRemaining;
    private WaveSpawner resumeSpawner;
    private CombatResumeHUD resumeHUD;
    public bool IsResumingCombat => resumeRemaining > 0f;
    public float ResumeRemaining => resumeRemaining;
    public bool IsGameplayBlocked => IsGameOver || IsPaused || IsChoosingUpgrade || IsChoosingClass || IsResumingCombat;

    public void BeginUpgradeResume()
    {
        if (IsGameOver || IsChoosingUpgrade || IsChoosingClass || upgradeResumeSeconds <= 0f) return;
        if (resumeSpawner == null) resumeSpawner = Object.FindAnyObjectByType<WaveSpawner>();
        if (resumeSpawner == null || !resumeSpawner.IsCombatActive) return;
        resumeRemaining = Mathf.Clamp(upgradeResumeSeconds, 0f, 2f);
        if (resumeHUD == null) resumeHUD = gameObject.AddComponent<CombatResumeHUD>();
        Time.timeScale = 0f;
    }

    private void TickUpgradeResume()
    {
        if (!IsResumingCombat || IsPaused || IsChoosingUpgrade || IsChoosingClass || IsGameOver) return;
        resumeRemaining = Mathf.Max(0f, resumeRemaining - Time.unscaledDeltaTime);
        if (!IsResumingCombat) Time.timeScale = IsGameplayBlocked ? 0f : 1f;
    }
	public TMP_Text HealthLabel => healthText;

	public void SetClassSelection(bool active)
	{
		if (active) resumeRemaining = 0f;
        IsChoosingClass = active && !IsGameOver;
		Time.timeScale = IsGameplayBlocked ? 0f : 1f;
	}

	public void SetUpgradeSelection(bool active)
	{
		if (active) resumeRemaining = 0f;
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
		if (resultPanel != null)
		{
			resultPanel.SetActive(false);
		}

		if (pausePanel != null)
		{
			pausePanel.SetActive(false);
		}

		if (healthText != null) healthText.font = SurvivorUIFont.Resolve(healthText.font);
		if (waveText != null) waveText.font = SurvivorUIFont.Resolve(waveText.font);
		if (resultText != null) resultText.font = SurvivorUIFont.Resolve(resultText.font);
		RefreshHealthUI();
	}

	private void Update()
	{
        TickUpgradeResume();
		if (IsGameOver || IsChoosingUpgrade || IsChoosingClass)
		{
			return;
		}

		if (SurvivorInput.GetKeyDown(KeyCode.Escape))
		{
			if (IsPaused)
			{
				ResumeGame();
			}
			else
			{
				PauseGame();
			}
		}
	}

	public void PauseGame()
	{
		if (IsGameOver || IsPaused || IsChoosingUpgrade || IsChoosingClass)
		{
			return;
		}

		if (pausePanel == null)
		{
			Debug.LogWarning(
				"GameManager: Assign Pause Panel."
			);

			return;
		}

		IsPaused = true;

		pausePanel.transform.SetAsLastSibling();
		pausePanel.SetActive(true);

		Time.timeScale = 0f;
	}

	public void ResumeGame()
	{
		if (IsGameOver || !IsPaused)
		{
			return;
		}

		IsPaused = false;

		if (pausePanel != null)
		{
			pausePanel.SetActive(false);
		}

		Time.timeScale = IsGameplayBlocked ? 0f : 1f;
	}

	public void RefreshHealthUI()
	{
		if (healthText == null || playerHealth == null)
		{
			return;
		}

		healthText.text =
			$"HP: {playerHealth.CurrentHealth} / {playerHealth.MaxHealth}";
	}

	public void SetWave(int currentWave, int totalWaves)
	{
		if (waveText != null)
		{
			waveText.text =
				$"WAVE: {currentWave} / {totalWaves}";
		}
	}

	public void SetPreparing(int nextWave, int totalWaves)
	{
		if (waveText != null)
		{
			waveText.text = $"전투 준비: {nextWave} / {totalWaves}";
		}
	}

	public void FinishGame(bool cleared)
	{
		if (IsGameOver)
		{
			return;
		}

		IsGameOver = true;
        resumeRemaining = 0f;
		IsPaused = false;
		IsChoosingUpgrade = false;
		IsChoosingClass = false;

		if (pausePanel != null)
		{
			pausePanel.SetActive(false);
		}

		if (resultText != null)
		{
			resultText.text =
				cleared ? "CLEAR!" : "GAME OVER";
		}

		if (resultPanel != null)
		{
			resultPanel.SetActive(true);
		}

		Time.timeScale = 0f;
	}

	public void RestartGame()
	{
		Time.timeScale = 1f;

		SceneManager.LoadScene(
			SceneManager.GetActiveScene().buildIndex
		);
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}
}
