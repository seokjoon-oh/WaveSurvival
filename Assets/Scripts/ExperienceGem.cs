using System.Collections.Generic;
using UnityEngine;

// No prefab or collider is required. A small shared sprite is created at runtime.
public class ExperienceGem : MonoBehaviour
{
    private static Sprite gemSprite;
    private PlayerExperience receiver;
    private int amount;
    private bool attracted;
    private bool collected;
    private const float TravelSpeed = 12f;
    private static readonly HashSet<ExperienceGem> live = new HashSet<ExperienceGem>();
    private static Material trailMaterial;
    private bool sweeping;
    private float delay, sweepSpeed;
    private void OnEnable() { live.Add(this); }
    private void OnDisable() { live.Remove(this); }
    public static void AttractAll(PlayerExperience target)
    {
        int index = 0;
        foreach (var gem in live)
        {
            if (gem == null || gem.collected || gem.receiver != target) continue;
            gem.sweeping = true; gem.attracted = true;
            if (gem.GetComponent<TrailRenderer>() == null)
            {
                if (trailMaterial == null)
                {
                    var shader = Shader.Find("Sprites/Default");
                    if (shader != null) trailMaterial = new Material(shader);
                }
                if (trailMaterial != null)
                {
                    var trail = gem.gameObject.AddComponent<TrailRenderer>();
                    trail.sharedMaterial = trailMaterial; trail.time = 0.12f;
                    trail.startWidth = 0.09f; trail.endWidth = 0f;
                    trail.startColor = new Color(0.3f, 0.9f, 1f, 0.7f); trail.endColor = Color.clear;
                    trail.minVertexDistance = 0.06f; trail.sortingOrder = 3;
                }
            }
            gem.delay = Mathf.Min(0.45f, index++ * 0.012f);
            gem.sweepSpeed = Mathf.Max(12f, Vector2.Distance(gem.transform.position, target.transform.position) / 0.8f);
        }
    }
    public static bool HasUncollected(PlayerExperience target)
    {
        foreach (var gem in live) if (gem != null && !gem.collected && gem.receiver == target) return true;
        return false;
    }

    public static void Spawn(Vector3 position, int value, PlayerExperience target)
    {
        if (target == null || value <= 0) return;
        if (WorldBounds2D.Active != null)
            position = WorldBounds2D.Active.Clamp(position, 0.5f);

        if (gemSprite == null)
        {
            const int size = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float distance = Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 7.5f);
                    texture.SetPixel(x, y, distance <= 7.5f ? Color.white : Color.clear);
                }
            texture.Apply();
            gemSprite = Sprite.Create(texture, new Rect(0, 0, size, size),
                Vector2.one * 0.5f, size);
        }

        var go = new GameObject("Experience Gem");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.28f;
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = gemSprite;
        renderer.color = new Color(0.3f, 0.9f, 1f);
        renderer.sortingOrder = 4;
        var gem = go.AddComponent<ExperienceGem>();
        gem.receiver = target;
        gem.amount = value;
    }

    private void Update()
    {
        if (collected || receiver == null || !receiver.isActiveAndEnabled ||
            (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked))
            return;

        if (sweeping && delay > 0f) { delay -= Time.deltaTime; return; }
        if (sweeping) sweepSpeed += 35f * Time.deltaTime;
        Vector3 destination = receiver.transform.position;
        float distance = Vector2.Distance(transform.position, destination);
        if (distance <= receiver.PickupRadius) attracted = true;
        if (!attracted) return;

        transform.position = Vector3.MoveTowards(
            transform.position, destination, (sweeping ? sweepSpeed : TravelSpeed) * Time.deltaTime);
        if (Vector2.Distance(transform.position, destination) > 0.25f) return;

        collected = true;
        receiver.AddExperience(amount);
        Destroy(gameObject);
    }
}
