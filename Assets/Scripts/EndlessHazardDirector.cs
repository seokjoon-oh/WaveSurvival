using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Phase 163: Endless Mode Void environmental hazards + Safe vs Risk post-clear reward system.
// Zero upfront free heals — rewards are granted ONLY after surviving the chosen wave.
public enum EndlessHazardKind
{
    None = 0,          // 안정 도전: 기믹 없음 · 생존 시 체력 +1
    VoidMeteors = 1,   // 공허 운석우: 5.5초마다 이동 예측 포함 공허 운석 3발 · 생존 시 추가 강화 +2 & 체력 +1
    VoidFog = 2,       // 침식의 안개: 캐릭터 주변 시야 축소 · 생존 시 추가 강화 +2 & 체력 +1
    GravityWells = 3,  // 중력 왜곡: 6.5초마다 공허 늪 생성(이속 -30% · 공속 -15%) · 생존 시 추가 강화 +2 & 체력 +1
    VoidOvercharge = 4 // 공허의 과부하: 적 이속 +22% · 생존 시 추가 강화 +3 (회복 없음)
}

public sealed class EndlessHazardDirector : MonoBehaviour
{
    public static EndlessHazardDirector Instance { get; private set; }
    public static EndlessHazardKind ActiveHazard { get; private set; } = EndlessHazardKind.None;
    public static bool HasActiveChoice { get; private set; }
    public static int RiskClearStacks { get; private set; }
    public static float ResonanceDamageScale => 1f + RiskClearStacks * 0.10f;

    private static readonly List<VoidGravityWell> wells = new List<VoidGravityWell>();
    private static readonly List<VoidMeteorStrike> meteors = new List<VoidMeteorStrike>();
    private static Sprite softDiscSprite;

    private PlayerHealth hero;
    private PlayerMovement heroMove;
    private Image fogOverlay;
    private float spawnTimer;

    public static float EnemySpeedScale => ActiveHazard == EndlessHazardKind.VoidOvercharge ? 1.25f : 1f;

    public static float PlayerMoveSpeedScale
    {
        get
        {
            if (ActiveHazard != EndlessHazardKind.GravityWells || Instance == null || Instance.hero == null) return 1f;
            return IsHeroInGravityWell(Instance.hero.transform.position) ? 0.65f : 1f;
        }
    }

    public static float PlayerAttackIntervalScale
    {
        get
        {
            if (ActiveHazard != EndlessHazardKind.GravityWells || Instance == null || Instance.hero == null) return 1f;
            return IsHeroInGravityWell(Instance.hero.transform.position) ? 1.20f : 1f;
        }
    }

    public static bool IsHeroInGravityWell(Vector3 pos)
    {
        for (int i = 0; i < wells.Count; i++)
        {
            var w = wells[i];
            if (w != null && Vector2.Distance(pos, w.transform.position) <= w.Radius) return true;
        }
        return false;
    }

    public static EndlessHazardKind RollRiskHazard(EndlessHazardKind previous)
    {
        int pick = Random.Range(1, 5);
        if ((EndlessHazardKind)pick == previous) pick = 1 + (pick % 4);
        return (EndlessHazardKind)pick;
    }

    public static string HazardTitle(EndlessHazardKind kind) => kind switch
    {
        EndlessHazardKind.VoidMeteors => "공허 운석우",
        EndlessHazardKind.VoidFog => "침식의 안개",
        EndlessHazardKind.GravityWells => "중력 왜곡",
        EndlessHazardKind.VoidOvercharge => "공허의 과부하",
        _ => "안정 도전"
    };

    public static string HazardSummary(EndlessHazardKind kind) => kind switch
    {
        EndlessHazardKind.VoidMeteors => "4.5초마다 정조준 포함 공허 운석 4발 낙하\n<color=#7FFFA0>생존 보상: 강화 +3회 · 체력 +2 · 공명 공격력 +10%</color>",
        EndlessHazardKind.VoidFog => "외곽 시야를 가리는 짙은 공허 안개\n<color=#8AE6FF>생존 보상: 강화 +3회 · 보호막 +1 · 공명 공격력 +10%</color>",
        EndlessHazardKind.GravityWells => "중력 늪 다수 생성 (이속 -35% · 공속 -20%)\n<color=#FFB86C>생존 보상: 강화 +3회 · 최대체력 +1 · 공명 공격력 +10%</color>",
        EndlessHazardKind.VoidOvercharge => "모든 적 이동속도 +25% 폭주\n<color=#FFD27D>생존 보상: 강화 +4회 · 공명 공격력 +10% (회복 없음)</color>",
        _ => "환경 기믹 없음 · 기본 진행\n<color=#9BE8C4>생존 보상: 강화 +1회 · 체력 +1 회복</color>"
    };

