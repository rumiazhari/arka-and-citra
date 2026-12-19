using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArkaAndCitra.Population;
using static System.MathF;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Each pocket has a public apron toward the real surveyed approach. All
    // fixed objects, even the support behind the shelf, remain in its disc.
    // Runtime slots are metric XZ and independent of stream/render quality.
    private sealed record KAV2ActivitySlot(int YardId, Vector2 P, Vector2 Face, Activity Pose) {
        // P is clear for approach/occupancy; RenderP can lie over a solid
        // bench. These are deliberately not the same for a seated person.
        public Vector2 RenderP {get;init;}=P;
        public float SeatTop {get;init;}
    }
    private const float KAV2SeatY=.397f, KAV2SeatPad=.025f;
    private readonly List<KAV2ActivitySlot> kav2ActivitySlots=new();
    private sealed record KAV2Court(int Id,KADensitySeed Seed,Vector2 F,Vector2 Side) {
        public Node3D? Root;
        public KAV2Tie? Tie;
        public Vector2 At(float x,float z)=>Seed.P+Seed.Radius*(x*Side+z*F);
    }
    private readonly Dictionary<int,KAV2Court> kav2Courts=new();

    private void KAV2RegisterCourt(int id,KADensitySeed q)
    {
        var f=q.P.DirectionTo(q.Toward);
        var court=new KAV2Court(id,q,f,f.Orthogonal());
        court.Tie=KAV2FindWallTie(court);
        kav2Courts.Add(id,court);
        // One continuously backed fixture. This envelope holds the counter,
        // dry shelf or bench plus *all* posts and lower stock. Front is open.
        float w=q.Kind==KADensityKind.Wash?1.18f:1.34f;
        KADensityFurnishings.Add(new(court.At(0,-.33f),court.Side,court.F,
                                      q.Radius*w*.5f,q.Radius*.28f));
        // Small side bay for return bottles, the wash bucket, tool spares or
        // the book-return box. No obstruction on approach down the centre.
        KADensityFurnishings.Add(new(court.At(.59f,.26f),court.Side,court.F,
                                      q.Radius*.14f,q.Radius*.16f));
        var pose=q.Kind switch {
            KADensityKind.Wash=>Activity.Fold,KADensityKind.Repair=>Activity.Crouch,
            KADensityKind.Sit=>id%2==0?Activity.Sweep:Activity.Stand,
            KADensityKind.Produce=>id%3==0?Activity.Carry:Activity.Stand,
            _=>Activity.Stand};
        if(q.Kind==KADensityKind.Sit){
            const float seatX=-.147f,seatZ=-.226f;
            var tileCentre=court.At(seatX,-.31f);
            kav2ActivitySlots.Add(new(id,court.At(seatX,.36f),court.F,Activity.Sit){
                RenderP=court.At(seatX,seatZ),
                SeatTop=Grade(tileCentre)+.066f+KAV2SeatY+KAV2SeatPad/2
            });
        }else kav2ActivitySlots.Add(new(id,court.At(-.19f,q.Kind==KADensityKind.Wash?.27f:.36f),-court.F,pose));
        if(q.Radius>=1.42f && q.Kind is KADensityKind.Produce or KADensityKind.Sit){
            // Off-axis counterpart, leaving the approach and passage open.
            kav2ActivitySlots.Add(new(id,court.At(-.58f,.59f),(court.F*.52f+court.Side*(-.85f)).Normalized()*-1,
                                       q.Kind==KADensityKind.Sit?Activity.Stand:Activity.Carry));
        }
    }

    // Called on neighbourhood block transition. Keep the collision reservations
    // independent from the render lifetime and never allocate a mesh per tin.
    private void KAV2StreamSocial()
    {
        foreach(var site in kav2Courts.Values){
            float d=site.Seed.P.DistanceSquaredTo(feet);
            if(site.Root!=null){
                if(d>90*90){site.Root.QueueFree();site.Root=null;}
            }else if(d<63*63)KAV2BuildCourt(site);
        }
    }

    private void KAV2SocialCheck()
    {
        if(kav2Courts.Count<48 || !KAV2SocialSites.Keys.All(kav2Courts.ContainsKey))
            throw new InvalidOperationException($"Kali Anyar: lahan sosial tertolak; aktif {kav2Courts.Count}");
        var counts=new Dictionary<KADensityKind,int>();
        foreach(var c in kav2Courts.Values){
            var q=c.Seed; counts[q.Kind]=counts.GetValueOrDefault(q.Kind)+1;
            int n=Math.Max(2,(int)Ceiling(c.At(0,.33f).DistanceTo(q.Toward)/.075f));
            for(int i=0;i<=n;i++)if(!KADensityClear(c.At(0,.33f).Lerp(q.Toward,(float)i/n)))
                throw new InvalidOperationException($"Kali Anyar: akses kantong sosial terhalang {c.Id}");
        }
        foreach(var slot in kav2ActivitySlots){
            if(!KADensityClear(slot.P) || Abs(slot.Face.Length()-1)>.005f)
                throw new InvalidOperationException($"Kali Anyar: titik kegiatan tidak aman {slot.YardId}");
        }
        KAV2CheckTies();
        GD.Print($"KAV2SOCIAL baru={KAV2SocialSites.Count} ruang_aktif={kav2Courts.Count} kios={counts[KADensityKind.Produce]} duduk={counts[KADensityKind.Sit]} cuci={counts[KADensityKind.Wash]} kerja={counts[KADensityKind.Repair]} baca={counts[KADensityKind.Read]} slot={kav2ActivitySlots.Count}");
    }

    private void KAV2BuildCourt(KAV2Court c)
    {
        var q=c.Seed;float r=q.Radius;int id=c.Id;
        var root=Group($"KAV2_{q.Kind}_{id}",GroundAt(q.P,.066f));
        c.Root=root;
        root.RotateY(Atan2(c.F.X,c.F.Y));
        root.Scale=new(r,1,r);
        var slab=new Joinery();var wood=new Joinery(); var steel=new Joinery();
        var paint=new Joinery();var cloth=new Joinery();var wet=new Joinery();
        // Subtract the local grade instead of floating an end of the apron.
        float Y(float x,float z)=>Grade(c.At(x,z))-Grade(q.P);
        Vector3 Floor(float x,float z,float h)=>new(x,Y(x,z)+h,z);
        void Tile(float a,float b,float l,float n,string color,float h=.015f){
            slab.Shape.FlatQuad(Floor(a,l,h),Floor(b,l,h),Floor(b,n,h),Floor(a,n,h),new(color));
        }
        void Pl(Joinery j,float x,float y,float z,float w,float h,float d,string rgb)=>
            j.Plank(x,Y(x,z)+y,z,w,h,d,rgb);
        void Rod(Joinery j,float x,float y,float z,float x2,float y2,float z2,float radius,string color,int sides=6)=>
            j.Beam(Floor(x,z,y),Floor(x2,z2,y2),radius,color,sides);
        void Shelf(float x,float y,float z,float w,float d){
            Pl(wood,x,y,z,w,.045f,d,"#a08058");
            foreach(int s in new[]{-1,1}) Rod(steel,x+s*w*.36f,y-.15f,z-d*.42f,x+s*w*.36f,y-.02f,z+d*.32f,.015f,"#63675b",5);
        }
        void Vessel(float x,float y,float z,float rr,float h,string tint,bool capped=false){
            float g=Y(x,z);
            Spin(paint,new(x,y+g,z),tint,(0,0),(rr*.78f,0),(rr,h*.86f),(rr,h),(rr*.92f,h),(rr*.73f,h*.11f),(0,h*.1f));
            if(capped)Spin(steel,new(x,y+h+g,z),"#9b7655",(0,0),(rr*1.018f,0),(rr*1.02f,.027f),(0,.029f));
        }
        void SideCrate(bool bottle){
            const float x=.59f,z=.26f;
            Pl(wood,x,.035f,z,.26f,.067f,.28f,"#8c7154");
            foreach(int s in new[]{-1,1}){
                Pl(wood,x+s*.12f,.12f,z,.025f,.19f,.28f,"#9b7957");
                for(int j=0;j<2;j++) Pl(wood,x,.079f+j*.083f,z+s*.132f,.26f,.042f,.018f,"#aa8962");
            }
            if(bottle)for(int j=0;j<4;j++){
                float a=x+(j%2-.5f)*.103f,b=z+(j/2-.5f)*.122f;
                Spin(paint,Floor(a,b,.056f),j%2==0?"#617665":"#7a8565",(0,0),(.041f,.015f),(.04f,.19f),(.021f,.216f),(.018f,.274f),(0,.274f));
            }
        }
        void Posts(float w,float h){
            foreach(int s in new[]{-1,1}){
                Pl(wood,s*w,h*.5f,-.53f,.056f,h,.058f,"#795b41");
                Rod(steel,s*w,h-.47f,-.53f,s*w,h-.15f,.16f,.025f,"#685b49",5);
            }
            Pl(wood,0,h,-.53f,w*2+.078f,.061f,.069f,"#69533f");
        }
        void Roof(float w,float back,float front,float h,string color, bool ridged){
            var a=new Color(color);
            for(int i=0;i<18;i++){
                float x=Mathf.Lerp(-w,w,i/18f),b=Mathf.Lerp(-w,w,(i+1)/18f);
                float d=ridged?(i%2==0?.038f:0):.045f*Sin(PI*i/18f);
                float e=ridged?((i+1)%2==0?.038f:0):.045f*Sin(PI*(i+1)/18f);
                var batch=ridged?steel:cloth;
                batch.Shape.FlatQuad(Floor(x,back,h+d),Floor(b,back,h+e),Floor(b,front,h+e-.15f),Floor(x,front,h+d-.15f),i%2==1?a.Darkened(.06f):a);
            }
            Rod(steel,-w,h-.14f,front,w,h-.14f,front,.017f,"#837863",5);
        }
        // Keep an irregular central public apron, rather than a closed square
        // plinth. A repair strip turns the corner into the shop or washer.
        for(int j=0;j<3;j++)for(int i=0;i<5;i++){
            if((i==0&&j==0)||(i==4&&j==2))continue;
            float a=-.715f+i*.277f+j*.019f,z=-.10f+j*.205f;
            Tile(a+.006f,a+.269f,z+.004f,z+.195f,(id+i+3*j)%7==0?"#a5a699":j==2?"#a39c8a":"#aba08a");
        }
        float shelterH=0;
        bool sheltered=r>1.2f || q.Kind is KADensityKind.Produce or KADensityKind.Wash;
        switch(q.Kind){
        case KADensityKind.Produce:{
            bool sayur=id%3==0;float top=.87f;
            foreach(int s in new[]{-1,1}){
                Pl(wood,s*.54f,.39f,-.32f,.062f,.78f,.39f,"#78553d");
                Pl(wood,s*.54f,.40f,-.33f,.16f,.069f,.44f,"#6f583e");
            }
            Shelf(0,.22f,-.34f,1.17f,.38f); Shelf(0,top,-.284f,1.24f,.44f);
            if(!sayur){
                // Framed, open service hatch: stock below, a clear sight
                // line to the rear instead of an opaque crate masquerading as glass.
                for(int i=0;i<7;i++)Pl(slab,-.489f+i*.162f,.50f,-.084f,.153f,.50f,.026f,
                                        i%3==0?"#66856e":"#708875");
                foreach(int s in new[]{-1,1})Pl(wood,s*.51f,1.10f,-.14f,.038f,.45f,.047f,"#b08b5e");
                Shelf(0,1.35f,-.28f,1.11f,.30f);
                for(int i=0;i<4;i++)Vessel(-.38f+i*.237f,top+.023f,-.25f,.065f,.18f+.035f*(i%2),
                                           i%2==0?"#bd8f57":"#beab77",true);
                // Connected strips of sachets over counter, never in the route.
                Rod(steel,-.56f,1.94f,-.18f,.56f,1.94f,-.18f,.013f,"#6d6753",4);
                for(int i=0;i<5;i++){
                    float x=-.46f+i*.14f;
                    Rod(steel,x,1.94f,-.18f,x,1.82f,-.18f,.007f,"#746b53",4);
                    for(int j=0;j<2+i%3;j++){
                        float yy=1.80f-j*.103f;
                        Pl(cloth,x,yy,-.182f,.109f,.099f,.014f,i%3==0?"#bd804d":i%3==1?"#87945e":"#aa6257");
                        Pl(paint,x,yy-.014f,-.169f,.074f,.014f,.010f,"#e2d3a5");
                    }
                }
            }else{
                for(int j=0;j<3;j++){
                    float x=-.38f+j*.38f;
                    Pl(wood,x,top+.041f,-.28f,.344f,.049f,.31f,"#997248");
                    foreach(int s in new[]{-1,1})Pl(wood,x,top+.099f,-.28f+s*.14f,.347f,.092f,.021f,"#b18b57");
                    for(int i=0;i<6;i++)paint.Beam(Floor(x+(i%3-1)*.081f,-.28f+(i/3-.5f)*.10f,top+.10f),
                        Floor(x+(i%3-1)*.081f,-.28f+(i/3-.5f)*.10f,top+.155f),.043f,j==0?"#ad603d":j==1?"#889243":"#c29652",7);
                }
            }
            shelterH=2.24f;Posts(.58f,shelterH);Roof(.70f,-.60f,.33f,shelterH,sayur?"#a78954":"#708971",!sayur);
            SideCrate(true);break;}
        case KADensityKind.Wash:{
            // Hollow masonry wash trough: water falls *inside*, with a
            // separate low waste pipe continuing along the visible runout.
            float z=-.32f,w=1.07f,d=.43f,h=.65f;
            Pl(slab,0,.20f,z,w-.038f,.38f,d-.028f,"#87897e");
            Pl(slab,0,.448f,z,w,.112f,d,"#969787");
            foreach(int s in new[]{-1,1}){
                Pl(slab,0,h-.075f,z+s*(d*.5f-.024f),w,.28f,.048f,"#9b9e8f");
                Pl(slab,s*(w*.5f-.024f),h-.075f,z,.046f,.28f,d,"#8e978b");
            }
            wet.Shape.Runoff=KAV2ActiveTap(id)?-.78f:.55f;
            // Saturated inner face at the actual waterline, not a damp
            // rectangle painted over the whole apron. Side and floor readings
            // change only at active taps or in rain; the pool stays inside.
            foreach(int s in new[]{-1,1}){
                Pl(wet,0,.538f,z+s*(d*.5f-.051f),w-.093f,.042f,.010f,"#818d7e");
                Pl(wet,s*(w*.5f-.051f),.538f,z,.010f,.042f,d-.098f,"#828e80");
            }
            KAV2BasinWater(c);
            Rod(steel,-.38f,.06f,-.50f,-.38f,1.23f,-.50f,.023f,"#c4c8b8");
            Rod(steel,-.38f,1.23f,-.50f,-.12f,1.23f,-.50f,.023f,"#c4c8b8");
            Rod(steel,-.12f,1.23f,-.50f,-.12f,1.23f,-.31f,.022f,"#9b987f");
            Rod(steel,-.12f,1.23f,-.31f,-.12f,1.15f,-.31f,.019f,"#9b987f");
            if(KAV2ActiveTap(id))Rod(steel,-.12f,1.255f,-.458f,-.12f,1.255f,-.33f,.013f,"#57817b");
            else Rod(steel,-.19f,1.255f,-.394f,-.052f,1.255f,-.394f,.013f,"#57817b");
            Rod(steel,.38f,.231f,-.119f,.38f,.231f,.006f,.034f,"#aba997");
            Rod(steel,.38f,.231f,.006f,.38f,.069f,.006f,.034f,"#aba997");
            foreach(float x in new[]{.27f,.34f,.41f,.48f})Pl(steel,x,.034f,.14f,.033f,.018f,.18f,"#565c53");
            wet.Shape.FlatQuad(Floor(.344f,.012f,.033f),Floor(.401f,.012f,.033f),Floor(.461f,.209f,.034f),Floor(.343f,.209f,.034f),new("#89988a"));
            Vessel(.59f,.025f,.26f,.127f,.31f,id%2==0?"#516f81":"#7e9b91");
            Rod(steel,.52f,.28f,.26f,.596f,.415f,.26f,.011f,"#a9ada2");
            Rod(steel,.596f,.415f,.26f,.66f,.28f,.26f,.011f,"#a9ada2");
            Posts(.55f,2.12f);
            if(c.Tie!=null || id%3==0){
                shelterH=2.12f;Roof(.63f,-.59f,.10f,shelterH,"#8b9c8f",false);
            }
            Rod(steel,-.55f,1.89f,-.51f,.55f,1.86f,-.51f,.009f,"#646c5d",4);
            for(int i=0;i<3;i++){
                float x=.015f+i*.18f,ht=1.867f+.006f*i,bot=ht-.36f-.08f*(i%2);
                var dye=new Color(i==0?"#bba987":i==1?"#808d9a":"#98695e");
                // Two pinned top corners stay put. Local terrain slope is not fabric flex.
                cloth.Shape.Flex=p=>Mathf.Clamp((ht-(p.Y-Y(p.X,p.Z)))/Mathf.Max(.05f,ht-bot),0f,1f)*.024f;
                foreach(int j in new[]{0,1}){
                    float a=x-.07f+j*.071f;
                    cloth.Shape.FlatQuad(Floor(a,-.492f,ht),Floor(a+.07f,-.508f,ht),Floor(a+.073f,-.49f,bot+.013f*j),Floor(a,-.475f,bot),dye.Darkened(.08f*j));
                }
                cloth.Shape.Flex=null;
            }
            break;}
        case KADensityKind.Sit:{
            // Low tiled plinth with two masonry feet, not café tables in the alley.
            foreach(int s in new[]{-1,1})Pl(slab,s*.42f,.170f,-.34f,.192f,.329f,.35f,"#978f7b");
            Pl(slab,0,.359f,-.31f,1.32f,.057f,.42f,"#878c7f");
            for(int i=0;i<9;i++)Pl(slab,-.582f+i*.145f,KAV2SeatY,-.31f,.14f,KAV2SeatPad,.41f,i%3==0?"#64796f":"#718676");
            Pl(slab,0,.86f,-.557f,1.29f,1.49f,.074f,"#c0b394");
            for(int i=0;i<7;i++){
                // Geometric painted band, not a copied mural or lettering.
                float x=-.55f+i*.16f;
                paint.Shape.FlatTri(Floor(x,-.516f,1.2f),Floor(x+.157f,-.516f,1.2f),Floor(x+.08f,-.516f,1.37f),
                                    new(i%2==0?"#809582":"#aa8663"));
            }
            if(sheltered){shelterH=2.16f;Posts(.58f,2.16f);Roof(.70f,-.59f,.27f,2.16f,"#839087",true);}
            SideCrate(false);
            Pl(wood,.59f,.30f,.26f,.125f,.30f,.145f,"#947351");
            break;}
        case KADensityKind.Repair:{
            foreach(int s in new[]{-1,1})Pl(steel,s*.52f,.39f,-.31f,.055f,.75f,.35f,"#536864");
            Shelf(0,.77f,-.29f,1.24f,.44f);Shelf(0,.21f,-.33f,1.1f,.34f);
            Pl(wood,-.18f,1.15f,-.54f,.86f,.62f,.044f,"#967a56");
            for(int i=0;i<5;i++){
                float x=-.50f+i*.153f;
                Rod(steel,x,1.32f,-.495f,x+.018f,1.11f-(i%2)*.08f,-.487f,.014f,"#969a8b",5);
                Pl(steel,x,1.339f,-.495f,.052f,.038f,.021f,"#85918a");
            }
            // The field bench is a workstation, not a loose board in a yard:
            // upright posts physically support the toolboard and sloping roof.
            shelterH=2.22f;Posts(.57f,shelterH);
            Roof(.67f,-.60f,.20f,shelterH,id%2==0?"#8c9381":"#9a8c71",true);
            // Two trays occupy the lower shelf. A coiled tube is hung at
            // hand-height, with the service wheel still out in the side bay.
            foreach(int k in new[]{-1,1}){
                float xx=k*.24f;Pl(wood,xx,.268f,-.34f,.42f,.091f,.30f,"#918064");
                for(int n=0;n<3;n++)Pl(steel,xx+(n-1)*.089f,.341f,-.35f,.060f,.057f,.165f,
                    n%2==0?"#8c9487":"#616e64");
            }
            for(int n=0;n<12;n++){
                float a=Tau*n/12,b=Tau*(n+1)/12;
                Rod(paint,.34f+.11f*Cos(a),1.43f+.164f*Sin(a),-.445f,
                    .34f+.11f*Cos(b),1.43f+.164f*Sin(b),-.445f,.015f,"#4c554d",5);
            }
            Rod(steel,.34f,1.63f,-.53f,.34f,1.63f,-.43f,.012f,"#90998c",4);
            // Bench vise and handcrank; wheel leaned in the side bay.
            Pl(steel,.39f,.873f,-.19f,.207f,.158f,.20f,"#57716d");
            Pl(steel,.46f,.967f,-.16f,.068f,.066f,.197f,"#969d90");
            Rod(steel,.43f,.855f,-.13f,.573f,.855f,-.13f,.016f,"#8b9589");
            Rod(steel,.565f,.792f,-.13f,.565f,.921f,-.13f,.011f,"#999e91");
            for(int i=0;i<16;i++){
                float a=Tau*i/16,b=Tau*(i+1)/16;float ax=.58f+.103f*Cos(a),bx=.58f+.103f*Cos(b);
                float az=.26f+.082f*Cos(a),bz=.26f+.082f*Cos(b);
                Rod(steel,ax,.233f+.214f*Sin(a),az,bx,.233f+.214f*Sin(b),bz,.023f,"#4e5049",5);
                if(i%2==0)Rod(steel,.58f,.233f,.26f,ax,.233f+.214f*Sin(a),az,.008f,"#91998e",4);
            }
            break;}
        default:{
            // Lending/repacking bench: angled display and closed returning case.
            foreach(int s in new[]{-1,1})Pl(wood,s*.53f,.34f,-.31f,.064f,.68f,.35f,"#8d7155");
            Shelf(0,.69f,-.29f,1.22f,.44f);Shelf(0,.36f,-.34f,1.08f,.32f);
            Pl(wood,0,1.03f,-.53f,1.13f,.64f,.046f,"#738478");
            for(int j=0;j<2;j++){
                float y=.745f+.283f*j;Shelf(0,y,-.412f,1.08f,.147f);
                for(int i=0;i<6;i++){
                    float x=-.446f+i*.147f,h=.129f+.014f*(i%3);
                    Pl(paint,x,y+.027f+h*.5f,-.397f,.098f,h,.07f,i%3==0?"#bf9066":i%3==1?"#63857f":"#a19d75");
                    Pl(paint,x,y+.05f+h*.5f,-.355f,.057f,.019f,.007f,"#ddd0ac");
                }
            }
            SideCrate(false);
            Pl(wood,.59f,.28f,.26f,.188f,.13f,.229f,"#6f8a7a");
            if(sheltered){shelterH=2.17f;Posts(.55f,2.17f);Roof(.70f,-.59f,.25f,2.17f,"#b8a474",false);}
            break;}
        }
        if(shelterH>0)KAV2ShelterReturn(c,shelterH,cloth,steel,wood);
        Place(slab,"#d0c8aa",root,.61f,FinishKind.Concrete);
        Place(steel,"#c3c6b6",root,.55f,FinishKind.Iron);
        Place(wood,"#c9ab87",root,.61f,FinishKind.Wood);
        Place(paint,"#d4c8ad",root,.47f,FinishKind.Paint);
        Place(cloth,"#d5c8ab",root,.49f,FinishKind.Fabric);
        Place(wet,"#b8c1b2",root,.56f,FinishKind.Concrete);
    }
}
