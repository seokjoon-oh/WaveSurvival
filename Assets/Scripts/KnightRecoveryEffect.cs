using TMPro;
using UnityEngine;

public class KnightRecoveryEffect : MonoBehaviour
{
    private Transform owner;
    private TMP_Text caption;
    private SpriteRenderer ring;
    private float age;
    public static void Show(Transform player, int amount, string label = "흡혈")
    {
        var obj = new GameObject("Knight Life Steal");
        var effect = obj.AddComponent<KnightRecoveryEffect>();
        effect.owner = player;
        var ringObject = new GameObject("Recovery Ring"); ringObject.transform.SetParent(obj.transform, false);
        effect.ring = ringObject.AddComponent<SpriteRenderer>();
        effect.ring.sprite = SurvivorSprites.Ring(); effect.ring.sortingOrder = 30;
        var textObject = new GameObject("Recovery Text"); textObject.transform.SetParent(obj.transform, false);
        var text = textObject.AddComponent<TextMeshPro>(); effect.caption = text;
        text.font = SurvivorUIFont.Resolve(null); text.fontSize = 3f;
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(4f, 0.7f);
        bool hideNum = amount <= 0 || string.IsNullOrEmpty(label) || label.EndsWith("!") || label.Contains("+");
        text.text = hideNum ? label : (label + (label == "방어" ? " " : " +") + amount);
        text.GetComponent<MeshRenderer>().sortingOrder = 40;
        effect.Draw();
    }
    private void Update()
    {
        var gm = GameManager.Instance;
        if (owner == null || (gm != null && gm.IsGameOver)) { Destroy(gameObject); return; }
        if (gm != null && gm.IsGameplayBlocked) return;
        age += Time.deltaTime;
        if (age >= 0.65f) { Destroy(gameObject); return; }
        Draw();
    }
    private void Draw()
    {
        if (owner == null) return;
        transform.position = owner.position;
        float t = Mathf.Clamp01(age / 0.65f);
        ring.transform.localScale = Vector3.one * Mathf.Lerp(0.65f, 1.7f, t);
        ring.color = new Color(0.3f, 1f, 0.55f, 1f - t);
        caption.transform.localPosition = Vector3.up * (0.8f + t * 0.6f);
        caption.color = new Color(0.45f, 1f, 0.65f, 1f - t);
    }
}
