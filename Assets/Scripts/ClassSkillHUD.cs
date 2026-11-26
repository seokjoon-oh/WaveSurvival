using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public class ClassSkillHUD : MonoBehaviour
{
    private ClassSkillController skill;
    private PlayerAutoAttack attack;
    private PlayerHealth health;
    private GameObject root, aura;
    private RectTransform panel, fill;
    private TMP_Text label;
    private Image fillImage;
    private SpriteRenderer auraRenderer, body;
    private Camera worldCamera;
    private void Start()
    {
        skill = GetComponent<ClassSkillController>(); attack = GetComponent<PlayerAutoAttack>(); health = GetComponent<PlayerHealth>();
        worldCamera = Camera.main;
        var bodyTransform = transform.Find("Visual/Body");
        body = bodyTransform != null ? bodyTransform.GetComponent<SpriteRenderer>() : GetComponent<SpriteRenderer>();
        root = CombatHealthBar.CanvasRoot("Player Skill Gauge", 32);
        panel = Rect("Skill Gauge", root.transform, Vector2.one * .5f, Vector2.one * .5f);
        panel.pivot = new Vector2(.5f,1f); panel.sizeDelta = new Vector2(116f,34f);
        var track = Rect("Track", panel, new Vector2(0,.7f), Vector2.one);
        var background = track.gameObject.AddComponent<Image>(); background.color = new Color(.025f,.04f,.05f,.95f); background.raycastTarget = false;
        var inner = Rect("Inner",track,Vector2.zero,Vector2.one); inner.offsetMin = Vector2.one * 2; inner.offsetMax = Vector2.one * -2;
        fill = Rect("Fill",inner,Vector2.zero,Vector2.one);
        fillImage = fill.gameObject.AddComponent<Image>(); fillImage.raycastTarget = false;
        label = Rect("Status",panel,Vector2.zero,new Vector2(1,.7f)).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = SurvivorUIFont.Resolve(GameManager.Instance != null && GameManager.Instance.HealthLabel != null
            ? GameManager.Instance.HealthLabel.font : TMP_Settings.defaultFontAsset);
        label.fontSize = 14; label.enableAutoSizing = true; label.fontSizeMin = 10; label.fontSizeMax = 14;
        label.alignment = TextAlignmentOptions.Center; label.color = Color.white; label.raycastTarget = false;
        var shadow = label.gameObject.AddComponent<Shadow>(); shadow.effectDistance = new Vector2(1,-1); shadow.effectColor = Color.black;
        aura = new GameObject("Active Skill Aura"); aura.transform.SetParent(transform,false);
        aura.transform.localScale = Vector3.one * 1.5f;
        auraRenderer = aura.AddComponent<SpriteRenderer>(); auraRenderer.sprite = SurvivorSprites.Ring(); auraRenderer.sortingOrder = 3;
        panel.gameObject.SetActive(false); auraRenderer.enabled = false;
    }
    private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer)).GetComponent<RectTransform>();
        rect.SetParent(parent,false); rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
    }
    private void LateUpdate()
    {
        if (panel == null) return;
        var gm = GameManager.Instance;
        bool visible = skill != null && skill.isActiveAndEnabled && attack != null && attack.IsConfigured &&
            health != null && health.CurrentHealth > 0 && gm != null && !gm.IsGameOver && !gm.IsPaused && !gm.IsChoosingUpgrade && !gm.IsChoosingClass;
        auraRenderer.enabled = visible && skill.ActiveRemaining > 0f;
        if (!visible) { panel.gameObject.SetActive(false); return; }
        if (worldCamera == null) worldCamera = Camera.main;
        if (worldCamera == null) { panel.gameObject.SetActive(false); return; }
        Vector3 point = transform.position;
        point.y = body != null ? body.bounds.min.y - .2f : point.y - .75f;
        Vector3 screen = worldCamera.WorldToScreenPoint(point);
        bool onScreen = screen.z > 0 && screen.x >= 0 && screen.x <= Screen.width && screen.y >= 0 && screen.y <= Screen.height;
        panel.gameObject.SetActive(onScreen);
        if (!onScreen) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)root.transform,screen,null,out Vector2 local))
            panel.anchoredPosition = local;
        Color color = attack.CurrentClass == SurvivorClassKind.Knight ? new Color(1f,.35f,.4f) :
            attack.CurrentClass == SurvivorClassKind.Archer ? new Color(.65f,1f,.35f) :
            attack.CurrentClass == SurvivorClassKind.Mage ? new Color(.8f,.5f,1f) : new Color(1f,.85f,.3f);
        fill.anchorMax = new Vector2(Mathf.Clamp01(skill.Gauge / 100f),1f);
        fillImage.color = skill.Gauge >= 100f ? Color.Lerp(color,Color.white,(Mathf.Sin(Time.time * 5f)+1f)*.25f) : color;
        label.text = skill.IsUsingSkill ? skill.SkillName + " " + skill.Status :
            skill.Gauge >= 100f ? (MobileGameControls.TouchUIActive ? "스킬 " : "R ") + skill.Status : Mathf.FloorToInt(skill.Gauge) + "%";
        auraRenderer.color = new Color(color.r,color.g,color.b,.5f);
    }
    private void OnEnable() { if (root != null) root.SetActive(true); }
    private void OnDisable() { if (root != null) root.SetActive(false); if (auraRenderer != null) auraRenderer.enabled = false; }
    private void OnDestroy() { if (root != null) Destroy(root); if (aura != null) Destroy(aura); }
}
