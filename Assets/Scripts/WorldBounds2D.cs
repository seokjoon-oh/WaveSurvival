using UnityEngine;

[DisallowMultipleComponent]
public class WorldBounds2D : MonoBehaviour
{
    public static WorldBounds2D Active { get; private set; }
    [SerializeField] private Vector2 center = Vector2.zero;
    [SerializeField] private Vector2 size = new Vector2(60f, 40f);
    public Vector2 Center => (Vector2)transform.position + center;
    public Vector2 Size => new Vector2(Mathf.Max(1f, size.x), Mathf.Max(1f, size.y));
    public Vector2 Min => Center - Size * 0.5f;
    public Vector2 Max => Center + Size * 0.5f;

    private void OnEnable()
    {
        if (Active != null && Active != this)
        {
            Debug.LogError("WorldBounds2D: 씬에 하나만 연결하세요.", this);
            enabled = false;
            return;
        }
        Active = this;
    }
    private void OnDisable() { if (Active == this) Active = null; }

    public Vector3 Clamp(Vector3 position, float padding)
    {
        Vector2 half = Size * 0.5f;
        float x = Mathf.Max(0f, half.x - Mathf.Max(0f, padding));
        float y = Mathf.Max(0f, half.y - Mathf.Max(0f, padding));
        return new Vector3(Mathf.Clamp(position.x, Center.x - x, Center.x + x),
            Mathf.Clamp(position.y, Center.y - y, Center.y + y), position.z);
    }

    public Vector3 ClampCamera(Vector3 position, Camera camera)
    {
        float availableX = Mathf.Max(0f, Size.x * 0.5f - camera.orthographicSize * camera.aspect);
        float availableY = Mathf.Max(0f, Size.y * 0.5f - camera.orthographicSize);
        position.x = Mathf.Clamp(position.x, Center.x - availableX, Center.x + availableX);
        position.y = Mathf.Clamp(position.y, Center.y - availableY, Center.y + availableY);
        return position;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 1f, 0.6f, 1f);
        Gizmos.DrawWireCube(Center, new Vector3(Size.x, Size.y, 0f));
    }
}
