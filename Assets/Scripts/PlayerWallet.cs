using TMPro;
using UnityEngine;

public class PlayerWallet : MonoBehaviour
{
	[SerializeField] private int startingGold = 0;
	[SerializeField] private TMP_Text goldText;

	public int CurrentGold { get; private set; }

	private void Awake()
	{
		CurrentGold = Mathf.Max(0, startingGold);
	}

	private void Start()
	{
		RefreshGoldUI();
	}

	public void AddGold(int amount)
	{
		// 게임이 끝났다면 골드를 지급하지 않는다.
		if (GameManager.Instance != null &&
			GameManager.Instance.IsGameplayBlocked)
		{
			return;
		}

		// 0 이하의 보상은 처리하지 않는다.
		if (amount <= 0)
		{
			return;
		}

		CurrentGold += amount;
		RefreshGoldUI();
	}

	public bool TrySpendGold(int amount)
	{
		// 게임 종료 후에는 골드를 사용할 수 없다.
		if (GameManager.Instance != null &&
			GameManager.Instance.IsGameplayBlocked)
		{
			return false;
		}

		// 비용이 잘못되었거나 골드가 부족하면 실패한다.
		if (amount <= 0 || CurrentGold < amount)
		{
			return false;
		}

		CurrentGold -= amount;
		RefreshGoldUI();

		return true;
	}

	private void RefreshGoldUI()
	{
		if (goldText != null)
		{
			goldText.text = $"GOLD: {CurrentGold}";
		}
	}
}