using UnityEngine;

[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private WorldBounds2D worldBounds;
    [SerializeField] private bool clampToWorld = true;
    [SerializeField, Min(0f)] private float smoothTime = 0.08f;
    private Camera view;
    private Vector3 velocity;
    private float depth;

    private void Start()
    {
        view = GetComponent<Camera>();
        depth = transform.position.z;
        if (target == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }
        if (worldBounds == null) worldBounds = WorldBounds2D.Active;
        if (target == null || !view.orthographic || (clampToWorld && worldBounds == null))
        {
            Debug.LogError("CameraFollow2D: Target, Orthographic Camera, World Bounds를 확인하세요.", this);
            enabled = false;
            return;
        }
        transform.position = Destination();
    }

    private Vector3 Destination()
    {
        Vector3 point = new Vector3(target.position.x, target.position.y, depth);
        return clampToWorld && worldBounds != null ? worldBounds.ClampCamera(point, view) : point;
    }

    private void LateUpdate()
    {
        if (target == null || (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked))
            return;
        Vector3 destination = Destination();
        transform.position = smoothTime <= 0f
            ? destination
            : Vector3.SmoothDamp(transform.position, destination, ref velocity,
                smoothTime, Mathf.Infinity, Time.deltaTime);
    }
}
