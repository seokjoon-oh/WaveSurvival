using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(200)]
public class PlayerVitalsFeedback : MonoBehaviour
{
    [SerializeField, Min(.2f)] private float healthBarSeconds = 2f;
    [SerializeField, Min(.1f)] private float hitFlashSeconds = .45f;
    private PlayerHealth health;
    private SpriteRenderer body;
    private Color originalColor;
    private float visibleRemaining, flashRemaining;
    private GameObject canvasRoot;
    private CombatHealthBar bar;
    private Camera viewCamera;
    private void Awake() { health = GetComponent<PlayerHealth>(); }
    private void Start()
    {
        canvasRoot = CombatHealthBar.CanvasRoot("Player Local Health Canvas", 31);
        bar = new CombatHealthBar(canvasRoot.transform, 72, 9, new Color(.3f,.95f,.6f));
        viewCamera = Camera.main;
    }
    public void NotifyChange(bool tookDamage)
    {
        visibleRemaining = Mathf.Max(.2f,healthBarSeconds);
        if (!tookDamage) return;
        if (body == null)
        {
            var visual = transform.Find("Visual/Body");
            body = visual != null ? visual.GetComponent<SpriteRenderer>() : GetComponent<SpriteRenderer>();
        }
        if (body != null && flashRemaining <= 0f) originalColor = body.color;
        flashRemaining = Mathf.Max(.1f,hitFlashSeconds);
    }
    private void LateUpdate()
    {
        if (bar == null || health == null) return;
        if (viewCamera == null) viewCamera = Camera.main;
        var gm = GameManager.Instance;
        bool blocked = gm != null && gm.IsGameplayBlocked;
        bool visible = gm != null && !gm.IsGameOver && !gm.IsPaused && !gm.IsChoosingClass && !gm.IsChoosingUpgrade;
        if (!blocked)
        {
            visibleRemaining = Mathf.Max(0, visibleRemaining - Time.deltaTime);
            if (flashRemaining > 0f)
            {
                flashRemaining = Mathf.Max(0, flashRemaining - Time.deltaTime);
                if (body != null)
                {
                    if (flashRemaining <= 0f) body.color = originalColor;
                    else
                    {
                        Color flash = Color.Lerp(originalColor, Color.white, .85f);
                        flash.a = originalColor.a * (Mathf.FloorToInt(flashRemaining / .09f) % 2 == 0 ? .45f : 1f);
                        body.color = flash;
                    }
                }
            }
        }
        Vector3 point = transform.position + Vector3.up * .85f;
        if (body != null && body.enabled) point.y = body.bounds.max.y + .18f;
        float ratio = (float)health.CurrentHealth / Mathf.Max(1, health.MaxHealth);
        bar.SetColor(ratio <= .3f ? new Color(1f,.4f,.25f) : new Color(.3f,.95f,.6f));
        bar.SetRatio(ratio, blocked ? 0f : Time.deltaTime);
        bar.Place(viewCamera, point, visible && (visibleRemaining > 0f || ratio <= .5f) && health.CurrentHealth > 0);
    }
    private void OnDisable()
    {
        if (body != null && flashRemaining > 0f) body.color = originalColor;
        flashRemaining = 0;
        if (canvasRoot != null) canvasRoot.SetActive(false);
    }
    private void OnEnable() { if (canvasRoot != null) canvasRoot.SetActive(true); }
    private void OnDestroy() { if (canvasRoot != null) Destroy(canvasRoot); }
}
