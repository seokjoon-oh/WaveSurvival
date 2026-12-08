using UnityEngine;

// Unarmed body plus exactly one separately rotating representative weapon.
[DisallowMultipleComponent]
public class ClassWeaponVisual : MonoBehaviour
{
    [SerializeField] private SpriteRenderer bodyRenderer;
    private SpriteRenderer held;
    private SpriteRenderer transcendentAura;
    private SpriteRenderer[] genesisOrbs;
    private SpriteRenderer silhouetteOutline;
    private SurvivorClassKind activeHeroKind;
    private int currentDir8 = 1; // 0=S, 1=SE, 2=E, 3=NE, 4=N, 5=NW, 6=W, 7=SW
    private float animTimer;
    private PlayerAutoAttack attack;
    private PlayerFacing facing;
    private Vector3 restPosition, restScale, previousPosition, shadowBaseScale;
    private Transform groundShadow;
    private float recoil, walkPhase, dustCooldown, tipFlashTimer, monkLunge;
    private Vector2 recoilDirection, monkLungeDir;
    private int swingParity;
    private SpriteRenderer tipFlash;
    private static Sprite flashDotSprite;
    private bool configured;
    private EquippedWeapon displayed;
    public void Configure(SurvivorClassKind selected)
    {
        if(bodyRenderer==null)
        {
            var body=transform.Find("Visual/Body");
            bodyRenderer=body!=null?body.GetComponent<SpriteRenderer>():GetComponent<SpriteRenderer>();
        }
        ExpeditionArt.Player(transform,selected);
        var hp = GetComponent<PlayerHealth>();
        if (hp != null) hp.ConfigureHitbox(selected);
        attack=GetComponent<PlayerAutoAttack>();
        facing=GetComponent<PlayerFacing>();
        if(facing==null)facing=gameObject.AddComponent<PlayerFacing>();
        if(held==null)
        {
            var go=new GameObject("Representative Held Weapon");go.transform.SetParent(transform,false);
            held=go.AddComponent<SpriteRenderer>();held.sortingOrder=17;
            if(bodyRenderer!=null)held.sortingLayerID=bodyRenderer.sortingLayerID;
        }
        var oldHb = transform.Find("Hitbox Ring");
        if (oldHb != null) Destroy(oldHb.gameObject);
        var oldInd = transform.Find("Hitbox Indicator");
        if (oldInd != null) Destroy(oldInd.gameObject);
        if (silhouetteOutline == null && bodyRenderer != null)
        {
            var ol = new GameObject("Silhouette Outline");
            ol.transform.SetParent(bodyRenderer.transform, false);
            ol.transform.localPosition = Vector3.zero;
            ol.transform.localRotation = Quaternion.identity;
            ol.transform.localScale = Vector3.one;
            silhouetteOutline = ol.AddComponent<SpriteRenderer>();
            silhouetteOutline.sortingLayerID = bodyRenderer.sortingLayerID;
            silhouetteOutline.sortingOrder = bodyRenderer.sortingOrder - 1;
            silhouetteOutline.color = new Color(0.35f, 0.95f, 1f, 0.88f);
        }
        if (silhouetteOutline != null)
        {
            silhouetteOutline.enabled = CombatFeedbackFX.ShowHitbox;
            silhouetteOutline.sprite = ExpeditionArt.HeroOutlineFrame(selected, 1, false, 0);
        }
        if (transcendentAura == null)
        {
            var au = new GameObject("Transcendent Aura");
            au.transform.SetParent(transform, false);
            au.transform.localScale = Vector3.one * 1.48f;
            transcendentAura = au.AddComponent<SpriteRenderer>();
            transcendentAura.sprite = SurvivorSprites.Ring();
            transcendentAura.color = new Color(1f, 0.84f, 0.28f, 0.55f);
            transcendentAura.sortingOrder = 13;
            transcendentAura.enabled = false;
        }
        held.enabled=true; displayed=null;configured=true;
        activeHeroKind = selected;
        currentDir8 = 1;
        animTimer = 0f;
        if (bodyRenderer != null)
        {
            restPosition = bodyRenderer.transform.localPosition;
            restScale = bodyRenderer.transform.localScale;
            bodyRenderer.flipX = false;
        }
        groundShadow = DynamicMotionFX.AttachShadow(transform, 0.92f, 0.34f, -0.58f, 11);
        if (groundShadow != null) shadowBaseScale = groundShadow.localScale;
        previousPosition=transform.position;RefreshHeld();
    }
    public void SetSlot(int index,int choice,int style,float size) { RefreshHeld(); }
    public void SetSlot(int index,SurvivorClassKind kind,int choice,int style,float size) { RefreshHeld(); }
    public void SetBuild(int choice) { RefreshHeld(); }
    public void SetSwordStyle(int style) { RefreshHeld(); }
    public void SetSize(float size) { RefreshHeld(); }
    public void Fire(Vector2 direction){FireSlot(0,direction);}
    public void TriggerMonkLunge(Vector2 direction)
    {
        if (!configured) return;
        monkLunge = 0.095f;
        monkLungeDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
        if (facing != null) facing.SetAttack(monkLungeDir);
    }

