using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Lightweight object pool for high-frequency WebGL/mobile combat objects (bullets, gems, telegraphs, VFX).
public static class ObjectPool
{
    private static readonly Dictionary<EntityId, Stack<Bullet>> bulletPools = new Dictionary<EntityId, Stack<Bullet>>(4);
    private static readonly Dictionary<Bullet, EntityId> bulletKeys = new Dictionary<Bullet, EntityId>(64);
    private static readonly Stack<EnemyProjectile> enemyProjectiles = new Stack<EnemyProjectile>(64);
    private static readonly Stack<ExperienceGem> experienceGems = new Stack<ExperienceGem>(64);
    private static readonly Stack<ClassShotEffect> shotEffects = new Stack<ClassShotEffect>(32);
    private static readonly Stack<WeaponLightningTrace> lightningTraces = new Stack<WeaponLightningTrace>(32);
    private static readonly Stack<CombatTelegraph> telegraphs = new Stack<CombatTelegraph>(32);
    private static bool subscribed;

    private static void EnsureSubscribed()
    {
        if (subscribed) return;
        subscribed = true;
        SceneManager.sceneUnloaded += _ => ClearAll();
    }

    public static void ClearAll()
    {
        bulletPools.Clear();
        bulletKeys.Clear();
        enemyProjectiles.Clear();
        experienceGems.Clear();
        shotEffects.Clear();
        lightningTraces.Clear();
        telegraphs.Clear();
        EnemySpatialGrid.Invalidate();
    }

    public static Bullet RentBullet(Bullet prefab, Vector3 position)
    {
        EnsureSubscribed();
        EntityId key = prefab.GetEntityId();

		if (bulletPools.TryGetValue(key, out var stack))
        {
            while (stack.Count > 0)
            {
                var recycled = stack.Pop();
                if (recycled == null) continue;
                recycled.transform.position = position;
                recycled.ResetState();
                recycled.SetPooled(true);
                recycled.gameObject.SetActive(true);
                return recycled;
            }
        }
        var created = Object.Instantiate(prefab, position, Quaternion.identity);
        created.ResetState();
        created.SetPooled(true);
        bulletKeys[created] = key;
        return created;
    }

    public static void ReleaseBullet(Bullet bullet)
    {
        if (bullet == null) return;
        bullet.gameObject.SetActive(false);
        if (!bulletKeys.TryGetValue(bullet, out EntityId key))
        {
            Object.Destroy(bullet.gameObject);
            return;
        }
        if (!bulletPools.TryGetValue(key, out var stack))
        {
            stack = new Stack<Bullet>(32);
            bulletPools[key] = stack;
        }
        if (stack.Count < 160) stack.Push(bullet);
        else { bulletKeys.Remove(bullet); Object.Destroy(bullet.gameObject); }
    }

    public static EnemyProjectile RentEnemyProjectile()
    {
        EnsureSubscribed();
        while (enemyProjectiles.Count > 0)
        {
            var item = enemyProjectiles.Pop();
            if (item == null) continue;
            item.gameObject.SetActive(true);
            return item;
        }
        return null;
    }

    public static void ReleaseEnemyProjectile(EnemyProjectile item)
    {
        if (item == null) return;
        item.gameObject.SetActive(false);
        if (enemyProjectiles.Count < 128) enemyProjectiles.Push(item);
        else Object.Destroy(item.gameObject);
    }

    public static ExperienceGem RentGem()
    {
        EnsureSubscribed();
        while (experienceGems.Count > 0)
        {
            var item = experienceGems.Pop();
            if (item == null) continue;
            item.gameObject.SetActive(true);
            return item;
        }
        return null;
    }

    public static void ReleaseGem(ExperienceGem item)
    {
        if (item == null) return;
        item.gameObject.SetActive(false);
        if (experienceGems.Count < 160) experienceGems.Push(item);
        else Object.Destroy(item.gameObject);
    }

    public static ClassShotEffect RentShotEffect()
    {
        EnsureSubscribed();
        while (shotEffects.Count > 0)
        {
            var item = shotEffects.Pop();
            if (item == null) continue;
            item.gameObject.SetActive(true);
            return item;
        }
        return null;
    }

    public static void ReleaseShotEffect(ClassShotEffect item)
    {
        if (item == null) return;
        item.gameObject.SetActive(false);
        if (shotEffects.Count < 64) shotEffects.Push(item);
        else Object.Destroy(item.gameObject);
    }

    public static WeaponLightningTrace RentLightningTrace()
    {
        EnsureSubscribed();
        while (lightningTraces.Count > 0)
        {
            var item = lightningTraces.Pop();
            if (item == null) continue;
            item.gameObject.SetActive(true);
            return item;
        }
        return null;
    }

    public static void ReleaseLightningTrace(WeaponLightningTrace item)
    {
        if (item == null) return;
        item.gameObject.SetActive(false);
        if (lightningTraces.Count < 64) lightningTraces.Push(item);
        else Object.Destroy(item.gameObject);
    }

    public static CombatTelegraph RentTelegraph()
    {
        EnsureSubscribed();
        while (telegraphs.Count > 0)
        {
            var item = telegraphs.Pop();
            if (item == null) continue;
            item.gameObject.SetActive(true);
            return item;
        }
        return null;
    }

    public static void ReleaseTelegraph(CombatTelegraph item)
    {
        if (item == null) return;
        item.gameObject.SetActive(false);
        if (telegraphs.Count < 64) telegraphs.Push(item);
        else Object.Destroy(item.gameObject);
    }
}
