using Godot;
using System;
using System.Text.Json;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private void BuildStreets(JsonElement map){
        var land=new Sculpt();using var water=new SurfaceTool();water.Begin(Godot.Mesh.PrimitiveType.Triangles);var walls=new Sculpt();
        for(int i=0;i<170;i++){
            float a=bend[i],b=bend[i+1],z=i*5;
            Vector3 A(float u,float y)=>new(a+u,y,z);
            Vector3 B(float u,float y)=>new(b+u,y,z+5);
            foreach(var (l,r) in new[]{(-75f,-25f),(0f,9f),(9f,9f+5.6f/.023f),(9f+5.6f/.023f,765f)}){
                float Y(float u)=>Mathf.Clamp((u-9)*.023f,0,5.6f)-5.6f;
                land.FlatQuad(A(l,Y(l)),A(r,Y(r)),B(r,Y(r)),B(l,Y(l)),new("#c0af93"));
            }
            void Wet(Vector3 p,float s){
                water.SetUV(new(s,25-s));water.SetNormal(Vector3.Up);water.AddVertex(p);
            }
            Wet(A(-25,-7.4f),0);Wet(A(0,-7.4f),25);Wet(B(0,-7.4f),25);
            Wet(A(-25,-7.4f),0);Wet(B(0,-7.4f),25);Wet(B(-25,-7.4f),0);
            foreach(float u in new[]{0f,-25f}){
                walls.FlatQuad(A(u,-7.5f),B(u,-7.5f),B(u,-5.59f),A(u,-5.59f),new(i%7==0?"#837966":"#979281"));
                walls.FlatQuad(A(u,-6.91f),B(u,-6.85f),B(u,-7.42f),A(u,-7.42f),new("#534f39"));
            }
        }
        Authored(land,Vector3.Zero,"#c0ad96",world,.71f,FinishKind.Concrete);
        world.AddChild(new MeshInstance3D{Mesh=water.Commit(),MaterialOverride=Mat("#447572",.25f,FinishKind.Water)});
        BuildRiverLife();
        Authored(walls,Vector3.Zero,"#b0a392",world,.74f,FinishKind.Concrete);
        var rails=new Joinery();var deck=new Joinery();
        foreach(float z in new[]{224f,601f}){
            float x=Kali(z);
            for(int i=0;i<100;i++)deck.Plank(x-26.35f+i*.28f,-5.63f,z,.275f,.18f,3.32f,z==224?"#8e6c54":"#b6aa8c");
            foreach(int s in new[]{-1,1}){
                float v=z+s*1.59f;
                for(int j=0;j<=20;j++){
                    float u=x-25.5f+j*1.3f;
                    rails.Plank(u,-5.12f,v,.081f,1.21f,.082f,"#875635");
                    if(j<20)rails.Beam(new(u,-5.42f,v),new(u+1.3f,-4.62f,v),.037f,"#704731");
                    if(j%5==0)rails.Plank(u,-6.69f,v,.32f,2.15f,.35f,"#625e53");
                }
                rails.Plank(x-12.5f,-4.54f,v,26.2f,.085f,.115f,"#986348");
                rails.Plank(x-12.5f,-5.76f,v,26.6f,.31f,.17f,"#4b483e");
            }
        }
        for(int i=0;i<850;i++){
            if(Abs(i-224)<3||Abs(i-601)<3)continue;
            foreach(float offset in new[]{.055f,-25.055f}){
                var a=new Vector3(Kali(i)+offset,-5.6f,i);
                var b=new Vector3(Kali(i+1)+offset,-5.6f,i+1);
                rails.Beam(a,a+Vector3.Up*.92f,.038f,"#7d5843",5);
                foreach(float y in new[]{.25f,.87f})rails.Beam(a+Vector3.Up*y,b+Vector3.Up*y,.029f,"#817461",5);
            }
        }
        Place(rails,"#b9a08b",world,.59f,FinishKind.Iron);
        Place(deck,"#c1a18a",world,.56f,FinishKind.Wood);
        var blind=map.GetProperty("courts").EnumerateArray().Select(i=>i.GetInt32()).ToHashSet();
        int serial=0;
        foreach(var row in map.GetProperty("roads").EnumerateArray()){
            var points=ReadPairs(row[2]);float w=row[0].GetSingle();bool asphalt=row[1].GetInt32()==1;
            bool paving=!asphalt && (blind.Contains(serial) || serial%4!=0);
            var road=new Sculpt();var sides=new Joinery();
            float height=asphalt?.046f:.024f;
            string pigment=asphalt?(w>6?"#53575a":"#645f58"):serial%3==0?"#a0876b":"#b6a98e";
            for(int j=1;j<points.Length;j++){
                Vector2 a=points[j-1],b=points[j],u=a.DirectionTo(b),n=u.Orthogonal();
                float L=a.DistanceTo(b);if(L<.02f)continue;
                int count=(int)Ceiling(L/1.55f);
                Vector3 P(float t,float x,float lift=0)=>GroundAt(a+u*t+n*x,height+lift);
                for(int k=0;k<count;k++){
                    float s=L*k/count,t=L*(k+1)/count;
                    if(k%5==0)paths.Add((a+u*s,a+u*Min(L,L*(k+5)/count),w));
                    float r=w*.5f+.018f;
                    road.FlatQuad(P(s,-r),P(s,r),P(t,r),P(t,-r),new Color(pigment).Darkened(R(0,.045f)));
                    if(!asphalt){
                        // Precast slabs or a narrow brick border in the smaller alleys.
                        float gap=Min(.012f,(t-s)*.15f);
                        if(!paving)road.FlatQuad(P(s,-r,.004f),P(s,r,.004f),P(s+gap,r,.004f),P(s+gap,-r,.004f),new("#786a54"));
                        if(serial%3==1){
                            for(int tile=0;tile<5;tile++){
                                float d=Mathf.Lerp(s,t,tile*.2f),e=Mathf.Lerp(s,t,tile*.2f+.19f);
                                road.FlatQuad(P(d,-r,.006f),P(d,-r+.14f,.006f),P(e,-r+.14f,.006f),P(e,-r,.006f),
                                    new((tile+j)%3==1?"#965b41":"#b57951"));
                            }
                        }
                    }
                    if(asphalt && w>6 && k%3==0 && (j+k)%7!=2)
                        road.FlatQuad(P(s,-.045f,.009f),P(s,.045f,.009f),P(t,.045f,.009f),P(t,-.045f,.009f),new("#d4c7a4"));
                    if((serial+k+j)%4==0){
                        float d=r*R(-.56f,.56f),wide=.21f*r;
                        if(!paving)road.FlatQuad(P(s+.07f,d-wide,.007f),P(s+.23f,d+wide,.007f),P(t,d+wide*.72f,.007f),P(t-.06f,d-wide*.71f,.007f),
                            new Color(pigment).Darkened(.16f));
                    }
                    if(asphalt){
                        // Gravel carried in at the outer wheel track and a
                        // crumbling shoulder along the unkerbed side.
                        float Width(float q)=>.105f+.068f*Sin(q*3.12f)+.051f*Cos(q*1.71f)+.13f*(1+Sin(q*.87f));
                        for(int part=0;part<4;part++){
                            float sa=Mathf.Lerp(s,t,part*.25f),sb=Mathf.Lerp(s,t,(part+1)*.25f);
                            road.FlatQuad(P(sa,-r,.008f),P(sa,-r+Width(sa),.008f),
                                P(sb,-r+Width(sb),.008f),P(sb,-r,.008f),new("#9b8462"));
                        }
                        if((k+serial+j)%5==1 && t-s>.62f){
                            float d=r*.52f*Sin(k+serial);
                            for(int m=0;m<11;m++){
                                Vector3 Rim(int edge){
                                    float angle=Tau*(edge%11)/11f;
                                    return P((s+t)*.5f+Cos(angle)*.39f*(t-s),d+Sin(angle)*(.34f+.087f*Sin(edge*2.43f)),.014f);
                                }
                                road.FlatTri(P((s+t)*.5f,d,.014f),Rim(m),Rim(m+1),new("#353b3c"));
                            }
                            for(int m=0;m<5;m++){
                                float v=s+(t-s)*m/5;
                                sides.Beam(P(v,d+.3f+.09f*Sin(m*7),.016f),P(v+(t-s)/5,d+.3f+.09f*Sin((m+1)*7),.016f),.012f,"#39372c",4);
                            }
                        }
                    }
                    if(w>2.2f){
                        road.FlatQuad(P(s,r-.21f,.009f),P(s,r,.009f),P(t,r,.009f),P(t,r-.21f,.009f),new("#474541"));
                        for(int m=0;m<3;m++)sides.Beam(P(s+(t-s)*m/3,r-.22f,.014f),P(s+(t-s)*m/3,r,.014f),.018f,"#89806c",4);
                    }
                }
                // Match the twelve sides of the buffered road ends in the survey.
                void EndCap(float at){
                    float r=w/2+.026f;
                    for(int m=0;m<12;m++)
                        road.FlatTri(P(at,0,.002f),P(at+r*Cos(m*Tau/12),r*Sin(m*Tau/12),.002f),
                            P(at+r*Cos((m+1)*Tau/12),r*Sin((m+1)*Tau/12),.002f),new(pigment));
                }
                EndCap(0);
                if(j==points.Length-1)EndCap(L);
                if(j==1 && blind.Contains(serial)){
                    var entrance=Group("MulutGang",P(Min(.6f,L*.5f),0));
                    entrance.Rotation=new(0,Atan2(-u.X,-u.Y),0);
                    var sign=new Joinery();
                    foreach(int side in new[]{-1,1})
                        sign.Plank(side*(w*.5f-.044f),1.45f,0,.069f,2.9f,.069f,"#6a614a");
                    sign.Plank(0,2.67f,0,w,.32f,.069f,"#285651");
                    Sign(entrance,"GANG BUNTU",new(0,2.67f,.041f),.128f);
                    Place(sign,"#c8c6ae",entrance,.55f,FinishKind.Iron);
                }
                if(asphalt && w>3.4f){
                    float edge=-w*.46f;
                    for(int wire=0;wire<3;wire++){
                        Vector3 Tip(float v)=>P(L*v,edge+.09f*wire,5.74f-.19f*wire-Min(.41f,L*.028f)*Sin(v*PI));
                        for(int m=0;m<5;m++)sides.Beam(Tip(m/5f),Tip((m+1)/5f),.017f,"#34322d",4);
                    }
                }
                if(asphalt && w>3.4f && j%3==1){
                    float r=-w*.46f;
                    var pole=P(0,r);var other=P(L,r);
                    sides.Beam(pole,pole+Vector3.Up*6.3f,.093f,"#796f62",7);
                    sides.Beam(pole+Vector3.Up*5.9f,P(0,r+1.08f,6.08f),.041f,"#574e47");
                    sides.Plank(pole.X,pole.Y+2.4f,pole.Z,.27f,.43f,.27f,"#696e63");
                    if(pole.Y< -3.5f){
                        for(int tick=0;tick<=20;tick++){
                            sides.Plank(pole.X,pole.Y+.10f*tick,pole.Z,.203f,.043f,.203f,
                                tick%5==0?"#b63723":"#e0dfbb");
                        }
                        Sign(world,"200",pole+new Vector3(0,2,.115f),.09f);
                    }
                    sides.Beam(other,other+Vector3.Up*6,.075f,"#716854",6);
                }
            }
            if(road.Triangles>0)Authored(road,Vector3.Zero,"#ddd4c5",world,.7f,asphalt?FinishKind.Asphalt:paving?FinishKind.Paver:FinishKind.Concrete);
            Place(sides,"#b9ab95",world,.58f,FinishKind.Iron);serial++;
        }
        var plants=new Joinery();var stems=new Joinery();var beds=new Joinery();var soil=new Joinery();var drums=new Joinery();
        int kaYardIndex=0;
        foreach(var y in map.GetProperty("yards").EnumerateArray()){
            int kaYard=kaYardIndex++;
            var v=ReadPairs(y);if(v.Length<3)continue;
            var tris=Geometry2D.TriangulatePolygon(v);
            float largest=0;var c=v[0];
            for(int j=0;j<tris.Length;j+=3){
                var a=v[tris[j]];var b=v[tris[j+1]];var d=v[tris[j+2]];
                float area=Abs((b-a).Cross(d-a))*.5f;
                soil.Shape.FlatTri(GroundAt(a,.057f),GroundAt(b,.057f),GroundAt(d,.057f),new("#705939"));
                if(area>largest){largest=area;c=(a+b+d)/3;}
            }
            if(KADensityYard(kaYard,v))continue;
            // A narrow joint remains paved. Place props inside the
            // inscribed clearance of each separate court, never at the
            // centroid of a concave gap or across the neighbour's wall.
            float room=RimDistance(v,c);
            if(largest<.08f || room<.16f)continue;
            if(room>.46f && largest>1.4f){
                if(v.Length%3==0){
                    var pad=GroundAt(c,.06f);
                    beds.Plank(c.X,pad.Y+.12f,c.Y,.61f,.24f,.61f,"#957e5f");
                    Spin(drums,pad+Vector3.Up*.24f,"#407f89",(.27f,0),(.34f,.13f),(.34f,1.02f),(.25f,1.12f),(0,1.14f));
                    continue;
                }
                if(v.Length%3==1){
                    var basePoint=GroundAt(c,.06f);
                    for(int j=0;j<3;j++)
                        beds.Plank(c.X,basePoint.Y+.117f+.234f*j,c.Y,.62f,.208f,.49f,j==1?"#867354":"#ac7c46");
                    continue;
                }
            }
            var pt=GroundAt(c);float h=Min(R(.74f,4.4f),room*4);
            stems.Beam(pt,pt+Vector3.Up*h,.078f,"#776147",7);
            for(int k=0;k<11;k++){
                float a=k*2.4f;
                var top=pt+Vector3.Up*(h-R(0,.28f)*h);
                plants.Shape.Leaf(top,top+new Vector3(Cos(a),R(-.52f,.63f),Sin(a))*Min(room*.9f,1.5f),Min(.32f,room*.6f),new(k%2==0?"#537047":"#899252"));
            }
        }
        Place(beds,"#c1aa8e",world,.61f,FinishKind.Concrete);
        Place(soil,"#886849",world,.61f,FinishKind.Soil);
        Place(drums,"#7d928d",world,.67f,FinishKind.Iron);
        AdjacentKampung();
        Place(plants,"#b7c783",world,.42f,FinishKind.Leaf);Place(stems,"#a58d6f",world,.52f,FinishKind.Wood);
    }
}
