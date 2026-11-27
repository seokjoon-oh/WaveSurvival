using System.Collections.Generic;
using UnityEngine;

// Explicit sweeps are needed because the existing motors move Transform, not Rigidbody2D.
public static class TerrainCollision
{
    private static Rect Expanded(Rect r,float pad) => new Rect(r.xMin-pad,r.yMin-pad,r.width+2*pad,r.height+2*pad);
    public static bool IsFree(Vector2 point,float radius)
    {
        var b=WorldBounds2D.Active;
        if(b!=null)
        {
            var arena=ArenaFloorVisual.Active;
            Vector2 min=arena!=null?arena.WalkMin:b.Min,max=arena!=null?arena.WalkMax:b.Max;
            if(point.x<min.x+radius||point.x>max.x-radius||point.y<min.y+radius||point.y>max.y-radius)return false;
        }
        if(ArenaFloorVisual.Active!=null) foreach(var r in ArenaFloorVisual.Active.Obstacles) if(Expanded(r,radius).Contains(point)) return false;
        return true;
    }
    public static Vector3 Move(Vector3 from,Vector3 to,float radius)
    {
        Vector2 delta=(Vector2)(to-from); float distance=delta.magnitude;
        if(distance<.00001f)return from;
        int steps=Mathf.Max(1,Mathf.CeilToInt(distance/.12f));
        Vector2 position=from, step=delta/steps;
        for(int i=0;i<steps;i++)
        {
            var next=position+step;
            if(IsFree(next,radius))position=next;
            else
            {
                next=position+new Vector2(step.x,0);if(IsFree(next,radius))position=next;
                next=position+new Vector2(0,step.y);if(IsFree(next,radius))position=next;
            }
        }
        return new Vector3(position.x,position.y,to.z);
    }
    public static bool ClearSegment(Vector2 a,Vector2 b,float radius)
    {
        if(!IsFree(a,radius)||!IsFree(b,radius))return false;
        if(ArenaFloorVisual.Active==null)return true;
        foreach(var raw in ArenaFloorVisual.Active.Obstacles)
        {
            var r=Expanded(raw,radius);var d=b-a;float enter=0,exit=1;
            if(Slab(a.x,d.x,r.xMin,r.xMax,ref enter,ref exit)&&Slab(a.y,d.y,r.yMin,r.yMax,ref enter,ref exit)) return false;
        }
        return true;
    }
    private static bool Slab(float origin,float direction,float min,float max,ref float enter,ref float exit)
    {
        if(Mathf.Abs(direction)<.000001f)return origin>=min&&origin<=max;
        float a=(min-origin)/direction,b=(max-origin)/direction;
        if(a>b){float tmp=a;a=b;b=tmp;}enter=Mathf.Max(enter,a);exit=Mathf.Min(exit,b);return enter<=exit;
    }
    // Visibility graph around expanded rectangle corners; cached by each enemy for 0.4 s.
    public static Vector2 NextWaypoint(Vector2 from,Vector2 target,float radius)
    {
        if(!IsFree(target,radius))
        {
            Vector2 original=target;bool found=false;
            for(int ring=1;ring<=3 && !found;ring++)for(int k=0;k<16;k++)
            {
                float a=k*Mathf.PI*2/16;var candidate=original+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*ring*.6f;
                if(IsFree(candidate,radius)){target=candidate;found=true;break;}
            }
            if(!found)return from;
        }
        if(ClearSegment(from,target,radius))return target;
        var nodes=new List<Vector2>{from,target};
        if(ArenaFloorVisual.Active!=null)foreach(var raw in ArenaFloorVisual.Active.Obstacles)
        {
            Rect r=Expanded(raw,radius+.10f);
            var corners=new[]{new Vector2(r.xMin,r.yMin),new Vector2(r.xMin,r.yMax),new Vector2(r.xMax,r.yMin),new Vector2(r.xMax,r.yMax)};
            foreach(var c in corners)if(IsFree(c,radius))nodes.Add(c);
        }
        int n=nodes.Count;var cost=new float[n];var previous=new int[n];var used=new bool[n];
        for(int i=0;i<n;i++){cost[i]=float.PositiveInfinity;previous[i]=-1;}cost[0]=0;
        for(int k=0;k<n;k++)
        {
            int u=-1;for(int i=0;i<n;i++)if(!used[i]&&(u<0||cost[i]<cost[u]))u=i;
            if(u<0||float.IsPositiveInfinity(cost[u]))break;if(u==1)break;used[u]=true;
            for(int v=0;v<n;v++)if(!used[v]&&v!=u&&ClearSegment(nodes[u],nodes[v],radius))
            {float value=cost[u]+Vector2.Distance(nodes[u],nodes[v]);if(value<cost[v]){cost[v]=value;previous[v]=u;}}
        }
        if(previous[1]<0)return from;
        int node=1;while(previous[node]>0)node=previous[node];return nodes[node];
    }
}

