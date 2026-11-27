using UnityEngine;

[DefaultExecutionOrder(-10)]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    // Keep the old serialized field so existing scene references are retained.
    [SerializeField] private Camera arenaCamera;
    [SerializeField, Min(0f)] private float edgePadding = 0.5f;
    [SerializeField] private bool limitToWorldBounds = true;
    [SerializeField] private WorldBounds2D worldBounds;
    private PlayerFacing facing;
    public float MoveSpeed => moveSpeed * RiftGamble.MoveScale;

    public void SetStartingMoveSpeed(float value)
    {
        moveSpeed = Mathf.Max(0.1f, value);
    }

    private void Awake()
    {
        facing=GetComponent<PlayerFacing>(); if(facing==null)facing=gameObject.AddComponent<PlayerFacing>();
        if (GetComponent<MobileGameControls>() == null) gameObject.AddComponent<MobileGameControls>();
    }

    private void Start()
    {
        if (worldBounds == null) worldBounds = WorldBounds2D.Active;
        if (limitToWorldBounds && worldBounds == null)
        {
            Debug.LogError("PlayerMovement: Environment에 WorldBounds2D를 추가하고 연결하세요.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        Vector2 direction = SurvivorInput.KeyboardMovement;
        if (direction.sqrMagnitude < 0.001f) direction = MobileGameControls.Movement;
        direction = Vector2.ClampMagnitude(direction, 1f);
        facing.SetMovement(direction);
        Vector3 next = transform.position + (Vector3)(direction * MoveSpeed * Time.deltaTime);
        if (limitToWorldBounds && worldBounds != null)
            next = worldBounds.Clamp(next, edgePadding);
        transform.position = TerrainCollision.Move(transform.position, next, Mathf.Max(.3f,edgePadding));
    }

    public void IncreaseMoveSpeed(float amount)
    {
        if (amount > 0f) moveSpeed += amount;
    }
}
