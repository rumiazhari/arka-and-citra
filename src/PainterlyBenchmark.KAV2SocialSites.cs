using System.Collections.Generic;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    partial void KAV2CollectSocialWash(System.Collections.Generic.List<Godot.Vector2> taps)
    {
        foreach(var seed in KAV2SocialSites.Values)
            if(seed.Kind==KADensityKind.Wash)taps.Add(seed.P);
    }
    partial void KAV2DescribeWashDischarge(List<(int Id,Godot.Vector2 P,Godot.Vector2 Out,bool Open)> source)
    {
        // The published outlet is a world point, not a vector, and is
        // independent of whether its visual kit is currently streamed.
        foreach(var c in kav2Courts.Values)if(c.Seed.Kind==KADensityKind.Wash)
            source.Add((c.Id,c.Seed.P,c.At(.40f,.21f),KAV2ActiveTap(c.Id)));
        foreach(var entry in KADensitySites){
            var q=entry.Value;if(q.Kind!=KADensityKind.Wash || kav2Courts.ContainsKey(entry.Key))continue;
            if(KAV2BridgeSeed(entry.Key) is {} s){source.Add((entry.Key,s.P,s.At(.55f,-.389f),false));continue;}
            var f=q.P.DirectionTo(q.Toward);source.Add((entry.Key,q.P,q.P+q.Radius*(-.25f*f.Orthogonal()+.41f*f),false));
        }
    }
    // Additional pocket discs and their walkable approach on the fictional game survey.
    // No real addresses: these 45 sites complement the original landmark courts.
    private static readonly Dictionary<int,KADensitySeed> KAV2SocialSites=new(){
        [12232]=new(new(-46.323f,16.230f),new(-46.046f,13.545f),1.70f,KADensityKind.Wash), // RW 01
        [11718]=new(new(-31.248f,74.264f),new(-29.681f,70.739f),1.70f,KADensityKind.Produce), // RW 01
        [12656]=new(new(-134.411f,72.250f),new(-133.454f,74.692f),1.49f,KADensityKind.Sit), // RW 01
        [16578]=new(new(218.313f,68.458f),new(214.508f,68.181f),1.70f,KADensityKind.Repair), // RW 01
        [12625]=new(new(-106.233f,64.213f),new(-103.650f,64.176f),1.70f,KADensityKind.Read), // RW 01
        [11389]=new(new(-39.661f,166.928f),new(-40.017f,169.736f),1.70f,KADensityKind.Wash), // RW 02
        [13179]=new(new(-182.985f,142.795f),new(-181.116f,140.069f),1.68f,KADensityKind.Produce), // RW 02
        [11012]=new(new(100.931f,156.613f),new(101.784f,154.221f),1.46f,KADensityKind.Sit), // RW 02
        [10812]=new(new(140.168f,136.121f),new(142.586f,135.518f),1.48f,KADensityKind.Repair), // RW 02
        [10637]=new(new(266.058f,115.163f),new(266.805f,112.620f),1.67f,KADensityKind.Wash), // RW 02
        [8694]=new(new(-131.764f,276.102f),new(-134.208f,275.609f),1.70f,KADensityKind.Wash), // RW 03
        [14502]=new(new(-264.956f,282.533f),new(-263.664f,284.698f),1.56f,KADensityKind.Produce), // RW 03
        [8787]=new(new(-131.640f,219.841f),new(-128.889f,220.485f),1.70f,KADensityKind.Sit), // RW 03
        [14162]=new(new(-171.361f,240.414f),new(-171.278f,243.175f),1.70f,KADensityKind.Read), // RW 03
        [13619]=new(new(-234.092f,197.379f),new(-236.140f,198.556f),1.55f,KADensityKind.Repair), // RW 03
        [17458]=new(new(178.618f,368.932f),new(180.727f,370.478f),1.70f,KADensityKind.Wash), // RW 04
        [9202]=new(new(35.843f,289.937f),new(31.893f,289.465f),1.70f,KADensityKind.Produce), // RW 04
        [9816]=new(new(265.135f,339.268f),new(264.591f,342.334f),1.70f,KADensityKind.Sit), // RW 04
        [13859]=new(new(-193.248f,291.443f),new(-193.866f,294.088f),1.69f,KADensityKind.Repair), // RW 04
        [14567]=new(new(-130.041f,369.086f),new(-129.616f,371.498f),1.70f,KADensityKind.Read), // RW 04
        [17716]=new(new(241.883f,410.176f),new(242.937f,407.822f),1.69f,KADensityKind.Wash), // RW 05
        [14724]=new(new(-229.131f,417.088f),new(-226.580f,417.080f),1.59f,KADensityKind.Produce), // RW 05
        [8099]=new(new(-26.075f,405.114f),new(-24.249f,403.776f),1.33f,KADensityKind.Sit), // RW 05
        [7557]=new(new(54.631f,452.747f),new(52.402f,452.183f),1.41f,KADensityKind.Repair), // RW 05
        [14983]=new(new(-126.058f,413.039f),new(-128.294f,410.897f),1.70f,KADensityKind.Wash), // RW 05
        [5486]=new(new(203.886f,556.483f),new(206.302f,557.387f),1.70f,KADensityKind.Wash), // RW 06
        [15345]=new(new(-134.992f,521.807f),new(-132.537f,522.482f),1.66f,KADensityKind.Produce), // RW 06
        [6005]=new(new(187.888f,509.787f),new(188.149f,512.057f),1.55f,KADensityKind.Sit), // RW 06
        [7131]=new(new(90.314f,505.053f),new(90.660f,502.377f),1.70f,KADensityKind.Read), // RW 06
        [5434]=new(new(264.883f,516.114f),new(264.633f,518.786f),1.54f,KADensityKind.Repair), // RW 06
        [1833]=new(new(-290.091f,617.453f),new(-292.535f,616.545f),1.70f,KADensityKind.Wash), // RW 07
        [5598]=new(new(175.151f,619.328f),new(173.291f,620.856f),1.42f,KADensityKind.Produce), // RW 07
        [1679]=new(new(-172.834f,596.088f),new(-175.149f,596.949f),1.56f,KADensityKind.Sit), // RW 07
        [4630]=new(new(80.577f,645.430f),new(80.936f,647.947f),1.63f,KADensityKind.Repair), // RW 07
        [4221]=new(new(4.047f,633.258f),new(4.754f,630.692f),1.67f,KADensityKind.Read), // RW 07
        [2158]=new(new(-228.478f,699.078f),new(-227.370f,696.668f),1.70f,KADensityKind.Wash), // RW 08
        [3384]=new(new(57.508f,750.465f),new(56.605f,752.863f),1.59f,KADensityKind.Produce), // RW 08
        [3448]=new(new(6.156f,740.124f),new(5.409f,742.661f),1.66f,KADensityKind.Sit), // RW 08
        [17987]=new(new(197.008f,729.487f),new(196.630f,731.956f),1.45f,KADensityKind.Repair), // RW 08
        [17803]=new(new(219.385f,750.206f),new(218.523f,752.672f),1.70f,KADensityKind.Wash), // RW 08
        [2512]=new(new(-170.242f,814.651f),new(-167.889f,815.420f),1.70f,KADensityKind.Wash), // RW 09
        [2713]=new(new(-17.601f,837.672f),new(-19.158f,839.423f),1.59f,KADensityKind.Produce), // RW 09
        [18230]=new(new(128.105f,811.810f),new(128.704f,808.529f),1.49f,KADensityKind.Sit), // RW 09
        [18503]=new(new(50.180f,828.474f),new(52.952f,828.794f),1.70f,KADensityKind.Read), // RW 09
        [18436]=new(new(178.202f,768.231f),new(178.728f,764.229f),1.70f,KADensityKind.Repair), // RW 09
    };
}
