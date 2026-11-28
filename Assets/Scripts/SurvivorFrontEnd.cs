using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class SurvivorFrontEnd : MonoBehaviour
{
    [Header("Opening text (editable in Inspector)")]
    [SerializeField] private string gameTitle = "균열의 밤";
    [SerializeField] private string subtitle = "직업을 고르고, 무작위 강화로 성장하며 몰려오는 적을 버텨내세요.";
    private const string VolumeKey = "WaveSurvival.MasterVolume";
    private GameObject root, titlePanel, pausePanel, detailsPanel, weaponHUD;
    private TMP_Text weaponText, pauseStats;
    private WeaponStatsGrid pauseWeapons;
    private TMP_FontAsset font;
    private PlayerAutoAttack attack;
    private bool initialized;
    public bool IsTitleOpen { get; private set; }

    public void Initialize(TMP_FontAsset uiFont)
    {
        if (initialized) return;
        initialized = true; font = SurvivorUIFont.Resolve(uiFont); attack = GetComponent<PlayerAutoAttack>();
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.8f));
        root = new GameObject("Survivor Front End", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 90;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = 0.5f;

        weaponHUD = Rect("Weapon HUD", root.transform, Vector2.zero, Vector2.one).gameObject;
        weaponText = Label("Weapon State", weaponHUD.transform, new Vector2(0.25f, 0.08f), new Vector2(0.75f, 0.13f), "", 21);
        Button("일시정지", weaponHUD.transform, new Vector2(0.87f, 0.88f), new Vector2(0.98f, 0.96f),
            () => { if (GameManager.Instance != null) GameManager.Instance.PauseGame(); });

        Button("스킬 설명",weaponHUD.transform,new Vector2(.018f,.785f),new Vector2(.13f,.83f),
            ()=>{if(GameManager.Instance!=null){GameManager.Instance.PauseGame();ShowSkillDetails();}});
        titlePanel = Panel("Title");
        var titleFloor=Image(Rect("Stone Texture",titlePanel.transform,Vector2.zero,Vector2.one),new Color(.32f,.34f,.36f),false);
        titleFloor.sprite=ExpeditionArt.Cell("TerrainAtlas",2,2,0,0,6);titleFloor.type=UnityEngine.UI.Image.Type.Tiled;
        AddPortrait(titlePanel.transform,0,new Vector2(.015f,.18f),new Vector2(.28f,.60f));
        AddPortrait(titlePanel.transform,3,new Vector2(.72f,.18f),new Vector2(.985f,.60f));
        Label("Title", titlePanel.transform, new Vector2(0.08f, 0.63f), new Vector2(0.92f, 0.85f), gameTitle, 64);
        Label("Subtitle", titlePanel.transform, new Vector2(0.08f, 0.51f), new Vector2(0.92f, 0.63f), subtitle, 24);
        Button("게임 시작", titlePanel.transform, new Vector2(0.35f, 0.34f), new Vector2(0.65f, 0.44f), StartGame);
        Button("설정", titlePanel.transform, new Vector2(0.35f, 0.21f), new Vector2(0.49f, 0.30f), ShowSettings);
        Button("조작법", titlePanel.transform, new Vector2(0.51f, 0.21f), new Vector2(0.65f, 0.30f), ShowControls);
        Label("Version", titlePanel.transform, new Vector2(0.12f, 0.06f), new Vector2(0.88f, 0.13f), "이끼 낀 성채 → 잿불 지하성 · 두 지역 원정", 18);

        pausePanel = Panel("Pause");
        Label("Title",pausePanel.transform,new Vector2(.03f,.88f),new Vector2(.97f,.97f),"일시정지 · 현재 성장",36);
        pauseStats=Label("Character Stats",pausePanel.transform,new Vector2(.03f,.12f),new Vector2(.29f,.85f),"",20);
        pauseStats.alignment=TextAlignmentOptions.TopLeft;
        pauseWeapons=new WeaponStatsGrid(pausePanel.transform,font,new Vector2(.315f,.26f),new Vector2(.98f,.85f));
        Button("계속하기",pausePanel.transform,new Vector2(.315f,.12f),new Vector2(.475f,.21f),
            ()=>{if(GameManager.Instance!=null)GameManager.Instance.ResumeGame();});
        Button("설정",pausePanel.transform,new Vector2(.483f,.12f),new Vector2(.643f,.21f),ShowSettings);
        Button("조작법",pausePanel.transform,new Vector2(.651f,.12f),new Vector2(.811f,.21f),ShowControls);
        Button("처음 화면으로",pausePanel.transform,new Vector2(.819f,.12f),new Vector2(.979f,.21f),
            ()=>{if(GameManager.Instance!=null)GameManager.Instance.RestartGame();});
        Button("스킬 설명",pausePanel.transform,new Vector2(.315f,.025f),new Vector2(.475f,.085f),ShowSkillDetails);
        Label("Hint",pausePanel.transform,new Vector2(.49f,.025f),new Vector2(.98f,.085f),
            "처음 화면으로 돌아가면 이번 전투의 진행 상황은 초기화됩니다.",18);
        pausePanel.SetActive(false);
        if (GameManager.Instance != null) GameManager.Instance.ConfigurePausePanel(pausePanel);
        // Hide only old buttons explicitly wired to this manager's PauseGame.
        // The newly created button uses a runtime listener and is not matched.
        foreach (var button in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                if (button.onClick.GetPersistentTarget(i) == GameManager.Instance &&
                    button.onClick.GetPersistentMethodName(i) == "PauseGame")
                { button.gameObject.SetActive(false); break; }
        IsTitleOpen = true;
    }
    private void StartGame()
    {
        if (!IsTitleOpen) return;
        IsTitleOpen = false; titlePanel.SetActive(false); CloseDetails();
        // ClassSelectionController still owns the pause until a class is picked.
    }
    private void Update()
    {
        if (!initialized) return;
        if (IsTitleOpen && SurvivorInput.GetKeyDown(KeyCode.Escape))
        {
            if (detailsPanel != null && detailsPanel.activeSelf) CloseDetails(); else ShowSettings();
        }
    }
    private void LateUpdate()
    {
        if (!initialized || GameManager.Instance == null) return;
        var gm = GameManager.Instance;
        weaponHUD.SetActive(!IsTitleOpen && !gm.IsGameplayBlocked && attack != null && attack.IsConfigured);
        if (weaponHUD.activeSelf) weaponText.text = ""; // Dedicated four-slot ExpeditionHUD owns this row.
        if(pausePanel.activeSelf)
        {
            pauseStats.text=CombatStatsSummary.Character(gameObject);
            pauseWeapons.Refresh(attack);
        }
        if (!IsTitleOpen && !gm.IsPaused) CloseDetails();
    }
    private void CloseDetails()
    {
        if (detailsPanel != null && detailsPanel.activeSelf) { detailsPanel.SetActive(false); PlayerPrefs.Save(); }
    }
    private void NewDetails(string heading)
    {
        if (detailsPanel != null) { detailsPanel.SetActive(false); Destroy(detailsPanel); }
        detailsPanel = Panel("Details");
        Label("Heading", detailsPanel.transform, new Vector2(0.1f, 0.73f), new Vector2(0.9f, 0.86f), heading, 40);
        Button("돌아가기", detailsPanel.transform, new Vector2(0.38f, 0.13f), new Vector2(0.62f, 0.23f), CloseDetails);
    }
    private void ShowSkillDetails()
    {
        if(attack==null || attack.Skills==null)return;
        NewDetails("직업 스킬");
        var description=Label("Skill Description",detailsPanel.transform,new Vector2(.15f,.29f),new Vector2(.85f,.70f),attack.Skills.Description,25);
        description.alignment=TextAlignmentOptions.MidlineLeft;
    }
    private void ShowControls()
    {
        NewDetails("조작법");
        ControlsGuideUI.Build(detailsPanel.transform, font, MobileGameControls.TouchUIActive);
    }

    private void ShowSettings()
    {
        NewDetails("설정");
        var valueLabel = Label("Volume", detailsPanel.transform, new Vector2(0.2f, 0.57f), new Vector2(0.8f, 0.67f),
            "전체 음량 " + Mathf.RoundToInt(AudioListener.volume * 100f) + "%", 28);
        var area = Rect("Volume Slider", detailsPanel.transform, new Vector2(0.25f, 0.43f), new Vector2(0.75f, 0.51f));
        Image(area, new Color(0f, 0f, 0f, 0f), true);
        var track = Rect("Track", area, new Vector2(0f, 0.42f), new Vector2(1f, 0.58f));
        Image(track, new Color(0.15f, 0.32f, 0.39f), false);
        var handleArea = Rect("Handle Area", area, new Vector2(0.02f, 0f), new Vector2(0.98f, 1f));
        var handle = Rect("Handle", handleArea, Vector2.zero, new Vector2(0f, 1f));
        handle.sizeDelta = new Vector2(24f, 0f);
        var picture = Image(handle, new Color(0.35f, 0.85f, 0.9f), true);
        var slider = area.gameObject.AddComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight; slider.minValue = 0f; slider.maxValue = 1f;
        slider.handleRect = handle; slider.targetGraphic = picture; slider.value = AudioListener.volume;
        slider.onValueChanged.AddListener(value =>
        {
            AudioListener.volume = value;
            PlayerPrefs.SetFloat(VolumeKey, value);
            valueLabel.text = "전체 음량 " + Mathf.RoundToInt(value * 100f) + "%";
        });
        Button("조이스틱: " + (MobileJoystick.FixedMode ? "고정형" : "자유형"), detailsPanel.transform,
            new Vector2(.24f,.29f),new Vector2(.76f,.39f), () =>
            { MobileJoystick.SetFixedMode(!MobileJoystick.FixedMode); ShowSettings(); });
        Label("Settings Hint",detailsPanel.transform,new Vector2(.1f,.235f),new Vector2(.9f,.28f),
            "모바일 조작 · 음량과 조이스틱 방식은 다음 실행에도 유지됩니다.",18);
    }
    private void AddPortrait(Transform parent,int index,Vector2 min,Vector2 max)
    {
        var picture=Image(Rect("Adventurer",parent,min,max),new Color(.8f,.8f,.8f),false);
        picture.sprite=ExpeditionArt.Cell("PlayerAtlas",2,2,index%2,index/2,1.65f);picture.preserveAspect=true;
    }
    private GameObject Panel(string name)
    {
        var rect = Rect(name, root.transform, Vector2.zero, Vector2.one);
        Image(rect, new Color(0.025f, 0.045f, 0.075f, 1f), true);
        return rect.gameObject;
    }
    private RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform; rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
    }
    private Image Image(RectTransform rect, Color color, bool raycast)
    {
        var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = raycast; return image;
    }
    private TMP_Text Label(string name, Transform parent, Vector2 min, Vector2 max, string text, int size)
    {
        var label = Rect(name, parent, min, max).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font; label.text = text; label.color = Color.white; label.raycastTarget = false;
        label.enableAutoSizing = true; label.fontSizeMin = 14; label.fontSizeMax = size; label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center; return label;
    }
    private void Button(string text, Transform parent, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
    {
        var rect = Rect(text, parent, min, max);
        var image = Image(rect, new Color(.14f,.16f,.19f), true);
        var outline=rect.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.56f,.47f,.28f,.8f);outline.effectDistance=new Vector2(1,-1);
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
        // Mouse clicks shouldn't leave a button selected for the next Space key press.
        var navigation = button.navigation; navigation.mode = Navigation.Mode.None; button.navigation = navigation;
        Label("Text", rect, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.97f), text, 27);
    }
    private void OnDisable() { PlayerPrefs.Save(); if (root != null) root.SetActive(false); }
    private void OnEnable() { if (root != null) root.SetActive(true); }
    private void OnDestroy() { if (root != null) Destroy(root); }
}

