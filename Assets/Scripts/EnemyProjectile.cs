using System.Collections.Generic;
using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    private static readonly List<EnemyProjectile> live = new List<EnemyProjectile>(64);
    private PlayerHealth target;
    private Vector2 direction;
    private float speed, age;
    private int damage;
    private SpriteRenderer art;

    private void OnEnable() { if (!live.Contains(this)) live.Add(this); }
    private void OnDisable() { live.Remove(this); }

    public static void ClearAllActive()
    {
        for (int i = live.Count - 1; i >= 0; i--)
        {
            if (live[i] != null) live[i].Release();
        }
        live.Clear();
    }

    public static void Fire(Vector3 position, Vector2 direction, PlayerHealth target, float speed = 5f, int damage = 1)
    {
        var shot = ObjectPool.RentEnemyProjectile();
        if (shot == null)
        {
            shot = new GameObject("Enemy Projectile").AddComponent<EnemyProjectile>();
            shot.art = shot.gameObject.AddComponent<SpriteRenderer>();
            shot.art.sprite = SurvivorSprites.Projectile(SurvivorClassKind.Mage);
            shot.art.color = new Color(1f, 0.28f, 0.12f);
            shot.art.sortingOrder = 23;
            shot.transform.localScale = Vector3.one * 0.32f;
        }
        shot.transform.position = position;
        shot.direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        shot.target = target;
        shot.speed = speed;
        shot.damage = damage;
        shot.age = 0f;
    }

    private void Release()
    {
        ObjectPool.ReleaseEnemyProjectile(this);
    }

    private void Update()
    {
        if (target == null || target.CurrentHealth <= 0 || (GameManager.Instance != null && GameManager.Instance.IsGameOver)) { Release(); return; }
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        Vector2 from = transform.position;
        Vector2 to = from + direction * speed * Time.deltaTime;
        Vector2 delta = to - from;
        Vector2 hero = target.transform.position;
        float along = Mathf.Clamp01(Vector2.Dot(hero - from, delta) / Mathf.Max(0.000001f, delta.sqrMagnitude));
        if (Vector2.Distance(hero, from + delta * along) <= 0.38f)
        {
            target.TakeDamage(damage); Release(); return;
        }
        transform.position = new Vector3(to.x, to.y, transform.position.z);
        age += Time.deltaTime;
        if (age >= 4.5f) Release();
    }
}
