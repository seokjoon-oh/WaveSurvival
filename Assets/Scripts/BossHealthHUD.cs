using System.Collections.Generic;
using UnityEngine;

// Shared health-bar canvas: bosses always visible, normal enemies only after damage.
[DefaultExecutionOrder(200)]
public class BossHealthHUD : MonoBehaviour
{
    private sealed class Entry
    {
        public EnemyChase boss;
        public SpriteRenderer body;
        public CombatHealthBar bar;
    }
    private static BossHealthHUD instance;
    private readonly List<Entry> entries = new List<Entry>();
    private Camera viewCamera;
    private GameObject canvasRoot;
    public static void Register(EnemyChase boss)
    {
        if (boss == null) return;
        if (instance == null) instance = new GameObject("Boss Health Tracker").AddComponent<BossHealthHUD>();
        foreach (var entry in instance.entries) if (entry.boss == boss) return;
        var bodyTransform = boss.transform.Find("Visual/Body");
        var body = bodyTransform != null ? bodyTransform.GetComponent<SpriteRenderer>() : boss.GetComponent<SpriteRenderer>();
        instance.entries.Add(new Entry { boss = boss, body = body,
            bar = new CombatHealthBar(instance.canvasRoot.transform, 82, 7, new Color(.95f,.24f,.3f)) });
    }
    public static void Unregister(EnemyChase boss)
    {
        if (instance == null) return;
        for (int i = instance.entries.Count - 1; i >= 0; i--)
            if (instance.entries[i].boss == boss) { instance.entries[i].bar.Destroy(); instance.entries.RemoveAt(i); }
    }
    private void Awake()
    {
        canvasRoot = CombatHealthBar.CanvasRoot("Boss Small Health Canvas", 30);
        viewCamera = Camera.main;
    }
    private void LateUpdate()
    {
        if (viewCamera == null) viewCamera = Camera.main;
        var gm = GameManager.Instance;
        bool visible = gm != null && !gm.IsGameOver && !gm.IsPaused && !gm.IsChoosingClass && !gm.IsChoosingUpgrade;
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            var entry = entries[i];
            if (entry.boss == null || !entry.boss.IsAlive || !entry.boss.isActiveAndEnabled)
            { entry.bar.Destroy(); entries.RemoveAt(i); continue; }
            Vector3 feet = entry.boss.transform.position;
            feet.y = entry.body != null && entry.body.enabled ? entry.body.bounds.min.y - .18f : feet.y - entry.boss.CrowdRadius - .2f;
            entry.bar.SetRatio(entry.boss.HealthRatio, gm != null && gm.IsGameplayBlocked ? 0f : Time.deltaTime);
            entry.bar.Place(viewCamera, feet, visible && (entry.boss.IsBoss || entry.boss.HealthRatio < .999f));
        }
    }
    private void OnDisable() { if (canvasRoot != null) canvasRoot.SetActive(false); }
    private void OnEnable() { if (canvasRoot != null) canvasRoot.SetActive(true); }
    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (canvasRoot != null) Destroy(canvasRoot);
    }
}
