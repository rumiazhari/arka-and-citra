using Godot;
using System.Text.Json;
using System.Linq;
namespace ArkaAndCitra;

public sealed class Act1Survey
{
    public record Plot(string Id,float[][] Polygon,float Yaw,float Ground,float[] Entrance,int Floors,string Function,int Capacity,string Access)
    {
        public Vector2[] Footprint=>Polygon.Select(p=>new Vector2(p[0],p[1])).ToArray();
        public Vector3 Door=>Point(Entrance);
        public Vector3 Front=>new Basis(Vector3.Up,Mathf.DegToRad(Yaw)).Z;
    }
    public record Flight(string Id,float[] Top,float[] Bottom,float Width);
    public record Crossing(string Id,int X,float Width);
    public Plot[] Plots {get;init;}=[];
    public Flight[] Stairs {get;init;}=[];
    public Crossing[] Bridges {get;init;}=[];
    public float[][][] Ramps {get;init;}=[];
    public float[][] Banks {get;init;}=[];
    public float WaterY {get;init;}
    public float Datum {get;init;}
    public static Vector3 Point(float[] p)=>new(p[0],p[1],p[2]);
    public static Act1Survey Load(){
        using var stream=typeof(Act1Survey).Assembly.GetManifestResourceStream("Act1Survey")!;
        return JsonSerializer.Deserialize<Act1Survey>(stream,new JsonSerializerOptions{PropertyNameCaseInsensitive=true})!;
    }
    public float Bank(float x,int side=1){
        float u=Mathf.Clamp(x-Banks[0][0],0,Banks.Length-1);
        int i=System.Math.Min((int)u,Banks.Length-2);
        return Mathf.Lerp(Banks[i][side],Banks[i+1][side],u-i);
    }
}
