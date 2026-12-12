using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pooled TMP damage numbers (replaces heavy OnGUI calls for WebGL & mobile performance).
[RequireComponent(typeof(AudioSource))]
public class GateFeedback : MonoBehaviour
{
    public AudioClip deathSound;
    private static GateFeedback instance;

    private sealed class PopEntry
    {
        public RectTransform rect;
        public TMP_Text label;
        public Vector3 worldPos;
        public float age, duration, emphasis;
        public Color baseColor;
        public bool hurt;
    }

    private const int MaxActivePops = 48;
    private readonly List<PopEntry> active = new List<PopEntry>(MaxActivePops);
    private readonly Stack<PopEntry> pool = new Stack<PopEntry>(MaxActivePops);
    private GameObject canvasRoot;
    private RectTransform canvasRect;
    private TMP_FontAsset uiFont;
    private AudioSource audioOut;
    private Camera cam;
    private float nextSound;
    private int jitterIndex;

    private void Awake()
    {
        instance = this;
        cam = Camera.main;
        audioOut = GetComponent<AudioSource>();
        audioOut.playOnAwake = false;
        audioOut.spatialBlend = 0f;
        BuildCanvas();
    }

    private void BuildCanvas()
    {
        canvasRoot = new GameObject("Damage Numbers Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 35;
        var scaler = canvasRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasRect = canvasRoot.GetComponent<RectTransform>();
        uiFont = SurvivorUIFont.Resolve(TMP_Settings.defaultFontAsset);
    }

    private PopEntry Rent()
    {
        if (pool.Count > 0)
        {
            var recycled = pool.Pop();
            recycled.rect.gameObject.SetActive(true);
            return recycled;
        }
        var go = new GameObject("Damage Pop", typeof(RectTransform));
        go.transform.SetParent(canvasRoot.transform, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(220f, 52f);
        var label = go.AddComponent<TextMeshProUGUI>();
        label.font = uiFont;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        if (!SurvivorDevice.IsMobile)
        {
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
        }
        return new PopEntry { rect = rect, label = label };
    }

    private void ReturnEntry(PopEntry entry)
    {
        entry.rect.gameObject.SetActive(false);
        pool.Push(entry);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (canvasRoot != null) Destroy(canvasRoot);
    }

    public static void Hurt(Vector3 at, int n)
    {
        if (n > 0 && instance != null)
        {
            instance.Add(at, "-" + n, new Color(1f, .44f, .52f), true, 1.35f);
            CameraFollow2D.Shake(0.11f, 0.12f);
        }
    }

    public static void Hit(Vector3 at, int n, DamageVisualKind kind = DamageVisualKind.Normal)
    {
        if (n <= 0 || instance == null) return;
        Color color = kind == DamageVisualKind.Poison ? new Color(.55f, 1f, .4f)
            : kind == DamageVisualKind.Skill ? new Color(1f, .62f, .24f)
            : kind == DamageVisualKind.Heavy ? new Color(1f, .88f, .45f)
            : Color.white;
        float emphasis = kind == DamageVisualKind.Poison ? .82f
            : kind == DamageVisualKind.Skill ? 1.32f
            : kind == DamageVisualKind.Heavy ? 1.16f : 1f;
        string labelText = CombatNumbers.Format(n);
        instance.Add(at, labelText, color, false, emphasis);
    }

    public static void Kill(Vector3 at, int gold)
    {
        if (instance == null) return;
        ClassShotEffect.ShowDeathBurst(at, new Color(1f, 0.82f, 0.55f, 0.7f));
        if (gold > 0) instance.Add(at + Vector3.up * .32f, "+" + gold + " G", new Color(1f, .8f, .23f), false, 1f);
        if (instance.deathSound != null && Time.unscaledTime >= instance.nextSound)
        {
            instance.audioOut.pitch = Random.Range(.91f, 1.09f);
            instance.audioOut.PlayOneShot(instance.deathSound, .48f);
            instance.nextSound = Time.unscaledTime + .055f;
        }
    }

    private void Add(Vector3 at, string text, Color color, bool hurt, float emphasis)
    {
        if (canvasRoot == null) return;
        int cap = SurvivorDevice.IsMobile ? 24 : MaxActivePops;
        if (active.Count >= cap)
        {
            int idx = active.FindIndex(p => !p.hurt);
            if (idx < 0) idx = 0;
            ReturnEntry(active[idx]);
            active.RemoveAt(idx);
        }
        var entry = Rent();
        // Radial horizontal/vertical spread minimizes overlapping rapid-fire numbers.
        float angle = (jitterIndex++ % 8) * (Mathf.PI * 0.25f);
        Vector3 spread = hurt ? Vector3.up * 0.85f : new Vector3(Mathf.Cos(angle) * 0.24f, 0.38f + Mathf.Sin(angle) * 0.14f, 0f);
        entry.worldPos = at + spread;
        entry.age = 0f;
        entry.duration = hurt ? 0.95f : 0.72f;
        entry.emphasis = emphasis;
        entry.baseColor = color;
        entry.hurt = hurt;
        entry.label.text = text;
        entry.label.fontSize = Mathf.RoundToInt(26f * emphasis);
        entry.label.color = color;
        if (hurt) entry.rect.SetAsLastSibling();
        active.Add(entry);
    }

    private void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        var gm = GameManager.Instance;
        bool hide = gm != null && (gm.IsChoosingClass || gm.IsChoosingUpgrade || gm.IsPaused || gm.IsGameOver);
        if (canvasRoot != null && canvasRoot.activeSelf == hide) canvasRoot.SetActive(!hide);
        if (hide || cam == null || canvasRect == null) return;

        float dt = Time.deltaTime;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var e = active[i];
            e.age += dt;
            if (e.age >= e.duration)
            {
                ReturnEntry(e);
                active.RemoveAt(i);
                continue;
            }
            float t = Mathf.Clamp01(e.age / e.duration);
            Vector3 world = e.worldPos + Vector3.up * (t * 0.78f);
            Vector3 screen = cam.WorldToScreenPoint(world);
            if (screen.z <= 0f) { e.rect.gameObject.SetActive(false); continue; }
            if (!e.rect.gameObject.activeSelf) e.rect.gameObject.SetActive(true);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
            e.rect.anchoredPosition = local - canvasRect.rect.min;

            // Punchy pop-in scale then gentle settle.
            float scale = 1f + 0.26f * Mathf.Max(0f, 1f - t * 5.5f);
            e.rect.localScale = Vector3.one * scale;
            Color c = e.baseColor;
            c.a = Mathf.Clamp01((1f - t) * 3.5f);
            e.label.color = c;
        }
    }
}
