using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class MobileJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler,
    IPointerUpHandler, IInitializePotentialDragHandler, IEndDragHandler, ICanvasRaycastFilter
{
    private RectTransform pad, knob, host;
    private CanvasGroup padVisibility;
    private GameObject idleHint;
    private Vector2 origin, direction;
    private int pointerId;
    private bool held, floating;
    private bool configuredFloating, lastFixed;
    public static bool FixedMode => PlayerPrefs.GetInt("WaveSurvival.FixedJoystick",0)==1;
    public static void SetFixedMode(bool value) {PlayerPrefs.SetInt("WaveSurvival.FixedJoystick",value?1:0);PlayerPrefs.Save();}
    private int heldScreenWidth, heldScreenHeight;
    private Rect heldSafeArea, heldHostRect;
    private float requestedSize;
    private const float DeadZone = 0.12f;
    private const float EdgeInset = 24f;
    private Selectable[] selectables = new Selectable[32];

    // Return zero immediately, even when PlayerMovement updates before this component.
    public Vector2 Direction => isActiveAndEnabled && held && CanMove && LayoutUnchanged
        ? direction : Vector2.zero;
    private bool CanMove => GameManager.Instance == null || !GameManager.Instance.IsGameplayBlocked;
    private bool CanAcceptTouch => GameManager.Instance == null || !GameManager.Instance.IsGameplayBlocked || GameManager.Instance.CanResumeFromMobileTouch;
    private bool LayoutUnchanged => Screen.width == heldScreenWidth && Screen.height == heldScreenHeight &&
        Screen.safeArea == heldSafeArea && (!floating || (host != null && host.rect == heldHostRect));

    // Retained for any older, manually configured fixed joystick.
    public void Configure(RectTransform padRect, RectTransform knobRect)
    {
        pad = padRect; knob = knobRect; floating = false;
        host = null; idleHint = null; padVisibility = null; ResetInput();
    }
    public void ConfigureFloating(RectTransform padRect, RectTransform knobRect, GameObject hint)
    {
        pad = padRect; knob = knobRect; host = pad.parent as RectTransform;
        floating = true; configuredFloating = true; lastFixed = FixedMode; idleHint = hint; requestedSize = pad.sizeDelta.x;
        padVisibility = pad.GetComponent<CanvasGroup>();
        if (padVisibility == null) padVisibility = pad.gameObject.AddComponent<CanvasGroup>();
        padVisibility.interactable = false; padVisibility.blocksRaycasts = false;
        ApplyPreference();
    }
    private void ApplyPreference()
    {
        lastFixed=FixedMode;floating=!lastFixed;
        if(!floating && host!=null && pad!=null)
        {pad.localPosition=new Vector3(host.rect.xMin+requestedSize*.5f+48f,host.rect.yMin+requestedSize*.5f+48f,0);pad.sizeDelta=Vector2.one*requestedSize;knob.sizeDelta=Vector2.one*requestedSize*.38f;}
        ResetInput();
    }
    public void OnInitializePotentialDrag(PointerEventData data) { data.useDragThreshold = false; }
    public void OnPointerDown(PointerEventData data)
    {
        if (held || !CanAcceptTouch || pad == null || knob == null ||
            data.button != PointerEventData.InputButton.Left) return;
        if (GameManager.Instance != null && GameManager.Instance.CanResumeFromMobileTouch)
        {
            if (Time.frameCount <= GameManager.Instance.LastUpgradeSelectionFrame + 1) return;
            GameManager.Instance.ResumeFromMobileTouch();
        }
        if(configuredFloating && !floating && !RectTransformUtility.RectangleContainsScreenPoint(pad,data.position,data.pressEventCamera))return;
        if (floating)
        {
            if (host == null || !IsRaycastLocationValid(data.position, data.pressEventCamera)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(host, data.position,
                data.pressEventCamera, out origin)) return;
            // The artwork stays inside the safe area; input still starts at the actual finger.
            // Clamping the input origin would make an edge tap move the player immediately.
            float available = Mathf.Min(host.rect.width, host.rect.height) - EdgeInset * 2f;
            float size = Mathf.Max(1f, Mathf.Min(requestedSize, available));
            pad.sizeDelta = Vector2.one * size;
            knob.sizeDelta = Vector2.one * size * .38f;
            float margin = size * .5f + EdgeInset;
            Vector2 center = new Vector2(
                ClampCenter(origin.x, host.rect.xMin, host.rect.xMax, margin),
                ClampCenter(origin.y, host.rect.yMin, host.rect.yMax, margin));
            Vector3 local = pad.localPosition; local.x = center.x; local.y = center.y;
            pad.localPosition = local;
        }
        held = true; pointerId = data.pointerId;
        heldScreenWidth = Screen.width; heldScreenHeight = Screen.height;
        heldSafeArea = Screen.safeArea; heldHostRect = host != null ? host.rect : new Rect();
        if (padVisibility != null) padVisibility.alpha = 1f;
        if (idleHint != null) idleHint.SetActive(false);
        ReadPosition(data);
    }
    private static float ClampCenter(float value, float min, float max, float margin)
    {
        return max - min <= margin * 2f ? (min + max) * .5f : Mathf.Clamp(value, min + margin, max - margin);
    }
    public void OnDrag(PointerEventData data)
    {
        if (!held || pointerId != data.pointerId) return;
        if (!CanMove || !LayoutUnchanged) { ResetInput(); return; }
        ReadPosition(data);
    }
    public void OnPointerUp(PointerEventData data)
    {
        if (held && pointerId == data.pointerId) ResetInput();
    }
    public void OnEndDrag(PointerEventData data)
    {
        if (held && pointerId == data.pointerId) ResetInput();
    }
    private void ReadPosition(PointerEventData data)
    {
        RectTransform reference = floating ? host : pad;
        if (reference == null || knob == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
            reference, data.position, data.pressEventCamera, out Vector2 local)) return;
        Vector2 delta = floating ? local - origin : local;
        // Knob radius .19 + travel .30 keeps the full knob inside the pad.
        float radius = Mathf.Max(1f, Mathf.Min(pad.rect.width, pad.rect.height) * .30f);
        Vector2 vector = Vector2.ClampMagnitude(delta / radius, 1f);
        knob.anchoredPosition = vector * radius;
        float strength = Mathf.InverseLerp(DeadZone, 1f, vector.magnitude);
        direction = strength <= 0f ? Vector2.zero : vector.normalized * strength;
    }
    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        if (!isActiveAndEnabled || !CanAcceptTouch) return false;
        if (!floating) return pad != null && RectTransformUtility.RectangleContainsScreenPoint(pad,screenPoint,eventCamera);
        // Let existing Start Wave / menu buttons receive the original pointer event.
        // Do not raycast the EventSystem recursively from inside its raycast filter.
        int needed = Selectable.allSelectableCount;
        if (selectables.Length < needed) selectables = new Selectable[needed + 8];
        int count = Selectable.AllSelectablesNoAlloc(selectables);
        for (int i = 0; i < count; i++)
        {
            var selectable = selectables[i];
            if (selectable == null || !selectable.isActiveAndEnabled || selectable.transform.IsChildOf(transform)) continue;
            var graphic = selectable.targetGraphic;
            if (graphic == null || !graphic.isActiveAndEnabled || !graphic.raycastTarget || graphic.canvas == null) continue;
            var canvas = graphic.canvas;
            if (!canvas.isActiveAndEnabled) continue;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (RectTransformUtility.RectangleContainsScreenPoint(graphic.rectTransform, screenPoint, camera) &&
                graphic.Raycast(screenPoint, camera)) return false;
        }
        return true;
    }
    public void ResetInput()
    {
        held = false; pointerId = int.MinValue; direction = Vector2.zero;
        if (knob != null) knob.anchoredPosition = Vector2.zero;
        if (padVisibility != null) padVisibility.alpha = configuredFloating && !floating ? 1f : 0f;
        if (idleHint != null) idleHint.SetActive(!configuredFloating || floating);
    }
    private void Update()
    {
        if(configuredFloating && (lastFixed!=FixedMode || (!held && (heldScreenWidth!=Screen.width||heldScreenHeight!=Screen.height))))
        {ApplyPreference();heldScreenWidth=Screen.width;heldScreenHeight=Screen.height;}
        if(held && (!CanMove || !LayoutUnchanged))ResetInput();
    }
    private void OnDisable() { ResetInput(); }
    private void OnApplicationFocus(bool focused) { if (!focused) ResetInput(); }
    private void OnApplicationPause(bool paused) { if (paused) ResetInput(); }
}
