using Godot;
using System;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // The administrative boundary runs down the street. Show the opposite
    // frontage beyond it without adding those houses to the resident count.
    private void AdjacentKampung(){
        var mass=new Joinery();var trim=new Joinery();var cap=new Joinery();var metal=new Joinery();
        int id=0;
        void Row(Vector2 start,Vector2 end,Vector2 back){
            int plots=Math.Max(1,(int)(start.DistanceTo(end)/6.4f));
            for(int i=0;i<plots;i++,id++){
                var a=start.Lerp(end,i/(float)plots);var b=start.Lerp(end,(i+1f)/plots);
                float depth=R(6,10),y=Min(Grade(a),Grade(b))-.32f;
                float first=y+R(3.38f,3.81f);
                float top=first+rng.Next(3)*2.85f;
                Vector3 P(float t,float level,float d=0){
                    var p=a.Lerp(b,t)+back*d;
                    return new(p.X,level,p.Y);
                }
                var paint=new Color(Plaster[(id*5+id/7)%Plaster.Length]);
                var tile=new Color(RoofTiles[id%RoofTiles.Length]);
                bool lean=id%5 is 0 or 2;
                mass.Shape.FlatQuad(P(0,y),P(1,y),P(1,first),P(0,first),paint);
                if(top>first){
                    var upper=new Color(Plaster[(id/3+5)%Plaster.Length]);
                    mass.Shape.FlatQuad(P(0,first),P(1,first),P(1,top),P(0,top),upper);
                    trim.Beam(P(0,first),P(1,first),.09f,"#745f4a",4);
                }
                if(lean)metal.Shape.FlatQuad(P(0,top),P(1,top),P(1,top+.72f,depth),P(0,top+.72f,depth),new("#908779"));
                mass.Shape.FlatQuad(P(0,y),P(1,y),P(1,y,depth),P(0,y,depth),paint);
                foreach(int s in new[]{0,1}){
                    mass.Shape.FlatQuad(P(s,y),P(s,y,depth),P(s,top,depth),P(s,top),paint);
                    if(lean){
                        mass.Shape.FlatTri(P(s,top),P(s,top,depth),P(s,top+.72f,depth),paint);
                        continue;
                    }
                    mass.Shape.FlatTri(P(s,top),P(s,top,depth),P(s,top+1,depth*.5f),paint);
                    cap.Shape.FlatQuad(P(0,top,s*depth),P(1,top,s*depth),P(1,top+1,depth*.5f),P(0,top+1,depth*.5f),tile);
                }
                float door=id%3==0?.21f:id%3==1?.5f:.79f;
                trim.Shape.FlatQuad(P(door-.105f,y,-.04f),P(door+.105f,y,-.04f),
                    P(door+.105f,y+2.56f,-.04f),P(door-.105f,y+2.56f,-.04f),new("#554134"));
                for(float f=y+1.27f;f+1.1f<top;f+=2.85f){
                    foreach(float c in new[]{.21f,.5f,.79f}){
                        if(f<first && c==door)continue;
                        trim.Shape.FlatQuad(P(c-.095f,f,-.04f),P(c+.095f,f,-.04f),P(c+.095f,f+1,-.04f),P(c-.095f,f+1,-.04f),new("#394846"));
                        for(int j=0;j<4;j++)
                            trim.Beam(P(c-.095f,f+j*.25f,-.08f),P(c+.095f,f+j*.25f,-.08f),.025f,"#968574",4);
                    }
                }
                float left=Max(.02f,door-.37f),right=Min(.98f,door+.37f);
                float reach=.52f+.12f*(id%4);
                metal.Shape.FlatQuad(P(left,y+3),P(right,y+3),P(right,y+2.76f,-reach),
                    P(left,y+2.76f,-reach),new(Awnings[id%6]));
            }
        }
        Row(new(eastLimit+.34f,0),new(eastLimit+.34f,850),Vector2.Right);
        for(int i=0;i<170;i++)Row(new(bend[i]-75.5f,i*5),new(bend[i+1]-75.5f,i*5+5),Vector2.Left);
        foreach(int z in new[]{0,850}){
            var away=z==0?Vector2.Up:Vector2.Down;
            float bank=Kali(z);
            for(int row=0;row<3;row++){
                float edge=z+away.Y*(.6f+row*11);
                Row(new(bank+.35f,edge),new(eastLimit+1,edge),away);
                Row(new(bank-76,edge),new(bank-25.35f,edge),away);
            }
            // Carry the same water surface past the cut at each end.
            using var river=new SurfaceTool();
            river.Begin(Godot.Mesh.PrimitiveType.Triangles);
            foreach(var v in new[]{(0,0),(25,0),(25,115),(0,0),(25,115),(0,115)}){
                river.SetNormal(Vector3.Up);river.SetUV(new(v.Item1,25-v.Item1));
                river.AddVertex(new(bank-25+v.Item1,-7.4f,z+away.Y*v.Item2));
            }
            world.AddChild(new MeshInstance3D{Mesh=river.Commit(),MaterialOverride=Mat("#447572",.25f,FinishKind.Water)});
            foreach(float u in new[]{bank,bank-25}){
                float end=z+away.Y*115;
                mass.Shape.FlatQuad(new(u,-7.6f,z),new(u,-7.6f,end),new(u,-5.5f,end),new(u,-5.5f,z),new("#746f57"));
            }
        }
        Place(mass,"#d6cabb",world,.58f,FinishKind.Limewash);
        Place(trim,"#dbc4a6",world,.53f,FinishKind.Wood);
        Place(metal,"#a5917c",world,.48f,FinishKind.Zinc);
        Place(cap,"#d6c5b5",world,.56f,FinishKind.Clay);
    }
}
