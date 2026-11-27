using UnityEngine;
[DisallowMultipleComponent]
public class PlayerFacing : MonoBehaviour
{
    public Vector2 Direction { get; private set; } = Vector2.right;
    private float attackLookUntil;
    public void SetMovement(Vector2 direction)
    {
        if(Time.time>=attackLookUntil && direction.sqrMagnitude>.01f)Direction=direction.normalized;
    }
    public void SetAttack(Vector2 direction)
    {
        if(direction.sqrMagnitude<.0001f)return;
        Direction=direction.normalized; attackLookUntil=Time.time+.45f;
    }
    // Compatibility only; movement direction never restricts auto targeting.
    public bool InFront(Vector2 offset) => offset.sqrMagnitude<.0001f || Vector2.Dot(Direction,offset.normalized)>=.34f;
}
