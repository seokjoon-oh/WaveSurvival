using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

[DisallowMultipleComponent]
public class MobileGameControls : MonoBehaviour
{
    public enum DisplayMode { Auto, Always, Disabled }
    [SerializeField] private DisplayMode controlMode = DisplayMode.Auto;
    [SerializeField, Range(120f, 240f)] private float joystickSize = 180f;
    // A separate multiplier also enlarges scenes that already serialized the old 180 value.
    [SerializeField, Range(.8f, 1.6f)] private float joystickScale = 1.25f;
    [SerializeField, Range(30, 60)] private int mobileFrameRate = 60;
    private static MobileGameControls instance;
    private GameObject root, controls, rotatePanel;
    private MobileJoystick joystick;
    private Button reload;
    private TMP_Text reloadText;
    private PlayerAutoAttack attack;
    private bool initialized, fittedCanvases;
    public static bool TouchUIActive => instance != null && instance.isActiveAndEnabled && instance.UseTouch;
    public static Vector2 Movement => instance != null && instance.isActiveAndEnabled && instance.UseTouch && instance.controls != null && instance.controls.activeInHierarchy && instance.joystick != null
        ? instance.joystick.Direction : Vector2.zero;
    // Always is an Editor preview only; a saved preview setting cannot leak into a PC build.
    private bool UseTouch => Application.isEditor ? controlMode == DisplayMode.Always :
        controlMode != DisplayMode.Disabled && SurvivorDevice.IsMobile;

    private void Awake()
    {
        instance = this;
        attack = GetComponent<PlayerAutoAttack>();
        EnsureEventSystem();
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        Screen.orientation = ScreenOrientation.AutoRotation;
        Application.targetFrameRate = mobileFrameRate;
#endif
    }
    private void Start()
    {
        BuildUI(); initialized = true;
        Refresh();
    }
    private static void EnsureEventSystem()
    {
        var system = EventSystem.current;
        if (system == null) system = Object.FindAnyObjectByType<EventSystem>();
        if (system == null) system = new GameObject("EventSystem").AddComponent<EventSystem>();
        BaseInputModule selected = null;
#if ENABLE_INPUT_SYSTEM
        var input = system.GetComponent<InputSystemUIInputModule>();
        if (input == null) input = system.gameObject.AddComponent<InputSystemUIInputModule>();
        if (input.actionsAsset == null) input.AssignDefaultActions();
        // Preserve individual finger pointers, so movement and class skills work together.
        input.pointerBehavior = UIPointerBehavior.SingleMouseOrPenButMultiTouchAndTrack;
        selected = input;
#elif ENABLE_LEGACY_INPUT_MANAGER
        var input = system.GetComponent<StandaloneInputModule>();
        if (input == null) input = system.gameObject.AddComponent<StandaloneInputModule>();
        selected = input;
#endif
        if (selected == null) { Debug.LogError("MobileGameControls: Player Settings의 Active Input Handling을 확인하세요."); return; }
        foreach (var module in system.GetComponents<BaseInputModule>()) module.enabled = module == selected;
        selected.enabled = true;
    }
    private void LateUpdate() { if (initialized) Refresh(); }
    private void Refresh()
    {
        bool touch = UseTouch;
        if (touch && !fittedCanvases)
        {
            foreach (var canvas in Object.FindObjectsByType<Canvas>())
                // World-tracking health bars have no GraphicRaycaster and must keep their screen coordinates.
                if (canvas.GetComponent<GraphicRaycaster>() != null) MobileSafeArea.Attach(canvas);
            fittedCanvases = true;
        }
        bool portrait = touch && Screen.height > Screen.width;
        rotatePanel.SetActive(portrait);
        var gm = GameManager.Instance;
        if (portrait && gm != null && !gm.IsGameplayBlocked) gm.PauseGame();
        bool canControl = touch && !portrait && gm != null && (!gm.IsGameplayBlocked || gm.CanResumeFromMobileTouch) && attack != null && attack.IsConfigured;
        controls.SetActive(canControl);
        if (!canControl) { joystick.ResetInput(); return; }
        reload.gameObject.SetActive(true);
        var skill = attack.Skills;
        reload.interactable = skill != null && skill.CanActivate;
        reloadText.text = skill != null ? skill.SkillName + "\n" + skill.Status : "스킬";
        var colors = reload.colors;
        colors.normalColor = skill != null && skill.CanActivate ? new Color(1f, .9f, .45f) : Color.white;
        reload.colors = colors;
    }
    private void Reload()
    {
        if (GameManager.Instance == null || GameManager.Instance.IsGameplayBlocked || attack == null || !UseTouch) return;
        attack.TryActivateSkill();
    }

