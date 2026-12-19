using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Use + population come from the in-game register: a rice/laundry shop
    // with listed residents still receives a domestic floor. No identities
    // or ownership claims are being assigned to real Jakarta residents.
    private static bool V2WorkingShop(Persil h)=>(h.Use is 5 or 6 && h.People==0 && h.Families==0) || V2FoodShop(h);
    private static string? V2WorkType(Persil h,Space b,int f)=>!V2WorkingShop(h)?null:(h.Use,b.Kind) switch{
        (5,"Usaha")=>"timbang-beras",(5,"GudangBeras")=>"gudang-karung",(5,"KemasBeras")=>"kemas-beras",
        (6,"Usaha")=>"terima-cucian",(6,"MesinCuci")=>"mesin-cuci",(6,"Jemur")=>"jemur-pesanan",(6,"Sortir")=>"lipat-pesanan",_=>V2FoodKind(h,b)
    };
    private static bool V2DayEquipment(Persil h,int f,Space b,Node3D node,KitRoom k,string wood,string dye){
        if(V2MakeFood(h,b,f,node,k,wood,dye))return true;
        string? kind=V2WorkType(h,b,f);if(kind==null)return false;
        float w=b.W-.075f,d=b.L-.075f;uint seed=KABaySeed(h,b,f);
        if(kind=="timbang-beras"){V2RiceCounter(k,w,d,wood,dye,seed);node.SetMeta("ka_den_groups","neraca meja;bak takar;karung sampel;sekop;kantong kertas");}
        else if(kind=="gudang-karung"){V2RiceStore(k,w,d,wood,seed);node.SetMeta("ka_den_groups","palet terangkat;karung simpan terikat;peti beras");}
        else if(kind=="kemas-beras"){V2RicePacking(k,w,d,wood);node.SetMeta("ka_den_groups","bangku kemas;kantong lipat;alat segel");}
        else if(kind=="mesin-cuci"){V2Drum(k,w,d,wood,dye);node.SetMeta("ka_den_groups","selubung kabinet;ambang bundar berlubang;tabung masuk;selang;panel kontrol");}
        else if(kind=="terima-cucian"){V2LaundryCounter(k,w,d,wood,dye);node.SetMeta("ka_den_groups","timbangan cucian;keranjang terima;rak pengambilan;bundel berikat");}
        else if(kind=="jemur-pesanan"){V2OrderRail(k,w,d,wood,seed);node.SetMeta("ka_den_groups","rel jemur;kemeja tergantung;pipa silang;kaki rak");}
        else{V2FoldCounter(k,w,d,wood,dye);node.SetMeta("ka_den_groups","meja setrika;setrika dengan pegangan;keranjang bersih;linen lipat");}
        node.SetMeta("kav2_piece",kind);return true;
    }
    private static void V2ServiceTable(KitRoom k,float x,float y,float z,float w,float d,string color){
        k.Box(x,y,z,w,.046f,d,color);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
            k.Box(x+i*w*.436f,(y-.026f)*.5f,z+j*d*.397f,Min(w*.09f,.045f),y-.026f,Min(d*.12f,.045f),color);
        foreach(int i in new[]{-1,1})k.Box(x,y-.076f,z+i*d*.396f,w*.91f,.055f,Min(d*.12f,.041f),color);
    }
    private static void V2RiceSack(KitRoom k,float x,float y,float z,float r,float h,bool open,uint seed){
        // A sewn light polypropylene bag with a mill-coloured stripe is as
        // plausible as plain burlap; a room full of brown sacks resembles waste.
        bool printed=!open && seed%3u!=0;
        Color sack=new(KATint(seed,2));sack=sack.Lerp(new Color(printed?"#dbd8c1":"#bfaa81"),printed?.91f:.75f);
        Color stripe=new(KATint(seed,4));
        string sackColor=sack.ToHtml(false);var j=k.Part(KACloth);
        Vector3 P(int i,float t,float s){
            float a=Mathf.Tau*i/12,pleat=Cos(a*3+seed%5)*.027f;
            return new(x+Cos(a)*r*(s+pleat),y+t*h,z+Sin(a)*r*.83f*(s+pleat));
        }
        (float t,float s)[] rows=open?[(0,.72f),(.15f,.93f),(.60f,1f),(.90f,.91f),(1,.95f)]:
            [(0,.72f),(.12f,.90f),(.43f,1f),(.77f,.90f),(.90f,.42f),(.94f,.20f),(1,.34f)];
        for(int i=0;i<12;i++){
            for(int t=0;t<rows.Length-1;t++){
                var a=rows[t];var b=rows[t+1];
                j.Shape.FlatQuad(P(i,a.t,a.s),P(i+1,a.t,a.s),P(i+1,b.t,b.s),P(i,b.t,b.s),
                    printed && (i==3 || i==8) && t>0 && t<4 ? stripe : i%4==1?sack.Darkened(.059f):sack);
            }
            float collar=open?.97f:.946f;float wide=open?.94f:.226f;
            j.Beam(P(i,collar,wide),P(i+1,collar,wide),.006f,open?sackColor:"#735b42",4);
            if(open){
                j.Shape.FlatQuad(P(i,1,.95f),P(i+1,1,.95f),P(i+1,.958f,.88f),P(i,.958f,.88f),sack.Lightened(.08f));
                j.Shape.Tri(P(i,.93f,.88f),P(i+1,.93f,.88f),new(x,y+h*.982f,z),new("#d9cfa6"));
            }else j.Shape.Tri(P(i,1,.34f),P(i+1,1,.34f),new(x,y+h*1.015f,z),sack.Darkened(.095f));
        }
        if(open && r>.09f){
            // A small rice scoop is *in* the grain, not another crate.
            k.Rod(new(x+r*.10f,y+h*.984f,z),new(x+r*.62f,y+h+.07f,z+r*.04f),.009f,wooden,FinishKind.Wood);
            Spin(k.Part(KAMetal),new(x-r*.05f,y+h*.97f,z),V2Steel,(0,0),(r*.22f,.006f),(r*.26f,.023f),(r*.21f,.026f),(0,.013f));
        }
    }
    private const string wooden="#8e7758";
    private static void V2DialScale(KitRoom k,float x,float baseY,float z,float w,float d){
        float scale=Min(1,Min(w/.4f,d/.32f));float y=baseY;
        k.Box(x,y+.056f*scale,z,.31f*scale,.109f*scale,.259f*scale,"#648278",KAPaint);
        k.Box(x,y+.138f*scale,z,.092f*scale,.087f*scale,.104f*scale,V2Steel,KAMetal);
        Spin(k.Part(KAMetal),new(x,y+.174f*scale,z),"#a3b2a5",(0,0),(.091f*scale,0),(.154f*scale,.038f*scale),(.15f*scale,.046f*scale),(.143f*scale,.042f*scale),(0,.014f*scale));
        Vector3 front=new(x,y+.064f*scale,z-.133f*scale);
        k.Rod(front,front+Vector3.Forward*.009f*scale,.042f*scale,"#dddece",KATile);
        k.Rod(front+Vector3.Forward*.012f*scale,front+new Vector3(.015f,.023f,-.013f)*scale,.0035f*scale,V2Ink);
    }
    private static void V2RiceCounter(KitRoom k,float w,float d,string wood,string dye,uint seed){
        float width=w*.92f,depth=Min(d*.80f,.75f),top=.78f;
        V2ServiceTable(k,0,top,0,width,depth,wood);
        V2DialScale(k,-width*.24f,top+.024f,0,width*.46f,depth*.91f);
        float r=Min(.17f,Min(width*.19f,depth*.346f));
        V2RiceSack(k,width*.235f,top+.024f,0,r,Min(.28f,r*1.52f),true,seed);
        k.Box(0,.13f,0,width*.82f,.028f,depth*.77f,wood);
        k.Box(-width*.15f,.205f,.006f,width*.33f,.097f,depth*.62f,"#b19b79",KACloth);
    }
    private static void V2RiceStore(KitRoom k,float w,float d,string wood,uint seed){
        float pw=w*.948f,pd=d*.91f,deck=.105f;
        foreach(int s in new[]{-1,1})k.Box(s*pw*.33f,.045f,0,.048f,.084f,pd,wood);
        int slats=System.Math.Clamp((int)Ceiling(pw/.14f),4,15);
        for(int i=0;i<slats;i++)k.Box(pw*((i+.5f)/slats-.5f),deck,0,pw*(.84f/slats),.036f,pd,wood);
        int cols=pw>1.18f?3:pw>.64f?2:1,rows=pd>.78f?2:1;
        float cw=pw/cols,cd=pd/rows,r=Min(.25f,Min(cw*.428f,cd*.46f)),hh=Min(.50f,r*2.20f);
        for(int i=0;i<cols;i++)for(int j=0;j<rows;j++){
            float x=pw*((i+.5f)/cols-.5f),z=pd*((j+.5f)/rows-.5f);
            V2RiceSack(k,x,deck+.021f,z,r,hh*(.91f+.05f*((seed+(uint)i)%3)),false,seed+(uint)(i+5*j));
        }
        if(cols>=2 && r>.165f){
            float x=pw*(1f/cols-.5f),z=rows>1?-pd*.25f:0;
            V2RiceSack(k,x,deck+.021f+hh*.84f,z,r*.86f,hh*.84f,false,seed+10);
        }
    }
    private static void V2RicePacking(KitRoom k,float w,float d,string wood){
        float sw=w*.92f,sd=d*.78f;V2ServiceTable(k,0,.71f,0,sw,sd,wood);
        for(int i=0;i<6;i++)k.Box(-sw*.19f,.739f+i*.012f,0,sw*(.37f+i*.0015f),.011f,sd*.67f,"#bdab8c",KACloth);
        k.Box(sw*.23f,.77f,0,sw*.35f,.067f,sd*.29f,"#496864",KAPaint);
        k.Rod(new(sw*.09f,.81f,.0f),new(sw*.37f,.864f,.0f),.015f,V2Steel);
    }
    private static void V2Drum(KitRoom k,float w,float d,string wood,string dye){
        float sw=Min(.64f,w*.88f),sd=Min(.62f,d*.88f),h=Min(.91f,sw*1.53f),front=-sd*.5f,back=-front;
        // Exceptionally narrow service bays use a vertical top-loading tub;
        // a made-up 20cm front loader would read as neither washer nor place.
        if(sw<.45f || sd<.35f){
            float r=Min(sw*.405f,sd*.46f),hh=.571f;
            Spin(k.Part(KAPaint),new(0,.024f,0),"#8fa69b",(0,0),(r*.8f,0),(r,hh*.25f),(r,hh),(r*.83f,hh),(r*.8f,hh*.21f),(0,hh*.21f));
            k.Rod(new(-r*.75f,.39f,0),new(-r*.90f,.62f,.028f),.011f,V2Steel);return;
        }
        float lf=-sw*.5f,rt=-lf,cy=h*.486f,r0=Min(sw*.338f,h*.278f),r1=r0*.805f;
        k.Box(0,h-.027f,0,sw,.054f,sd,"#c4c9b8",KAPaint);
        k.Box(0,.045f,0,sw*.95f,.080f,sd*.95f,"#667875",KAMetal);
        foreach(float x in new[]{lf+.017f,rt-.017f})k.Box(x,h*.5f,0,.034f,h-.07f,sd,"#a3b2a6",KAPaint);
        k.Box(0,h*.48f,back-.016f,sw*.96f,h*.9f,.032f,V2Ink,KAMetal);
        var paint=k.Part(KAPaint);var metal=k.Part(KAMetal);var dark=k.Part(FinishKind.Glass);
        var face=new Color("#aab9b0");var steel=new Color("#8e9d95");var bevel=new Color("#525e59");
        var angles=Enumerable.Range(0,24).Select(i=>Mathf.Tau*i/24f).ToList();
        foreach(float xx in new[]{lf,rt})foreach(float yy in new[]{.082f,h-.054f})
            angles.Add(Mathf.PosMod(Atan2(yy-cy,xx),Mathf.Tau));
        angles.Sort();
        Vector3 Rim(int i,float radius,float z){float a=angles[i];return new(radius*Cos(a),cy+radius*Sin(a),z);}
        Vector3 Frame(int i){
            float a=angles[i],dx=Cos(a),dy=Sin(a),sx=sw*.5f/Max(Abs(dx),.00001f);
            float sy=(dy>0?h-.054f-cy:cy-.082f)/Max(Abs(dy),.00001f);float scale=Min(sx,sy);
            return new(dx*scale,cy+dy*scale,front);
        }
        for(int i=0;i<angles.Count;i++){
            int n=(i+1)%angles.Count;paint.Shape.FlatQuad(Frame(i),Frame(n),Rim(n,r0,front),Rim(i,r0,front),face);
            metal.Shape.FlatQuad(Rim(i,r0,front),Rim(n,r0,front),Rim(n,r0*.91f,front-.018f),Rim(i,r0*.91f,front-.018f),steel);
            paint.Shape.FlatQuad(Rim(i,r0*.91f,front-.018f),Rim(n,r0*.91f,front-.018f),Rim(n,r1,front+.041f),Rim(i,r1,front+.041f),bevel);
            metal.Shape.FlatQuad(Rim(i,r1,front+.041f),Rim(n,r1,front+.041f),Rim(n,r1*.86f,front+.165f),Rim(i,r1*.86f,front+.165f),steel.Darkened(.35f));
            dark.Shape.Tri(Rim(i,r1*.86f,front+.165f),Rim(n,r1*.86f,front+.165f),new(0,cy,front+.172f),new("#586a66"));
            if(i%4==0)metal.Beam(Rim(i,r1*.89f,front+.078f),Rim(i,r1*.70f,front+.145f),.009f,"#9daa9e",5);
        }
        k.Box(0,h*.86f,front-.01f,sw*.88f,.074f,.016f,"#8e9f96",KAPaint);
        k.Box(-sw*.20f,h*.86f,front-.020f,.105f,.030f,.012f,"#405951",FinishKind.Glass);
        k.Rod(new(sw*.25f,h*.865f,front-.025f),new(sw*.25f,h*.865f,front-.041f),.032f,"#dbdabe",KAPaint);
    }
    private static void V2LaundryCounter(KitRoom k,float w,float d,string wood,string dye){
        float sw=w*.94f,sd=d*.82f,top=.79f;V2ServiceTable(k,0,top,0,sw,sd,wood);
        float x=-sw*.16f;V2DialScale(k,x,top+.024f,0,sw*.55f,sd*.84f);
        float ry=top+.025f;
        // Order parcels sit on timber at one side of the intake scale.
        float px=sw*.265f,ww=sw*.305f,dd=sd*.60f;
        V2Pad(k,px,ry,0,ww,dd,.084f,dye);k.Box(px,ry+.094f,0,ww*.12f,.016f,dd*.91f,KAPaper,KACloth);
        if(sw>.8f){V2Pad(k,px,ry+.101f,0,ww*.92f,dd*.87f,.068f,"#a99883");k.Box(px,ry+.184f,0,ww*.105f,.012f,dd*.79f,KAPaper,KACloth);}
        k.Box(0,.086f,0,sw*.83f,.032f,sd*.76f,wood);
        V2Hamper(k,0,0,.104f,Min(.52f,sw*.69f),Min(.38f,sd*.71f),.278f,"#7a7058");
    }
    private static void V2OrderRail(KitRoom k,float w,float d,string wood,uint seed){
        float span=w*.88f,z=d*.12f,h=1.66f;
        foreach(int i in new[]{-1,1}){
            float x=i*span*.47f;k.Rod(new(x,.065f,z),new(x,h,z),.018f,V2Steel);
            k.Rod(new(x,.050f,-d*.34f),new(x,.050f,d*.39f),.023f,V2Steel);
            foreach(float off in new[]{-d*.31f,d*.35f})k.Box(x,.033f,off,.05f,.051f,.075f,V2Ink,KAMetal);
        }
        k.Rod(new(-span*.5f,h,z),new(span*.5f,h,z),.021f,V2Steel);
        int count=Math.Clamp((int)(span/.34f),1,5);float slot=span/count;
        for(int i=0;i<count;i++){
            float x=span*((i+.5f)/count-.5f);string shirt=KATint(seed,i);
            float wide=Min(.36f,slot*.90f),length=.42f+.035f*(i%3),cy=h-.155f;
            Vector3 P(float xx,float yy,float shift)=>new(x+xx*wide,cy+yy*length,z+shift);
            var cloth=k.Part(KACloth);var ink=new Color(shirt);
            k.Rod(new(x,h+.013f,z),new(x,h-.106f,z-.010f),.007f,V2Steel);
            k.Rod(P(-.34f,-.10f,0),P(0,.12f,0),.009f,KAReed,FinishKind.Wood);k.Rod(P(0,.12f,0),P(.34f,-.10f,0),.009f,KAReed,FinishKind.Wood);
            for(int side=-1;side<=1;side+=2){
                float dz=side*.012f;void Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 e,Color color){if(side<0)cloth.Shape.FlatQuad(a,b,c,e,color);else cloth.Shape.FlatQuad(b,a,e,c,color);}
                Panel(P(-.31f,-.073f,dz),P(.31f,-.073f,dz),P(.27f,-1,dz-.01f),P(-.27f,-1,dz-.01f),ink);
                foreach(int s in new[]{-1,1})Panel(P(s*.21f,-.073f,dz),P(s*.32f,-.073f,dz),P(s*.5f,-.32f,dz),P(s*.33f,-.36f,dz),ink.Darkened(.045f));
                Panel(P(-.09f,-.073f,dz+.001f*side),P(.09f,-.073f,dz+.001f*side),P(.035f,-.21f,dz+.001f*side),P(-.035f,-.21f,dz+.001f*side),ink.Lightened(.11f));
            }
        }
    }
    private static void V2FoldCounter(KitRoom k,float w,float d,string wood,string dye){
        float sw=w*.91f,sd=d*.76f,top=.791f;V2ServiceTable(k,0,top,0,sw,sd,wood);
        for(int i=0;i<3;i++)V2Pad(k,-sw*.187f,top+.026f+i*.05f,0,sw*(.44f-.027f*i),sd*.7f,.045f,i%2==0?dye:"#c9b59b");
        float x=sw*.245f,z=sd*.08f,y=top+.024f;
        float iw=Min(.135f,sw*.20f),il=Min(.23f,sd*.64f);var steel=k.Part(KAMetal).Shape;
        Vector3 B(float a,float b,float h)=>new(x+a*iw,y+h,z+b*il);
        var tint=new Color("#a0a49a");
        steel.Tri(B(-.47f,.44f,0),B(.47f,.44f,0),B(0,-.51f,0),tint);
        steel.Tri(B(-.41f,.40f,.029f),B(0,-.45f,.029f),B(.41f,.40f,.029f),tint.Lightened(.05f));
        steel.FlatQuad(B(-.47f,.44f,0),B(0,-.51f,0),B(0,-.45f,.029f),B(-.41f,.4f,.029f),tint);
        steel.FlatQuad(B(0,-.51f,0),B(.47f,.44f,0),B(.41f,.4f,.029f),B(0,-.45f,.029f),tint);
        k.Rod(B(0,-.15f,.031f),B(0,-.12f,.103f),.013f,V2Ink,KAPaint);
        k.Rod(B(0,-.12f,.103f),B(0,.29f,.103f),.014f,V2Ink,KAPaint);
        k.Rod(B(0,.29f,.103f),B(0,.34f,.032f),.013f,V2Ink,KAPaint);
    }
    // Contract for registered *day businesses*: a dedicated worker bay on
    // upper floors; never replace a registered family's private room.
    private static void V2AuditWorkSite(HousePlan p){
        var h=p.Home;if(!V2WorkingShop(h))return;
        if(!p.Levels[0].Any(b=>b.Kind=="Usaha") || p.Levels.Any(l=>!l.Any(b=>V2WorkType(h,b,0)!=null)) ||
           p.Levels.Any(l=>l.Any(b=>b.Kind is "Kamar" or "Tirai" or "Lipat" or "Dapur" or "Tamu")))
            throw new InvalidOperationException("Day shop program mismatched register "+h.Key);
    }

    private static V2ProofRoom[] V2TradingViews()=>[
        new(254811,"Usaha","timbang-beras","v2-toko-timbang-dekat"),
        new(254811,"GudangBeras","gudang-karung","v2-toko-gudang-dekat",1),
        new(547145,"MesinCuci","mesin-cuci","v2-toko-mesin-dekat"),
        new(547145,"Usaha","terima-cucian","v2-toko-terima-dekat")];
    private void CheckV2TradingWalk()=>V2CheckBusinessCohort(V2TradingViews(),"DAY_STORE");
    private void V2CheckBusinessCohort(V2ProofRoom[] proofs,string cohort){
        traceRoutes=true;int visited=0,stations=0,stairs=0,paneCount=0;var shape=new Dictionary<string,int>();
        int[] ids=proofs.Select(p=>p.Key).Distinct().ToArray();
        foreach(int id in ids){
            LeaveHouse();var h=parcels.Single(v=>v.Key==id);
            feet=h.Door+h.Out*.49f;around.Clear();
            around.AddRange(parcels.Where(z=>z.Centre.DistanceSquaredTo(h.Centre)<26*26));
            if(h.Entry==null){DropHouse(h);h.Detail=true;RaiseHouse(h);}
            if(!V2WorkingShop(h)||!CanWalk(feet)||CanWalk(h.Door))throw new InvalidOperationException("Service entrance "+id);
            UseLeaf();var p=visitPlan!;
            if(!h.Open || p==null || p.Home!=h)throw new InvalidOperationException("Shop didn't open "+id);
            V2AuditWorkSite(p);VerifyFootprints(p);CheckV2RoomGeometry(p,shape);
            void Move(Vector2 v){
                if(!StrideKota(v-feet)||feet.DistanceSquaredTo(v)>.002f*.002f)
                    throw new InvalidOperationException($"Shop route {id}/{level}: {feet} to {v}");
            }
            void Route(IEnumerable<Vector2> r){foreach(var v in r)Move(v);}
            Move(h.Door);Move(h.Door-h.Out*.42f);
            for(int f=0;f<h.Floors;f++){
                foreach(var b in p.Levels[f]){
                    var piece=V2WorkType(h,b,f);if(piece==null)continue;
                    if(piece is "etalase-lauk" or "etalase-kue"){
                        var holder=storeys[f].Root.GetChildren().OfType<Node3D>().Single(n=>n.HasMeta("kav2_piece") &&
                            n.GetMeta("kav2_piece").AsString()==piece && new Vector2(n.Position.X,n.Position.Z).DistanceSquaredTo(b.C)<.00001f);
                        var pane=holder.GetNodeOrNull<MeshInstance3D>("Kaca bening");
                        if(pane?.MaterialOverride is not ShaderMaterial shader || shader.Shader?.ResourcePath!="res://assets/window.gdshader" ||
                           shader.GetShaderParameter("stock").AsGodotObject() is not Texture2D || pane.GetAabb().Size.Y<.36f)
                            throw new InvalidOperationException("Opaque or absent food display "+id);paneCount++;
                    }
                    var r=p.Routes[f][b.Pad];
                    Route(r);if(!CanWalk(b.Pad)||CanWalk(b.C))throw new InvalidOperationException("Unusable shop bay "+piece);
                    if(!storeys[f].Root.GetChildren().OfType<Node3D>().Any(
                        n=>n.HasMeta("kav2_piece")&&n.GetMeta("kav2_piece").AsString()==piece&&
                            new Vector2(n.Position.X,n.Position.Z).DistanceSquaredTo(b.C)<.00001f))
                        throw new InvalidOperationException("Missing working mesh "+id+"/"+piece);
                    Route(r.Reverse());stations++;
                }
                if(f==h.Floors-1)break;
                var s=p.Flight!;Route(p.Routes[f][s.Pad]);Move(s.C);Move(s.Landing);
                if(level!=f+1||flight>=0)throw new InvalidOperationException("Shop stair "+id);stairs++;
            }
            for(int f=h.Floors-1;f>0;f--){
                var s=p.Flight!;Route(p.Routes[f][s.Landing]);Move(s.Pad);
                if(level!=f-1||flight>=0)throw new InvalidOperationException("Shop stair return "+id);
                Route(p.Routes[f-1][s.Pad].Reverse());
            }
            foreach(var t in proofs.Where(t=>t.Key==id))
                if(!p.Levels[t.Floor].Any(b=>b.Kind==t.Kind&&V2WorkType(h,b,t.Floor)==t.Piece))
                    throw new InvalidOperationException("Requested proof bay unavailable: "+t.Piece);
            string roles=string.Join("|",p.Levels.Select(l=>string.Join(",",l.Select(b=>b.Kind))));
            Move(h.Door+h.Out*.49f);UseLeaf();
            if(h.Open||h.Inside!=null)throw new InvalidOperationException("Shop remained open "+id);
            GD.Print($"KAV2_{cohort} id={id} floors={h.Floors} people={h.People} zones={roles} return=ok");visited++;
        }
        if(visited!=ids.Length||stairs<1||stations<5 || cohort=="FOOD" && paneCount<2)throw new InvalidOperationException("Incomplete service walk");
        GD.Print($"KAV2_{cohort}_WALK sites={visited} stations={stations} real_stairs={stairs} returned={visited}");
        LeaveHouse();around.Clear();
    }
}
