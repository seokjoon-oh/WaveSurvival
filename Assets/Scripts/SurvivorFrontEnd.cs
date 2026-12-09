using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class SurvivorFrontEnd : MonoBehaviour
{
    [Header("Opening text (editable in Inspector)")]
    [SerializeField] private string gameTitle = "균열의 밤";
    [SerializeField] private string subtitle = "직업을 고르고, 무작위 강화로 성장하며 몰려오는 적을 버텨내세요.";
    private const string VolumeKey = "WaveSurvival.MasterVolume";
    private GameObject root, titlePanel, pausePanel, detailsPanel, weaponHUD;
    private TMP_Text weaponText, pauseStats, titleRankStatusText;
    private RectTransform titleRankRowsRoot;
    private static readonly string[] RankTabLabels = { "전체", "총사", "궁수", "마법사", "검사", "무투가" };
    private static bool bootIntroPlayedThisSession;
    private int selectedRankTab;
    private int rankFetchVersion;
    private UnityEngine.UI.Image[] rankTabBgs;
    private TMP_Text[] rankTabTexts;

    [Serializable]
    private class RankEntryListWrapper
    {
        public List<EndlessLeaderboard.Entry> items = new List<EndlessLeaderboard.Entry>();
    }
    private TMP_InputField titleNicknameInput;
    private WeaponStatsGrid pauseWeapons;
    private TMP_FontAsset font;
    private PlayerAutoAttack attack;
    private bool initialized;
    public bool IsTitleOpen { get; private set; }

    public void OnWebNicknameSubmitted(string entered)
    {
        PersistentStorage.RestoreWebKeyboardCapture();
        if (entered == "__CANCEL__") return;
        string clean = EndlessLeaderboard.SanitizeName(entered);
        if (titleNicknameInput != null) titleNicknameInput.SetTextWithoutNotify(clean);
        EndlessLeaderboard.SavedNickname = clean;
    }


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
        var titleFloor = Image(Rect("Stone Texture", titlePanel.transform, Vector2.zero, Vector2.one), new Color(.32f, .34f, .36f), false);
        titleFloor.sprite = ExpeditionArt.Cell("TerrainAtlas", 2, 2, 0, 0, 6); titleFloor.type = UnityEngine.UI.Image.Type.Tiled;
        AddPortrait(titlePanel.transform, 0, new Vector2(.02f, .15f), new Vector2(.29f, .55f));
        Label("Title", titlePanel.transform, new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.91f), gameTitle, 62);
        Label("Subtitle", titlePanel.transform, new Vector2(0.08f, 0.61f), new Vector2(0.92f, 0.71f), subtitle, 22);
        BuildTitleNicknameBox(titlePanel.transform);
        Button("게임 시작", titlePanel.transform, new Vector2(0.33f, 0.36f), new Vector2(0.63f, 0.455f), StartGame);
        Button($"통합 도감 ({EvolutionCodex.TotalUnlockedCount}/{EvolutionCodex.TotalDiscoverableCount})", titlePanel.transform, new Vector2(0.33f, 0.255f), new Vector2(0.63f, 0.335f), ShowCodex);
        Button("서막", titlePanel.transform, new Vector2(0.33f, 0.155f), new Vector2(0.422f, 0.235f), () => ShowPrologue(false));
        Button("설정", titlePanel.transform, new Vector2(0.434f, 0.155f), new Vector2(0.526f, 0.235f), ShowSettings);
        Button("조작법", titlePanel.transform, new Vector2(0.538f, 0.155f), new Vector2(0.63f, 0.235f), ShowControls);
        BuildTitleLeaderboardCard(titlePanel.transform);
        Label("Version", titlePanel.transform, new Vector2(0.12f, 0.04f), new Vector2(0.88f, 0.11f), "이끼 낀 성채 → 잿불 지하성 → 만년설의 요새 → 공허의 무한 균열", 18);

        pausePanel = Panel("Pause");
        Label("Title", pausePanel.transform, new Vector2(.03f, .88f), new Vector2(.97f, .97f), "일시정지 · 현재 성장", 36);
        pauseStats = Label("Character Stats", pausePanel.transform, new Vector2(.03f, .12f), new Vector2(.29f, .85f), "", 20);
        pauseStats.alignment = TextAlignmentOptions.TopLeft;
        pauseWeapons = new WeaponStatsGrid(pausePanel.transform, font, new Vector2(.315f, .26f), new Vector2(.98f, .85f));
        Button("계속하기", pausePanel.transform, new Vector2(.315f, .12f), new Vector2(.475f, .21f),
            () => { if (GameManager.Instance != null) GameManager.Instance.ResumeGame(); });
        Button("설정", pausePanel.transform, new Vector2(.483f, .12f), new Vector2(.643f, .21f), ShowSettings);
        Button("조작법", pausePanel.transform, new Vector2(.651f, .12f), new Vector2(.811f, .21f), ShowControls);
        Button("처음 화면으로", pausePanel.transform, new Vector2(.819f, .12f), new Vector2(.979f, .21f),
            () => { if (GameManager.Instance != null) GameManager.Instance.RestartGame(); });
        Button("통합 도감", pausePanel.transform, new Vector2(.315f, .025f), new Vector2(.54f, .085f), ShowCodex);
        Label("Hint", pausePanel.transform, new Vector2(.56f, .025f), new Vector2(.98f, .085f),
            "전체화면 일시정지는 P 키 · 처음 화면 복귀 시 진행 초기화", 15);
        pausePanel.SetActive(false);
        if (GameManager.Instance != null) GameManager.Instance.ConfigurePausePanel(pausePanel);
        // Hide only old buttons explicitly wired to this manager's PauseGame.
        // The newly created button uses a runtime listener and is not matched.
        foreach (var button in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>())
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                if (button.onClick.GetPersistentTarget(i) == GameManager.Instance &&
                    button.onClick.GetPersistentMethodName(i) == "PauseGame")
                { button.gameObject.SetActive(false); break; }
        IsTitleOpen = true;
        if (!bootIntroPlayedThisSession)
        {
            bootIntroPlayedThisSession = true;
            if (PersistentStorage.GetString("WaveSurvival.PrologueSeen", "0") != "1")
            {
                PersistentStorage.SetString("WaveSurvival.PrologueSeen", "1");
                ShowPrologue(true);
            }
            else
            {
                ShowBootLogoOnly();
            }
        }
    }

    private void StartGame()
    {
        if (!IsTitleOpen) return;
        if (titleNicknameInput != null && !string.IsNullOrWhiteSpace(titleNicknameInput.text))
            EndlessLeaderboard.SavedNickname = titleNicknameInput.text;
        CombatFeedbackFX.EnsureBgm();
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
        if (pausePanel.activeSelf)
        {
            pauseStats.text = CombatStatsSummary.Character(gameObject);
            pauseWeapons.Refresh(attack);
        }
        if (!IsTitleOpen && !gm.IsPaused) CloseDetails();
    }

    private void CloseDetails()
    {
        if (detailsPanel != null && detailsPanel.activeSelf) { detailsPanel.SetActive(false); try { PlayerPrefs.Save(); } catch { } }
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
        if (attack == null || attack.Skills == null) return;
        NewDetails("직업 스킬");
        var description = Label("Skill Description", detailsPanel.transform, new Vector2(.15f, .29f), new Vector2(.85f, .70f), attack.Skills.Description, 25);
        description.alignment = TextAlignmentOptions.MidlineLeft;
    }

    private void ShowPrologue(bool withLogo = false)
    {
        NewDetails("서막 · 균열의 밤");
        StoryPrologueUI.Build(detailsPanel.transform, font, CloseDetails, withLogo);
    }

    private void ShowBootLogoOnly()
    {
        NewDetails("균열의 밤");
        StoryPrologueUI.ShowLogoOnly(detailsPanel.transform, font, CloseDetails);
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
        ph.font = font; ph.fontSize = 16; ph.text = "닉네임 입력 (최대 30자)";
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
        titleNicknameInput.characterLimit = 30;
        titleNicknameInput.enabled = false;
        titleNicknameInput.enabled = true;
#if UNITY_WEBGL && !UNITY_EDITOR
        titleNicknameInput.interactable = false;
        var clickCover = Rect("WebNickClickCover", inRect, Vector2.zero, Vector2.one);
        var coverImg = clickCover.gameObject.AddComponent<Image>();
        coverImg.color = new Color(0f, 0f, 0f, 0f);
        var coverBtn = clickCover.gameObject.AddComponent<Button>();
        var coverNav = coverBtn.navigation; coverNav.mode = Navigation.Mode.None; coverBtn.navigation = coverNav;
        coverBtn.onClick.AddListener(() =>
        {
            var corners = new Vector3[4];
            inRect.GetWorldCorners(corners);
            float sw = Mathf.Max(1f, Screen.width);
            float sh = Mathf.Max(1f, Screen.height);
            float xNorm = Mathf.Clamp01(corners[0].x / sw);
            float wNorm = Mathf.Clamp01((corners[2].x - corners[0].x) / sw);
            float yTopNorm = Mathf.Clamp01(1f - corners[2].y / sh);
            float hNorm = Mathf.Clamp01((corners[2].y - corners[0].y) / sh);
            string cur = titleNicknameInput.text ?? "";
            PersistentStorage.OpenWebNicknameInline(gameObject.name, nameof(OnWebNicknameSubmitted), cur, xNorm, yTopNorm, wNorm, hNorm);
        });
#endif
        string saved = EndlessLeaderboard.SavedNickname;
        if (saved != "모험가") titleNicknameInput.text = saved;
        titleNicknameInput.onSelect.AddListener(_ => { if (inBg != null) inBg.color = new Color(0.20f, 0.17f, 0.12f, 0.98f); });
        titleNicknameInput.onDeselect.AddListener(_ => { if (inBg != null) inBg.color = SurvivorUITheme.StonePanel; });
        titleNicknameInput.onEndEdit.AddListener(v => { if (!string.IsNullOrWhiteSpace(v)) EndlessLeaderboard.SavedNickname = v; });
    }

    private void BuildTitleLeaderboardCard(Transform parent)
    {
        var box = Rect("Title Leaderboard Card", parent, new Vector2(0.650f, 0.135f), new Vector2(0.965f, 0.595f));
        var bg = box.gameObject.AddComponent<UnityEngine.UI.Image>();
        SurvivorUITheme.ApplyPanel(bg, SurvivorUITheme.StonePanel);

        var heading = Label("LB Mini Header", box, new Vector2(0.04f, 0.89f), new Vector2(0.76f, 0.978f),
            "<color=#FFD27D><b>무한 균열 랭킹 TOP 10</b></color>", 17);
        heading.alignment = TextAlignmentOptions.MidlineLeft;
        Button("갱신", box, new Vector2(0.78f, 0.895f), new Vector2(0.96f, 0.972f), RefreshTitleLeaderboard);

        // Class filter tabs: 전체 | 총사 | 궁수 | 마법사 | 검사
        var tabBar = Rect("LB Filter Tabs", box, new Vector2(0.03f, 0.812f), new Vector2(0.97f, 0.882f));
        rankTabBgs = new UnityEngine.UI.Image[RankTabLabels.Length];
        rankTabTexts = new TMP_Text[RankTabLabels.Length];
        float tabW = 1f / RankTabLabels.Length;
        for (int i = 0; i < RankTabLabels.Length; i++)
        {
            int tabIdx = i;
            var tRect = Rect("RankTab_" + i, tabBar, new Vector2(i * tabW + 0.006f, 0.04f), new Vector2((i + 1) * tabW - 0.006f, 0.96f));
            var tBg = Image(tRect, new Color(0.10f, 0.12f, 0.16f, 0.90f), true);
            var tOl = tRect.gameObject.AddComponent<Outline>();
            tOl.effectColor = new Color(0.45f, 0.39f, 0.25f, 0.70f);
            tOl.effectDistance = new Vector2(1, -1);
            var tBtn = tRect.gameObject.AddComponent<Button>();
            tBtn.targetGraphic = tBg;
            var nav = tBtn.navigation; nav.mode = Navigation.Mode.None; tBtn.navigation = nav;
            tBtn.onClick.AddListener(() => SelectRankTab(tabIdx));
            var tLbl = AddCellLabel(tRect, Vector2.zero, Vector2.one, RankTabLabels[i], 12, TextAlignmentOptions.Center, 9);
            rankTabBgs[i] = tBg;
            rankTabTexts[i] = tLbl;
        }
        UpdateRankTabVisuals();

        titleRankStatusText = Label("LB Status", box, new Vector2(0.04f, 0.750f), new Vector2(0.96f, 0.805f),
            "<color=#C8C0B4>랭킹 불러오는 중...</color>", 11);
        titleRankStatusText.alignment = TextAlignmentOptions.MidlineLeft;
        titleRankStatusText.fontSizeMin = 8;

        // Column headers
        var colHeader = Rect("LB Col Header", box, new Vector2(0.03f, 0.685f), new Vector2(0.97f, 0.745f));
        AddCellLabel(colHeader, new Vector2(0.00f, 0f), new Vector2(0.10f, 1f), "<color=#D8CFC0><b>순위</b></color>", 12, TextAlignmentOptions.MidlineLeft);
        AddCellLabel(colHeader, new Vector2(0.10f, 0f), new Vector2(0.41f, 1f), "<color=#D8CFC0><b>닉네임</b></color>", 12, TextAlignmentOptions.MidlineLeft);
        AddCellLabel(colHeader, new Vector2(0.41f, 0f), new Vector2(0.53f, 1f), "<color=#D8CFC0><b>직업</b></color>", 12, TextAlignmentOptions.Center);
        AddCellLabel(colHeader, new Vector2(0.53f, 0f), new Vector2(0.68f, 1f), "<color=#D8CFC0><b>기록</b></color>", 12, TextAlignmentOptions.Center);
        AddCellLabel(colHeader, new Vector2(0.68f, 0f), new Vector2(0.86f, 1f), "<color=#D8CFC0><b>총 딜량</b></color>", 12, TextAlignmentOptions.MidlineRight);
        AddCellLabel(colHeader, new Vector2(0.87f, 0f), new Vector2(1.00f, 1f), "<color=#D8CFC0><b>빌드</b></color>", 11, TextAlignmentOptions.Center);

        titleRankRowsRoot = Rect("LB Rows Root", box, new Vector2(0.03f, 0.025f), new Vector2(0.97f, 0.680f));
        RefreshTitleLeaderboard();
    }

    private void SelectRankTab(int idx)
    {
        idx = Mathf.Clamp(idx, 0, RankTabLabels.Length - 1);
        if (selectedRankTab == idx) return;
        selectedRankTab = idx;
        UpdateRankTabVisuals();
        RefreshTitleLeaderboard();
    }

    private void UpdateRankTabVisuals()
    {
        if (rankTabBgs == null || rankTabTexts == null) return;
        for (int i = 0; i < rankTabBgs.Length; i++)
        {
            bool active = i == selectedRankTab;
            if (rankTabBgs[i] != null)
                rankTabBgs[i].color = active ? new Color(0.28f, 0.22f, 0.11f, 0.98f) : new Color(0.10f, 0.12f, 0.16f, 0.85f);
            if (rankTabTexts[i] != null)
                rankTabTexts[i].text = active ? $"<color=#FFD27D><b>{RankTabLabels[i]}</b></color>" : $"<color=#B8B0A4>{RankTabLabels[i]}</color>";
        }
    }

    private void FetchFilteredTop(string classFilter, Action<List<EndlessLeaderboard.Entry>, bool> onDone)
    {
        if (string.IsNullOrEmpty(classFilter))
        {
            EndlessLeaderboard.FetchTop(this, onDone);
            return;
        }
        if (!EndlessLeaderboard.IsOnlineConfigured)
        {
            onDone?.Invoke(FilterLocalByClass(classFilter), false);
            return;
        }
        StartCoroutine(FetchClassTopRoutine(classFilter, onDone));
    }

    private static List<EndlessLeaderboard.Entry> FilterLocalByClass(string classFilter)
    {
        var all = EndlessLeaderboard.LoadLocal();
        var filtered = new List<EndlessLeaderboard.Entry>();
        for (int i = 0; i < all.Count; i++)
            if (all[i] != null && (all[i].class_name == classFilter || (classFilter == "무투가" && all[i].class_name == "무도가"))) filtered.Add(all[i]);
        return filtered;
    }

    private IEnumerator FetchClassTopRoutine(string classFilter, Action<List<EndlessLeaderboard.Entry>, bool> onDone)
    {
        string baseUrl = EndlessLeaderboard.SupabaseUrl.TrimEnd('/') + "/rest/v1/endless_leaderboard";
        string eqFilter = classFilter == "무투가" ? "&class_name=in.(" + UnityWebRequest.EscapeURL("무투가") + "," + UnityWebRequest.EscapeURL("무도가") + ")" : "&class_name=eq." + UnityWebRequest.EscapeURL(classFilter);
        string url = baseUrl + "?select=player_name,class_name,endless_wave,total_damage,survival_seconds,build_summary" + eqFilter + "&order=endless_wave.desc,total_damage.desc&limit=10";
        using (var req = BuildClassGetRequest(url))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success && TryParseRankEntries(req.downloadHandler.text, out var list))
            {
                onDone?.Invoke(list, true);
                yield break;
            }
            if (req.responseCode == 400)
            {
                string legacyUrl = baseUrl + "?select=player_name,class_name,endless_wave,total_damage,survival_seconds" + eqFilter + "&order=endless_wave.desc,total_damage.desc&limit=10";
                using (var retry = BuildClassGetRequest(legacyUrl))
                {
                    yield return retry.SendWebRequest();
                    if (retry.result == UnityWebRequest.Result.Success && TryParseRankEntries(retry.downloadHandler.text, out var legacyList))
                    {
                        onDone?.Invoke(legacyList, true);
                        yield break;
                    }
                }
            }
        }
        onDone?.Invoke(FilterLocalByClass(classFilter), false);
    }

    private static UnityWebRequest BuildClassGetRequest(string url)
    {
        var req = UnityWebRequest.Get(url);
        req.SetRequestHeader("apikey", EndlessLeaderboard.SupabaseAnonKey);
        if (EndlessLeaderboard.SupabaseAnonKey.StartsWith("eyJ"))
            req.SetRequestHeader("Authorization", "Bearer " + EndlessLeaderboard.SupabaseAnonKey);
        req.timeout = 8;
        return req;
    }

    private static bool TryParseRankEntries(string rawJson, out List<EndlessLeaderboard.Entry> list)
    {
        list = null;
        if (string.IsNullOrWhiteSpace(rawJson)) return false;
        try
        {
            var wrap = JsonUtility.FromJson<RankEntryListWrapper>("{\"items\":" + rawJson + "}");
            if (wrap != null && wrap.items != null) { list = wrap.items; return true; }
        }
        catch { }
        return false;
    }

    private void RefreshTitleLeaderboard()
    {
        if (titleRankRowsRoot == null) return;
        int myVersion = ++rankFetchVersion;
        string classFilter = selectedRankTab == 0 ? "" : RankTabLabels[selectedRankTab];
        if (titleRankStatusText != null)
            titleRankStatusText.text = $"<color=#C8C0B4>{(string.IsNullOrEmpty(classFilter) ? "전체" : classFilter)} 랭킹 불러오는 중...</color>";

        FetchFilteredTop(classFilter, (entries, isOnline) =>
        {
            if (titleRankRowsRoot == null || myVersion != rankFetchVersion) return;
            for (int c = titleRankRowsRoot.childCount - 1; c >= 0; c--)
                Destroy(titleRankRowsRoot.GetChild(c).gameObject);

            string tag = isOnline ? "<color=#7FFFA0>● 온라인</color>" : "<color=#FFD27D>● 로컬</color>";
            string scope = string.IsNullOrEmpty(classFilter) ? "전체" : classFilter;
            if (titleRankStatusText != null)
                titleRankStatusText.text = $"{tag} · <color=#FFD27D>{scope}</color>  <color=#B8B0A4>3지역 클리어 후 무한 균열 등록 · [상세]로 빌드 확인</color>";

            if (entries == null || entries.Count == 0)
            {
                string emptyMsg = string.IsNullOrEmpty(classFilter)
                    ? "<color=#C8C0B4>아직 등록된 기록이 없습니다.\n무한 균열 첫 기록에 도전해 보세요!</color>"
                    : $"<color=#C8C0B4>아직 {classFilter} 기록이 없습니다.\n{classFilter} 첫 1위에 도전해 보세요!</color>";
                var empty = Label("Empty", titleRankRowsRoot, Vector2.zero, Vector2.one, emptyMsg, 14);
                empty.alignment = TextAlignmentOptions.Center;
                return;
            }

            int count = Mathf.Min(10, entries.Count);
            float rowH = 1f / 10f;
            for (int i = 0; i < count; i++)
            {
                int rank = i + 1;
                var entry = entries[i];
                float y1 = 1f - i * rowH;
                float y0 = y1 - rowH + 0.008f;

                var rowRect = Rect("Row_" + rank, titleRankRowsRoot, new Vector2(0f, y0), new Vector2(1f, y1));
                var rowBg = Image(rowRect, i % 2 == 0 ? new Color(0.11f, 0.13f, 0.17f, 0.65f) : new Color(0.08f, 0.09f, 0.13f, 0.45f), true);
                var rowBtn = rowRect.gameObject.AddComponent<Button>();
                rowBtn.targetGraphic = rowBg;
                var nav = rowBtn.navigation; nav.mode = Navigation.Mode.None; rowBtn.navigation = nav;
                rowBtn.onClick.AddListener(() => ShowLeaderboardEntryDetail(rank, entry));

                string col = i == 0 ? "#FFD27D" : i == 1 ? "#DCE6F2" : i == 2 ? "#E5A572" : "#F2E8D5";
                string nick = string.IsNullOrEmpty(entry.player_name) ? "모험가" : entry.player_name;
                string cls = string.IsNullOrEmpty(entry.class_name) ? "-" : (entry.class_name == "무도가" ? "무투가" : entry.class_name);

                AddCellLabel(rowRect, new Vector2(0.00f, 0f), new Vector2(0.10f, 1f), $"<color={col}><b>#{rank}</b></color>", 12, TextAlignmentOptions.MidlineLeft);
                var nickLbl = AddCellLabel(rowRect, new Vector2(0.10f, 0f), new Vector2(0.41f, 1f), $"<color={col}>{nick}</color>", 12, TextAlignmentOptions.MidlineLeft, 10);
                nickLbl.textWrappingMode = TextWrappingModes.NoWrap;
                nickLbl.overflowMode = TextOverflowModes.Ellipsis;
                AddCellLabel(rowRect, new Vector2(0.41f, 0f), new Vector2(0.53f, 1f), $"<color={col}>{cls}</color>", 12, TextAlignmentOptions.Center);
                AddCellLabel(rowRect, new Vector2(0.53f, 0f), new Vector2(0.68f, 1f), $"<color={col}><b>{entry.endless_wave}웨이브</b></color>", 12, TextAlignmentOptions.Center);
                var dmgLbl = AddCellLabel(rowRect, new Vector2(0.68f, 0f), new Vector2(0.86f, 1f), $"<color={col}>{EndlessLeaderboard.FormatDamage(entry.total_damage)}</color>", 12, TextAlignmentOptions.MidlineRight);
                dmgLbl.overflowMode = TextOverflowModes.Truncate;

                var badgeRect = Rect("DetailBadge", rowRect, new Vector2(0.875f, 0.12f), new Vector2(0.995f, 0.88f));
                Image(badgeRect, new Color(0.22f, 0.19f, 0.12f, 0.92f), false);
                var ol = badgeRect.gameObject.AddComponent<Outline>();
                ol.effectColor = new Color(0.62f, 0.50f, 0.26f, 0.85f);
                ol.effectDistance = new Vector2(1, -1);
                AddCellLabel(badgeRect, Vector2.zero, Vector2.one, "<color=#FFD27D>상세</color>", 10, TextAlignmentOptions.Center, 8);
            }
        });
    }

    private void ShowLeaderboardEntryDetail(int rank, EndlessLeaderboard.Entry entry)
    {
        if (entry == null) return;
        string nick = string.IsNullOrEmpty(entry.player_name) ? "모험가" : entry.player_name;
        string cls = string.IsNullOrEmpty(entry.class_name) ? "-" : (entry.class_name == "무도가" ? "무투가" : entry.class_name);
        NewDetails($"#{rank}  {nick}  ·  {cls}");

        var box = Rect("LB Detail Box", detailsPanel.transform, new Vector2(0.11f, 0.25f), new Vector2(0.89f, 0.72f));
        var bg = box.gameObject.AddComponent<UnityEngine.UI.Image>();
        SurvivorUITheme.ApplyPanel(bg, SurvivorUITheme.StonePanel);

        // Top summary row: wave/class/level on left, exact total damage flush right so it never overflows
        var topBar = Rect("Top Summary", box, new Vector2(0.03f, 0.82f), new Vector2(0.97f, 0.96f));
        Image(topBar, new Color(0.08f, 0.10f, 0.14f, 0.88f), false);

        int playerLv = EndlessLeaderboard.DecodePlayerLevel(entry.build_summary);
        string lvBadge = playerLv > 0 ? $"   <color=#7FFFA0><b>Lv.{playerLv}</b></color>" : "";
        var leftInfo = Label("Wave Info", topBar, new Vector2(0.03f, 0.08f), new Vector2(0.48f, 0.92f),
            $"<color=#FFD27D><b>무한 {entry.endless_wave}웨이브</b></color>   <color=#D8CFC0>{cls}</color>{lvBadge}", 20);
        leftInfo.alignment = TextAlignmentOptions.MidlineLeft;
        leftInfo.fontSizeMin = 13;

        var rightDmg = Label("Exact Damage", topBar, new Vector2(0.49f, 0.08f), new Vector2(0.97f, 0.92f),
            $"<color=#C8C0B4>총 딜량</color>  <color=#FFD27D><b>{EndlessLeaderboard.FormatExactDamage(entry.total_damage)}</b></color>", 22);
        rightDmg.alignment = TextAlignmentOptions.MidlineRight;
        rightDmg.fontSizeMin = 12;
        rightDmg.overflowMode = TextOverflowModes.Truncate;

        string statsLine = EndlessLeaderboard.DecodeStatsLine(entry.build_summary);
        bool hasStats = !string.IsNullOrEmpty(statsLine);
        if (hasStats)
        {
            var statsBar = Rect("Core Stats Bar", box, new Vector2(0.03f, 0.71f), new Vector2(0.97f, 0.80f));
            Image(statsBar, new Color(0.07f, 0.09f, 0.13f, 0.78f), false);
            var statsLbl = Label("Core Stats Text", statsBar, new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f),
                "<color=#D8CFC0>" + statsLine + "</color>", 15);
            statsLbl.alignment = TextAlignmentOptions.Center;
            statsLbl.fontSizeMin = 10;
            statsLbl.overflowMode = TextOverflowModes.Ellipsis;
        }

        float secTop = hasStats ? 0.69f : 0.79f;
        float secBot = hasStats ? 0.61f : 0.71f;
        bool isMonkEntry = entry.class_name == "무투가" || entry.class_name == "무도가";
        var secTitle = Label("Build Header", box, new Vector2(0.035f, secBot), new Vector2(0.965f, secTop),
            isMonkEntry ? "<color=#FFD27D><b>최종 수련 무술 (4종)</b></color>" : "<color=#D8CFC0><b>최종 장착 무기 (4칸)</b></color>", 16);
        secTitle.alignment = TextAlignmentOptions.MidlineLeft;

        var slots = EndlessLeaderboard.DecodeBuild(entry.build_summary);
        var grid = Rect("Weapon Grid", box, new Vector2(0.03f, 0.05f), new Vector2(0.97f, secBot - 0.01f));
        if (slots.Count == 0)
        {
            var note = Label("No Build Note", grid, new Vector2(0.06f, 0.15f), new Vector2(0.94f, 0.85f),
                "<color=#B8C0CA>이전 버전 기록이라 무기 빌드 정보가 저장되지 않았습니다.\n새로 등록되는 무한 균열 기록부터 장착 무기 4칸이 표시됩니다.</color>", 19);
            note.alignment = TextAlignmentOptions.Center;
            return;
        }

        for (int i = 0; i < 4; i++)
        {
            int col = i % 2;
            int row = i / 2;
            float x0 = col == 0 ? 0.00f : 0.515f;
            float x1 = col == 0 ? 0.485f : 1.00f;
            float y1 = row == 0 ? 1.00f : 0.47f;
            float y0 = row == 0 ? 0.53f : 0.00f;

            var card = Rect("Slot_" + i, grid, new Vector2(x0, y0), new Vector2(x1, y1));
            bool has = i < slots.Count;
            Color cardBg = !has ? new Color(0.07f, 0.08f, 0.11f, 0.65f)
                : slots[i].Tier == 'T' ? new Color(0.22f, 0.17f, 0.09f, 0.94f)
                : slots[i].Tier == 'P' ? new Color(0.15f, 0.11f, 0.22f, 0.94f)
                : slots[i].Tier == 'E' ? new Color(0.09f, 0.17f, 0.16f, 0.94f)
                : new Color(0.11f, 0.13f, 0.17f, 0.90f);
            Image(card, cardBg, false);
            var outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = !has ? new Color(0.28f, 0.30f, 0.35f, 0.5f)
                : slots[i].Tier == 'T' ? new Color(0.95f, 0.78f, 0.32f, 0.9f)
                : slots[i].Tier == 'P' ? new Color(0.75f, 0.52f, 0.98f, 0.85f)
                : slots[i].Tier == 'E' ? new Color(0.42f, 0.92f, 0.72f, 0.85f)
                : new Color(0.45f, 0.42f, 0.36f, 0.7f);
            outline.effectDistance = new Vector2(1, -1);

            if (!has)
            {
                var emptyLbl = Label("Empty", card, Vector2.zero, Vector2.one, $"<color=#78808C>슬롯 {i + 1} · 비어 있음</color>", 16);
                emptyLbl.alignment = TextAlignmentOptions.Center;
                continue;
            }

            var s = slots[i];
            var iconBox = Rect("IconBox", card, new Vector2(0.035f, 0.12f), new Vector2(0.245f, 0.88f));
            Image(iconBox, new Color(0.05f, 0.06f, 0.09f, 0.92f), false);

            Sprite sp = null;
            Color tint = Color.white;
            if (s.IsPassive)
            {
                sp = PassiveWeaponSystem.IconSprite;
                tint = PassiveWeaponSystem.ColorOf(s.PassiveKind);
            }
            else if (s.WeaponKind == SurvivorClassKind.Monk || isMonkEntry)
            {
                int artIdx = Mathf.Clamp(s.WeaponChoice, 0, 3);
                sp = MonkVisualFX.ArtIcon((MonkArtKind)artIdx);
                tint = s.Tier == 'T' ? new Color(1f, 0.92f, 0.42f, 1f) : Color.white;
            }
            else
            {
                Sprite customSp = (s.Tier == 'T' || s.Tier == 'E') ? EvolutionCodex.SpriteForEvolution(s.Name) : null;
                if (customSp != null)
                {
                    sp = customSp;
                    tint = Color.white;
                }
                else
                {
                    var def = WeaponDatabase.Get(s.WeaponKind, s.WeaponChoice);
                    sp = def != null ? def.Sprite : null;
                    tint = s.Tier == 'T' ? new Color(1f, 0.86f, 0.35f, 1f)
                        : s.Tier == 'E' ? new Color(0.70f, 1f, 0.96f, 1f)
                        : Color.white;
                }
            }
            if (sp != null)
            {
                var imgRect = Rect("Icon", iconBox, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));
                var img = Image(imgRect, tint, false);
                img.sprite = sp;
                img.preserveAspect = true;
            }

            string tierTag = s.Tier == 'T' ? "<color=#FFD27D>[초월]</color>"
                : s.Tier == 'E' ? "<color=#7FFFA0>[진화]</color>"
                : s.Tier == 'P' ? "<color=#D3A4FF>[패시브]</color>"
                : "<color=#C8C0B4>[기본]</color>";
            long slotSum = 0L;
            for (int k = 0; k < slots.Count; k++) slotSum += slots[k].Damage;
            long denom = System.Math.Max(entry.total_damage, slotSum);
            string lvText = s.IsPassive && s.Rank >= PassiveWeaponSystem.MaxLevel ? $"Lv.{s.Rank} MAX" : $"Lv.{s.Rank}";
            string dmgLine;
            if (s.IsPassive)
                dmgLine = "<size=82%><color=#D3A4FF>4번 슬롯 전용 보조 패시브</color></size>";
            else if (s.Damage > 0L)
            {
                float pct = denom > 0L ? (s.Damage * 100f / denom) : 0f;
                dmgLine = $"<size=84%><color=#9EE6FF>딜량 {EndlessLeaderboard.FormatExactDamage(s.Damage)} ({pct:0.0}%)</color></size>";
            }
            else
                dmgLine = "<size=80%><color=#9FA8B2>개별 딜량 기록 없음</color></size>";
            var info = Label("SlotInfo", card, new Vector2(0.275f, 0.07f), new Vector2(0.965f, 0.93f),
                $"{tierTag}  <color=#FFD27D><b>{lvText}</b></color>\n<size=110%><b>{s.Name}</b></size>\n{dmgLine}", 17);
            info.alignment = TextAlignmentOptions.MidlineLeft;
            info.fontSizeMin = 11;
        }
    }

    private void ShowCodex()
    {
        if (detailsPanel != null) { detailsPanel.SetActive(false); Destroy(detailsPanel); }
        detailsPanel = Panel("Details");
        Label("Heading", detailsPanel.transform, new Vector2(0.1f, 0.88f), new Vector2(0.9f, 0.97f), "통합 도감", 36);
        var box = Rect("Codex Box", detailsPanel.transform, new Vector2(0.035f, 0.12f), new Vector2(0.965f, 0.875f));
        var bg = box.gameObject.AddComponent<UnityEngine.UI.Image>();
        SurvivorUITheme.ApplyPanel(bg, SurvivorUITheme.StonePanel);
        EvolutionCodex.BuildTabbedCodexUI(box, font, 0);
        Button("돌아가기", detailsPanel.transform, new Vector2(0.39f, 0.025f), new Vector2(0.61f, 0.105f), CloseDetails);
    }

    private void ShowSettings()
    {
        NewDetails("설정");
        var valueLabel = Label("Volume", detailsPanel.transform, new Vector2(0.2f, 0.64f), new Vector2(0.8f, 0.72f),
            "전체 음량 " + Mathf.RoundToInt(AudioListener.volume * 100f) + "%", 26);
        var area = Rect("Volume Slider", detailsPanel.transform, new Vector2(0.25f, 0.565f), new Vector2(0.75f, 0.635f));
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
            try { PlayerPrefs.SetFloat(VolumeKey, value); } catch { }
            valueLabel.text = "전체 음량 " + Mathf.RoundToInt(value * 100f) + "%";
        });
        Button("배경음악: " + (CombatFeedbackFX.BgmEnabled ? "켜짐" : "꺼짐"), detailsPanel.transform,
            new Vector2(.16f, .475f), new Vector2(.485f, .545f), () =>
            { CombatFeedbackFX.BgmEnabled = !CombatFeedbackFX.BgmEnabled; ShowSettings(); });
        Button("화면 흔들림: " + (CameraFollow2D.ShakeEnabled ? "켜짐" : "꺼짐"), detailsPanel.transform,
            new Vector2(.515f, .475f), new Vector2(.84f, .545f), () =>
            { CameraFollow2D.ShakeEnabled = !CameraFollow2D.ShakeEnabled; ShowSettings(); });
        Button("조이스틱: " + (MobileJoystick.FixedMode ? "고정형" : "자유형"), detailsPanel.transform,
            new Vector2(.16f, .395f), new Vector2(.485f, .465f), () =>
            { MobileJoystick.SetFixedMode(!MobileJoystick.FixedMode); ShowSettings(); });
        Button("히트박스: " + (CombatFeedbackFX.ShowHitbox ? "켜짐" : "꺼짐"), detailsPanel.transform,
            new Vector2(.515f, .395f), new Vector2(.84f, .465f), () =>
            { CombatFeedbackFX.ShowHitbox = !CombatFeedbackFX.ShowHitbox; ShowSettings(); });
        Button("투사체 투명도: " + CombatFeedbackFX.EffectOpacityLabel, detailsPanel.transform,
            new Vector2(.16f, .315f), new Vector2(.485f, .385f), () =>
            { CombatFeedbackFX.EffectOpacityStep = (CombatFeedbackFX.EffectOpacityStep + 1) % 4; ShowSettings(); });
        Button("화면 배율: " + CameraFollow2D.ZoomLabel, detailsPanel.transform,
            new Vector2(.515f, .315f), new Vector2(.84f, .385f), () =>
            { CameraFollow2D.ZoomStep = (CameraFollow2D.ZoomStep + 1) % 4; ShowSettings(); });
        Label("Settings Hint", detailsPanel.transform, new Vector2(.1f, .25f), new Vector2(.9f, .305f),
            "음량·조이스틱·히트박스·투사체 투명도·화면 배율 설정은 자동 저장됩니다.", 17);
    }

    private void AddPortrait(Transform parent, int index, Vector2 min, Vector2 max)
    {
        var picture = Image(Rect("Adventurer", parent, min, max), new Color(.8f, .8f, .8f), false);
        picture.sprite = ExpeditionArt.HeroFrame((SurvivorClassKind)index, 1, false, 0); picture.preserveAspect = true;
    }

    private TMP_Text AddCellLabel(Transform parent, Vector2 min, Vector2 max, string text, int maxSize, TextAlignmentOptions align, int minSize = 9)
    {
        var label = Rect("Cell", parent, min, max).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font; label.text = text; label.color = Color.white; label.raycastTarget = false;
        label.enableAutoSizing = true; label.fontSizeMin = minSize; label.fontSizeMax = maxSize; label.fontSize = maxSize;
        label.alignment = align;
        return label;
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

    private UnityEngine.UI.Button Button(string text, Transform parent, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
    {
        var rect = Rect(text, parent, min, max);
        var image = Image(rect, new Color(.14f, .16f, .19f), true);
        var outline = rect.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(.56f, .47f, .28f, .8f); outline.effectDistance = new Vector2(1, -1);
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
        // Mouse clicks shouldn't leave a button selected for the next Space key press.
        var navigation = button.navigation; navigation.mode = Navigation.Mode.None; button.navigation = navigation;
        Label("Text", rect, new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.97f), text, 27);
        return button;
    }

    private void OnDisable() { try { PlayerPrefs.Save(); } catch { } if (root != null) root.SetActive(false); }
    private void OnEnable() { if (root != null) root.SetActive(true); }
    private void OnDestroy() { if (root != null) Destroy(root); }
}
