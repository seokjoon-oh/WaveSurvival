using UnityEngine;

public class RecoveryPickup : MonoBehaviour
{
    private FieldRecovery source;
    private PlayerHealth player;
    private float age;
    private bool consumed;
    private Transform picture;
    private static Sprite square;
    public void Initialize(FieldRecovery owner,PlayerHealth target)
    {
        source=owner;player=target;
        if(square==null)square=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),Vector2.one*.5f,Texture2D.whiteTexture.width);
        picture=new GameObject("Recovery Cross").transform;picture.SetParent(transform,false);
        Piece("Dark Rim",new Vector2(.65f,.65f),new Color(.035f,.12f,.08f),20);
        Piece("Green Tile",new Vector2(.55f,.55f),new Color(.12f,.63f,.36f),21);
        Piece("Cross Vertical",new Vector2(.12f,.36f),Color.white,22);
        Piece("Cross Horizontal",new Vector2(.36f,.12f),Color.white,22);
    }
    private void Piece(string name,Vector2 scale,Color color,int order)
    {
        var go=new GameObject(name);go.transform.SetParent(picture,false);go.transform.localScale=new Vector3(scale.x,scale.y,1);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=square;sr.color=color;sr.sortingOrder=order;
    }
    private void Update()
    {
        var gm=GameManager.Instance;
        if(consumed)return;
        if(player==null || player.CurrentHealth<=0 || (gm!=null && gm.IsGameOver)){Destroy(gameObject);return;}
        if(gm!=null && gm.IsGameplayBlocked)return;
        age+=Time.deltaTime;
        if(age>=FieldRecovery.Lifetime){Destroy(gameObject);return;}
        picture.localPosition=Vector3.up*(.1f+Mathf.Sin(age*3f)*.045f);
        if(player.CurrentHealth>=player.MaxHealth || Vector2.Distance(transform.position,player.transform.position)>.7f ||
            !TerrainCollision.ClearSegment(transform.position,player.transform.position,.12f))return;
        int before=player.CurrentHealth;player.Heal(1);
        if(player.CurrentHealth<=before)return;
        consumed=true;
        KnightRecoveryEffect.Show(player.transform,player.CurrentHealth-before,"회복");
        if(source!=null)source.Forget(this);
        Destroy(gameObject);
    }
    private void OnDestroy(){if(source!=null)source.Forget(this);}
}
