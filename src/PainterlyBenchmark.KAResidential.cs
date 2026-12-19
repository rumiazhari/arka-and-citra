using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private const FinishKind KACloth=FinishKind.Fabric, KAMetal=FinishKind.Iron,
        KATile=FinishKind.Ceramic, KAPaint=FinishKind.Paint;
    private static readonly string[] KADyes=["#8c493b","#c5974c","#4c7973","#547589","#ab7160","#76905e"];
    private const string KAPaper="#e8d8ad", KAReed="#ad8658", KADark="#4b3c37";

    private static uint KAHouseholdSeed(Persil h,int floor,int salt=0){
        uint v=unchecked((uint)h.Key*2654435761u+(uint)(h.Families*103+floor*1471+salt*131));
        v^=v>>16; v=unchecked(v*2246822519u); return v^(v>>13);
    }
    private static string KATint(uint seed,int i)=>KADyes[(int)((seed+(uint)i)%6)];
    private static bool KAHabited(Persil h)=>h.Use<14 && h.People>0;

    private static uint KABaySeed(Persil h,Space b,int f)
        =>KAHouseholdSeed(h,f,unchecked(b.Kind.Length+29*(int)Round(b.C.X*10)+43*(int)Round(b.C.Y*10)));

    private static uint KALivingUse(Persil h,int f,uint seed) => f==0 && h.Key==511549 ? 0u : f==0 && h.Key==456705 ? 1u : (seed>>8)%4;

    // Semantic tags for review tools, not physics and not an object tally.
    private static void KAResidentialNote(HousePlan plan,Space b,int f,Node3D node){
        if(!KAHabited(plan.Home))return;
        uint v=KABaySeed(plan.Home,b,f);
        string activity(uint layout)=>layout switch{
            0=>"buku latihan;kotak pensil;penggaris;gelas",
            1=>"tudung saji;dua piring;gelas;nampan",
            2=>"kain lipat;kotak alat;gulungan benang;alat reparasi",
            _=>"nampan;teko;cangkir;piring kudapan"
        };
        string groups=b.Kind switch{
            "Tamu" when b.W-.04f<.90f || b.L-.04f<.55f => "tikar berlapis;bantal duduk;gelas enamel",
            "Tamu" => "tikar berlapis;bantal duduk;keranjang;meja rendah;"+activity(KALivingUse(plan.Home,f,v)),
            "Meja" => "meja kerja;bangku;"+activity(v%4),
            "Lemari" => "lemari laci;bak simpan;rak baju lipat;label isi",
            "Kamar" or "Tirai" when ServiceDepth(b)>=.72f => "kotak kolong dipan;rak atas;buntalan kain;bingkai gambar",
            "Lipat" => "rak atas;alas tidur lipat;keranjang;gantungan kain",
            _ => ""
        };
        if(groups.Length>0)node.SetMeta("ka_den_groups",groups);
    }

    // All additions are rendered only per visit, into KitRoom's existing
    // per-material batches. Never resize a bay or add a physics body.
    private static bool KAResidentialDress(HousePlan plan,Space b,int f,KitRoom k,string dye,string wood){
        var h=plan.Home;
        if(!KAHabited(h))return false;
        uint v=KABaySeed(h,b,f);
        float w=b.W-.04f,d=b.L-.04f;
        if(b.Kind is "Kamar" or "Tirai"){KASleepWall(k,b,h,f,v,wood);return false;}
        if(b.Kind=="Lipat"){KAFoldedShelf(k,w,d,v,wood);return false;}
        if(b.Kind=="Lemari"){KAHouseStorage(k,w,d,v,wood);return true;}
        if(b.Kind=="Meja"){KAOccupiedTable(k,w,d,(int)(v%4),v,wood,false);return true;}
        if(b.Kind!="Tamu")return false;

        // Thick woven centre, piping and contrasted inset to break up the
        // rectangular mass from both the cropped and standing cameras.
        k.Box(0,.012f,0,w*.98f,.022f,d*.96f,KAReed,KACloth);
        k.Box(0,.024f,0,w*.87f,.002f,d*.86f,KATint(v,0),KACloth);
        k.Box(0,.026f,0,w*.82f,.002f,d*.77f,KAReed,KACloth);
        foreach(int s in new[]{-1,1}) for(int i=0;i<4;i++)
            k.Box(s*w*(.34f+i*.018f),.028f,0,.006f,.002f,d*.72f,dye,KACloth);
        if(w<.90f || d<.55f){
            // Preserve the original compact cushion-led Tamu, not a
            // walkable corridor. Small parcels get large readable silhouettes.
            k.Box(-w*.22f,.071f,d*.15f,w*.46f,.086f,d*.49f,KATint(v,3),KACloth);
            k.Box(w*.22f,.055f,d*.20f,w*.27f,.054f,d*.31f,KATint(v,1),KACloth);
            float r=Min(.045f,Min(w,d)*.12f);
            k.Rod(new(w*.20f,.032f,-d*.25f),new(w*.20f,.15f,-d*.25f),r,KAPaper,KATile);
            return true;
        }

        int use=(int)KALivingUse(h,f,v);
        KAOccupiedTable(k,w,d,use,v,wood,true);
        return true;
    }

    private static void KAOccupiedTable(KitRoom k,float w,float d,int use,uint v,string wood,bool ground){
        // Fractional ornaments sit against a real dining/study surface and
        // stay within its outline in even the tightest 1.2x0.8 m living bay.
        float x=ground?-w*.09f:0,z=ground?d*.12f:d*.19f;
        float tw=ground?Min(.79f,w*.61f):w*.89f;
        float td=ground?Min(.47f,d*.57f):d*.54f;
        float y=ground ? (use==1 ? .32f : .37f) : .74f;
        k.Box(x,y,z,tw,.052f,td,wood);
        k.Box(x,y-.043f,z,tw*.9f,.061f,td*.86f,KADark);
        foreach(int s in new[]{-1,1})foreach(int t in new[]{-1,1})
            k.Box(x+s*tw*.408f,y*.474f,z+t*td*.367f,.044f,y*.948f,.044f,wood);
        if(ground){
            k.Box(w*.324f,.078f,0,w*.22f,.126f,d*.46f,KATint(v,3),KACloth);
            k.Box(w*.315f,.052f,-d*.349f,w*.21f,.078f,d*.19f,KATint(v,4),KACloth);
            float bw=w*.25f,bd=d*.22f,bx=-w*.295f,bz=-d*.331f;
            k.Box(bx,.12f,bz,bw,.24f,bd,KAReed,KACloth);
            k.Box(bx,.247f,bz,bw*.98f,.028f,bd*.99f,wood);
            k.Box(bx,.172f,bz-bd*.5f+.006f,bw*.41f,.042f,.013f,KADark);
        }else{
            // Preserve the existing Meja's paired seat facing the working area.
            k.Box(0,.415f,-d*.31f,w*.78f,.067f,d*.26f,KATint(v,0));
            foreach(int s in new[]{-1,1})
                k.Box(s*w*.302f,.202f,-d*.31f,.047f,.403f,d*.23f,wood);
        }
        float top=y+.026f;
        float X(float a)=>x+tw*a;
        float Z(float a)=>z+td*a;
        void Pack(float a,float c,float width,float depth,float yy,float thick,string tint,FinishKind kind=KACloth)
            =>k.Box(X(a),yy+thick/2,Z(c),tw*width,thick,td*depth,tint,kind);
        void Cup(float a,float c,float radius,float height,string tint,FinishKind kind=KATile){
            float r=Min(tw,td)*radius;
            k.Rod(new(X(a),top,Z(c)),new(X(a),top+height,Z(c)),r,tint,kind);
            k.Rod(new(X(a),top+height,Z(c)),new(X(a),top+height+.008f,Z(c)),.8f*r,KADark,kind);
        }
        if(use==0){
            // Homework, not a generic stack of cubes: page fold, workbook,
            // ruler, pencil box, cup, and bag on the adjacent floor.
            Pack(-.15f,.14f,.23f,.50f,top,.012f,KAPaper);
            Pack(.085f,.14f,.23f,.50f,top,.012f,"#ede1ba");
            Pack(-.032f,.14f,.018f,.44f,top+.012f,.006f,KADark);
            for(int i=0;i<3;i++)
                Pack(.086f,.01f+i*.11f,.16f,.016f,top+.012f,.001f,"#b4a08d");
            Pack(-.27f,-.30f,.30f,.24f,top,.031f,KATint(v,0));
            Pack(.19f,-.28f,.32f,.058f,top,.018f,"#cc9e53",KAPaint);
            Pack(.34f,.14f,.093f,.52f,top,.035f,KATint(v,1),KAPaint);
            Cup(.31f,-.29f,.075f,.084f,"#92a894");
        }else if(use==1){
            // Nasi and lauk cluster: elevated food cover, dinner plates,
            // glasses and flat serving tray, all recognisable from the threshold.
            float r=Min(tw*.17f,td*.28f);
            k.Rod(new(X(0),top,Z(.06f)),new(X(0),top+.046f,Z(.06f)),r,"#ac9561",KACloth);
            k.Rod(new(X(0),top+.043f,Z(.06f)),new(X(0),top+.096f,Z(.06f)),r*.75f,"#c1a36b",KACloth);
            Pack(0,.06f,.075f,.075f,top+.094f,.033f,KADark);
            foreach(int s in new[]{-1,1}){
                Cup(s*.31f,.025f,.118f,.016f,KAPaper);
                Cup(s*.27f,-.28f,.063f,.09f,KATint(v,2));
            }
            Pack(.032f,.35f,.40f,.10f,top,.018f,KATint(v,4));
        }else if(use==2){
            // Keep fabrics, thread and repair tools as another household use,
            // not a 'business' identity inferred from the map registry.
            for(int j=0;j<4;j++)
                Pack(-.20f,.09f,.42f-j*.046f,.57f-j*.065f,top+j*.026f,.027f,KATint(v,j));
            Pack(.19f,-.25f,.31f,.24f,top,.037f,wood);
            for(int i=0;i<3;i++)
                Cup(.11f+i*.105f,-.24f,.058f,.09f+i*.012f,KATint(v,i),KACloth);
            Pack(.24f,.20f,.32f,.054f,top,.017f,"#c8b999",KAMetal);
            Pack(.12f,.275f,.099f,.14f,top,.026f,KATint(v,2),KAPaint);
        }else{
            Pack(-.18f,.095f,.53f,.67f,top,.026f,KATint(v,1),KAPaint);
            Cup(-.225f,.08f,.135f,.19f,"#778f86");
            Cup(-.015f,.18f,.076f,.082f,KAPaper);
            Cup(-.01f,-.14f,.076f,.082f,"#e1aa69");
            Pack(.255f,.15f,.32f,.49f,top,.038f,KATint(v,2));
            Pack(.255f,.16f,.28f,.42f,top+.037f,.018f,KAPaper);
            Pack(.30f,-.32f,.22f,.16f,top,.045f,KAReed,KACloth);
        }
    }

    private static void KASleepWall(KitRoom k,Space b,Persil h,int f,uint v,string wood){
        float w=b.W-.19f, back=b.L*.5f-.09f, bed=Min(1.98f,w),x=(bed-w)*.5f;
        float sleepD=Min(1.06f,ServiceDepth(b)-.13f);
        if(sleepD<.59f)return; // avoid the forward edge in very shallow rooms
        for(int i=0;i<3;i++){
            float px=x+(i-1)*Min(.43f,bed*.30f),z=back-.39f,ww=Min(.34f+(i%2)*.035f,bed*.28f);
            k.Box(px,.103f,z,ww,.202f,.33f,KATint(v,i),i==1?KACloth:FinishKind.Wood);
            k.Box(px,.209f,z,ww+.011f,.029f,.338f,i==1?KAPaper:wood,KACloth);
            k.Box(px,.132f,z-.166f,.083f,.025f,.018f,KADark);
        }
        // All vertical clutter occupies only the bed's rear/service part,
        // high enough to clear the upper bunk and the window sash.
        bool bunk=h.People>4 && f>0;
        float sh=bunk?2.11f:2.075f,sx=x+bed*.15f,sw=Min(.88f,w*.48f);
        k.Box(sx,sh,back-.136f,sw,.045f,.235f,wood);
        foreach(int i in new[]{-1,1})
            k.Box(sx+i*sw*.372f,sh-.087f,back-.09f,.035f,.151f,.14f,wood);
        for(int j=0;j<3;j++){
            float ox=sx+sw*(j-1)*.294f,ht=.095f+(j%2)*.074f;
            k.Box(ox,sh+.024f+ht*.5f,back-.157f,sw*.228f,ht,.17f,KATint(v,2+j),KACloth);
            k.Box(ox,sh+.024f+ht*.59f,back-.245f,sw*.161f,.019f,.009f,KAPaper,KACloth);
        }
        float wall=-w*.29f;
        k.Box(wall,bunk?2.40f:2.31f,back-.034f,.29f,.22f,.028f,wood);
        k.Box(wall,bunk?2.40f:2.31f,back-.051f,.251f,.177f,.009f,KAPaper,KAPaint);
        for(int i=0;i<2;i++)
            k.Box(wall-.04f+i*.096f,bunk?2.39f:2.30f,back-.057f,.055f,.062f,.005f,KATint(v,3+i),KAPaint);
    }

    private static void KAFoldedShelf(KitRoom k,float w,float d,uint v,string wood){
        if(w<.30f || d<.26f)return;
        float sw=Min(w*.86f,.79f),sd=Min(d*.60f,.19f),z=d*.424f-sd*.5f;
        k.Box(0,1.78f,z,sw,.043f,sd,wood);
        foreach(int s in new[]{-1,1}) k.Box(s*sw*.36f,1.694f,z,.037f,.128f,sd*.85f,wood);
        for(int i=0;i<3;i++)
            k.Box(-sw*.15f,1.827f+i*.068f,z,sw*.54f,.067f,sd*.86f,KATint(v,i),KACloth);
        k.Box(sw*.315f,1.908f,z,sw*.245f,.206f,sd*.90f,KAReed,KACloth);
        k.Box(sw*.315f,2.019f,z,sw*.249f,.027f,sd*.95f,wood);
        k.Box(-sw*.28f,1.37f,z+sd*.30f,sw*.24f,.24f,.026f,KATint(v,4),KACloth);
    }

    private static void KAHouseStorage(KitRoom k,float w,float d,uint v,string wood){
        float ww=w*.92f, dd=d*.89f;
        // Back and sides define a shallow free-standing wall cabinet
        // within the footprint already owned by Lemari.
        k.Box(0,.88f,dd*.46f,ww,1.76f,.026f,wood);
        foreach(int i in new[]{-1,1})k.Box(i*ww*.471f,.88f,0,ww*.054f,1.76f,dd,wood);
        k.Box(0,.085f,0,ww,.17f,dd,wood);
        k.Box(0,1.748f,0,ww,.049f,dd,wood);
        foreach(int i in new[]{-1,1}){
            k.Box(i*ww*.222f,.404f,-dd*.432f,ww*.428f,.461f,.034f,KATint(v,2));
            k.Box(i*ww*.072f,.439f,-dd*.481f,.039f,.095f,.022f,KAPaper,KAMetal);
        }
        for(int row=0;row<3;row++){
            float y=.646f+row*.365f;
            k.Box(0,y,0,ww,.041f,dd,wood);
            for(int i=0;i<3;i++){
                float cx=ww*(i-1)*.278f,height=.111f+(i+row)%3*.039f;
                string color=row==0?KAReed:KATint(v,i+row);
                k.Box(cx,y+.023f+height*.5f,0,ww*.235f,height,dd*.68f,color,KACloth);
                k.Box(cx,y+.047f+height*.5f,-dd*.342f,ww*.129f,.031f,.009f,KAPaper,KAPaint);
            }
        }
    }

    private void KAResidentialThreshold(Persil h,Node3D full){
        if(!KAHabited(h))return;
        // Right-hand front wall sits clear of the doorway and its handle.
        // Above the existing window head and not over a standing pad.
        float available=(h.Width-h.EntryWidth)*.5f;
        if(available<.22f)return;
        float x=h.EntryWidth*.5f+available*.53f,w=Min(.56f,available*.76f);
        var node=LocalRoom(full,"Barang di atas pintu",h.Door,-h.Out);
        node.SetMeta("ka_den_groups","rak atas pintu;wadah berlabel");
        var k=new KitRoom(this,node);
        uint v=KAHouseholdSeed(h,0);
        k.Box(x,2.127f,.074f,w,.039f,.126f,KAReed);
        foreach(int s in new[]{-1,1})
            k.Box(x+s*w*.32f,2.078f,.065f,.029f,.08f,.10f,KAReed);
        for(int i=0;i<3;i++){
            float px=x+(i-1)*w*.294f,ht=.067f+((i+(int)(v%3))%3)*.025f;
            k.Box(px,2.147f+ht/2,.073f,w*.234f,ht,.101f,KATint(v,i),KACloth);
            k.Box(px,2.15f+ht*.58f,.126f,w*.154f,.011f,.006f,KAPaper,KAPaint);
        }
        k.Finish();
    }
}
