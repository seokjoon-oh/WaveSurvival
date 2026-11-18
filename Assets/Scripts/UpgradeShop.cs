using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeShop : MonoBehaviour
{
	[SerializeField] private WaveSpawner waveSpawner;

	[SerializeField] private PlayerWallet wallet;
	[SerializeField] private PlayerHealth playerHealth;
	[SerializeField] private PlayerMovement playerMovement;
	[SerializeField] private PlayerAutoAttack playerAttack;

	[SerializeField] private GameObject shopPanel;
	[SerializeField] private TMP_Text messageText;

	[SerializeField] private Button healButton;
	[SerializeField] private Button healthButton;
	[SerializeField] private Button attackButton;
	[SerializeField] private Button speedButton;
	[SerializeField] private PlayerSword playerSword;
	[SerializeField] private Button swordButton;
	[SerializeField] private TurretBuilder turretBuilder;
	[SerializeField] private Button turretButton;
	[SerializeField] private TMP_Text swordButtonText;

	[SerializeField] private Button caliberButton, spreadButton;
	public void BuyCaliber()
	{
		if (!CanShop || playerAttack.Caliber >= 2 || !wallet.TrySpendGold(40)) return;
		playerAttack.AddCaliber(); messageText.text = $"대구경 관통탄 {playerAttack.Caliber}/2"; RefreshUI();
	}
	public void BuySpread()
	{
		if (!CanShop || playerAttack.Spread >= 2 || !wallet.TrySpendGold(50)) return;
		playerAttack.AddSpread(); messageText.text = $"분산 사격 {playerAttack.Spread}/2"; RefreshUI();
	}
	private const int SwordCost = 30;

	private const int HealCost = 20;
	private const int HealthCost = 30;
	private const int AttackCost = 50;
	private const int SpeedCost = 30;

	private const int MaxUpgradeLevel = 3;

	private int healthLevel;
	private int attackLevel;
	private int speedLevel;

	private bool CanShop =>
		GameManager.Instance != null &&
		!GameManager.Instance.IsGameplayBlocked &&
		waveSpawner != null &&
		waveSpawner.IsPreparing;

	private void Start()
	{
		if (waveSpawner == null ||
			wallet == null ||
			playerHealth == null ||
			playerMovement == null ||
			playerAttack == null ||
			shopPanel == null ||
			messageText == null ||
			healButton == null ||
			healthButton == null ||
			attackButton == null ||
			speedButton == null ||
			playerSword == null ||
			swordButton == null ||
			swordButtonText == null ||
			turretBuilder == null ||
			turretButton == null)
		{
			Debug.LogError(
				"UpgradeShop: Check all Inspector references."
			);

			if (shopPanel != null)
			{
				shopPanel.SetActive(false);
			}

			enabled = false;
			return;
		}

		messageText.text = "다음 레벨을 견디기 위해 구매하세요.";
		RefreshUI();
	}

	private void Update()
	{
		RefreshUI();
	}

	private void RefreshUI()
	{
		bool visible =
			GameManager.Instance != null &&
			!GameManager.Instance.IsGameOver &&
			waveSpawner.IsPreparing;

		if (shopPanel.activeSelf != visible)
		{
			shopPanel.SetActive(visible);
		}

		if (!visible)
		{
			return;
		}

		bool canBuy = CanShop;
		if (caliberButton) caliberButton.interactable = canBuy && playerAttack.Caliber < 2 && wallet.CurrentGold >= 40;
		if (spreadButton) spreadButton.interactable = canBuy && playerAttack.Spread < 2 && wallet.CurrentGold >= 50;

		healButton.interactable =
			canBuy &&
			wallet.CurrentGold >= HealCost &&
			playerHealth.CurrentHealth < playerHealth.MaxHealth;

		healthButton.interactable =
			canBuy &&
			wallet.CurrentGold >= HealthCost &&
			healthLevel < MaxUpgradeLevel;

		attackButton.interactable =
			canBuy &&
			wallet.CurrentGold >= AttackCost &&
			attackLevel < MaxUpgradeLevel;

		speedButton.interactable =
			canBuy &&
			wallet.CurrentGold >= SpeedCost &&
			speedLevel < MaxUpgradeLevel;

		swordButton.interactable =
			canBuy &&
			playerSword.CanUnlock &&
			wallet.CurrentGold >= SwordCost;

		turretButton.interactable =
			canBuy &&
			turretBuilder.CanBuyTurret;
	}

	public void BuyHeal()
	{
		if (!CanShop ||
			playerHealth.CurrentHealth >= playerHealth.MaxHealth)
		{
			return;
		}

		if (!wallet.TrySpendGold(HealCost))
		{
			return;
		}

		playerHealth.Heal(2);
		messageText.text = "체력을 최대 2 회복했습니다.";

		RefreshUI();
	}

	public void BuyMaxHealth()
	{
		if (!CanShop || healthLevel >= MaxUpgradeLevel)
		{
			return;
		}

		if (!wallet.TrySpendGold(HealthCost))
		{
			return;
		}

		playerHealth.IncreaseMaxHealth(1);
		healthLevel++;

		messageText.text =
			$"최대 체력 강화: {healthLevel}/{MaxUpgradeLevel}";

		RefreshUI();
	}

	public void BuyAttack()
	{
		if (!CanShop || attackLevel >= MaxUpgradeLevel)
		{
			return;
		}

		if (!wallet.TrySpendGold(AttackCost))
		{
			return;
		}

		playerAttack.IncreaseAttackDamage(1);
		attackLevel++;

		messageText.text =
			$"공격력 강화: {attackLevel}/{MaxUpgradeLevel}";

		RefreshUI();
	}

	public void BuySpeed()
	{
		if (!CanShop || speedLevel >= MaxUpgradeLevel)
		{
			return;
		}

		if (!wallet.TrySpendGold(SpeedCost))
		{
			return;
		}

		playerMovement.IncreaseMoveSpeed(0.5f);
		speedLevel++;

		messageText.text =
			$"이동 속도 강화: {speedLevel}/{MaxUpgradeLevel}";

		RefreshUI();
	}

	public void BuySword()
	{
		if (!CanShop || !playerSword.CanUnlock)
		{
			return;
		}

		if (!wallet.TrySpendGold(SwordCost))
		{
			return;
		}

		playerSword.UnlockSword();

		messageText.text = "검을 장착했습니다.";

		RefreshUI();
	}

	public void BuyTurret()
	{
		if (!CanShop || !turretBuilder.TryBuyTurret())
		{
			return;
		}

		messageText.text = "포탑 1개 구매 완료!";

		RefreshUI();
	}
}