using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-75)]
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerAutoAttack), typeof(PlayerHealth), typeof(PlayerMovement))]
public class ClassSelectionController : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset uiFont;
    [SerializeField] private bool useCurrentBalancePreset = true;
    [Header("Starting stats (used when current balance preset is disabled)")]
    [SerializeField] private SurvivorClassDefinition gunner = SurvivorClassDefinition.GunnerDefaults();
    [SerializeField] private SurvivorClassDefinition archer = SurvivorClassDefinition.ArcherDefaults();
    [SerializeField] private SurvivorClassDefinition mage = SurvivorClassDefinition.MageDefaults();
    [SerializeField] private SurvivorClassDefinition knight = SurvivorClassDefinition.KnightDefaults();
    [SerializeField] private SurvivorClassDefinition monk = SurvivorClassDefinition.MonkDefaults();
    [Header("Optional: hide an old weapon picture, not the Player or Visual root")]
    [SerializeField] private GameObject legacyWeaponVisual;
    [SerializeField] private string selectedClass = "선택 전";

    private PlayerAutoAttack attack;
    private PlayerHealth health;
    private PlayerMovement movement;
    private GameObject canvasRoot;
    private GameObject selectionPanel;
    private TMP_Text classLabel;
    private bool initialized;
    private bool hasSelected;
    private bool ownsPause;
    private SurvivorFrontEnd frontEnd;
    public bool HasSelected => hasSelected;
    public string SelectedClass => selectedClass;

    private void Awake()
    {
        attack = GetComponent<PlayerAutoAttack>();
        health = GetComponent<PlayerHealth>();
        movement = GetComponent<PlayerMovement>();
    }

    private void Start()
    {
        if (GameManager.Instance == null || attack == null || health == null || movement == null ||
            !attack.HasBulletPrefab || GetComponent<LevelUpController>() == null)
        {
            Debug.LogError("ClassSelectionController: Player의 LevelUpController와 Bullet Prefab, 씬의 GameManager를 확인하세요.", this);
            enabled = false;
            return;
        }
        ValidateDefinitions();
        if (uiFont == null && GameManager.Instance.HealthLabel != null)
            uiFont = GameManager.Instance.HealthLabel.font;
        uiFont = SurvivorUIFont.Resolve(uiFont);
        BuildUI();
        initialized = true;
        ownsPause = true;
        GameManager.Instance.SetClassSelection(true);
        frontEnd = GetComponent<SurvivorFrontEnd>();
        if (frontEnd == null) frontEnd = gameObject.AddComponent<SurvivorFrontEnd>();
        frontEnd.Initialize(uiFont);
    }

    private void ValidateDefinitions()
    {
        if (useCurrentBalancePreset)
        {
            gunner=SurvivorClassDefinition.GunnerDefaults(); archer=SurvivorClassDefinition.ArcherDefaults();
            mage=SurvivorClassDefinition.MageDefaults(); knight=SurvivorClassDefinition.KnightDefaults();
            monk=SurvivorClassDefinition.MonkDefaults();
        }
        if (gunner == null) gunner = SurvivorClassDefinition.GunnerDefaults();
        if (archer == null) archer = SurvivorClassDefinition.ArcherDefaults();
        if (mage == null) mage = SurvivorClassDefinition.MageDefaults();
        if (knight == null) knight = SurvivorClassDefinition.KnightDefaults();
        if (monk == null) monk = SurvivorClassDefinition.MonkDefaults();
        gunner.Validate(); archer.Validate(); mage.Validate(); knight.Validate(); monk.Validate();
    }

    private void Update()
    {
        if (!initialized || GameManager.Instance == null) return;
        var gm = GameManager.Instance;
        if (gm.IsGameOver)
        {
            selectionPanel.SetActive(false);
            classLabel.gameObject.SetActive(false);
            return;
        }
        classLabel.gameObject.SetActive(hasSelected && !gm.IsPaused && !gm.IsChoosingUpgrade);
        if (hasSelected)
        {
            if (attack.CurrentClass == SurvivorClassKind.Monk && MonkMartialArts.Active != null)
                classLabel.text = MonkMartialArts.Active.IsAwakened ? "무투가 · ★극의 개방" : "무투가 · 극의 " + MonkMartialArts.Active.MaxedArtCount + "/4";
            else
                classLabel.text = selectedClass + " · 무기 " + attack.WeaponCount + "/4";
        }
        if (hasSelected || !gm.IsChoosingClass || gm.IsPaused || (frontEnd != null && frontEnd.IsTitleOpen)) return;
        if (SurvivorInput.GetKeyDown(KeyCode.Alpha1)) SelectClass(0);
        else if (SurvivorInput.GetKeyDown(KeyCode.Alpha2)) SelectClass(1);
        else if (SurvivorInput.GetKeyDown(KeyCode.Alpha3)) SelectClass(2);
        else if (SurvivorInput.GetKeyDown(KeyCode.Alpha4)) SelectClass(3);
        else if (SurvivorInput.GetKeyDown(KeyCode.Alpha5)) SelectClass(4);
    }

    private SurvivorClassDefinition Definition(SurvivorClassKind kind)
    {
        return kind == SurvivorClassKind.Monk ? monk : kind == SurvivorClassKind.Knight ? knight : kind == SurvivorClassKind.Archer ? archer : kind == SurvivorClassKind.Mage ? mage : gunner;
    }

    private void SelectClass(int index)
    {
        var gm = GameManager.Instance;
        if (!initialized || hasSelected || gm == null || gm.IsGameOver || gm.IsPaused ||
            !gm.IsChoosingClass || (frontEnd != null && frontEnd.IsTitleOpen) || index < 0 || index > 4) return;
        var kind = (SurvivorClassKind)index;
        var definition = Definition(kind);
        hasSelected = true; // Prevent repeated UI events from resetting health/upgrades.
        var visual = GetComponent<ClassWeaponVisual>();
        if (visual == null) visual = gameObject.AddComponent<ClassWeaponVisual>();
        visual.Configure(kind);
        attack.ConfigureClass(kind, definition);
        health.SetStartingHealth(definition.maxHealth);
        if (kind == SurvivorClassKind.Knight) health.IncreaseShield(1);
        movement.SetStartingMoveSpeed(definition.moveSpeed);
        var xp = GetComponent<PlayerExperience>();
        if (xp != null && kind == SurvivorClassKind.Mage) xp.IncreaseExperienceBonus(25);
        if (legacyWeaponVisual != null)
        {
            // Never disable this controller or the newly created weapon through an ancestor.
            Transform old = legacyWeaponVisual.transform;
            if (old != transform && !transform.IsChildOf(old) && !visual.transform.IsChildOf(old))
                legacyWeaponVisual.SetActive(false);
            else Debug.LogWarning("Legacy Weapon Visual에는 Player가 아닌 기존 무기 그림만 연결하세요.", this);
        }
        selectedClass = SurvivorClassDefinition.ClassName(kind);
        classLabel.text = selectedClass + " · " + SurvivorClassDefinition.WeaponName(kind);
        classLabel.gameObject.SetActive(true);
        selectionPanel.SetActive(false);
        ownsPause = false;
        gm.SetClassSelection(false);
        Debug.Log("직업 선택: " + selectedClass + " / 체력 " + health.MaxHealth +
            " / 이동 " + movement.MoveSpeed + " / 공격력 " + attack.AttackDamage, this);
    }

    private string KnightAbility()
    {
        return "강철 갑옷: 보호막 1 보유\n10초 비피격 시 보호막 자동 재생";
    }
    private string Description(SurvivorClassKind kind)
    {
        var value = Definition(kind);
        string ability = kind == SurvivorClassKind.Monk ? "무기 드롭 없음 · 4종 무술 & 능력치 전용" : kind == SurvivorClassKind.Knight ? KnightAbility() : kind == SurvivorClassKind.Archer ? "화살 1발: 최대 2명 명중" :
            kind == SurvivorClassKind.Mage ? "경험치 +25% · 낮은 시작 체력" : "균형 잡힌 기본 능력치";
        return "<b>" + ((int)kind + 1) + ". " + SurvivorClassDefinition.ClassName(kind) + "</b>\n" +
            SurvivorClassDefinition.WeaponName(kind) + " · " + ability + "\n\n" +
            "체력 " + value.maxHealth + "  |  이동 " + value.moveSpeed.ToString("0.0") + "\n" +
            "공격력 " + (CombatNumbers.FromLegacy(value.damage) + (kind == SurvivorClassKind.Monk ? 50 : 0)) + "  |  간격 " + attack.StartingInterval(kind, value).ToString("0.00") + "초\n" +
            "사거리 " + value.attackRange.ToString("0.0") + "\n" + attack.PacingDescription(kind) + "\n" + ClassMasteryProgress.BadgeLine(kind);
    }

    private RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        return rect;
    }

    private TMP_Text Label(RectTransform rect, string text, int size)
    {
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = uiFont;
        label.text = text;
        SurvivorUITheme.ApplyTextShadow(label);
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 11; label.fontSizeMax = size; label.fontSize = size;
        label.raycastTarget = false;
        return label;
    }

    private void BuildUI()
    {
        canvasRoot = new GameObject("Class Selection Canvas", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        var scaler = canvasRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;
        classLabel = Label(Rect("Selected Class", canvasRoot.transform, new Vector2(0.72f, 0.92f),
            new Vector2(0.86f, 0.98f)), "", 25);
        classLabel.gameObject.SetActive(false);

        var panel = Rect("Choose Class", canvasRoot.transform, Vector2.zero, Vector2.one);
        selectionPanel = panel.gameObject;
        var background = panel.gameObject.AddComponent<Image>();
        background.color = SurvivorUITheme.Backdrop;
        background.raycastTarget = true;
        Label(Rect("Title", panel, new Vector2(0.08f, 0.86f), new Vector2(0.92f, 0.98f)),
            "이번 전투의 직업을 선택하세요", 36);
        Label(Rect("Hint", panel, new Vector2(0.08f, 0.01f), new Vector2(0.92f, 0.09f)),
            "클릭 또는 숫자 1 / 2 / 3 / 4 / 5 · 선택 후 전투 시작\n직업은 한 판 동안 유지됩니다.", 22);

        for (int i = 0; i < 5; i++)
        {
            var kind = (SurvivorClassKind)i;
            float cardW = 0.295f;
            float left = i < 3 ? (0.04f + i * 0.312f) : (0.195f + (i - 3) * 0.315f);
            float bottom = i < 3 ? 0.49f : 0.11f;
            var card = Rect("Class Card " + i, panel, new Vector2(left, bottom), new Vector2(left + cardW, bottom + 0.35f));
            var picture = card.gameObject.AddComponent<Image>();
            Color cTint = kind == SurvivorClassKind.Monk ? new Color(0.30f, 0.17f, 0.09f) : kind == SurvivorClassKind.Knight ? new Color(0.24f, 0.20f, 0.13f) : kind == SurvivorClassKind.Archer ? new Color(0.13f, 0.22f, 0.16f) :
                kind == SurvivorClassKind.Mage ? new Color(0.21f, 0.13f, 0.27f) : new Color(0.14f, 0.18f, 0.24f);
            SurvivorUITheme.ApplyCard(picture, cTint);
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = picture;
            int captured = i;
            button.onClick.AddListener(() => SelectClass(captured));
            var icon = Rect("Weapon Icon", card, new Vector2(0.025f, 0.29f), new Vector2(0.25f, 0.77f));
            var iconImage = icon.gameObject.AddComponent<Image>();
            iconImage.sprite = ExpeditionArt.HeroFrame((SurvivorClassKind)i, 1, false, 0);
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            Label(Rect("Description", card, new Vector2(0.28f, 0.05f), new Vector2(0.97f, 0.95f)),
                Description(kind), 23);
        }
    }

    private void OnEnable()
    {
        if (!initialized) return;
        if (canvasRoot != null) canvasRoot.SetActive(true);
        if (!hasSelected && GameManager.Instance != null && !GameManager.Instance.IsGameOver)
        {
            selectionPanel.SetActive(true);
            ownsPause = true;
            GameManager.Instance.SetClassSelection(true);
        }
    }

    private void OnDisable()
    {
        if (canvasRoot != null) canvasRoot.SetActive(false);
        if (ownsPause && GameManager.Instance != null)
            GameManager.Instance.SetClassSelection(false);
        ownsPause = false;
    }

    private void OnDestroy() { if (canvasRoot != null) Destroy(canvasRoot); }
}

