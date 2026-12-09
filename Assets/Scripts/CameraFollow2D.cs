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
    private const string ZoomPrefKey = "WaveSurvival.CameraZoomStep";
    private static readonly float[] ZoomOrthoMults = { 1.00f, 1.18f, 1.32f, 0.87f };
    private static readonly string[] ZoomLabels = { "100% (기본)", "85% (넓은 시야)", "75% (초광역)", "115% (확대)" };
    private float baseOrthoSize;
    private float shakeRemaining, shakeDuration, shakeMagnitude, nextShakeAt;
    private int lastScreenW, lastScreenH;

    public static bool ShakeEnabled
    {
        get => PlayerPrefs.GetInt(ShakePrefKey, 1) != 0;
        set { try { PlayerPrefs.SetInt(ShakePrefKey, value ? 1 : 0); PlayerPrefs.Save(); } catch { } }
    }

    public static int ZoomStep
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(ZoomPrefKey, 0), 0, ZoomOrthoMults.Length - 1);
        set
        {
            int v = Mathf.Clamp(value, 0, ZoomOrthoMults.Length - 1);
            try { PlayerPrefs.SetInt(ZoomPrefKey, v); PlayerPrefs.Save(); } catch { }
            if (Active != null) Active.ApplyZoom();
        }
    }

    public static string ZoomLabel => ZoomLabels[ZoomStep];

    public void ApplyZoom()
    {
        if (view == null || !view.orthographic || baseOrthoSize <= 0.1f) return;
        float desired = baseOrthoSize * ZoomOrthoMults[ZoomStep];
        if (clampToWorld && worldBounds != null)
        {
            Vector2 s = worldBounds.Size;
            float maxHalfH = s.y * 0.49f;
            float aspect = Mathf.Max(0.25f, view.aspect);
            float maxHalfHByW = (s.x * 0.49f) / aspect;
            desired = Mathf.Min(desired, Mathf.Max(2.5f, Mathf.Min(maxHalfH, maxHalfHByW)));
        }
        view.orthographicSize = desired;
        if (target != null) transform.position = Destination();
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
        baseOrthoSize = view.orthographicSize;
        ApplyZoom();
        transform.position = Destination();
    }

    private Vector3 Destination()
    {
        Vector3 point = new Vector3(target.position.x, target.position.y, depth);
        return clampToWorld && worldBounds != null ? worldBounds.ClampCamera(point, view) : point;
    }

    private static bool IsFiniteVec(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);

    private void LateUpdate()
    {
        if (target == null) return;
        bool resized = Screen.width != lastScreenW || Screen.height != lastScreenH;
        if (resized && Screen.width > 0 && Screen.height > 0)
        {
            lastScreenW = Screen.width;
            lastScreenH = Screen.height;
            velocity = Vector3.zero;
            ApplyZoom();
            transform.position = Destination();
        }
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)
            return;
        Vector3 destination = Destination();
        if (!IsFiniteVec(transform.position) || !IsFiniteVec(velocity))
        {
            velocity = Vector3.zero;
            transform.position = destination;
        }
        float dt = Mathf.Min(Time.deltaTime, 0.1f);
        Vector3 pos = smoothTime <= 0f || dt <= 0f
            ? destination
            : Vector3.SmoothDamp(transform.position, destination, ref velocity,
                smoothTime, Mathf.Infinity, dt);
        if (!IsFiniteVec(pos)) { velocity = Vector3.zero; pos = destination; }

        if (shakeRemaining > 0f)
        {
            shakeRemaining = Mathf.Max(0f, shakeRemaining - dt);
            float t = shakeRemaining / Mathf.Max(0.01f, shakeDuration);
            Vector2 offset = Random.insideUnitCircle * (shakeMagnitude * t);
            pos.x += offset.x;
            pos.y += offset.y;
            if (shakeRemaining <= 0f) shakeMagnitude = 0f;
        }
        transform.position = pos;
    }
}
