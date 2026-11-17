using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WaveSpawner : MonoBehaviour
{
	[SerializeField] private EnemyChase enemyPrefab;
	[SerializeField] private Transform player;

	[SerializeField] private EnemyChase fastEnemyPrefab;
	[SerializeField] private EnemyChase heavyEnemyPrefab;
	[SerializeField] private EnemyChase eliteEnemyPrefab;
	[SerializeField] private EnemyChase bossPrefab;

	// N: 기본, F: 빠른 적, H: 중장형, E: 정예. 한 글자당 한 마리.
	[Tooltip("한 줄이 한 웨이브입니다. N/F/H/E/B를 등장 순서대로 입력하세요.")]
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

	private int totalWaves => wavePatterns == null ? 0 : wavePatterns.Length;

	[SerializeField] private float spawnInterval = 1f;
	[SerializeField] private float spawnRadius = 5f;

	[SerializeField] private Button startWaveButton;
	[SerializeField] private TMP_Text buildHintText;

	private readonly List<EnemyChase> aliveEnemies =
		new List<EnemyChase>();

	private int currentWave;
	private bool isPreparing;
	private bool isInitialized;
	private bool finishUIHandled;

	private bool IsFinished =>
		GameManager.Instance != null &&
		GameManager.Instance.IsGameOver;

	public bool IsPreparing =>
		isInitialized && isPreparing && !IsFinished;

	private void Start()
	{
		if (enemyPrefab == null ||
			player == null ||
			GameManager.Instance == null ||
			startWaveButton == null)
		{
			Debug.LogError(
				"WaveSpawner: Check Enemy Prefab, Player, " +
				"GameManager and Start Wave Button."
			);

			if (startWaveButton != null)
			{
				startWaveButton.gameObject.SetActive(false);
			}

			enabled = false;
			return;
		}

		if (!ValidatePatterns() ||
			spawnInterval <= 0f ||
			spawnRadius <= 0f)
		{
			Debug.LogError(
				"WaveSpawner: Check wave counts and spawn settings."
			);

			startWaveButton.gameObject.SetActive(false);
			enabled = false;
			return;
		}

		currentWave = 0;
		isInitialized = true;

		EnterPreparation();
	}

	private void Update()
	{
		if (!isInitialized || !IsFinished || finishUIHandled)
		{
			return;
		}

		finishUIHandled = true;
		isPreparing = false;

		StopAllCoroutines();

		startWaveButton.interactable = false;
		startWaveButton.gameObject.SetActive(false);

		if (buildHintText != null)
		{
			buildHintText.text = "";
		}
	}

	private void EnterPreparation()
	{
		if (IsFinished)
		{
			return;
		}

		isPreparing = true;

		GameManager.Instance.SetPreparing(
			currentWave + 1,
			totalWaves
		);

		startWaveButton.gameObject.SetActive(true);
		startWaveButton.interactable = true;

		RefreshTurretHint();
	}

	public void RefreshTurretHint(string notice = "")
	{
		if (!IsPreparing || buildHintText == null || player == null)
		{
			return;
		}

		TurretBuilder builder = player.GetComponent<TurretBuilder>();

		if (builder == null)
		{
			return;
		}

		string action = builder.StoredTurrets > 0
			? "T키: 현재 위치에 설치"
			: "상점에서 구매 가능";

		if (!string.IsNullOrEmpty(notice))
		{
			action = notice;
		}

		buildHintText.text = $"설치가능한 포탑: {builder.StoredTurrets}개 | {action}";
	}

	public void StartNextWave()
	{
		if (GameManager.Instance != null &&
			GameManager.Instance.IsGameplayBlocked)
		{
			return;
		}

		if (!IsPreparing || currentWave >= totalWaves)
		{
			return;
		}

		isPreparing = false;

		startWaveButton.interactable = false;
		startWaveButton.gameObject.SetActive(false);

		if (buildHintText != null)
		{
			buildHintText.text = "전투 중에는 포탑을 설치할 수 없습니다.";
		}

		currentWave++;

		GameManager.Instance.SetWave(
			currentWave,
			totalWaves
		);

		StartCoroutine(RunWave());
	}

	private IEnumerator RunWave()
	{
		string pattern = wavePatterns[currentWave - 1];
		int enemyCount = pattern.Length;
		Debug.Log($"Wave {currentWave}: {enemyCount} enemies ({pattern})");

		for (int i = 0; i < enemyCount; i++)
		{
			if (IsFinished)
			{
				yield break;
			}

			SpawnEnemy(PrefabFor(pattern[i]));

			yield return new WaitForSeconds(spawnInterval * Mathf.Lerp(1f, 0.55f, (currentWave - 1f) / Mathf.Max(1, totalWaves - 1)));
		}

		while (!IsFinished)
		{
			// 일시정지 중에는 웨이브 완료 판정도 기다린다.
			if (GameManager.Instance != null &&
				GameManager.Instance.IsPaused)
			{
				yield return null;
				continue;
			}

			aliveEnemies.RemoveAll(enemy => enemy == null);

			if (aliveEnemies.Count == 0)
			{
				break;
			}

			yield return null;
		}

		if (IsFinished)
		{
			yield break;
		}

		Debug.Log($"Wave {currentWave} completed");

		if (currentWave >= totalWaves)
		{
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
			case 'H': return heavyEnemyPrefab;
			case 'E': return eliteEnemyPrefab;
			case 'B': return bossPrefab;
			default: return null;
		}
	}

	private bool ValidatePatterns()
	{
		if (totalWaves == 0) return false;
		for (int i = 0; i < totalWaves; i++)
		{
			string pattern = wavePatterns[i];
			if (string.IsNullOrWhiteSpace(pattern))
			{
				Debug.LogError($"웨이브 {i + 1}: 등장 순서가 비어 있습니다.", this);
				return false;
			}
			foreach (char kind in pattern)
			{
				if (PrefabFor(kind) == null)
				{
					Debug.LogError($"웨이브 {i + 1}: '{kind}' 기호와 해당 프리팹 연결을 확인하세요.", this);
					return false;
				}
			}
		}
		return true;
	}

	private void SpawnEnemy(EnemyChase prefab)
	{
		float angle = Random.Range(0f, Mathf.PI * 2f);

		Vector2 offset =
			new Vector2(Mathf.Cos(angle), Mathf.Sin(angle))
			* spawnRadius;

		Vector3 spawnPosition =
			player.position + new Vector3(offset.x, offset.y, 0f);

		EnemyChase enemy = Instantiate(
			prefab,
			spawnPosition,
			Quaternion.identity
		);

		aliveEnemies.Add(enemy);
	}
}
