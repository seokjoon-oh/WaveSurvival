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
    public float BaseMoveSpeed => moveSpeed * RiftGamble.MoveScale;
        public float MoveSpeed
    {
        get
        {
            float frost = PlayerFrostStatus.MoveSpeedScale;
            if (frost <= 0.001f) return 0f; // 4-stack Freeze still roots player cleanly
            float slowMult = Mathf.Max(0.55f, frost * IcePatchZone.MoveSpeedScale * EndlessHazardDirector.PlayerMoveSpeedScale);
            return BaseMoveSpeed * FieldPowerupState.MoveSpeedScale * slowMult * (MonkMartialArts.Active != null ? MonkMartialArts.Active.MoveSpeedScale : 1f);
        }
    }

    public void SetStartingMoveSpeed(float value)
    {
        moveSpeed = Mathf.Max(0.1f, value);
    }

    private void Awake()
    {
        facing = GetComponent<PlayerFacing>(); if (facing == null) facing = gameObject.AddComponent<PlayerFacing>();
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

        Vector2 pushOut = ComputeSoftEnemySeparation(transform.position);
        Vector3 next = transform.position + (Vector3)((direction * MoveSpeed + pushOut) * Time.deltaTime);
        if (limitToWorldBounds && worldBounds != null)
            next = worldBounds.Clamp(next, edgePadding);
        transform.position = TerrainCollision.Move(transform.position, next, Mathf.Max(.3f, edgePadding));
    }

    // Prevent full 0-distance overlap with enemy bodies without harsh physics jitter.
    private static Vector2 ComputeSoftEnemySeparation(Vector2 playerPos)
    {
        Vector2 push = Vector2.zero;
        var live = EnemyChase.Live;
        for (int i = 0; i < live.Count; i++)
        {
            var enemy = live[i];
            if (enemy == null || !enemy.IsAlive) continue;
            float minDist = 0.22f + enemy.CrowdRadius * 0.45f;
            Vector2 delta = playerPos - (Vector2)enemy.transform.position;
            float sqr = delta.sqrMagnitude;
            if (sqr >= minDist * minDist) continue;
            float dist = Mathf.Sqrt(sqr);
            Vector2 dir = dist > 0.001f ? delta / dist : Vector2.right;
            push += dir * ((minDist - dist) * 9f);
        }
        return Vector2.ClampMagnitude(push, 4.2f);
    }

    public void IncreaseMoveSpeed(float amount)
    {
        if (amount > 0f) moveSpeed += amount;
    }
}
