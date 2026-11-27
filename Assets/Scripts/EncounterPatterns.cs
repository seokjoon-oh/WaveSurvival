// Pure encounter policy shared by the motor and editor data checks.
public static class EncounterPatterns
{
    public enum Kind { Slash, Dash, Fan, Slam, Nova, Cross }
    public static Kind Choose(char role,int region,int cycle)
    {
        if(role=='F'||role=='D')return Kind.Dash;
        if(role=='E')return Kind.Fan;
        if(role=='N')return Kind.Slash;
        if(role=='H')return region==1&&cycle%2==1?Kind.Cross:Kind.Slam;
        if(role=='M')return cycle%3==0?Kind.Dash:cycle%3==1?(region==1?Kind.Cross:Kind.Slam):Kind.Fan;
        if(region==0)return cycle%6==0?Kind.Dash:cycle%6==1?Kind.Fan:cycle%6==2?Kind.Slam:cycle%6==3?Kind.Nova:cycle%6==4?Kind.Slash:Kind.Cross;
        return cycle%6==0?Kind.Dash:cycle%6==1?Kind.Cross:cycle%6==2?Kind.Nova:cycle%6==3?Kind.Fan:cycle%6==4?Kind.Slash:Kind.Slam;
    }
    public static int Repeats(char role,int region,Kind pattern,bool enraged)
    {
        if(role=='B')return pattern==Kind.Dash?(region==1?3:2)+(enraged?1:0):region==1?2:1;
        if(role=='M')return region==1?2:1;
        return region==1&&(role=='D'||role=='F'||role=='E'||role=='N')?2:1;
    }
    public static float Warning(char role,int region,Kind pattern)
    {
        if(role=='B'||role=='M')return pattern==Kind.Dash?.75f:.95f;
        if(pattern==Kind.Dash)return role=='D'?.85f:(region==1?.60f:.72f);
        return pattern==Kind.Slash?.62f:.90f;
    }
}