    public static void BeginWaveHazard(EndlessHazardKind kind)
    {
        Ensure();
        ClearAllActiveHazards();
        ActiveHazard = kind;
        HasActiveChoice = true;
        if (Instance != null)
        {
            Instance.spawnTimer = kind == EndlessHazardKind.VoidMeteors ? 3.2f : 3.8f;
            Instance.RefreshFog(kind == EndlessHazardKind.VoidFog);
        }
        if (kind != EndlessHazardKind.None)
            ExpeditionHUD.ShowAlert($"위험 도전 발동! [{HazardTitle(kind)}]", 3.0f, new Color(0.84f, 0.54f, 1f, 1f));
    }

    // Returns how many bonus upgrades were granted (caller waits for upgrade screen before Endless Decision modal).
    public static int GrantSurvivalRewardAndClear(PlayerHealth playerHealth)
    {
        if (!HasActiveChoice) { ClearAllActiveHazards(); ActiveHazard = EndlessHazardKind.None; return 0; }
        var completed = ActiveHazard;
        HasActiveChoice = false;
        ActiveHazard = EndlessHazardKind.None;
        ClearAllActiveHazards();
        if (Instance != null) Instance.RefreshFog(false);

        int bonusUpgrades = 0;
        int healAmount = 0;
        if (completed == EndlessHazardKind.None)
        {
            bonusUpgrades = 1;
            healAmount = 1;
        }
        else if (completed == EndlessHazardKind.VoidMeteors)
        {
            RiskClearStacks++;
            bonusUpgrades = 3;
            healAmount = 2;
        }
        else if (completed == EndlessHazardKind.VoidFog)
        {
            RiskClearStacks++;
            bonusUpgrades = 3;
            if (playerHealth != null) playerHealth.IncreaseShield(1);
        }
        else if (completed == EndlessHazardKind.GravityWells)
        {
            RiskClearStacks++;
            bonusUpgrades = 3;
            if (playerHealth != null) playerHealth.IncreaseMaxHealth(1);
        }
        else if (completed == EndlessHazardKind.VoidOvercharge)
        {
            RiskClearStacks++;
            bonusUpgrades = 4;
        }

        if (healAmount > 0 && playerHealth != null) playerHealth.Heal(healAmount);
        if (bonusUpgrades > 0 && PlayerExperience.Active != null)
            PlayerExperience.Active.GrantReward(completed == EndlessHazardKind.None ? "안정 도전 생존" : $"위험 도전 생존 ({HazardTitle(completed)})", bonusUpgrades);
        else if (healAmount > 0)
            ExpeditionHUD.ShowAlert("안정 도전 생존 · 체력 +1 회복", 2.2f, new Color(0.55f, 1f, 0.72f, 1f));

        return bonusUpgrades;
    }

    public static void ResetAll()
    {
        HasActiveChoice = false;
        ActiveHazard = EndlessHazardKind.None;
        RiskClearStacks = 0;
        ClearAllActiveHazards();
        if (Instance != null) Instance.RefreshFog(false);
    }

    private static void ClearAllActiveHazards()
    {
        for (int i = wells.Count - 1; i >= 0; i--)
            if (wells[i] != null) Destroy(wells[i].gameObject);
        wells.Clear();
        for (int i = meteors.Count - 1; i >= 0; i--)
            if (meteors[i] != null) Destroy(meteors[i].gameObject);
        meteors.Clear();
    }

