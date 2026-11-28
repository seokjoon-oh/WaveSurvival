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
        }
        if (gunner == null) gunner = SurvivorClassDefinition.GunnerDefaults();
        if (archer == null) archer = SurvivorClassDefinition.ArcherDefaults();
        if (mage == null) mage = SurvivorClassDefinition.MageDefaults();
        if (knight == null) knight = SurvivorClassDefinition.KnightDefaults();
        gunner.Validate(); archer.Validate(); mage.Validate(); knight.Validate();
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
        if (hasSelected) classLabel.text = selectedClass + " · 무기 " + attack.WeaponCount + "/4";
        if (hasSelected || !gm.IsChoosingClass || gm.IsPaused || (frontEnd != null && frontEnd.IsTitleOpen)) return;
        if (SurvivorInput.GetKeyDown(KeyCode.Alpha1)) SelectClass(0);
        else if (SurvivorInput.GetKeyDown(KeyCode.Alpha2)) SelectClass(1);
        else if (SurvivorInput.GetKeyDown(KeyCode.Alpha3)) SelectClass(2);
        else if (SurvivorInput.GetKeyDown(KeyCode.Alpha4)) SelectClass(3);
    }

    private SurvivorClassDefinition Definition(SurvivorClassKind kind)
    {
        return kind == SurvivorClassKind.Knight ? knight : kind == SurvivorClassKind.Archer ? archer : kind == SurvivorClassKind.Mage ? mage : gunner;
    }

    private void SelectClass(int index)
    {
        var gm = GameManager.Instance;
        if (!initialized || hasSelected || gm == null || gm.IsGameOver || gm.IsPaused ||
            !gm.IsChoosingClass || (frontEnd != null && frontEnd.IsTitleOpen) || index < 0 || index > 3) return;
        var kind = (SurvivorClassKind)index;
        var definition = Definition(kind);
        hasSelected = true; // Prevent repeated UI events from resetting health/upgrades.
        var visual = GetComponent<ClassWeaponVisual>();
        if (visual == null) visual = gameObject.AddComponent<ClassWeaponVisual>();
        visual.Configure(kind);
        attack.ConfigureClass(kind, definition);
        health.SetStartingHealth(definition.maxHealth);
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
        var passive = GetComponent<KnightSustain>();
        if (passive == null) return "전방 자동 베기";
        return "명중 시 " + (passive.BaseChance * 100f).ToString("0") + "% 확률로 체력 " + passive.HealAmount +
            " 회복\n흡혈 대기 " + passive.Cooldown.ToString("0.#") + "초 · 연속 베기 포함 1회 판정";
    }
    private string Description(SurvivorClassKind kind)
    {
        var value = Definition(kind);
        string ability = kind == SurvivorClassKind.Knight ? KnightAbility() : kind == SurvivorClassKind.Archer ? "화살 1발: 최대 2명 명중" :
            kind == SurvivorClassKind.Mage ? "경험치 +25% · 낮은 시작 체력" : "균형 잡힌 기본 능력치";
        return "<b>" + ((int)kind + 1) + ". " + SurvivorClassDefinition.ClassName(kind) + "</b>\n" +
            SurvivorClassDefinition.WeaponName(kind) + " · " + ability + "\n\n" +
            "체력 " + value.maxHealth + "  |  이동 " + value.moveSpeed.ToString("0.0") + "\n" +
            "공격력 " + CombatNumbers.FromLegacy(value.damage) + "  |  간격 " + attack.StartingInterval(kind, value).ToString("0.00") + "초\n" +
            "사거리 " + value.attackRange.ToString("0.0") + "\n" + attack.PacingDescription(kind);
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
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 14; label.fontSizeMax = size; label.fontSize = size;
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
        background.color = new Color(0.025f, 0.055f, 0.075f, 1f);
        background.raycastTarget = true;
        Label(Rect("Title", panel, new Vector2(0.08f, 0.86f), new Vector2(0.92f, 0.98f)),
            "이번 전투의 직업을 선택하세요", 36);
        Label(Rect("Hint", panel, new Vector2(0.08f, 0.01f), new Vector2(0.92f, 0.09f)),
            "클릭 또는 숫자 1 / 2 / 3 / 4 · 선택 후 전투 시작\n직업은 한 판 동안 유지됩니다.", 22);

        for (int i = 0; i < 4; i++)
        {
            var kind = (SurvivorClassKind)i;
            float left = 0.08f + (i % 2) * 0.44f;
            float bottom = i < 2 ? 0.49f : 0.11f;
            var card = Rect("Class Card " + i, panel, new Vector2(left, bottom), new Vector2(left + 0.40f, bottom + 0.35f));
            var picture = card.gameObject.AddComponent<Image>();
            picture.color = kind == SurvivorClassKind.Knight ? new Color(0.28f, 0.26f, 0.15f) : kind == SurvivorClassKind.Archer ? new Color(0.13f, 0.28f, 0.19f) :
                kind == SurvivorClassKind.Mage ? new Color(0.24f, 0.15f, 0.34f) : new Color(0.12f, 0.24f, 0.3f);
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = picture;
            int captured = i;
            button.onClick.AddListener(() => SelectClass(captured));
            var icon = Rect("Weapon Icon", card, new Vector2(0.025f, 0.29f), new Vector2(0.25f, 0.77f));
            var iconImage = icon.gameObject.AddComponent<Image>();
            iconImage.sprite = ExpeditionArt.Cell("PlayerAtlas",2,2,i%2,i/2,1.65f);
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

