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
		messageText.text = "Recovered up to 2 HP.";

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
			$"Max HP upgrade: {healthLevel}/{MaxUpgradeLevel}";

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
			$"Attack upgrade: {attackLevel}/{MaxUpgradeLevel}";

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
			$"Speed upgrade: {speedLevel}/{MaxUpgradeLevel}";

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

		messageText.text = "Sword equipped! Auto melee enabled.";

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