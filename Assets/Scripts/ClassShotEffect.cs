using UnityEngine;

public class ClassShotEffect : MonoBehaviour
{
    private SpriteRenderer ring;
    private float radius;
    private float elapsed;
    private const float Duration = 0.22f;

    public static void ShowExplosion(Vector3 position, float blastRadius)
    {
        var go = new GameObject("Magic Explosion");
        go.transform.position = position;
        var effect = go.AddComponent<ClassShotEffect>();
        effect.radius = Mathf.Max(0.1f, blastRadius);
        effect.ring = go.AddComponent<SpriteRenderer>();
        effect.ring.sprite = SurvivorSprites.Ring();
        effect.ring.sortingOrder = 19;
        effect.ApplyFrame();
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        elapsed += Time.deltaTime;
        if (elapsed >= Duration) { Destroy(gameObject); return; }
        ApplyFrame();
    }

    private void ApplyFrame()
    {
        float progress = Mathf.Clamp01(elapsed / Duration);
        transform.localScale = Vector3.one * radius * 2f * Mathf.Lerp(0.45f, 1f, progress);
        ring.color = new Color(0.35f, 0.85f, 1f, 1f - progress);
    }
}

