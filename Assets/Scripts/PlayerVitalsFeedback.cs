using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(200)]
public class PlayerVitalsFeedback : MonoBehaviour
{
    [SerializeField, Min(.1f)] private float hitFlashSeconds = .45f;
    private PlayerHealth health;
    private SpriteRenderer body;
    private Color originalColor;
    private float flashRemaining;
    private void Awake() { health = GetComponent<PlayerHealth>(); }
    public void NotifyChange(bool tookDamage)
    {
        if (!tookDamage) return;
        if (body == null)
        {
            var visual = transform.Find("Visual/Body");
            body = visual != null ? visual.GetComponent<SpriteRenderer>() : GetComponent<SpriteRenderer>();
        }
        if (body != null && flashRemaining <= 0f) originalColor = body.color;
        flashRemaining = health != null ? Mathf.Max(.1f,health.InvincibleDuration) : hitFlashSeconds;
    }
    private void LateUpdate()
    {
        if (health == null) return;
        var gm = GameManager.Instance;
        bool blocked = gm != null && gm.IsGameplayBlocked;
        if (!blocked)
        {
            if (flashRemaining > 0f)
            {
                flashRemaining = Mathf.Max(0, flashRemaining - Time.deltaTime);
                if (body != null)
                {
                    if (flashRemaining <= 0f) body.color = originalColor;
                    else
                    {
                        Color flash = Color.Lerp(originalColor, Color.white, .85f);
                        flash.a = originalColor.a * (Mathf.FloorToInt(flashRemaining / .09f) % 2 == 0 ? .18f : 1f);
                        body.color = flash;
                    }
                }
            }
        }
    }
    private void OnDisable()
    {
        if (body != null && flashRemaining > 0f) body.color = originalColor;
        flashRemaining = 0;
    }
}
