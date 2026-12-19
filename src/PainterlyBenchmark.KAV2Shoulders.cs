using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private readonly record struct KaShoulderFace(Vector3 A,Vector3 B,Vector3 C);
    private readonly Dictionary<Vector2I,List<KaShoulderFace>> kaShoulderBins=new();
    private void KaShoulderTriangle(Sculpt mesh,Vector3 a,Vector3 b,Vector3 c,Color color){
        KaUpTri(mesh,a,b,c,color); // same triangles for draw and player foot support
        var lo=KaEdgeCell(new(Min(a.X,Min(b.X,c.X))-.001f,Min(a.Z,Min(b.Z,c.Z))-.001f));
        var hi=KaEdgeCell(new(Max(a.X,Max(b.X,c.X))+.001f,Max(a.Z,Max(b.Z,c.Z))+.001f));
        for(int i=lo.X;i<=hi.X;i++)for(int j=lo.Y;j<=hi.Y;j++){
            Vector2I key=new(i,j);
            if(!kaShoulderBins.TryGetValue(key,out var f))kaShoulderBins[key]=f=new();
            f.Add(new(a,b,c));
        }
    }
    private float KaShoulderFloor(Vector2 p,float floor){
        if(!kaShoulderBins.TryGetValue(KaEdgeCell(p),out var faces))return floor;
        foreach(var f in faces){
            Vector2 a=new(f.A.X,f.A.Z),ab=new(f.B.X-f.A.X,f.B.Z-f.A.Z),ac=new(f.C.X-f.A.X,f.C.Z-f.A.Z);
            float den=ab.Cross(ac);if(Abs(den)<.000006f)continue;
            var off=p-a;float u=off.Cross(ac)/den,v=ab.Cross(off)/den;
            if(u>=-.0001f && v>=-.0001f && u+v<=1.0001f)floor=Max(floor,f.A.Y+u*(f.B.Y-f.A.Y)+v*(f.C.Y-f.A.Y));
        }
        return floor;
    }
    private void KaBuildShoulders(KaStreetConstruction work){
        using var s=typeof(PainterlyBenchmark).Assembly.GetManifestResourceStream("KAShoulders")
            ??throw new InvalidOperationException("Missing market and civic street shoulders");
        using var doc=JsonDocument.Parse(s);
        int count=0,gang=0,market=0,sidefront=0;float area=0;
        foreach(var row in doc.RootElement.GetProperty("sections").EnumerateArray()){
            int h=row[0].GetInt32(),r=row[1].GetInt32(),kind=row[4].GetInt32();
            float station=row[3].GetSingle();var nodes=row[5];int n=nodes.GetArrayLength();
            if(n<3)throw new InvalidOperationException($"Short market edge {h}");
            var topMat=kind is 0 or 3?FinishKind.Concrete:FinishKind.Paver;
            var c=nodes[n/2];var mid=new Vector2(c[0].GetSingle(),c[1].GetSingle());
            var body=work.At(mid,topMat);var kerb=work.At(mid,FinishKind.Concrete);
            Color pigment=kind switch{0=>new("#b5ac98"),1=>new("#958777"),2=>new("#aa8871"),_=>new("#a7a99a")};
            var heel=new Color("#adab9b");var curb=new Color("#948f80");
            var wall=new Vector3[n];var hip=new Vector3[n];var toe=new Vector3[n];var midBand=new Vector3[n];
            for(int i=0;i<n;i++){
                var node=nodes[i];Vector2 ext=new(node[0].GetSingle(),node[1].GetSingle());
                Vector2 street=new(node[2].GetSingle(),node[3].GetSingle());float cut=node[4].GetSingle();
                // Edge bevel joins the existing asphalt; middle of each genuine
                // door retains a lowered cart opening. The nearest row of old
                // pothole decals is visually covered, not simply recoloured.
                toe[i]=GroundAt(street,.067f);
                hip[i]=GroundAt(street.Lerp(ext,kind==2?.33f:.21f),.073f+.073f*cut);
                wall[i]=GroundAt(ext,.082f+.094f*cut);
                midBand[i]=hip[i].Lerp(wall[i],kind==2?.42f:.65f);
                if(i>0){
                    float seg=new Vector2(wall[i].X-wall[i-1].X,wall[i].Z-wall[i-1].Z).Length();
                    area+=seg*((wall[i]-toe[i]).Length()+(wall[i-1]-toe[i-1]).Length())*.5f;
                }
            }
            void Shelf(Sculpt m,Vector3 a,Vector3 b,Vector3 c0,Vector3 d,Color col){
                KaShoulderTriangle(m,a,b,c0,col);KaShoulderTriangle(m,a,c0,d,col);
            }
            for(int i=1;i<n;i++){
                int a=i-1; bool door=nodes[i][4].GetSingle()<=.15f && nodes[a][4].GetSingle()<=.15f;
                kerb.Runoff=.12f;
                Shelf(kerb,toe[a],toe[i],hip[i],hip[a],door?heel:curb);
                body.Runoff=0;
                Shelf(body,hip[a],hip[i],midBand[i],midBand[a],door?pigment.Lightened(.11f):pigment);
                if(kind==2){
                    // A recognizable loading bay: running clay bricks across
                    // the outer edge; their joints turn with the tapered shoulder.
                    var p=midBand[a];var q=midBand[i];var t=wall[i];var v=wall[a];
                    Shelf(body,p,q,t,v,pigment.Darkened(.14f));
                    float len=Max((q-p).Length(),(t-v).Length());int nbrick=Math.Max(1,(int)Round(len/.34f));
                    for(int j=0;j<nbrick;j++){
                        float l=(j+.025f)/nbrick,z=(j+.965f)/nbrick;var lift=Vector3.Up*.004f;
                        KaUpQuad(body,p.Lerp(q,l)+lift,p.Lerp(q,z)+lift,v.Lerp(t,z)+lift,v.Lerp(t,l)+lift,
                            (i+j+h)%5==0?pigment.Lightened(.12f):pigment);
                    }
                }else Shelf(body,midBand[a],midBand[i],wall[i],wall[a],pigment);
                // Structural edge joints: non-uniform widths follow frontages.
                if(i>1 && i<n-1 && i%3!=1){
                    var offset=(wall[i]-wall[a]).Normalized()*.013f;var lift=Vector3.Up*.0025f;
                    KaUpQuad(body,wall[i]-offset+lift,wall[i]+lift,hip[i]+lift,hip[i]-offset+lift,pigment.Darkened(.22f));
                }
            }
            kerb.Runoff=0;body.Runoff=0;count++;
            if(r==8&&station>=616&&station<=667)gang++;
            if(r==14&&station>=176&&station<=226)market++;
            if(kind==3)sidefront++;
        }
        if(count<55 || gang<2 || market<8)throw new InvalidOperationException("Kali Anyar high street lacks enough real frontages");
        if(OS.GetCmdlineUserArgs().Contains("--cek-bahu-v2"))Callable.From(KaCheckShoulderCrossings).CallDeferred();
        GD.Print($"KAV2BAHU sections={count} gang={gang} pasar={market} sidefronts={sidefront} shoulder_m2={area:F0}");
    }
}
