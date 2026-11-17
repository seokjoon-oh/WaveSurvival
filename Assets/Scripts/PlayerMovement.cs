using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
	[SerializeField] private float moveSpeed = 5f;
	[SerializeField] private Camera arenaCamera;
	[SerializeField, Min(0f)] private float edgePadding = 0.5f;

	private Vector2 arenaCenter;
	private Vector2 arenaHalfSize;

	private void Start()
	{
		if (arenaCamera == null)
			arenaCamera = Camera.main;

		if (arenaCamera == null || !arenaCamera.orthographic)
		{
			Debug.LogError("PlayerMovement: 전장을 보여주는 Orthographic 카메라를 연결해 주세요.", this);
			enabled = false;
			return;
		}

		// 게임 시작 때 보이는 전장을 기준으로 경계를 고정한다.
		arenaCenter = arenaCamera.transform.position;
		float halfHeight = arenaCamera.orthographicSize;
		arenaHalfSize = new Vector2(halfHeight * arenaCamera.aspect, halfHeight);
	}

	private void Update()
	{
		if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)
			return;

		Vector2 direction = new Vector2(
			Input.GetAxisRaw("Horizontal"),
			Input.GetAxisRaw("Vertical")
		).normalized;

		Vector3 next = transform.position;
		next += (Vector3)(direction * moveSpeed * Time.deltaTime);

		// 캐릭터 중심뿐 아니라 몸통도 화면 안에 남도록 여백을 둔다.
		float limitX = Mathf.Max(0f, arenaHalfSize.x - edgePadding);
		float limitY = Mathf.Max(0f, arenaHalfSize.y - edgePadding);

		next.x = Mathf.Clamp(next.x, arenaCenter.x - limitX, arenaCenter.x + limitX);
		next.y = Mathf.Clamp(next.y, arenaCenter.y - limitY, arenaCenter.y + limitY);

		transform.position = next;
	}

	public void IncreaseMoveSpeed(float amount)
	{
		if (amount > 0f)
			moveSpeed += amount;
	}
}