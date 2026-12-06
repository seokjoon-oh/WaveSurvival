using UnityEngine;

// Stage 3 (Frosthold) player status: 4 frost stacks trigger a brief 0.85s freeze + 1 shatter damage + 2s immunity.
[DisallowMultipleComponent]
public sealed class PlayerFrostStatus : MonoBehaviour
{
    public static PlayerFrostStatus Active { get; private set; }

    public const int MaxStacks = 4;
    private const float StackDecayInterval = 7.5f;
    private const float FreezeDuration = 0.85f;
    private const float ImmunityAfterFreeze = 2.0f;

    private int stacks;
    private bool showedFirstTip;
    private float decayTimer;
    private int lastAppliedFrame = -1;
    private int lastAppliedAmount;
    private float freezeUntil;
    private float immunityUntil;

    private GameObject indicatorRoot;
    private SpriteRenderer[] pipRenderers;
    private SpriteRenderer freezeAura;
    private static Sprite solidSquare;

    public static int FreezeCount { get; private set; }
    public static int Stacks => Active != null ? Active.stacks : 0;
    public static bool IsFrozen => Active != null && Time.time < Active.freezeUntil;
    public static bool IsImmune => Active != null && Time.time < Active.immunityUntil;

    public static float MoveSpeedScale
    {
        get
        {
            if (Active == null) return 1f;
            if (Time.time < Active.freezeUntil) return 0f;
            return Mathf.Max(0.75f, 1f - 0.06f * Active.stacks);
        }
    }

    // Phase 156: Each frost stack slows attack speed (+6% attack interval per stack, up to +18% at 3 stacks).
    public static float AttackIntervalScale
    {
        get
        {
            if (Active == null || Active.stacks <= 0) return 1f;
            return 1f + 0.06f * Active.stacks;
        }
    }

    public static PlayerFrostStatus Ensure(PlayerHealth hero)
    {
        if (hero == null) return Active;
        if (Active != null && Active.gameObject == hero.gameObject) return Active;
        var existing = hero.GetComponent<PlayerFrostStatus>();
        if (existing == null) existing = hero.gameObject.AddComponent<PlayerFrostStatus>();
        Active = existing;
        return existing;
    }

    public static void ResetAll()
    {
        if (Active == null) return;
        Active.stacks = 0;
        Active.showedFirstTip = false;
        Active.decayTimer = 0f;
        Active.freezeUntil = 0f;
        Active.immunityUntil = 0f;
        Active.RefreshVisuals();
    }

    public static void ApplyFrostFromDamage(PlayerHealth hero)
    {
        ApplyFrost(hero, 1);
    }

    public static void ApplyFrost(PlayerHealth hero, int amount = 1)
    {
        if (hero == null || hero.CurrentHealth <= 0 || amount <= 0) return;
        var status = Ensure(hero);
        if (status == null) return;
        if (Time.time < status.freezeUntil || Time.time < status.immunityUntil) return;
        if (status.lastAppliedFrame == Time.frameCount)
        {
            int extra = amount - status.lastAppliedAmount;
            if (extra <= 0) return;
            status.lastAppliedAmount = amount;
            amount = extra;
        }
        else
        {
            status.lastAppliedFrame = Time.frameCount;
            status.lastAppliedAmount = amount;
        }

        status.stacks = Mathf.Min(MaxStacks, status.stacks + amount);
        status.decayTimer = StackDecayInterval;
        if (!status.showedFirstTip && status.stacks < MaxStacks)
        {
            status.showedFirstTip = true;
            ExpeditionHUD.ShowAlert($"서리 {status.stacks}/4 — 이속·공속 저하 (4스택 시 빙결!)", 2.4f, new Color(1f, 0.88f, 0.32f, 1f));
        }
        ClassShotEffect.ShowHitSpark(hero.transform.position, new Color(0.55f, 0.92f, 1f, 0.95f), 0.55f);

        if (status.stacks >= MaxStacks)
        {
            status.stacks = 0;
            FreezeCount++;
            status.freezeUntil = Time.time + FreezeDuration;
            status.immunityUntil = status.freezeUntil + ImmunityAfterFreeze;
            hero.TakeDamage(1);
            CameraFollow2D.Shake(0.14f, 0.14f);
            ClassShotEffect.ShowHitSpark(hero.transform.position, new Color(0.78f, 0.98f, 1f, 1f), 1.35f);
            ExpeditionHUD.ShowAlert("서리 4스택 · 빙결!", 1.8f, new Color(1f, 0.38f, 0.48f, 1f));

            // Soft knockback on very close enemies so 0.85s freeze feels tense rather than an instant unfair dogpile.
            var live = EnemyChase.Live;
            Vector2 p = hero.transform.position;
            for (int i = 0; i < live.Count; i++)
            {
                var e = live[i];
                if (e == null || !e.IsAlive || e.IsBoss) continue;
                Vector2 delta = (Vector2)e.transform.position - p;
                float dist = delta.magnitude;
                if (dist > 0.01f && dist < 2.5f)
                {
                    Vector2 pushed = (Vector2)e.transform.position + (delta / dist) * (2.5f - dist) * 0.75f;
                    e.transform.position = TerrainCollision.Move(e.transform.position, pushed, 0.35f);
                }
            }
        }
        status.RefreshVisuals();
    }

