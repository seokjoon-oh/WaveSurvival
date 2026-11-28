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
    private TMP_Text weaponText, pauseStats, titleRankText;
    private TMP_InputField titleNicknameInput;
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

        titlePanel = Panel("Title");
        var titleFloor=Image(Rect("Stone Texture",titlePanel.transform,Vector2.zero,Vector2.one),new Color(.32f,.34f,.36f),false);
        titleFloor.sprite=ExpeditionArt.Cell("TerrainAtlas",2,2,0,0,6);titleFloor.type=UnityEngine.UI.Image.Type.Tiled;
        AddPortrait(titlePanel.transform,0,new Vector2(.02f,.15f),new Vector2(.29f,.55f));
        Label("Title", titlePanel.transform, new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.91f), gameTitle, 62);
        Label("Subtitle", titlePanel.transform, new Vector2(0.08f, 0.61f), new Vector2(0.92f, 0.71f), subtitle, 22);
        BuildTitleNicknameBox(titlePanel.transform);
        Button("게임 시작", titlePanel.transform, new Vector2(0.33f, 0.36f), new Vector2(0.63f, 0.455f), StartGame);
        Button($"진화 도감 ({EvolutionCodex.UnlockedCount}/{EvolutionCodex.Recipes.Length})", titlePanel.transform, new Vector2(0.33f, 0.255f), new Vector2(0.63f, 0.335f), ShowCodex);
        Button("설정", titlePanel.transform, new Vector2(0.33f, 0.155f), new Vector2(0.47f, 0.235f), ShowSettings);
        Button("조작법", titlePanel.transform, new Vector2(0.49f, 0.155f), new Vector2(0.63f, 0.235f), ShowControls);
        BuildTitleLeaderboardCard(titlePanel.transform);
        Label("Version", titlePanel.transform, new Vector2(0.12f, 0.04f), new Vector2(0.88f, 0.11f), "이끼 낀 성채 → 잿불 지하성 → 공허의 무한 균열", 18);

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
        Button("진화 도감",pausePanel.transform,new Vector2(.483f,.025f),new Vector2(.643f,.085f),ShowCodex);
        Label("Hint",pausePanel.transform,new Vector2(.655f,.025f),new Vector2(.98f,.085f),
            "처음 화면으로 돌아가면 진행이 초기화됩니다.",16);
        pausePanel.SetActive(false);
        if (GameManager.Instance != null) GameManager.Instance.ConfigurePausePanel(pausePanel);
        // Hide only old buttons explicitly wired to this manager's PauseGame.
        // The newly created button uses a runtime listener and is not matched.
        foreach (var button in Object.FindObjectsByType<UnityEngine.UI.Button>())
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                if (button.onClick.GetPersistentTarget(i) == GameManager.Instance &&
                    button.onClick.GetPersistentMethodName(i) == "PauseGame")
                { button.gameObject.SetActive(false); break; }
        IsTitleOpen = true;
    }
    private void StartGame()
    {
        if (!IsTitleOpen) return;
        if (titleNicknameInput != null && !string.IsNullOrWhiteSpace(titleNicknameInput.text))
            EndlessLeaderboard.SavedNickname = titleNicknameInput.text;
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

    private void BuildTitleNicknameBox(Transform parent)
    {
        var hint = Label("Nickname Hint", parent, new Vector2(0.31f, 0.545f), new Vector2(0.65f, 0.595f),
            $"<color=#D8CFC0>닉네임 입력 시 내 태그(#{EndlessLeaderboard.DeviceTag})가 자동 부여됩니다 (선택)</color>", 14);
        hint.alignment = TextAlignmentOptions.Center;

        var inRect = Rect("Title Nickname Input", parent, new Vector2(0.33f, 0.475f), new Vector2(0.63f, 0.54f));
        var inBg = inRect.gameObject.AddComponent<UnityEngine.UI.Image>();
        SurvivorUITheme.ApplyPanel(inBg, SurvivorUITheme.StonePanel);

        var vp = Rect("Viewport", inRect, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f));
        vp.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();

        var phRect = Rect("Placeholder", vp, Vector2.zero, Vector2.one);
        var ph = phRect.gameObject.AddComponent<TextMeshProUGUI>();
        ph.font = font; ph.fontSize = 18; ph.text = "닉네임 입력 (최대 7자)";
        ph.color = new Color(0.65f, 0.62f, 0.58f, 0.8f); ph.alignment = TextAlignmentOptions.Center;

        var txRect = Rect("Text", vp, Vector2.zero, Vector2.one);
        var tx = txRect.gameObject.AddComponent<TextMeshProUGUI>();
        tx.font = font; tx.fontSize = 18; tx.color = Color.white; tx.alignment = TextAlignmentOptions.Center;

        titleNicknameInput = inRect.gameObject.AddComponent<TMP_InputField>();
        titleNicknameInput.textViewport = vp;
        titleNicknameInput.textComponent = tx;
        titleNicknameInput.placeholder = ph;
        titleNicknameInput.fontAsset = font;
        titleNicknameInput.customCaretColor = true;
        titleNicknameInput.caretColor = Color.white;
        titleNicknameInput.caretWidth = 2;
        titleNicknameInput.caretBlinkRate = 0.85f;
        titleNicknameInput.selectionColor = new Color(0.35f, 0.72f, 1f, 0.35f);
        titleNicknameInput.characterLimit = 7;
        titleNicknameInput.enabled = false;
        titleNicknameInput.enabled = true;
        string saved = EndlessLeaderboard.SavedNickname;
        if (saved != "모험가") titleNicknameInput.text = saved;
        titleNicknameInput.onSelect.AddListener(_ => { if (inBg != null) inBg.color = new Color(0.20f, 0.17f, 0.12f, 0.98f); });
        titleNicknameInput.onDeselect.AddListener(_ => { if (inBg != null) inBg.color = SurvivorUITheme.StonePanel; });
        titleNicknameInput.onEndEdit.AddListener(v => { if (!string.IsNullOrWhiteSpace(v)) EndlessLeaderboard.SavedNickname = v; });
    }

    private void BuildTitleLeaderboardCard(Transform parent)
    {
        var box = Rect("Title Leaderboard Card", parent, new Vector2(0.665f, 0.135f), new Vector2(0.975f, 0.595f));
        var bg = box.gameObject.AddComponent<UnityEngine.UI.Image>();
        SurvivorUITheme.ApplyPanel(bg, SurvivorUITheme.StonePanel);
        var heading = Label("LB Mini Header", box, new Vector2(0.05f, 0.865f), new Vector2(0.80f, 0.97f),
            "<color=#FFD27D><b>무한 균열 랭킹 TOP 10</b></color>", 18);
        heading.alignment = TextAlignmentOptions.MidlineLeft;
        Button("갱신", box, new Vector2(0.80f, 0.87f), new Vector2(0.955f, 0.965f), RefreshTitleLeaderboard);
        titleRankText = Label("LB Mini Rows", box, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.855f),
            "<color=#C8C0B4>랭킹 불러오는 중...</color>", 14);
        titleRankText.alignment = TextAlignmentOptions.TopLeft;
        RefreshTitleLeaderboard();
    }

    private void RefreshTitleLeaderboard()
    {
        if (titleRankText == null) return;
        EndlessLeaderboard.FetchTop(this, (entries, isOnline) =>
        {
            if (titleRankText == null) return;
            if (entries == null || entries.Count == 0)
            {
                titleRankText.alignment = TextAlignmentOptions.Center;
                titleRankText.text = "<color=#C8C0B4>아직 등록된 기록이 없습니다.\n무한 균열 첫 기록에 도전해 보세요!</color>";
                return;
            }
            titleRankText.alignment = TextAlignmentOptions.TopLeft;
            var sb = new System.Text.StringBuilder();
            string tag = isOnline ? "<color=#7FFFA0>● 온라인</color>" : "<color=#FFD27D>● 로컬</color>";
            sb.AppendLine($"<size=80%>{tag}</size>");
            sb.AppendLine("<color=#D8CFC0><b><pos=0%>순위<pos=12%>닉네임<pos=41%>직업<pos=55%>기록<pos=76%>총 딜량</b></color>");
            int count = Mathf.Min(10, entries.Count);
            for (int i = 0; i < count; i++)
            {
                var e = entries[i];
                string col = i == 0 ? "#FFD27D" : i == 1 ? "#DCE6F2" : i == 2 ? "#E5A572" : "#F2E8D5";
                string nick = string.IsNullOrEmpty(e.player_name) ? "모험가" : e.player_name;
                string cls = string.IsNullOrEmpty(e.class_name) ? "-" : e.class_name;
                sb.AppendLine($"<color={col}><pos=0%><b>#{i + 1}</b><pos=12%>{nick}<pos=41%>{cls}<pos=55%><b>{e.endless_wave}웨이브</b><pos=76%>{EndlessLeaderboard.FormatDamage(e.total_damage)}</color>");
            }
            titleRankText.text = sb.ToString().TrimEnd();
        });
    }

    private void ShowCodex()
    {
        NewDetails("무기 진화 도감");
        var box = Rect("Codex Box", detailsPanel.transform, new Vector2(0.14f, 0.27f), new Vector2(0.86f, 0.71f));
        var bg = box.gameObject.AddComponent<UnityEngine.UI.Image>();
        SurvivorUITheme.ApplyPanel(bg, SurvivorUITheme.StonePanel);
        var txt = Label("Codex List", box, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f), EvolutionCodex.BuildDisplayText(), 22);
        txt.alignment = TextAlignmentOptions.MidlineLeft;
    }

    private void ShowLeaderboard()
    {
        NewDetails("무한 균열 랭킹 TOP 10");
        var status = Label("LB Status", detailsPanel.transform, new Vector2(0.14f, 0.675f), new Vector2(0.86f, 0.725f),
            EndlessLeaderboard.IsOnlineConfigured ? "<color=#7FFFA0>온라인 랭킹 불러오는 중...</color>" : "<color=#FFD27D>로컬 TOP 10 기록 (온라인 DB 미연결)</color>", 18);
        var box = Rect("LB Box", detailsPanel.transform, new Vector2(0.14f, 0.26f), new Vector2(0.86f, 0.67f));
        var bg = box.gameObject.AddComponent<UnityEngine.UI.Image>();
        SurvivorUITheme.ApplyPanel(bg, SurvivorUITheme.StonePanel);
        var body = Label("LB Rows", box, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), "불러오는 중...", 20);
        body.alignment = TextAlignmentOptions.TopLeft;
        Button("새로고침", detailsPanel.transform, new Vector2(0.65f, 0.13f), new Vector2(0.83f, 0.23f), ShowLeaderboard);

        EndlessLeaderboard.FetchTop(this, (entries, isOnline) =>
        {
            if (body == null || status == null) return;
            status.text = isOnline
                ? "<color=#7FFFA0>● 온라인 전체 랭킹 TOP 10</color>"
                : (EndlessLeaderboard.IsOnlineConfigured
                    ? "<color=#F0A29B>● 오프라인 · 로컬 TOP 10 표시 중</color>"
                    : "<color=#FFD27D>● 로컬 TOP 10 (Supabase 키 입력 시 온라인 전환)</color>");
            if (entries == null || entries.Count == 0)
            {
                body.alignment = TextAlignmentOptions.Center;
                body.text = "아직 등록된 무한 모드 기록이 없습니다.\n2지역을 클리어하고 무한 균열에 도전해 첫 기록을 남겨보세요!";
                return;
            }
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("<color=#D8CFC0><b><pos=0%>순위<pos=16%>닉네임<pos=54%>직업<pos=76%>최고 기록</b></color>");
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                string col = i == 0 ? "#FFD27D" : i == 1 ? "#DCE6F2" : i == 2 ? "#E5A572" : "#F2E8D5";
                string nick = string.IsNullOrEmpty(e.player_name) ? "모험가" : e.player_name;
                string cls = string.IsNullOrEmpty(e.class_name) ? "-" : e.class_name;
                sb.AppendLine($"<color={col}><pos=0%><b>#{i + 1}</b><pos=16%>{nick}<pos=54%>{cls}<pos=76%><b>무한 W{e.endless_wave}</b></color>");
            }
            body.text = sb.ToString().TrimEnd();
        });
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

