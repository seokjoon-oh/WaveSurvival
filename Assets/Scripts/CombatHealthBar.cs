using UnityEngine;
using UnityEngine.UI;

// Small screen-size-consistent bar positioned from a world point. No text or raycast targets.
public sealed class CombatHealthBar
{
    public readonly RectTransform Root;
    private readonly RectTransform fill, delayed;
    private readonly Image fillImage;
    private float delayedRatio = 1f, previousRatio = 1f, hold;
    public CombatHealthBar(Transform parent, float width, float height, Color color)
    {
        Root = Rect("Small Health Bar", parent, Vector2.zero, Vector2.zero);
        Root.pivot = new Vector2(.5f,.5f); Root.sizeDelta = new Vector2(width, height);
        Picture(Root, new Color(.025f,.035f,.045f,.95f));
        var track = Rect("Health Track", Root, Vector2.zero, Vector2.one);
        track.offsetMin = Vector2.one * 2; track.offsetMax = Vector2.one * -2;
        Picture(track, new Color(.18f,.12f,.14f));
        delayed = Rect("Recent Damage", track, Vector2.zero, Vector2.one);
        Picture(delayed, new Color(1f,.8f,.32f));
        fill = Rect("Current Health", track, Vector2.zero, Vector2.one);
        fillImage = Picture(fill, color);
        Root.gameObject.SetActive(false);
    }
    public void SetColor(Color color) { fillImage.color = color; }
    public void SetRatio(float ratio, float deltaTime)
    {
        ratio = Mathf.Clamp01(ratio);
        if (ratio < previousRatio) hold = .25f;
        if (ratio > delayedRatio) delayedRatio = ratio;
        previousRatio = ratio;
        if (hold > 0f) hold -= deltaTime;
        else delayedRatio = Mathf.MoveTowards(delayedRatio, ratio, .8f * deltaTime);
        fill.anchorMax = new Vector2(ratio,1f); delayed.anchorMax = new Vector2(delayedRatio,1f);
    }
    public void Place(Camera camera, Vector3 worldPoint, bool visible)
    {
        if (camera == null || !visible) { Root.gameObject.SetActive(false); return; }
        Vector3 viewport = camera.WorldToViewportPoint(worldPoint);
        if (viewport.z <= 0 || viewport.x < 0 || viewport.x > 1 || viewport.y < 0 || viewport.y > 1)
        { Root.gameObject.SetActive(false); return; }
        Vector2 local;
        var parent = (RectTransform)Root.parent;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, camera.WorldToScreenPoint(worldPoint), null, out local))
        { Root.gameObject.SetActive(false); return; }
        // Fixed anchors at the parent's lower-left; convert from its pivot-relative coordinate.
        Root.anchoredPosition = local - parent.rect.min;
        Root.gameObject.SetActive(true);
    }
    public void Destroy() { if (Root != null) Object.Destroy(Root.gameObject); }
    public static GameObject CanvasRoot(string name, int order)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280,720); scaler.matchWidthOrHeight = .5f;
        return root;
    }
    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false); rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
    }
    private static Image Picture(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = false; return image;
    }
}