    private static EndlessHazardDirector Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("Endless Hazard Director");
        Instance = go.AddComponent<EndlessHazardDirector>();
        return Instance;
    }

    private void Awake()
    {
        Instance = this;
        BuildFogOverlay();
    }

    private void OnDestroy()
    {
        ClearAllActiveHazards();
        if (Instance == this) Instance = null;
    }

    private void BuildFogOverlay()
    {
        var canvasGo = new GameObject("Void Fog Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(transform, false);
        var c = canvasGo.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 44;

        var imgGo = new GameObject("Fog Mask", typeof(RectTransform), typeof(Image));
        imgGo.transform.SetParent(canvasGo.transform, false);
        var r = (RectTransform)imgGo.transform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;

        const int sz = 128;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[sz * sz];
        float mid = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - mid) / mid;
                float dy = (y - mid) / mid;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((d - 0.36f) / 0.50f);
                px[y * sz + x] = new Color32(10, 4, 18, (byte)(a * a * 204f));
            }
        tex.SetPixels32(px); tex.Apply();
        fogOverlay = imgGo.GetComponent<Image>();
        fogOverlay.sprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f));
        fogOverlay.color = new Color(1f, 1f, 1f, 0f);
        fogOverlay.raycastTarget = false;
    }

    private void RefreshFog(bool visible)
    {
        if (fogOverlay != null) fogOverlay.color = new Color(1f, 1f, 1f, visible ? 1f : 0f);
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.IsGameplayBlocked || WaveSpawner.Active == null || !WaveSpawner.Active.IsCombatActive) return;
        if (ActiveHazard == EndlessHazardKind.None) return;

        if (hero == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) { hero = p.GetComponent<PlayerHealth>(); heroMove = p.GetComponent<PlayerMovement>(); }
        }
        if (hero == null || hero.CurrentHealth <= 0) return;

        if (ActiveHazard == EndlessHazardKind.VoidMeteors)
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                spawnTimer = 4.5f;
                SpawnMeteorCluster();
            }
        }
        else if (ActiveHazard == EndlessHazardKind.GravityWells)
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                spawnTimer = 5.5f;
                SpawnGravityWell();
            }
        }
    }

    private void SpawnMeteorCluster()
    {
        Vector3 basePos = hero.transform.position;
        for (int i = 0; i < 4; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float dist = i == 0 ? Random.Range(0f, 0.7f) : Random.Range(1.8f, 4.4f);
            Vector3 spot = basePos + new Vector3(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist, 0f);
            if (WorldBounds2D.Active != null) spot = WorldBounds2D.Active.Clamp(spot, 1.2f);
            var go = new GameObject("VoidMeteorStrike");
            go.transform.position = spot;
            var strike = go.AddComponent<VoidMeteorStrike>();
            strike.Init(hero, 1.90f, 0.95f);
            meteors.Add(strike);
        }
    }

    private void SpawnGravityWell()
    {
        if (wells.Count >= 4) return;
        float ang = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(1.8f, 4.2f);
        Vector3 spot = hero.transform.position + new Vector3(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist, 0f);
        if (WorldBounds2D.Active != null) spot = WorldBounds2D.Active.Clamp(spot, 1.8f);
        var go = new GameObject("VoidGravityWell");
        go.transform.position = spot;
        var w = go.AddComponent<VoidGravityWell>();
        w.Init(2.9f, 8.5f);
        wells.Add(w);
    }

    public static Sprite GetSoftDiscSprite()
    {
        if (softDiscSprite != null) return softDiscSprite;
        const int sz = 48;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[sz * sz];
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                if (d > 1f) { px[y * sz + x] = new Color32(0, 0, 0, 0); continue; }
                float rim = d > 0.84f ? 1f : 0.34f * (1f - d * 0.35f);
                px[y * sz + x] = new Color32(255, 255, 255, (byte)(rim * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        softDiscSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return softDiscSprite;
    }

    public static void UnregisterWell(VoidGravityWell w) => wells.Remove(w);
    public static void UnregisterMeteor(VoidMeteorStrike m) => meteors.Remove(m);
}

public sealed class VoidMeteorStrike : MonoBehaviour
{
    private PlayerHealth hero;
    private float radius, delay, elapsed;
    private SpriteRenderer ringSr, fillSr;

    public void Init(PlayerHealth target, float r, float warnTime)
    {
        hero = target; radius = r; delay = warnTime;
        ringSr = gameObject.AddComponent<SpriteRenderer>();
        ringSr.sprite = SurvivorSprites.Ring();
        ringSr.color = new Color(0.84f, 0.32f, 1f, 0.85f);
        ringSr.sortingOrder = 10;
        transform.localScale = Vector3.one * (radius * 2f);

        var fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(transform, false);
        fillSr = fillGo.AddComponent<SpriteRenderer>();
        fillSr.sprite = EndlessHazardDirector.GetSoftDiscSprite();
        fillSr.color = new Color(0.76f, 0.24f, 1f, 0.28f);
        fillSr.sortingOrder = 9;
        fillGo.transform.localScale = Vector3.zero;
    }

    private void OnDestroy() => EndlessHazardDirector.UnregisterMeteor(this);

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameplayBlocked) return;
        elapsed += Time.deltaTime;
        float k = Mathf.Clamp01(elapsed / delay);
        if (fillSr != null) fillSr.transform.localScale = Vector3.one * k;
        if (elapsed >= delay)
        {
            ClassShotEffect.ShowExplosion(transform.position, radius * 0.95f, new Color(0.82f, 0.36f, 1f, 0.78f));
            CameraFollow2D.Shake(0.08f, 0.08f);
            if (hero != null && hero.CurrentHealth > 0 && Vector2.Distance(hero.FootPosition, transform.position) <= radius)
                hero.TakeDamage(1);
            Destroy(gameObject);
        }
    }
}

public sealed class VoidGravityWell : MonoBehaviour
{
    public float Radius { get; private set; }
    private float duration, elapsed;
    private SpriteRenderer sr;

    public void Init(float r, float dur)
    {
        Radius = r; duration = dur;
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = EndlessHazardDirector.GetSoftDiscSprite();
        sr.color = new Color(0.56f, 0.22f, 0.88f, 0.45f);
        sr.sortingOrder = 8;
        transform.localScale = Vector3.one * (Radius * 2f);
    }

    private void OnDestroy() => EndlessHazardDirector.UnregisterWell(this);

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameplayBlocked) return;
        elapsed += Time.deltaTime;
        transform.Rotate(0f, 0f, -45f * Time.deltaTime);
        float fade = elapsed > duration - 0.8f ? Mathf.Clamp01((duration - elapsed) / 0.8f) : Mathf.Clamp01(elapsed / 0.35f);
        if (sr != null) sr.color = new Color(0.56f, 0.22f, 0.88f, 0.45f * fade);
        if (elapsed >= duration) Destroy(gameObject);
    }
}
