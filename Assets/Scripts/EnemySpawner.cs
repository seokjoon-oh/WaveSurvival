using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
	[SerializeField] private EnemyChase enemyPrefab;
	[SerializeField] private Transform player;
	[SerializeField] private float spawnInterval = 2f;
	[SerializeField] private float spawnDistance = 6f;
	[SerializeField] private int maxEnemies = 12;

	private float spawnTimer;

	void Update()
	{
		spawnTimer += Time.deltaTime;

		if (spawnTimer < spawnInterval) return;

		spawnTimer = 0f;

		int enemyCount = FindObjectsByType<EnemyChase>().Length;

		if (enemyCount >= maxEnemies) return;

		Vector2 direction = Random.insideUnitCircle.normalized;
		Vector3 spawnPosition = player.position + (Vector3)(direction * spawnDistance);

		Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
	}
}