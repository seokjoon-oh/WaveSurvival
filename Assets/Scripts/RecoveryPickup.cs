using UnityEngine;

public class RecoveryPickup : MonoBehaviour
{
    private FieldRecovery source;
    private PlayerHealth player;
    private FieldPowerupKind kind = FieldPowerupKind.Heal;
    private float age;
    private bool consumed;
    private Transform picture;
    private static Sprite square;

    public void Initialize(FieldRecovery owner, PlayerHealth target, FieldPowerupKind powerupKind = FieldPowerupKind.Heal)
    {
        source = owner; player = target; kind = powerupKind;
        if (square == null)
            square = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), Vector2.one * .5f, Texture2D.whiteTexture.width);
        picture = new GameObject("Pickup Visual").transform; picture.SetParent(transform, false);

        Color rim, tile, glyph = Color.white;
        switch (kind)
        {
            case FieldPowerupKind.Magnet:
                rim = new Color(.05f, .10f, .24f); tile = new Color(.16f, .46f, .92f);
                Piece("Rim", new Vector2(.68f, .68f), rim, 20);
                Piece("Tile", new Vector2(.56f, .56f), tile, 21);
                Piece("ULeft", new Vector2(.10f, .34f), glyph, 22, new Vector2(-.12f, .02f));
                Piece("URight", new Vector2(.10f, .34f), glyph, 22, new Vector2(.12f, .02f));
                Piece("UBottom", new Vector2(.34f, .10f), glyph, 22, new Vector2(0f, -.12f));
                break;
            case FieldPowerupKind.Stopwatch:
                rim = new Color(.04f, .16f, .22f); tile = new Color(.22f, .76f, .92f);
                Piece("Rim", new Vector2(.68f, .68f), rim, 20);
                Piece("Tile", new Vector2(.56f, .56f), tile, 21);
                Piece("HandV", new Vector2(.08f, .22f), glyph, 22, new Vector2(0f, .07f));
                Piece("HandH", new Vector2(.18f, .08f), glyph, 22, new Vector2(.06f, 0f));
                break;
            case FieldPowerupKind.Frenzy:
                rim = new Color(.18f, .05f, .26f); tile = new Color(.65f, .24f, .92f);
                Piece("Rim", new Vector2(.68f, .68f), rim, 20);
                Piece("Tile", new Vector2(.56f, .56f), tile, 21);
                Piece("BoltTop", new Vector2(.12f, .24f), new Color(1f, .92f, .35f), 22, new Vector2(-.05f, .08f));
                Piece("BoltBot", new Vector2(.12f, .24f), new Color(1f, .92f, .35f), 22, new Vector2(.05f, -.08f));
                break;
            case FieldPowerupKind.Nuke:
                rim = new Color(.26f, .08f, .03f); tile = new Color(.95f, .42f, .12f);
                Piece("Rim", new Vector2(.72f, .72f), rim, 20);
                Piece("Tile", new Vector2(.58f, .58f), tile, 21);
                Piece("Core", new Vector2(.24f, .24f), new Color(1f, .95f, .55f), 22);
                break;
            default:
                Piece("Dark Rim", new Vector2(.65f, .65f), new Color(.035f, .12f, .08f), 20);
                Piece("Green Tile", new Vector2(.55f, .55f), new Color(.12f, .63f, .36f), 21);
                Piece("Cross Vertical", new Vector2(.12f, .36f), Color.white, 22);
                Piece("Cross Horizontal", new Vector2(.36f, .12f), Color.white, 22);
                break;
        }
    }

    private void Piece(string name, Vector2 scale, Color color, int order, Vector2 offset = default)
    {
        var go = new GameObject(name); go.transform.SetParent(picture, false);
        go.transform.localScale = new Vector3(scale.x, scale.y, 1);
        go.transform.localPosition = offset;
        var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = square; sr.color = color; sr.sortingOrder = order;
    }

    private void Update()
    {
        var gm = GameManager.Instance;
        if (consumed) return;
        if (player == null || player.CurrentHealth <= 0 || (gm != null && gm.IsGameOver)) { Destroy(gameObject); return; }
        if (gm != null && gm.IsGameplayBlocked) return;
        age += Time.deltaTime;
        if (age >= FieldRecovery.Lifetime) { Destroy(gameObject); return; }
        picture.localPosition = Vector3.up * (.1f + Mathf.Sin(age * 3.5f) * .05f);

        if (Vector2.Distance(transform.position, player.transform.position) > .85f ||
            !TerrainCollision.ClearSegment(transform.position, player.transform.position, .12f)) return;

        if (kind == FieldPowerupKind.Heal)
        {
            if (player.CurrentHealth >= player.MaxHealth) return;
            int before = player.CurrentHealth; player.Heal(1);
            if (player.CurrentHealth <= before) return;
            KnightRecoveryEffect.Show(player.transform, player.CurrentHealth - before, "회복");
        }
        else if (kind == FieldPowerupKind.Magnet)
        {
            var xp = PlayerExperience.Active;
            if (xp != null) ExperienceGem.AttractAll(xp);
            KnightRecoveryEffect.Show(player.transform, 1, "자석 흡수!");
            ClassShotEffect.ShowExplosion(player.transform.position, 2.8f, new Color(.25f, .65f, 1f, .85f));
        }
        else if (kind == FieldPowerupKind.Stopwatch)
        {
            FieldPowerupState.TriggerFreeze(4.0f);
            KnightRecoveryEffect.Show(player.transform, 4, "시간 정지!");
            ClassShotEffect.ShowExplosion(player.transform.position, 4.0f, new Color(.45f, .92f, 1f, .85f));
        }
        else if (kind == FieldPowerupKind.Frenzy)
        {
            FieldPowerupState.TriggerFrenzy(5.0f);
            KnightRecoveryEffect.Show(player.transform, 5, "광폭 가속!");
            ClassShotEffect.ShowExplosion(player.transform.position, 2.4f, new Color(.78f, .35f, 1f, .9f));
        }
        else if (kind == FieldPowerupKind.Nuke)
        {
            var snapshot = EnemyChase.Live.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                var foe = snapshot[i];
                if (foe == null || !foe.IsAlive) continue;
                int dmg = foe.IsBoss ? Mathf.Max(100, foe.MaxHealth / 20) : Mathf.Max(200, foe.MaxHealth / 2);
                foe.TakeDamage(dmg, 0, DamageVisualKind.Skill);
            }
            CameraFollow2D.Shake(0.20f, 0.22f);
            ClassShotEffect.ShowExplosion(player.transform.position, 9.0f, new Color(1f, .52f, .15f, .95f));
            KnightRecoveryEffect.Show(player.transform, 1, "균열 폭발!");
        }

        consumed = true;
        if (source != null) source.Forget(this);
        Destroy(gameObject);
    }

    private void OnDestroy() { if (source != null) source.Forget(this); }
}
