using UnityEngine;

[DisallowMultipleComponent]
public class ClassWeaponVisual : MonoBehaviour
{
    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField, Min(0.1f)] private float weaponScale = 0.8f;
    private Transform pivot;
    private SpriteRenderer art;
    private SurvivorClassKind kind;
    private float aim;
    private float pulse;
    private bool configured;
    private float sizeMultiplier = 1f;
    private int swordStyle;
    private int buildChoice;
    public void SetBuild(int choice) { buildChoice = choice; if (configured) ApplyPose(); }
    public void SetSwordStyle(int style) { swordStyle = style; if (configured) ApplyPose(); }
    public void SetSize(float value) { sizeMultiplier = Mathf.Max(1f, value); if (configured) ApplyPose(); }

    public void Configure(SurvivorClassKind selected)
    {
        kind = selected; swordStyle = 0; buildChoice = 0; sizeMultiplier = 1f;
        if (bodyRenderer == null)
        {
            var body = transform.Find("Visual/Body");
            if (body != null) bodyRenderer = body.GetComponent<SpriteRenderer>();
        }
        if (pivot == null)
        {
            pivot = new GameObject("Class Weapon Pivot").transform;
            pivot.SetParent(transform, false);
            var visual = new GameObject("Weapon Art");
            visual.transform.SetParent(pivot, false);
            art = visual.AddComponent<SpriteRenderer>();
        }
        art.sprite = SurvivorSprites.Weapon(kind);
        if (bodyRenderer != null)
        {
            art.sortingLayerID = bodyRenderer.sortingLayerID;
            art.sortingOrder = bodyRenderer.sortingOrder + 5;
            bodyRenderer.color = kind == SurvivorClassKind.Knight ? new Color(0.8f, 0.7f, 0.38f) : kind == SurvivorClassKind.Archer ? new Color(0.35f, 0.75f, 0.4f) :
                kind == SurvivorClassKind.Mage ? new Color(0.65f, 0.4f, 0.9f) : new Color(0.2f, 0.65f, 0.7f);
        }
        else art.sortingOrder = 15;
        aim = 0f;
        pulse = 0f;
        configured = true;
        ApplyPose();
    }

    public void Fire(Vector2 direction)
    {
        if (!configured) return;
        aim = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        pulse = 1f;
        ApplyPose();
    }

    private void LateUpdate()
    {
        if (!configured || (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked)) return;
        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime / 0.18f);
        ApplyPose();
    }

    private void ApplyPose()
    {
        float tilt = kind == SurvivorClassKind.Knight && pulse > 0f ? Mathf.Lerp(55f, -55f, pulse) :
            kind == SurvivorClassKind.Mage ? pulse * 16f : 0f;
        pivot.localRotation = Quaternion.Euler(0f, 0f, aim + tilt);
        art.transform.localPosition = new Vector3(kind == SurvivorClassKind.Knight ? 0.8f * sizeMultiplier : 0.45f - pulse * 0.12f, -0.04f, 0f);
        float squeeze = kind == SurvivorClassKind.Archer ? 1f - 0.18f * pulse : 1f;
        float facing = Mathf.Cos(aim * Mathf.Deg2Rad) < 0f ? -1f : 1f;
        float scale = weaponScale * sizeMultiplier * (kind == SurvivorClassKind.Knight ? 2.5f : 1f);
        float length = kind == SurvivorClassKind.Knight && swordStyle == 2 ? 1.25f : 1f;
        float width = kind == SurvivorClassKind.Knight ? (swordStyle == 1 ? 0.65f : swordStyle == 2 ? 1.3f : 1f) : 1f;
        art.color = kind == SurvivorClassKind.Knight && swordStyle == 1 ? new Color(0.7f, 0.9f, 1f) :
            kind == SurvivorClassKind.Knight && swordStyle == 2 ? new Color(1f, 0.8f, 0.5f) : Color.white;
        if (kind != SurvivorClassKind.Knight && buildChoice != 0)
        {
            art.color = WeaponBuild.Get(kind, buildChoice).color;
            length *= buildChoice == 2 ? 1.6f : buildChoice == 1 ? 1.15f : 1.2f;
            width *= buildChoice == 1 ? 1.35f : buildChoice == 2 ? 0.7f : 1.1f;
        }
        art.transform.localScale = new Vector3(scale * squeeze * length, scale * facing * width, 1f);
    }

    private void OnDisable() { if (pivot != null) pivot.gameObject.SetActive(false); }
    private void OnEnable() { if (pivot != null) pivot.gameObject.SetActive(true); }
    private void OnDestroy() { if (pivot != null) Destroy(pivot.gameObject); }
}