    private void StopAndPause()
    {
        if (joystick != null) joystick.ResetInput();
#if !UNITY_WEBGL
        if (UseTouch && GameManager.Instance != null && !GameManager.Instance.IsGameplayBlocked) GameManager.Instance.PauseGame();
#endif
    }
    private void OnApplicationPause(bool paused) { if (paused) StopAndPause(); }
    private void OnApplicationFocus(bool focused) { if (!focused) StopAndPause(); }
    private RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)); obj.transform.SetParent(parent, false);
        var rect = (RectTransform)obj.transform; rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
    }
    private TMP_Text Label(RectTransform rect, string value, int size)
    {
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = GameManager.Instance != null && GameManager.Instance.HealthLabel != null
            ? GameManager.Instance.HealthLabel.font : TMP_Settings.defaultFontAsset;
        label.font = SurvivorUIFont.Resolve(label.font);
        label.text = value; label.color = Color.white; label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false; label.fontSize = size; label.enableAutoSizing = true; label.fontSizeMin = 16; label.fontSizeMax = size;
        return label;
    }
    private void BuildUI()
    {
        root = new GameObject("Mobile Controls Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = 1f;
        controls = Rect("Touch Controls", root.transform, Vector2.zero, Vector2.one).gameObject;
        // Only the left/lower part starts movement. Active buttons pass through the joystick filter.
        var movementArea = Rect("Floating Move Area", controls.transform, Vector2.zero, new Vector2(.47f, .78f));
        var touchSurface = movementArea.gameObject.AddComponent<Image>();
        touchSurface.color = Color.clear; touchSurface.raycastTarget = true;
        touchSurface.canvasRenderer.cullTransparentMesh = false;
        float displaySize = Mathf.Clamp(joystickSize, 120f, 240f) * Mathf.Clamp(joystickScale, .8f, 1.6f);
        var pad = Rect("Move Joystick", controls.transform, Vector2.one * .5f, Vector2.one * .5f);
        pad.sizeDelta = Vector2.one * displaySize;
        var padImage = pad.gameObject.AddComponent<Image>(); padImage.sprite = CircleSprite;
        padImage.color = new Color(0.1f, 0.25f, 0.3f, 0.68f); padImage.raycastTarget = false;
        var knob = Rect("Knob", pad, Vector2.one * 0.5f, Vector2.one * 0.5f);
        knob.sizeDelta = Vector2.one * displaySize * 0.38f;
        var knobImage = knob.gameObject.AddComponent<Image>(); knobImage.sprite = CircleSprite;
        knobImage.color = new Color(0.45f, 0.88f, 0.94f, 0.9f); knobImage.raycastTarget = false;
        var hint = Label(Rect("Move Hint", controls.transform, new Vector2(.025f, .13f), new Vector2(.36f, .20f)),
            "왼쪽을 터치하고 끌어 이동", 22);
        hint.color = new Color(.75f, .9f, .95f, .7f);
        joystick = movementArea.gameObject.AddComponent<MobileJoystick>();
        joystick.ConfigureFloating(pad, knob, hint.gameObject);

        var buttonRect = Rect("Class Skill", controls.transform, new Vector2(1, 0), new Vector2(1, 0));
        buttonRect.sizeDelta = new Vector2(144, 112); buttonRect.anchoredPosition = new Vector2(-110, 115);
        var image = buttonRect.gameObject.AddComponent<Image>(); image.color = new Color(0.12f, 0.3f, 0.36f, 0.9f);
        reload = buttonRect.gameObject.AddComponent<Button>(); reload.targetGraphic = image; reload.onClick.AddListener(Reload);
        var nav = reload.navigation; nav.mode = Navigation.Mode.None; reload.navigation = nav;
        reloadText = Label(Rect("Text", buttonRect, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f)), "스킬", 26);
        controls.SetActive(false);

        rotatePanel = Rect("Rotate Phone", root.transform, Vector2.zero, Vector2.one).gameObject;
        rotatePanel.AddComponent<Image>().color = new Color(0.025f, 0.045f, 0.075f, 1f);
        Label(Rect("Rotate Hint", rotatePanel.transform, new Vector2(0.1f, 0.22f), new Vector2(0.9f, 0.78f)),
            "휴대폰을 가로로 돌려주세요.\n\n전투 중 회전했다면\n가로 화면에서 계속하기를 누르세요.", 30);
        rotatePanel.SetActive(false);
    }
    private static Sprite circleSprite;
    private static Sprite CircleSprite
    {
        get
        {
            if (circleSprite != null) return circleSprite;
            const int size = 64; var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Mobile UI Circle"; texture.filterMode = FilterMode.Bilinear; texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * size * 0.5f);
                pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(size * 0.5f - distance));
            }
            texture.SetPixels(pixels); texture.Apply(false, true);
            circleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            return circleSprite;
        }
    }
    private void OnEnable() { if (root != null) root.SetActive(true); }
    private void OnDisable() { if (joystick != null) joystick.ResetInput(); if (root != null) root.SetActive(false); }
    private void OnDestroy() { if (instance == this) instance = null; if (root != null) Destroy(root); }
}
