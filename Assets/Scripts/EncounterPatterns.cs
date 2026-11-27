// Pure encounter policy. Dash variants have distinct, locked trajectories.
public static class EncounterPatterns
{
    public enum Kind { Slash, Dash, Fan, Slam, Nova, Cross, ReturnDash, FlankDash, Leap }
    public static bool IsDash(Kind kind) => kind==Kind.Dash||kind==Kind.ReturnDash||kind==Kind.FlankDash;
    public static Kind Choose(char role,int region,int cycle)
    {
        if(role=='U')return Kind.ReturnDash;
        if(role=='V')return Kind.FlankDash;
        if(role=='J')return Kind.Leap;
        if(role=='F'||role=='D')return Kind.Dash;
        if(role=='E')return Kind.Fan;
        if(role=='N')return Kind.Slash;
        if(role=='H')return region==1&&cycle%2==1?Kind.Cross:Kind.Slam;
        if(role=='M')return cycle%3==0?(region==1?Kind.FlankDash:Kind.Dash):cycle%3==1?(region==1?Kind.Leap:Kind.Slam):Kind.Cross;
        if(region==0)return cycle%6==0?Kind.Dash:cycle%6==1?Kind.Fan:cycle%6==2?Kind.Slam:cycle%6==3?Kind.Nova:cycle%6==4?Kind.Slash:Kind.Cross;
        return cycle%6==0?Kind.ReturnDash:cycle%6==1?Kind.Cross:cycle%6==2?Kind.Leap:cycle%6==3?Kind.FlankDash:cycle%6==4?Kind.Nova:Kind.Slam;
    }
    public static int Repeats(char role,int region,Kind pattern,bool enraged)
    {
        if(pattern==Kind.ReturnDash||pattern==Kind.FlankDash)return 2;
        if(pattern==Kind.Leap)return role=='B'&&enraged?2:1;
        if(role=='B')return pattern==Kind.Dash?(region==1?3:2)+(enraged?1:0):region==1?2:1;
        if(role=='M')return region==1?2:1;
        return region==1&&(role=='D'||role=='F'||role=='N')?2:1;
    }
    public static float Warning(char role,int region,Kind pattern)
    {
        if(pattern==Kind.Leap)return 1.0f;
        if(pattern==Kind.ReturnDash)return .75f;
        if(pattern==Kind.FlankDash)return .70f;
        if(role=='B'||role=='M')return pattern==Kind.Dash?.75f:.95f;
        if(pattern==Kind.Dash)return role=='D'?.85f:(region==1?.60f:.72f);
        return pattern==Kind.Slash?.62f:.90f;
    }
}
