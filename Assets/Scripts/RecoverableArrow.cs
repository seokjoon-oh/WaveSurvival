using System.Collections.Generic;
using UnityEngine;

// Optional archer skill resource, separate from experience gems and basic ammunition.
public class RecoverableArrow : MonoBehaviour
{
    private static readonly HashSet<RecoverableArrow> live = new HashSet<RecoverableArrow>();
    private ClassSkillController owner;
    private float age;
    private bool attracted, spent;
    public static void Spawn(Vector3 position, ClassSkillController receiver)
    {
        if (receiver == null || !receiver.IsCombatActive) return;
        int count = 0;
        foreach (var arrow in live) if (arrow != null && arrow.owner == receiver) count++;
        if (count >= 32) return;
        if (WorldBounds2D.Active != null) position = WorldBounds2D.Active.Clamp(position, .5f);
        var go = new GameObject("Recoverable Arrow"); go.transform.position = position;
        var item = go.AddComponent<RecoverableArrow>(); item.owner = receiver;
        var art = new GameObject("Arrow Art"); art.transform.SetParent(go.transform, false);
        art.transform.localScale = Vector3.one * .8f;
        art.transform.localRotation = Quaternion.Euler(0,0,45f);
        var sprite = art.AddComponent<SpriteRenderer>();
        sprite.sprite = SurvivorSprites.Projectile(SurvivorClassKind.Archer);
        sprite.color = new Color(.75f,1f,.3f); sprite.sortingOrder = 5;
        var halo = new GameObject("Pickup Ring"); halo.transform.SetParent(go.transform,false);
        halo.transform.localScale = Vector3.one * .7f;
        var ring = halo.AddComponent<SpriteRenderer>(); ring.sprite = SurvivorSprites.Ring();
        ring.color = new Color(.6f,1f,.2f,.65f); ring.sortingOrder = 4;
    }
    public static void ClearFor(ClassSkillController receiver)
    {
        var snapshot = new List<RecoverableArrow>(live);
        foreach (var arrow in snapshot)
            if (arrow != null && arrow.owner == receiver) { arrow.spent = true; Destroy(arrow.gameObject); }
    }
    private void OnEnable() { live.Add(this); }
    private void OnDisable() { live.Remove(this); }
    private void Update()
    {
        var gm = GameManager.Instance;
        if (spent || owner == null || !owner.isActiveAndEnabled || !owner.IsCombatActive || (gm != null && gm.IsGameOver))
        { Destroy(gameObject); return; }
        if (gm != null && gm.IsGameplayBlocked) return;
        age += Time.deltaTime;
        if (age >= 15f) { Destroy(gameObject); return; }
        Vector3 target = owner.transform.position;
        if (((Vector2)(target - transform.position)).sqrMagnitude <= 1.1f * 1.1f) attracted = true;
        if (!attracted) return;
        transform.position = Vector3.MoveTowards(transform.position, target, 10f * Time.deltaTime);
        if (((Vector2)(target - transform.position)).sqrMagnitude > .25f * .25f) return;
        spent = true; owner.CollectArrow(); Destroy(gameObject);
    }
}
