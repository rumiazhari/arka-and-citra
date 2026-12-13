using Godot;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private const int FieldSize=1024;
    private const float Extent=64f;
    private Image skyAccess=null!;
    private ImageTexture skyMap=null!;
    private CameraAttributesPractical eye=null!;
    private float stops;
    private readonly System.Collections.Generic.List<(Lot lot,OmniLight3D lamp)> pendants=new();
    private static readonly Color SunTint=new(1,.972f,.935f); // ~6000 K, sRGB
    private static readonly Color LampTint=new("#ffce99"); // warm household LED

    // Each colour channel stores sky access for one storey. The field remains
    // independent of render visibility, including during roof cutaways.
    private void BuildSkyField(){
        var bytes=new byte[FieldSize*FieldSize*4];
        System.Array.Fill(bytes,(byte)255);
        foreach(var lot in lots){
            if(lot.Root.GetNodeOrNull<OmniLight3D>("Pendant") is {} source)pendants.Add((lot,source));
            var inverse=lot.Root.GlobalTransform.AffineInverse();
            var center=lot.Point(lot.W/2,0,-lot.D/2);
            int radius=(int)(new Vector2(lot.W,lot.D).Length()*FieldSize/Extent*.5f)+2;
            int x0=(int)((center.X/Extent+.5f)*FieldSize);
            int z0=(int)((center.Z/Extent+.5f)*FieldSize);
            bool open=lot.Id is "Warung" or "Bengkel" or "TukangKayu" or "PosRonda" or "Mushola" or "TambalBan" or "Kios";
            for(int z=Mathf.Max(0,z0-radius);z<Mathf.Min(FieldSize,z0+radius);z++)
            for(int x=Mathf.Max(0,x0-radius);x<Mathf.Min(FieldSize,x0+radius);x++){
                var q=inverse*new Vector3(((x+.5f)/FieldSize-.5f)*Extent,0,((z+.5f)/FieldSize-.5f)*Extent);
                if(q.X<=0||q.X>=lot.W||q.Z>=0||q.Z<=-lot.D)continue;
                for(int level=0;level<lot.Floors;level++){
                    bool shop=open&&level==0;
                    // Projected solid angle approximation for the door and window.
                    float axis=shop?.5f:lot.Style%3==1?.63f:.39f;
                    float dx=q.X-lot.W*axis;
                    float area=shop?lot.W*1.68f:2.86f;
                    float door=area/(area+Mathf.Pi*(q.Z*q.Z+dx*dx));
                    float window=q.X-lot.W*(axis>.5f?.25f:.75f);
                    float glass=shop?0:1.35f/(2+Mathf.Pi*(q.Z*q.Z+window*window));
                    float access=Mathf.Clamp(.086f+.84f*door+.57f*glass,.075f,1);
                    bytes[4*(z*FieldSize+x)+level]=(byte)(access*255);
                }
            }
        }
        skyAccess=Image.CreateFromData(FieldSize,FieldSize,false,Image.Format.Rgba8,bytes);
        skyMap=ImageTexture.CreateFromImage(skyAccess);
        foreach(var m in materials.Values)m.SetShaderParameter("sky_access",skyMap);
        eye=new CameraAttributesPractical{AutoExposureEnabled=false};
        camera.Attributes=eye;
    }

    private float MeterTarget(Vector3 p){
        int Index(float v)=>Mathf.Clamp((int)((v/Extent+.5f)*FieldSize),0,FieldSize-1);
        float sky=0;
        for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
            var zones=skyAccess.GetPixel(Index(p.X+x*.24f),Index(p.Z+z*.24f));
            sky+=zones[Mathf.Clamp((int)((p.Y+.1f)/Rise),0,3)]/9;
        }
        float incident=sky;
        foreach(var (lot,lamp) in pendants){
            if(!lamp.Visible)continue;
            var q=lot.Root.ToLocal(p);
            if(q.X<0||q.X>lot.W||q.Z>0||q.Z< -lot.D||q.Y>Rise-.1f)continue;
            incident+=lamp.LightEnergy*.105f/Max(1,(q+Vector3.Up*1.4f).DistanceSquaredTo(lamp.Position));
        }
        return Mathf.Clamp(-.47f*Log2(Max(.1f,incident)),0,1.18f);
    }
    private static float IntegrateStops(float current,float goal,float dt){
        float tau=goal>current?1.58f:.36f;
        return Mathf.Lerp(current,goal,1-Exp(-dt/tau));
    }

    private void Adapt(float dt,bool settle=false){
        float goal=MeterTarget(walker.Position);
        stops=settle?goal:IntegrateStops(stops,goal,dt);
        eye.ExposureMultiplier=Pow(2,stops);
    }
}
