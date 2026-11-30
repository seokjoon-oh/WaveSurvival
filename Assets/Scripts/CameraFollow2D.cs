using UnityEngine;

[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public class CameraFollow2D : MonoBehaviour
{
    public static CameraFollow2D Active { get; private set; }
    [SerializeField] private Transform target;
    [SerializeField] private WorldBounds2D worldBounds;
    [SerializeField] private bool clampToWorld = true;
    [SerializeField, Min(0f)] private float smoothTime = 0.08f;
    private Camera view;
    private Vector3 velocity;
    private float depth;
    private const string ShakePrefKey = "WaveSurvival.ScreenShake";
    private float shakeRemaining, shakeDuration, shakeMagnitude, nextShakeAt;

    public static bool ShakeEnabled
    {
        get => PlayerPrefs.GetInt(ShakePrefKey, 1) != 0;
        set { PlayerPrefs.SetInt(ShakePrefKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static void Shake(float duration, float magnitude)
    {
        if (!ShakeEnabled || Active == null || duration <= 0f || magnitude <= 0f) return;
        if (Time.unscaledTime < Active.nextShakeAt && magnitude <= Active.shakeMagnitude) return;
        Active.shakeDuration = Mathf.Clamp(duration, 0.04f, 0.22f);
        Active.shakeRemaining = Active.shakeDuration;
        Active.shakeMagnitude = Mathf.Min(0.18f, magnitude);
        Active.nextShakeAt = Time.unscaledTime + 0.35f;
    }

    private void OnEnable() { Active = this; }
    private void OnDisable() { if (Active == this) Active = null; }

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
        Vector3 pos = smoothTime <= 0f
            ? destination
            : Vector3.SmoothDamp(transform.position, destination, ref velocity,
                smoothTime, Mathf.Infinity, Time.deltaTime);

        if (shakeRemaining > 0f)
        {
            shakeRemaining = Mathf.Max(0f, shakeRemaining - Time.deltaTime);
            float t = shakeRemaining / Mathf.Max(0.01f, shakeDuration);
            Vector2 offset = Random.insideUnitCircle * (shakeMagnitude * t);
            pos.x += offset.x;
            pos.y += offset.y;
            if (shakeRemaining <= 0f) shakeMagnitude = 0f;
        }
        transform.position = pos;
    }
}
