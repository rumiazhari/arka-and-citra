using Godot;
using System;
using System.Text.Json;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private const float KAFirstBridge=224f,KASecondBridge=601f,KABridgeDeckWidth=3.32f;
    // The two surveyed crossings, then one wherever a main street used to stop
    // dead at the water, so nobody on the west bank is cut off.
    private static readonly float[] KAJembatan=[KAFirstBridge,KASecondBridge,112f,353f,477f,715f];
    private static float KAJarakJembatan(float z){float d=9999;foreach(float b in KAJembatan)d=Min(d,Abs(z-b));return d;}
    // A tall painted gate at both ends: a bridge has to be seen from down the lane.
    private void KAGapura(Joinery besi,float z){
        foreach(bool timur in new[]{true,false}){
            float x=Kali(z)+(timur?-.30f:-24.70f),muka=timur?1:-1;
            foreach(float s in new[]{-1.72f,1.72f}){
                besi.Beam(new(x,-5.7f,z+s),new(x,-2.32f,z+s),.062f,"#c9a13b",7);
                besi.Beam(new(x,-3.2f,z+s),new(x,-2.72f,z+s*.72f),.03f,"#c9a13b",5);
            }
            besi.Plank(x,-2.55f,z,.06f,.46f,3.36f,"#1f5a4c");besi.Plank(x,-2.29f,z,.10f,.05f,3.62f,"#c9a13b");
            // Leftover independence-day bunting, strung out over the water.
            for(int i=0;i<18;i++){
                float t=i/18f,u=x-muka*t*12,y=-2.36f-1.5f*Sin(t*PI*.5f);
                foreach(float s in new[]{-1.66f,1.66f}){
                    besi.Beam(new(u,y,z+s),new(x-muka*(t+1/18f)*12,-2.36f-1.5f*Sin((t+1/18f)*PI*.5f),z+s),.008f,"#4a4338",3);
                    besi.Shape.FlatTri(new(u,y,z+s),new(u-muka*.24f,y-.03f,z+s),new(u-muka*.12f,y-.27f,z+s),new(i%2==0?"#b3392c":"#e9e2cf"));
                    besi.Shape.FlatTri(new(u-muka*.24f,y-.03f,z+s),new(u,y,z+s),new(u-muka*.12f,y-.27f,z+s),new(i%2==0?"#b3392c":"#e9e2cf"));
                }
            }
            foreach(bool luar in new[]{true,false}){
                var papan=Group("GapuraJembatan",new(x+muka*(luar?.045f:-.045f),-2.55f,z),world);papan.RotateY(muka*(luar?1:-1)*PI/2);
                Sign(papan,timur==luar?"KE KAMPUNG SEBERANG":"KE PASAR",Vector3.Zero,.21f);
            }
        }
    }
    private void BuildStreets(JsonElement map){
        var land=new Sculpt();using var water=new SurfaceTool();water.Begin(Godot.Mesh.PrimitiveType.Triangles);var walls=new Sculpt();
        for(int i=0;i<170;i++){
            float a=bend[i],b=bend[i+1],z=i*5;
            Vector3 A(float u,float y)=>new(a+u,y,z);
            Vector3 B(float u,float y)=>new(b+u,y,z+5);
            foreach(var (l,r) in new[]{(-75f,-25f),(0f,9f),(9f,9f+5.6f/.023f),(9f+5.6f/.023f,765f)}){
                float Y(float u)=>Mathf.Clamp((u-9)*.023f,0,5.6f)-5.6f;
                land.FlatQuad(A(l,Y(l)),A(r,Y(r)),B(r,Y(r)),B(l,Y(l)),new("#8d7352"));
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
        Authored(land,Vector3.Zero,"#8a7050",world,.71f,FinishKind.Soil);
        world.AddChild(new MeshInstance3D{Mesh=water.Commit(),MaterialOverride=Mat("#447572",.25f,FinishKind.Water)});
        BuildRiverLife();
        Authored(walls,Vector3.Zero,"#b0a392",world,.74f,FinishKind.Concrete);
        var rails=new Joinery();var deck=new Joinery();
        foreach(float z in KAJembatan){
            float x=Kali(z);
            deck.Shape.BridgeDeck=z==KAFirstBridge||z==KASecondBridge?new(x,z):null;
            for(int i=0;i<100;i++){
                bool north=z==KAFirstBridge;
                // Short runs of boards repaired together; no uniformly spaced
                // stripe or animation. Use the existing 100 plank shapes.
                int group=i/3;int batch=(group*group*7+group*11+(north?7:13))%29;
                string timber=batch<4?north?"#a39779":"#b8ac93":
                    batch>=26?north?"#806a52":"#9b9279":north?"#92775d":"#aca187";
                deck.Plank(x-26.35f+i*.28f,-5.63f,z,.275f,.18f,KABridgeDeckWidth,timber);
            }
            deck.Shape.BridgeDeck=null;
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
        foreach(float z in KAJembatan)KAGapura(rails,z);
        for(int i=0;i<850;i++){
            if(KAJarakJembatan(i)<3)continue;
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
        var streetWorks=BeginKAStreetWorks(map);
        var lanes=new System.Collections.Generic.List<(int Id,Vector2[] P,float W)>();
        int serial=0;
        foreach(var row in map.GetProperty("roads").EnumerateArray()){
            var points=ReadPairs(row[2]);float w=row[0].GetSingle();bool asphalt=row[1].GetInt32()==1;
            bool paving=!asphalt && (blind.Contains(serial) || serial%4!=0);
            var road=new Sculpt();var sides=new Joinery();
            float height=asphalt?.046f:.024f;
            string pigment=asphalt?(w>6?"#53575a":"#645f58"):KaPavingTint(serial,w,blind.Contains(serial));
            if(!asphalt)lanes.Add((serial,points,w));
            for(int j=1;j<points.Length;j++){
                Vector2 a=points[j-1],b=points[j],u=a.DirectionTo(b),n=u.Orthogonal();
                float L=a.DistanceTo(b);if(L<.02f)continue;
                int count=(int)Ceiling(L/1.55f);
                Vector3 P(float t,float x,float lift=0)=>GroundAt(a+u*t+n*x,height+lift);
                road.Lane=(a,n,w*.5f+.018f);
                for(int k=0;k<count;k++){
                    float s=L*k/count,t=L*(k+1)/count;
                    if(k%5==0){var ruas=(a+u*s,a+u*Min(L,L*(k+5)/count),w);paths.Add(ruas);if(asphalt)aspalRuas.Add((ruas.Item1,ruas.Item2));}
                    float r=w*.5f+.018f;
                    road.FlatQuad(P(s,-r),P(s,r),P(t,r),P(t,-r),new Color(pigment).Darkened(R(0,.045f)));
                    if(asphalt && w>6 && k%3==0 && (j+k)%7!=2)
                        road.FlatQuad(P(s,-.045f,.009f),P(s,.045f,.009f),P(t,.045f,.009f),P(t,-.045f,.009f),new((k*7+j*3)%5<2?"#a79c84":"#5e5a53"));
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
                                P(sb,-r+Width(sb),.008f),P(sb,-r,.008f),new("#6f573a"));
                        }
                        // One occasional longitudinal resurfacing scar near an
                        // outer wheel track, not a circular "pothole" stamp every
                        // fifth panel down the camera's centreline.
                        int scar=KaPattern(serial*71+j,k);
                        if(scar%33==4 && t-s>.82f){
                            float d=(scar%2==0?-1:1)*(.27f+.08f*((scar/7)%4)/4)*w;
                            float len=t-s;
                            road.FlatQuad(P(s+.08f*len,d-.064f,.010f),P(s+.22f*len,d+.067f,.010f),
                                P(s+.68f*len,d+.10f,.010f),P(s+.78f*len,d-.018f,.010f),new("#535756"));
                            road.FlatTri(P(s+.69f*len,d+.095f,.010f),P(s+.93f*len,d+.053f,.010f),
                                P(s+.77f*len,d-.019f,.010f),new("#535756"));
                        }
                    }
                    if(asphalt && w>2.2f){
                        road.FlatQuad(P(s,r-.21f,.009f),P(s,r,.009f),P(t,r,.009f),P(t,r-.21f,.009f),new("#474541"));
                        for(int m=0;m<3;m++)sides.Beam(P(s+(t-s)*m/3,r-.22f,.014f),P(s+(t-s)*m/3,r,.014f),.018f,"#89806c",4);
                    }
                }
                // Match the twelve sides of the buffered road ends in the survey.
                void EndCap(float at){
                    float r=w/2+.026f;
                    // The joint between two stretches is mid-carriageway.
                    road.Lane=(a+u*at,Vector2.Zero,w*.5f);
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
                    for(int wire=0;wire<7;wire++){
                        Vector3 Tip(float v)=>P(L*v,edge+.06f*wire+.05f*Sin(v*9+wire*2.1f),5.78f-.15f*wire-Min(.75f,L*(.022f+.017f*((serial+wire*3)%4)))*Sin(v*PI));
                        for(int m=0;m<5;m++)sides.Beam(Tip(m/5f),Tip((m+1)/5f),wire%3==0?.024f:.014f,"#1f1d1b",3);
                    }
                }
                if(asphalt && w>3.4f && j%3==1){
                    float r=-w*.46f;
                    var pole=P(0,r);var other=P(L,r);
                    sides.Beam(pole,pole+Vector3.Up*6.3f,.093f,"#796f62",7);
                    sides.Beam(pole+Vector3.Up*5.9f,P(0,r+1.08f,6.08f),.041f,"#574e47");
                    sides.Plank(pole.X,pole.Y+2.4f,pole.Z,.27f,.43f,.27f,"#696e63");
                    KumuhTiang(sides,pole,serial+j);
                    LuTiang(pole,new(-u.X,0,-u.Y),serial*31+j,world);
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
        BuildKAAprons(streetWorks,map);
        KaBuildStreetThresholds(streetWorks);
        KaBuildShoulders(streetWorks);
        var plants=new Joinery();var stems=new Joinery();var beds=new Joinery();var soil=new Joinery();var drums=new Joinery();
        var apronsByYard=streetWorks.Aprons.ToDictionary(q=>q.Yard);
        int kaYardIndex=0;
        foreach(var y in map.GetProperty("yards").EnumerateArray()){
            int kaYard=kaYardIndex++;
            var v=ReadPairs(y);if(v.Length<3)continue;
            var tris=Geometry2D.TriangulatePolygon(v);
            float largest=0;var c=v[0];
            for(int j=0;j<tris.Length;j+=3){
                var a=v[tris[j]];var b=v[tris[j+1]];var d=v[tris[j+2]];
                float area=Abs((b-a).Cross(d-a))*.5f;
                soil.Shape.FlatTri(GroundAt(a,.057f),GroundAt(b,.057f),GroundAt(d,.057f),new("#5d452a"));
                if(area>largest){largest=area;c=(a+b+d)/3;}
            }
            if(KADensityYard(kaYard,v))continue;
            // A narrow joint remains paved. Place props inside the
            // inscribed clearance of each separate court, never at the
            // centroid of a concave gap or across the neighbour's wall.
            float room=RimDistance(v,c);
            if(largest<.08f || room<.16f)continue;
            int oldProp=room>.46f&&largest>1.4f?v.Length%3:2;
            float crown=1.5f;
            if(apronsByYard.TryGetValue(kaYard,out var rebuilt) &&
               !KaPlaceExistingInfill(streetWorks,kaYard,v,tris,rebuilt,oldProp,ref c,ref room,out crown)){
                // Preserve random state for other yards and existing actors.
                if(oldProp==2){R(.74f,4.4f);for(int k=0;k<11;k++){R(0,.28f);R(-.52f,.63f);}}
                continue;
            }
            if(TkIsiDi(c)!=null || TkDekat(c,.3f)>0){
                // A room stands here now; keep the random sequence.
                if(oldProp==2){R(.74f,4.4f);for(int k=0;k<11;k++){R(0,.28f);R(-.52f,.63f);}}
                continue;
            }
            if(oldProp!=2){
                if(oldProp==0){
                    var pad=GroundAt(c,.06f);
                    beds.Plank(c.X,pad.Y+.12f,c.Y,.61f,.24f,.61f,"#957e5f");
                    Spin(drums,pad+Vector3.Up*.24f,"#407f89",(.27f,0),(.34f,.13f),(.34f,1.02f),(.25f,1.12f),(0,1.14f));
                    continue;
                }
                if(oldProp==1){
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
                plants.Shape.Leaf(top,top+new Vector3(Cos(a),R(-.52f,.63f),Sin(a))*Min(room*.9f,crown),Min(.32f,Min(room,crown)*.6f),new(k%2==0?"#537047":"#899252"));
            }
        }
        // At this point every actual social yard has either registered or
        // failed its survey check. Build receivers from accepted tap geometry
        // (not every prospective seed) before committing the road-sector meshes.
        KaCollectAcceptedWash(streetWorks,map);
        foreach(var l in lanes)BuildKALaneSpine(streetWorks,l.Id,l.P,l.W,blind.Contains(l.Id));
        EndKAStreetWorks(streetWorks,map);
        GD.Print($"KAV2SETBACK original_clear={kaOldClear} relocated={kaOldShift} no_fit={kaOldNoFit}");
        Place(beds,"#c1aa8e",world,.61f,FinishKind.Concrete);
        Place(soil,"#886849",world,.61f,FinishKind.Soil);
        Place(drums,"#7d928d",world,.67f,FinishKind.Iron);
        AdjacentKampung();
        Place(plants,"#b7c783",world,.42f,FinishKind.Leaf);Place(stems,"#a58d6f",world,.52f,FinishKind.Wood);
    }
}