    public void FireSlot(int index,Vector2 direction)
    {
        if(!configured||attack==null||index!=attack.RepresentativeSlot)return;
        facing.SetAttack(direction);
        recoil = .13f;
        recoilDirection = direction.normalized;
        swingParity = 1 - swingParity;
        if (activeHeroKind != SurvivorClassKind.Knight && activeHeroKind != SurvivorClassKind.Monk)
        {
            if (tipFlash == null)
            {
                var fg = new GameObject("Weapon Tip Flash");
                fg.transform.SetParent(transform, false);
                tipFlash = fg.AddComponent<SpriteRenderer>();
                tipFlash.sprite = GetFlashDotSprite();
                tipFlash.sortingOrder = 18;
            }
            tipFlashTimer = 0.065f;
            tipFlash.enabled = true;
        }
    }
    private void RefreshHeld()
    {
        if(!configured||attack==null||held==null)return;
        if (silhouetteOutline != null) silhouetteOutline.enabled = CombatFeedbackFX.ShowHitbox;
        var w = attack.WeaponAt(attack.RepresentativeSlot);
        bool showFloating = w != null && (w.Evolved || activeHeroKind == SurvivorClassKind.Gunner);
        held.enabled = showFloating;
        bool hasGenesis = attack.HasGenesisWeapon;
        if (transcendentAura != null)
        {
            bool hasTrans = attack.HasAnyTranscendent || attack.IsBasicMasteryAwakened;
            transcendentAura.enabled = hasTrans;
            if (hasTrans)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(Time.time * (hasGenesis ? 3.2f : 4f));
                transcendentAura.transform.Rotate(0f, 0f, (hasGenesis ? 55f : 90f) * Time.deltaTime);
                transcendentAura.transform.localScale = Vector3.one * (hasGenesis ? 1.56f + p * 0.10f : 1.42f + p * 0.14f);
                transcendentAura.color = hasGenesis
                    ? Color.Lerp(new Color(0.55f, 0.94f, 1f, 0.38f + p * 0.16f), new Color(0.92f, 0.68f, 1f, 0.38f + p * 0.16f), p)
                    : new Color(1f, 0.84f, 0.28f, 0.42f + p * 0.25f);
            }
        }
        UpdateGenesisOrbs(hasGenesis);
        if (!showFloating) { displayed = null; return; }
        var targetHeld = w.DisplaySprite;
        if (displayed != w || held.sprite != targetHeld)
        {
            displayed = w;
            held.sprite = targetHeld;
        }
        // Display size stays readable while actual attack size grows without an upgrade cap.
        if (w.Transcendent)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
            held.color = Color.Lerp(new Color(1f, 0.94f, 0.72f), Color.white, pulse);
        }
        else if (w.Evolved)
            held.color = Color.white;
        else
            held.color = w.Definition.Tint;
    }

    private void UpdateGenesisOrbs(bool active)
    {
        if (!active)
        {
            if (genesisOrbs != null)
                for (int i = 0; i < genesisOrbs.Length; i++)
                    if (genesisOrbs[i] != null) genesisOrbs[i].enabled = false;
            return;
        }
        if (genesisOrbs == null)
        {
            genesisOrbs = new SpriteRenderer[4];
            SurvivorClassKind[] kinds = { SurvivorClassKind.Knight, SurvivorClassKind.Gunner, SurvivorClassKind.Archer, SurvivorClassKind.Mage };
            Color[] tints =
            {
                new Color(1f, 0.92f, 0.52f, 0.80f),   // Knight: Radiant Gold
                new Color(1f, 0.46f, 0.32f, 0.80f),   // Gunner: Crimson Ember
                new Color(0.45f, 1f, 0.86f, 0.80f),   // Archer: Astral Emerald
                new Color(0.84f, 0.54f, 1f, 0.80f),   // Mage: Arcane Violet
            };
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("Genesis Orbit " + i);
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                var def = WeaponDatabase.Get(kinds[i], 0);
                sr.sprite = def != null ? def.Sprite : SurvivorSprites.Ring();
                sr.color = tints[i];
                sr.sortingOrder = 14;
                go.transform.localScale = Vector3.one * 0.48f;
                genesisOrbs[i] = sr;
            }
        }
        float baseAngle = Time.time * 1.05f;
        float radius = 1.08f;
        for (int i = 0; i < 4; i++)
        {
            var sr = genesisOrbs[i];
            if (sr == null) continue;
            sr.enabled = true;
            float ang = baseAngle + i * (Mathf.PI * 0.5f);
            float bob = Mathf.Sin(Time.time * 3.2f + i * 1.57f) * 0.06f;
            sr.transform.localPosition = new Vector3(Mathf.Cos(ang) * radius, Mathf.Sin(ang) * radius + bob, 0f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg - 45f);
        }
    }
    private static Vector2 GlovePoint(SurvivorClassKind kind)
    {
        if(kind==SurvivorClassKind.Archer)return new Vector2(.68f,.45f);
        if(kind==SurvivorClassKind.Mage)return new Vector2(.66f,.47f);
        if(kind==SurvivorClassKind.Knight)return new Vector2(.635f,.495f);
        return new Vector2(.68f,.485f);
    }
    private static Vector3 SpritePoint(SpriteRenderer renderer,Vector2 point)
    {
        var sprite=renderer.sprite;
        Vector3 local=new Vector3((point.x*sprite.rect.width-sprite.pivot.x)/sprite.pixelsPerUnit,
            (point.y*sprite.rect.height-sprite.pivot.y)/sprite.pixelsPerUnit,0);
        if(renderer.flipX)local.x=-local.x;
        if(renderer.flipY)local.y=-local.y;
        return local;
    }
    private void LateUpdate()
    {
        if(!configured||bodyRenderer==null)return;
        RefreshHeld();
        var gm=GameManager.Instance;
        bool blocked=gm!=null && gm.IsGameplayBlocked;
        if(blocked)previousPosition=transform.position;
        Vector2 aim = facing.Direction;
        Vector3 moveDelta = transform.position - previousPosition;
        bool moving = moveDelta.sqrMagnitude > 0.000001f;
        previousPosition = transform.position;

        // Pick exact 1 of 8 facing directions from movement (or aim when standing still).
        Vector2 dirVec = moving ? new Vector2(moveDelta.x, moveDelta.y) : aim;
        if (dirVec.sqrMagnitude > 0.0001f)
        {
            float deg = Mathf.Atan2(dirVec.y, dirVec.x) * Mathf.Rad2Deg;
            float shifted = Mathf.Repeat(deg + 90f + 22.5f, 360f);
            currentDir8 = Mathf.FloorToInt(shifted / 45f) % 8;
        }

        if (!blocked)
        {
            animTimer += Time.deltaTime * (moving ? 12.5f : 5.5f);
            recoil = Mathf.Max(0f, recoil - Time.deltaTime);
            monkLunge = Mathf.Max(0f, monkLunge - Time.deltaTime);
            tipFlashTimer = Mathf.Max(0f, tipFlashTimer - Time.deltaTime);
        }

        bodyRenderer.flipX = false;
        int frameIdx = Mathf.FloorToInt(animTimer);
        var heroSp = ExpeditionArt.HeroFrame(activeHeroKind, currentDir8, moving, frameIdx);
        if (heroSp != null && bodyRenderer.sprite != heroSp) bodyRenderer.sprite = heroSp;
        if (silhouetteOutline != null && silhouetteOutline.enabled)
        {
            var olSp = ExpeditionArt.HeroOutlineFrame(activeHeroKind, currentDir8, moving, frameIdx);
            if (olSp != null && silhouetteOutline.sprite != olSp) silhouetteOutline.sprite = olSp;
        }

        if (bodyRenderer.transform != transform)
        {
            float rk = recoil / 0.13f;
            float lk = monkLunge / 0.095f;
            Vector3 offset = -(Vector3)recoilDirection * rk * 0.055f + (Vector3)monkLungeDir * lk * 0.13f;
            bodyRenderer.transform.localPosition = restPosition + offset;
            bodyRenderer.transform.localRotation = Quaternion.identity;
            if (restScale.sqrMagnitude > 0.0001f)
            {
                float sx = 1f + lk * 0.075f - rk * 0.03f;
                float sy = 1f - lk * 0.065f + rk * 0.025f;
                bodyRenderer.transform.localScale = new Vector3(restScale.x * sx, restScale.y * sy, restScale.z);
            }
        }
        if (tipFlash != null)
        {
            if (tipFlashTimer > 0f && !blocked)
            {
                float fk = tipFlashTimer / 0.065f;
                Color fc = activeHeroKind == SurvivorClassKind.Mage ? new Color(0.76f, 0.56f, 1f, 0.85f)
                    : activeHeroKind == SurvivorClassKind.Archer ? new Color(0.95f, 1f, 0.82f, 0.72f)
                    : new Color(1f, 0.78f, 0.32f, 0.90f);
                fc.a *= fk * Mathf.Max(0.25f, CombatFeedbackFX.EffectAlpha);
                tipFlash.color = fc;
                tipFlash.transform.position = bodyRenderer.transform.position + (Vector3)aim * 0.62f;
                float fsz = (activeHeroKind == SurvivorClassKind.Gunner ? 0.34f : 0.28f) * (0.7f + 0.5f * fk);
                tipFlash.transform.localScale = Vector3.one * fsz;
                tipFlash.enabled = true;
            }
            else tipFlash.enabled = false;
        }
        if (groundShadow != null && shadowBaseScale.sqrMagnitude > 0.0001f)
            groundShadow.localScale = shadowBaseScale;

        if (held == null || displayed == null) return;
        bool left = aim.x < -0.05f;
        Vector3 hand = bodyRenderer.transform.position + new Vector3(left ? -0.34f : 0.34f, -0.05f, 0f);
        float kickDist = activeHeroKind == SurvivorClassKind.Gunner ? 0.11f : 0.085f;
        held.transform.position = hand + (Vector3)aim * (0.24f - (recoil / 0.13f) * kickDist);
        Vector3 scale=transform.lossyScale;
        float size=displayed.Kind==SurvivorClassKind.Gunner?.72f:.90f;
        held.transform.localScale=new Vector3(size/Mathf.Max(.001f,Mathf.Abs(scale.x)),size/Mathf.Max(.001f,Mathf.Abs(scale.y)),1);
        // Bow's firing axis is perpendicular to the bow's long axis.
        float spriteAngle=displayed.Definition.SpriteAngle;
        held.flipY=left;
        float swingArc = (activeHeroKind == SurvivorClassKind.Knight && recoil > 0f)
            ? ((swingParity == 0 ? 1f : -1f) * 44f * (recoil / 0.13f))
            : (activeHeroKind == SurvivorClassKind.Mage && recoil > 0f ? (left ? -14f : 14f) * (recoil / 0.13f) : 0f);
        held.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg-(left?-spriteAngle:spriteAngle)+swingArc);
        if(displayed.Definition.AlignGrip &&
            held.sprite!=null && bodyRenderer.sprite!=null)
        {
            Vector3 glove=bodyRenderer.transform.TransformPoint(SpritePoint(bodyRenderer,GlovePoint(attack.CurrentClass)));
            Vector3 gripOffset=held.transform.TransformVector(SpritePoint(held,displayed.Definition.Grip));
            // Recompute after rotation/scale/mirroring. Body recoil and bob already move the glove.
            held.transform.position=glove-gripOffset;
        }
        held.sortingOrder=aim.y>.35f?14:17;
    }

    private static Sprite GetFlashDotSprite()
    {
        if (flashDotSprite != null) return flashDotSprite;
        const int sz = 16;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var px = new Color32[sz * sz];
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Clamp01(1f - d);
                px[y * sz + x] = d <= 1f ? new Color32(255, 255, 255, (byte)(a * a * 255f)) : new Color32(0, 0, 0, 0);
            }
        tex.SetPixels32(px); tex.Apply();
        flashDotSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);
        return flashDotSprite;
    }
}
