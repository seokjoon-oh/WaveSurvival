using UnityEngine;

[DisallowMultipleComponent]
public class ClassWeaponVisual : MonoBehaviour
{
    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField, Min(.1f)] private float weaponScale = .8f;
    private sealed class SlotArt
    {
        public Transform Pivot;
        public SpriteRenderer Art;
        public float Aim, Pulse, Size = 1f;
        public int Choice, SwordStyle;
        public SurvivorClassKind Kind;
    }
    private readonly SlotArt[] slots = new SlotArt[PlayerAutoAttack.MaxWeapons];
    private SurvivorClassKind kind;
    private bool configured;
    public void Configure(SurvivorClassKind selected)
    {
        kind = selected;
        if (bodyRenderer == null)
        {
            var body = transform.Find("Visual/Body");
            if (body != null) bodyRenderer = body.GetComponent<SpriteRenderer>();
        }
        if (bodyRenderer != null)
            bodyRenderer.color = kind == SurvivorClassKind.Knight ? new Color(.8f,.7f,.38f) :
                kind == SurvivorClassKind.Archer ? new Color(.35f,.75f,.4f) :
                kind == SurvivorClassKind.Mage ? new Color(.65f,.4f,.9f) : new Color(.2f,.65f,.7f);
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null) Destroy(slots[i].Pivot.gameObject);
            slots[i] = null;
        }
        ExpeditionArt.Player(transform, selected);
        configured = true; SetSlot(0, 0, 0, 1f);
    }
    public void SetSlot(int index, int choice, int style, float size) => SetSlot(index, kind, choice, style, size);
    public void SetSlot(int index, SurvivorClassKind slotKind, int choice, int style, float size)
    {
        if (!configured || index < 0 || index >= slots.Length) return;
        if (slots[index] == null)
        {
            var entry = new SlotArt();
            entry.Pivot = new GameObject("Equipped Weapon " + (index + 1)).transform;
            entry.Pivot.SetParent(transform, false);
            var child = new GameObject("Weapon Art"); child.transform.SetParent(entry.Pivot, false);
            entry.Art = child.AddComponent<SpriteRenderer>(); entry.Art.sprite = SurvivorSprites.Weapon(slotKind);
            if (bodyRenderer != null) entry.Art.sortingLayerID = bodyRenderer.sortingLayerID;
            entry.Art.sortingOrder = (bodyRenderer != null ? bodyRenderer.sortingOrder : 10) + 5 + index;
            slots[index] = entry;
        }
        var slot = slots[index]; slot.Kind = slotKind; slot.Art.sprite = SurvivorSprites.Weapon(slotKind); slot.Choice = choice; slot.SwordStyle = style; slot.Size = Mathf.Max(1f, size);
        for (int i = 0; i < slots.Length; i++) if (slots[i] != null) ApplyPose(i);
    }
    public void SetBuild(int choice) { if (slots[0] != null) SetSlot(0, choice, slots[0].SwordStyle, slots[0].Size); }
    public void SetSwordStyle(int style) { if (slots[0] != null) SetSlot(0, slots[0].Choice, style, slots[0].Size); }
    public void SetSize(float size) { if (slots[0] != null) SetSlot(0, slots[0].Choice, slots[0].SwordStyle, size); }
    public void Fire(Vector2 direction) { FireSlot(0, direction); }
    public void FireSlot(int index, Vector2 direction)
    {
        if (!configured || index < 0 || index >= slots.Length || slots[index] == null) return;
        var slot = slots[index]; slot.Aim = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        slot.Pulse = 1f; ApplyPose(index);
    }
    private void LateUpdate()
    {
        if (!configured || (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) continue;
            slots[i].Pulse = Mathf.MoveTowards(slots[i].Pulse, 0f, Time.deltaTime / .18f); ApplyPose(i);
        }
    }
    private void ApplyPose(int index)
    {
        var s = slots[index]; var kind = s.Kind;
        s.Pivot.localPosition = slots[1] != null ? new Vector3(index >= 2 ? -.30f : .08f, (index % 2 == 0 ? .24f : -.24f), 0) : Vector3.zero;
        float tilt = kind == SurvivorClassKind.Knight && s.Pulse > 0 ? Mathf.Lerp(55f, -55f, s.Pulse) : kind == SurvivorClassKind.Mage ? s.Pulse * 16f : 0;
        s.Pivot.localRotation = Quaternion.Euler(0, 0, s.Aim + tilt);
        s.Art.transform.localPosition = new Vector3(kind == SurvivorClassKind.Knight ? .8f * s.Size : .45f - s.Pulse * .12f, -.04f, 0);
        float squeeze = kind == SurvivorClassKind.Archer ? 1f - .18f * s.Pulse : 1f;
        float facing = Mathf.Cos(s.Aim * Mathf.Deg2Rad) < 0 ? -1 : 1;
        float scale = weaponScale * s.Size * (kind == SurvivorClassKind.Knight ? 2.5f : 1);
        float length = kind == SurvivorClassKind.Knight && s.SwordStyle == 2 ? 1.25f : 1;
        float width = kind == SurvivorClassKind.Knight ? (s.SwordStyle == 1 ? .65f : s.SwordStyle == 2 ? 1.3f : 1) : 1;
        var build = WeaponBuild.Get(kind, s.Choice); s.Art.color = build != null ? build.color : Color.white;
        if (kind != SurvivorClassKind.Knight && build != null)
        {
            length *= s.Choice == 2 ? 1.6f : s.Choice == 1 ? 1.15f : 1.2f;
            width *= s.Choice == 1 ? 1.35f : s.Choice == 2 ? .7f : 1.1f;
        }
        s.Art.transform.localScale = new Vector3(scale * squeeze * length, scale * facing * width, 1);
    }
    private void OnDisable() { foreach (var s in slots) if (s != null) s.Pivot.gameObject.SetActive(false); }
    private void OnEnable() { foreach (var s in slots) if (s != null) s.Pivot.gameObject.SetActive(true); }
    private void OnDestroy() { foreach (var s in slots) if (s != null) Destroy(s.Pivot.gameObject); }
}
