using UnityEngine;
using UnityEngine.UI;

// Fits only overlay UI; the world camera and movement bounds are left unchanged.
[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
public class MobileSafeArea : MonoBehaviour
{
    private RectTransform content;
    private Rect lastSafe;
    private int lastWidth, lastHeight;
    public static void Attach(Canvas canvas)
    {
        if (canvas == null || !canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) return;
        if (canvas.GetComponent<MobileSafeArea>() == null) canvas.gameObject.AddComponent<MobileSafeArea>();
    }
    private void Awake()
    {
        var canvas = GetComponent<Canvas>();
        if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) { enabled = false; return; }
        content = new GameObject("Mobile Safe Area", typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(transform, false);
        content.anchorMin = Vector2.zero; content.anchorMax = Vector2.one;
        content.offsetMin = content.offsetMax = Vector2.zero;
        var scaler = GetComponent<CanvasScaler>();
        if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
            scaler.matchWidthOrHeight = 1f;
        AdoptChildren(); Apply();
    }
    private void LateUpdate()
    {
        if (content == null) return;
        // Details/settings panels may be added after the original canvas was wrapped.
        AdoptChildren();
        if (Screen.width != lastWidth || Screen.height != lastHeight || Screen.safeArea != lastSafe) Apply();
    }
    private void AdoptChildren()
    {
        for (int i = 0; i < transform.childCount;)
        {
            Transform child = transform.GetChild(i);
            if (child == content) { i++; continue; }
            child.SetParent(content, false);
        }
    }
    private void Apply()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;
        lastWidth = Screen.width; lastHeight = Screen.height; lastSafe = Screen.safeArea;
        Rect safe = lastSafe;
        if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0, 0, lastWidth, lastHeight);
        content.anchorMin = new Vector2(Mathf.Clamp01(safe.xMin / lastWidth), Mathf.Clamp01(safe.yMin / lastHeight));
        content.anchorMax = new Vector2(Mathf.Clamp01(safe.xMax / lastWidth), Mathf.Clamp01(safe.yMax / lastHeight));
        content.offsetMin = content.offsetMax = Vector2.zero;
    }
}
