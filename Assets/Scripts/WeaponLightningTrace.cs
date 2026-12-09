using UnityEngine;

public sealed class WeaponLightningTrace : MonoBehaviour
{
    private static Material material;
    private LineRenderer line;
    private float age;

    public static void Show(Vector3 from, Vector3 to)
    {
        var trace = ObjectPool.RentLightningTrace();
        if (trace == null)
        {
            trace = new GameObject("Chain Lightning").AddComponent<WeaponLightningTrace>();
            trace.line = trace.gameObject.AddComponent<LineRenderer>();
            if (material == null) { var shader = Shader.Find("Sprites/Default"); if (shader != null) material = new Material(shader); }
            if (material != null) trace.line.sharedMaterial = material;
            trace.line.useWorldSpace = true;
            trace.line.positionCount = 5;
            trace.line.startWidth = .075f;
            trace.line.endWidth = .025f;
            trace.line.sortingOrder = 24;
        }
        trace.age = 0f;
        var l = trace.line;
        Vector3 dir = to - from;
        Vector3 side = Vector3.Cross(dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.right, Vector3.forward) * .14f;
        for (int i = 0; i < 5; i++)
            l.SetPosition(i, Vector3.Lerp(from, to, i / 4f) + (i == 0 || i == 4 ? Vector3.zero : side * (i % 2 == 0 ? -1f : 1f)));
        l.startColor = new Color(.70f, .94f, 1f, 1f);
        l.endColor = new Color(.35f, .68f, 1f, 1f);
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameplayBlocked) return;
        age += Time.deltaTime;
        float alpha = Mathf.Clamp01(1f - age / .18f);
        line.startColor = new Color(.65f, .9f, 1f, alpha);
        line.endColor = new Color(.3f, .6f, 1f, alpha);
        if (age >= .18f) ObjectPool.ReleaseLightningTrace(this);
    }
}
