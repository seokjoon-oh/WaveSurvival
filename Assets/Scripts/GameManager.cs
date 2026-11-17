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

	public bool IsGameplayBlocked => IsGameOver || IsPaused;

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

		RefreshHealthUI();
	}

	private void Update()
	{
		if (IsGameOver)
		{
			return;
		}

		if (Input.GetKeyDown(KeyCode.Escape))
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
		if (IsGameOver || IsPaused)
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

		Time.timeScale = 1f;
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
		IsPaused = false;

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