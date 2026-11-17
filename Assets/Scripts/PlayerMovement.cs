using UnityEngine;


public class PlayerMovement : MonoBehaviour
{
	[SerializeField] private float moveSpeed = 5f;

	void Update()
	{
		if (GameManager.Instance != null &&
			GameManager.Instance.IsGameOver)
		{
			return;
		}

		float horizontal = Input.GetAxisRaw("Horizontal");
		float vertical = Input.GetAxisRaw("Vertical");

		Vector2 direction = new Vector2(horizontal, vertical).normalized;

		transform.position += (Vector3)(direction * moveSpeed * Time.deltaTime);
	}

	public void IncreaseMoveSpeed(float amount)
	{
		if (amount <= 0f)
		{
			return;
		}

		moveSpeed += amount;
	}
}