using Godot;
using System;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // The generated register contains land use and occupancy, not biographies.
    // These are fictional dwelling arrangements, never inferred occupations.
    private enum V2Dwelling { Tea, Meals, School, Textile }
    private static V2Dwelling V2Program(Persil h,int floor){
        if(h.Use==7)return V2Dwelling.Textile;
        if(floor==0 && (h.Use is 1 or 8 or 12 || h.Key==456705))return V2Dwelling.Meals;
        if(floor==0 && h.Key==511549)return V2Dwelling.School;
        return (V2Dwelling)(KAHouseholdSeed(h,floor,147)%4);
    }

    // Exactly the sash rule used by FurnishHouse to draw an interior window.
    // A narrow front flanking the entrance need not have any sash at all.
    private static bool V2Sash(Persil h,int floor,int edge,float length,out float offset,out float half){
        bool front=edge==0 && floor==0;
        offset=front?.2f*length:length*.5f;
        half=Min(.55f,offset-.07f);
        if(front)half=Min(half,length*.29f-h.EntryWidth*.5f-.08f);
        return length>2.25f && half>=.19f;
    }
    private static Vector2? V2WindowFocus(Persil h,int f){
        float best=float.NegativeInfinity;Vector2? target=null;
        for(int i=0;i<h.V.Length;i++){
            Vector2 a=h.V[i],b=h.V[(i+1)%h.V.Length],axis=a.DirectionTo(b);
            if(!V2Sash(h,f,i,a.DistanceTo(b),out float at,out float half))continue;
            Vector2 pos=a+axis*at-axis.Orthogonal()*.19f;
            // Frontage gets a small preference, not a synthetic extra aperture.
            float score=half*3-(f==0?.27f:.09f)*pos.DistanceTo(h.Door)+(i==0?.6f:0);
            if(score>best){best=score;target=pos;}
        }
        return target;
    }

    // Shared by rendering and the audit. A planned bay is not proof that
    // a mesh was instantiated: the visual check records those separately.
    private static string? V2PieceOf(Persil h,Space b,int floor){
        bool resident=KAHabited(h);
        bool tailor=floor==0 && h.Use==7 && b.Kind=="Usaha";
        if(!resident && !tailor)return null;
        float w=b.W-.08f,d=b.L-.08f;
        if(w<.30f || d<.30f)return null;
        var use=V2Program(h,floor);
        return b.Kind switch {
            "Usaha" when tailor && w>=.96f && d>=.62f=>"mesin-jahit",
            "Meja" when use==V2Dwelling.Textile && w>=.96f && d>=.62f=>"mesin-jahit",
            "Lemari"=>"lemari-sekat",
            "Tamu"=>"tikar-keluarga",
            "Dapur" when w>=.68f && d>=.31f=>use is V2Dwelling.Meals or V2Dwelling.Tea?"dapur-rendah":"dapur-berdiri",
            "Cuci"=>"bak-cuci",
            _=>null
        };
    }

    // A new piece owns only the convex, grid-reserved furniture bay. The
    // reference-derived use is visible in the *form*, not a material swap.
    // Prioritise adequate width/depth: don't miniaturise a sewing machine
    // or put a second bed into a corridor just to meet a decor counter.
    private static bool KAV2RoomPiece(HousePlan p,Space b,int floor,Node3D node,KitRoom k,string wood,string dye){
        Persil h=p.Home;
        string? type=V2PieceOf(h,b,floor);
        if(type==null)return false;
        float w=b.W-.08f,d=b.L-.08f;
        var use=V2Program(h,floor);uint seed=KABaySeed(h,b,floor);
        void Tag(string type,string objects){
            node.SetMeta("kav2_piece",type);node.SetMeta("ka_den_groups",objects);
        }
        if(type=="mesin-jahit"){
            V2Treadle(k,w,d,wood,dye);
            Tag("mesin-jahit","mesin jahit berongga;roda tangan;pedal dan rangka besi;bangku;kain di bawah jarum;benang");
            return true;
        }
        if(b.Kind=="Lemari"){
            V2Divider(k,w,d,seed,wood,dye);
            Tag("lemari-sekat","lemari pakaian;rel gantung;baju tergantung;rak lipatan;keranjang;sekat kisi");
            return true;
        }
        if(b.Kind=="Tamu"){
            // Different silhouettes: sitting/storage edge, floor study, and
            // meal preparation. Supported objects gather around their users.
            V2FamilyMat(k,w,d,use,seed,wood,dye);
            Tag("tikar-keluarga",use switch{
                V2Dwelling.School when w>.83f && d>.54f=>"tikar berbingkai;meja belajar asimetris;buku latihan terbuka;lampu baca;tas;rak buku",
                V2Dwelling.Meals when w>.83f && d>.54f=>"tikar berbingkai;nampan saji rendah;tudung saji anyam;piring;gelas;penanak nasi",
                _=>"tikar berbingkai;kasur gulung;bantal;kotak simpan"
            });
            return true;
        }
        if(b.Kind=="Dapur"){
            // Small bays keep the compact two-use service unit: cramped
            // terraces cannot accommodate a full low cooking line.
            bool low=type=="dapur-rendah";
            V2CookingLine(k,w,d,low,seed,wood,dye);
            Tag(low?"dapur-rendah":"dapur-berdiri","kompor gas;kuali cekung;rak tiris;piring tegak;bak cuci;tabung gas;selang;ambalan bumbu");
            return true;
        }
        if(b.Kind=="Cuci"){
            V2WashTrough(k,w,d,wood,dye);
            Tag("bak-cuci","bak terbuka;keran dan pipa;saluran lantai;rak sabun");
            return true;
        }
        return false;
    }

    private static void V2Treadle(KitRoom k,float w,float d,string wood,string dye){
        const string metal="#3b4c4b",trim="#b8aa72",ink="#354242",cloth="#9c6264";
        // Feet and moving treadle under a table; the continuous arm and
        // needle (not a solid slab) leave space for the material to pass.
        float width=Min(w*.95f,1.28f),z=d*.12f,depth=Min(.56f,d*.62f),top=.766f;
        k.Box(0,top,z,width,.05f,depth,wood);
        foreach(int side in new[]{-1,1}){
            float x=side*width*.344f;
            k.Rod(new(x,.055f,z-depth*.41f),new(x,top-.03f,z-depth*.23f),.021f,ink);
            k.Rod(new(x,.055f,z+depth*.41f),new(x,top-.03f,z+depth*.23f),.021f,ink);
            k.Box(x,.043f,z,.12f,.047f,depth*.94f,metal,KAMetal);
            k.Rod(new(x,.22f,z-depth*.34f),new(x,.58f,z+depth*.29f),.013f,metal);
        }
        k.Rod(new(-width*.345f,.17f,z),new(width*.345f,.17f,z),.018f,metal);
        k.Box(-.035f,.143f,z,.29f,.035f,depth*.51f,ink,KAMetal);
        for(int j=0;j<5;j++)k.Box(-.145f+j*.054f,.164f,z,.01f,.009f,depth*.45f,trim,KAMetal);
        float cx=-Min(.12f,width*.10f),y=top+.025f;
        k.Box(cx,y+.024f,z,.46f,.048f,.207f,ink,KAMetal);
        k.Box(cx-.185f,y+.051f,z-.019f,.225f,.008f,depth*.80f,cloth,KACloth);
        k.Box(cx+.138f,y+.152f,z,.096f,.208f,.132f,ink,KAMetal);
        k.Box(cx+.01f,y+.276f,z,.365f,.076f,.115f,ink,KAMetal);
        k.Box(cx-.146f,y+.217f,z,.068f,.109f,.083f,metal,KAMetal);
        k.Rod(new(cx-.146f,y+.162f,z-.018f),new(cx-.146f,y+.052f,z-.018f),.006f,trim);
        // Fly wheel: lateral ring and spokes on a horizontal axle.
        Vector3 center=new(cx+.213f,y+.258f,z);
        for(int i=0;i<14;i++){
            Vector3 P(int n)=>center+new Vector3(0,Cos(n*Mathf.Tau/14)*.083f,Sin(n*Mathf.Tau/14)*.083f);
            k.Rod(P(i),P(i+1),.009f,trim);
            if(i%3==0)k.Rod(center,P(i),.004f,metal);
        }
        k.Rod(center,center+Vector3.Right*.027f,.017f,ink);
        // Belt attaches the upper hand wheel to the drive at pedal height.
        k.Rod(center+Vector3.Forward*.062f,new(center.X,.18f,z-.045f),.006f,"#77553c",KACloth);
        k.Rod(center+Vector3.Back*.062f,new(center.X,.18f,z+.045f),.006f,"#77553c",KACloth);
        k.Rod(new(cx+.065f,y+.313f,z),new(cx+.065f,y+.363f,z),.022f,dye,KACloth);
        // Folded stock is a pile, not a second line of freestanding boxes.
        for(int j=0;j<4;j++)
            k.Box(width*.352f,y+.013f+j*.026f,z,width*(.205f-j*.012f),.026f,depth*(.62f-j*.035f),
                j%2==0?dye:KAPaper,KACloth);
        float sz=-d*.349f,sw=Min(.53f,w*.42f),sd=Min(.28f,d*.24f);
        k.Box(0,.421f,sz,sw,.07f,sd,wood);
        foreach(int s in new[]{-1,1})k.Box(s*sw*.369f,.198f,sz,.05f,.396f,sd*.85f,wood);
    }

    private static void V2Divider(KitRoom k,float w,float d,uint v,string wood,string dye){
        const string shade="#4b3b34",frame="#785b41";float h=1.73f;
        // Closed storage to one side, a rail with hung cloth to the other:
        // turn the cabinet into a privacy edge instead of a wall of boxes.
        float z=d*.09f,dep=d*.74f,cab=w*.46f,x=-w*.245f;
        k.Box(0,.10f,z,w*.94f,.19f,dep,frame);
        k.Box(x,h*.51f,z,cab,h-.12f,dep,wood);
        k.Box(x,h*.50f,z-dep*.51f,cab*.85f,h*.80f,.028f,KATint(v,1));
        k.Box(x+cab*.27f,1.0f,z-dep*.55f,.024f,.132f,.022f,KAPaper,KAMetal);
        k.Box(0,h,z,w*.96f,.055f,dep*.99f,wood);
        k.Box(w*.455f,h*.50f,z,w*.05f,h,dep,wood);
        k.Box(w*.223f,.49f,z,w*.43f,.046f,dep*.98f,wood);
        k.Rod(new(x+cab*.45f,1.51f,z),new(w*.45f,1.51f,z),.016f,shade);
        for(int n=0;n<3;n++){
            float px=w*(.083f+.123f*n),len=.59f+.08f*((v+(uint)n)%3);
            k.Rod(new(px,1.515f,z),new(px,1.39f,z),.008f,shade);
            float sleeve=Min(.075f,w*.046f);
            k.Box(px,1.36f-len*.5f,z,width(w,n),len,dep*.23f,KATint(v,n+2),KACloth);
            k.Rod(new(px,1.34f,z),new(px+sleeve,1.24f,z),.026f,KATint(v,n+2),KACloth);
        }
        static float width(float total,int i)=>Min(.16f,total*(.096f+.009f*(i%2)));
        for(int j=0;j<3;j++)
            k.Box(w*.235f,.226f+j*.061f,z,w*(.31f-j*.022f),.058f,dep*.69f,KATint(v,j),KACloth);
        // A half-width reed side frame gives the piece two distinct faces.
        for(int j=0;j<5;j++)
            k.Box(w*(.005f+j*.09f),.95f,z+dep*.479f,.014f,1.39f,.021f,KAReed);
        k.Box(x,h+.121f,z,cab*.74f,.182f,dep*.60f,KAReed,KACloth);
        k.Box(x,h+.222f,z,cab*.78f,.024f,dep*.61f,dye,KACloth);
    }

    private static void V2FamilyMat(KitRoom k,float w,float d,V2Dwelling use,uint v,string wood,string dye){
        string grass="#b29568",warp="#795f45";k.Box(0,.014f,0,w,.026f,d,warp,KACloth);
        k.Box(0,.029f,0,w*.95f,.004f,d*.91f,grass,KACloth);
        for(int n=0;n<5;n++)foreach(int side in new[]{-1,1})
            k.Box(side*w*(.31f+n*.028f),.033f,0,w*.009f,.003f,d*.84f,n%2==0?dye:warp,KACloth);
        if((use is V2Dwelling.School or V2Dwelling.Meals) && w>.83f && d>.54f){
            if(use==V2Dwelling.School)V2FloorDesk(k,w,d,v,wood,dye);
            else V2MealCircle(k,w,d,v,wood,dye);
            return;
        }
        float r=Min(.105f,d*.19f);
        k.Rod(new(-w*.446f,.034f+r,d*.25f),new(w*.11f,.034f+r,d*.25f),r,KATint(v,1),KACloth);
        for(int i=0;i<2;i++){
            float x=w*(-.34f+.27f*i);
            k.Rod(new(x,.034f+r,d*.25f),new(x+.016f,.034f+r,d*.25f),r+.004f,warp,KACloth);
        }
        float a=w*.27f;
        k.Box(a,.169f,d*.20f,w*.32f,.27f,d*.44f,wood);
        k.Box(a,.324f,d*.20f,w*.335f,.043f,d*.465f,KAReed);
        k.Box(a,.174f,-d*.025f,w*.108f,.042f,.02f,KATint(v,2));
        k.Box(-.12f*w,.072f,-.199f*d,w*.37f,.083f,d*.30f,dye,KACloth);
        k.Box(-.12f*w,.117f,-.199f*d,w*.30f,.012f,d*.23f,KATint(v,4),KACloth);
    }
}