    public static void ReduceFrost(int amount = 1)
    {
        if (Active == null || amount <= 0) return;
        if (Active.stacks <= 0) return;
        Active.stacks = Mathf.Max(0, Active.stacks - amount);
        Active.RefreshVisuals();
    }

    private void Awake()
    {
        Active = this;
        BuildVisuals();
    }

    private void OnDestroy()
    {
        if (Active == this) Active = null;
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameplayBlocked) return;

        if (stacks > 0 && Time.time >= freezeUntil)
        {
            decayTimer -= Time.deltaTime;
            if (decayTimer <= 0f)
            {
                stacks--;
                decayTimer = stacks > 0 ? StackDecayInterval : 0f;
            }
        }
        RefreshVisuals();
    }

    private static Sprite SolidSquare
    {
        get
        {
            if (solidSquare != null) return solidSquare;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            solidSquare = Sprite.Create(tex, new Rect(0, 0, 4, 4), Vector2.one * 0.5f, 4);
            return solidSquare;
        }
    }

    private void BuildVisuals()
    {
        indicatorRoot = new GameObject("FrostIndicator");
        indicatorRoot.transform.SetParent(transform, false);
        indicatorRoot.transform.localPosition = new Vector3(0f, 1.05f, 0f);

        pipRenderers = new SpriteRenderer[MaxStacks];
        float spacing = 0.24f;
        float startX = -spacing * (MaxStacks - 1) * 0.5f;
        for (int i = 0; i < MaxStacks; i++)
        {
            var pip = new GameObject("FrostPip_" + i);
            pip.transform.SetParent(indicatorRoot.transform, false);
            pip.transform.localPosition = new Vector3(startX + i * spacing, 0f, 0f);
            pip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            pip.transform.localScale = new Vector3(0.14f, 0.14f, 1f);
            var sr = pip.AddComponent<SpriteRenderer>();
            sr.sprite = SolidSquare;
            sr.sortingOrder = 25;
            pipRenderers[i] = sr;
        }

        var auraGo = new GameObject("FreezeAura");
        auraGo.transform.SetParent(transform, false);
        auraGo.transform.localPosition = Vector3.zero;
        auraGo.transform.localScale = Vector3.one * 1.35f;
        freezeAura = auraGo.AddComponent<SpriteRenderer>();
        freezeAura.sprite = SurvivorSprites.Ring();
        freezeAura.color = new Color(0.55f, 0.94f, 1f, 0f);
        freezeAura.sortingOrder = 24;

        indicatorRoot.SetActive(false);
    }

    private void RefreshVisuals()
    {
        if (indicatorRoot == null || pipRenderers == null) return;
        bool frozen = Time.time < freezeUntil;
        bool showPips = stacks > 0 || frozen;
        indicatorRoot.SetActive(showPips);
        if (showPips)
        {
            for (int i = 0; i < pipRenderers.Length; i++)
            {
                if (pipRenderers[i] == null) continue;
                bool filled = frozen || i < stacks;
                pipRenderers[i].color = frozen
                    ? new Color(0.85f, 0.98f, 1f, 0.98f)
                    : filled ? new Color(0.38f, 0.88f, 1f, 0.96f) : new Color(0.14f, 0.22f, 0.30f, 0.65f);
            }
        }
        if (freezeAura != null)
        {
            freezeAura.color = frozen
                ? new Color(0.62f, 0.95f, 1f, 0.72f + 0.18f * Mathf.Sin(Time.time * 18f))
                : new Color(0.62f, 0.95f, 1f, 0f);
        }
    }
}
