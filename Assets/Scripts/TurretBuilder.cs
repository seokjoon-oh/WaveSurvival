using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerWallet))]
public class TurretBuilder : MonoBehaviour
{
	[SerializeField] private GameObject turretPrefab;
	[SerializeField, Min(1)] private int turretCost = 30;
	[SerializeField] private float minimumSpacing = 1.5f;
	[SerializeField] private WaveSpawner waveSpawner;

	private PlayerWallet wallet;
	private readonly List<GameObject> turrets = new List<GameObject>();

	// 아직 설치하지 않은 포탑 수량
	public int StoredTurrets { get; private set; }

	public int TurretCost => turretCost;

	private bool CanUseTurrets =>
		GameManager.Instance != null &&
		!GameManager.Instance.IsGameplayBlocked &&
		waveSpawner != null &&
		waveSpawner.IsPreparing;

	[SerializeField, Min(1)] private int turretLimit = 5;
	public int TurretLimit => turretLimit;
	private int InstalledCount { get { int n = 0; foreach (var t in turrets) if (t) n++; return n; } }
	public int OccupiedSlots => StoredTurrets + InstalledCount;
	public bool CanBuyTurret =>
		OccupiedSlots < turretLimit &&
		CanUseTurrets &&
		turretPrefab != null &&
		wallet != null &&
		turretCost > 0 &&
		wallet.CurrentGold >= turretCost;

	private void Awake()
	{
		wallet = GetComponent<PlayerWallet>();
		StoredTurrets = 0;
	}

	private void Update()
	{
		if (CanUseTurrets && Input.GetKeyDown(KeyCode.T))
		{
			TryBuildTurret();
		}
	}

	// 상점 버튼을 누를 때 호출: 골드는 여기에서만 차감
	public bool TryBuyTurret()
	{
		if (!CanBuyTurret || !wallet.TrySpendGold(turretCost))
		{
			return false;
		}

		StoredTurrets++;
		waveSpawner.RefreshTurretHint();
		return true;
	}

	// T키를 누를 때 호출: 골드 대신 보유 수량을 사용
	private void TryBuildTurret()
	{
		if (!CanUseTurrets || turretPrefab == null)
		{
			return;
		}

		if (StoredTurrets <= 0)
		{
			waveSpawner.RefreshTurretHint("상점에서 포탑을 먼저 구매하세요.");
			return;
		}

		Vector3 buildPosition = transform.position;
		turrets.RemoveAll(turret => turret == null);

		foreach (GameObject turret in turrets)
		{
			float distance = Vector2.Distance(
				buildPosition, turret.transform.position
			);

			if (distance < minimumSpacing)
			{
				waveSpawner.RefreshTurretHint("기존 포탑에서 조금 더 떨어지세요.");
				return;
			}
		}

		GameObject newTurret = Instantiate(
			turretPrefab, buildPosition, Quaternion.identity
		);

		turrets.Add(newTurret);
		StoredTurrets--;
		waveSpawner.RefreshTurretHint();
	}
}