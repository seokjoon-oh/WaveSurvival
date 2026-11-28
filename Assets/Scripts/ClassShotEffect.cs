using UnityEngine;

public class ClassShotEffect : MonoBehaviour
{
    private SpriteRenderer ring;
    private float radius;
    private float elapsed;
    private float duration = 0.22f;
    private Color baseColor = new Color(0.35f, 0.85f, 1f, 1f);

    public static void ShowExplosion(Vector3 position, float blastRadius)
        => ShowExplosion(position, blastRadius, new Color(0.35f, 0.85f, 1f, 1f));

    public static void ShowExplosion(Vector3 position, float blastRadius, Color color)
    {
        var effect = ObjectPool.RentShotEffect();
        if (effect == null)
        {
            var go = new GameObject("Magic Explosion");
            effect = go.AddComponent<ClassShotEffect>();
            effect.ring = go.AddComponent<SpriteRenderer>();
            effect.ring.sprite = SurvivorSprites.Ring();
            effect.ring.sortingOrder = 19;
        }
        effect.transform.position = position;
        effect.radius = Mathf.Max(0.1f, blastRadius);
        effect.elapsed = 0f;
        effect.duration = 0.22f;
        effect.baseColor = color;
        effect.ApplyFrame();
    }

    public static void ShowDeathBurst(Vector3 position, Color color)
    {
        ShowExplosion(position, 0.55f, color);
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            ObjectPool.ReleaseShotEffect(this);
            return;
        }
        ApplyFrame();
    }

    private void ApplyFrame()
    {
        float progress = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
        transform.localScale = Vector3.one * radius * 2f * Mathf.Lerp(0.45f, 1f, progress);
        ring.color = new Color(baseColor.r, baseColor.g, baseColor.b, (1f - progress) * baseColor.a);
    }
}
