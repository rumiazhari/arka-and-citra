using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private readonly Dictionary<int,KAV2Front?> kav2NicheByParcel=new();
    // A full returnable carboy or sewing table is not shrunk into a 10 cm
    // shelf. The alternative is the thing a household can hang vertically:
    // hoop, pot lid, sachet strip, collection tag, small hand tools.
    private KAV2Front? KAV2FitNiche(Persil h)
    {
        if(h.Use<1 || h.Use>13)return null;
        if(kav2NicheByParcel.TryGetValue(h.Key,out var found))return found;
        if(kav2FrontByParcel.TryGetValue(h.Key,out var wide)&&wide!=null)return null;
        float maxWidth=Min(1.06f,h.Width*.5f-.84f);
        if(maxWidth<.40f)return null;
        float sign0=h.Key%2==0?1:-1;
        var f=h.Out;var s=f.Orthogonal();var ns=KAV2NearParcels(h);
        foreach(float sign in new[]{sign0,-sign0}){
            foreach(float gain in new[]{1f,.76f}){
                float w=maxWidth*gain,d=(h.RoadWidth>2.0f?.137f:.108f)*gain;
                // Shallow lower wall: top at <=1.56 m, below the meter/RT marker.
                float x=sign*(.73f+w*.5f),z=.014f+d*.5f;
                var b=new KAV2Front(h.Door+s*x+f*z,s,f,w,d,x,z);
                if(KAV2FitsCorridor(h,b,ns)){kav2NicheByParcel.Add(h.Key,b);return b;}
            }
        }
        kav2NicheByParcel.Add(h.Key,null);return null;
    }

    private void KAV2CheckNiches()
    {
        var homes=parcels.Where(h=>kav2NicheByParcel.TryGetValue(h.Key,out var f)&&f!=null).ToList();
        int labels=homes.Select(h=>h.Use).Distinct().Count();
        float depth=0;
        foreach(var h in homes){
            var f=kav2NicheByParcel[h.Key]!;
            if((kav2FrontByParcel.TryGetValue(h.Key,out var full)&&full!=null) || f.D>.139f ||
                f.Cuts(h.Door-h.Out*.08f,h.Door+h.Out*1.50f,Body+.065f) ||
                !KAV2FitsCorridor(h,f,KAV2NearParcels(h)))
                throw new InvalidOperationException($"KAV2 rak gang sempit memakan jalur {h.Key}");
            depth=Max(depth,f.D);
        }
        if(homes.Count<8 || labels<4)throw new InvalidOperationException($"KAV2 rak gang belum teruji {homes.Count}");
        GD.Print($"KAV2NICHES rak_terpasang={homes.Count} jenis={labels} RW=" +
            $"{homes.Where(h=>h.RW>0).Select(h=>h.RW).Distinct().Count()} menjorok_maks={depth:F3} jalur=aman");
    }

    private bool KAV2InstallNiche(Persil h,Joinery wood,Joinery steel,Joinery pigment,Joinery cloth,out float x)
    {
        x=0;var b=KAV2FitNiche(h);if(b==null)return false;x=b.X;
        float X(float u)=>b.X+u*b.W;
        float Z(float t)=>b.Z+(t-.5f)*b.D;
        void Pl(Joinery j,float u,float y,float z,float w,float hh,float d,string c)=>
            j.Plank(X(u),y,Z(z),b.W*w,hh,b.D*d,c);
        void Rod(Joinery j,float a,float ay,float az,float bb,float by,float bz,float radius,string c,int faces=6)=>
            j.Beam(new(X(a),ay,Z(az)),new(X(bb),by,Z(bz)),radius,c,faces);
        void Hoop(Joinery j,float ox,float cy,float z,float r,float tube,string col,int sides=14){
            for(int k=0;k<sides;k++){
                float a=Tau*k/sides,bb=Tau*(k+1)/sides;
                j.Beam(new(X(ox)+r*Cos(a),cy+r*Sin(a),Z(z)),new(X(ox)+r*Cos(bb),cy+r*Sin(bb),Z(z)),
                       tube,col,5);
            }
        }
        void Plate(Joinery j,float ox,float cy,float z,float rad,string c){
            var a=new Color(c);
            for(int k=0;k<12;k++){
                float p=Tau*k/12f,q=Tau*(k+1)/12f;
                j.Shape.FlatTri(new(X(ox)+rad*Cos(p),cy+rad*Sin(p),Z(z)),
                    new(X(ox)+rad*Cos(q),cy+rad*Sin(q),Z(z)),new(X(ox),cy,Z(z+.13f)),a.Darkened(k%4*.023f));
            }
        }
        void Rail(float ht,string c){
            Pl(wood,0,ht,.23f,.92f,.059f,.35f,c);
            foreach(int ss in new[]{-1,1})Pl(steel,ss*.390f,ht,.42f,.023f,.022f,.09f,"#65685d");
        }
        void Shutter(float ht,float bot,string color){
            // Hinges anchored on the jamb, with a single break between boards.
            for(int i=0;i<4;i++)
                Pl(pigment,-.345f+i*.231f,(ht+bot)*.5f,.17f,.223f,ht-bot,.17f,color);
            foreach(int s in new[]{-1,1})Pl(wood,s*.456f,(ht+bot)/2,.20f,.034f,ht-bot+.024f,.18f,"#836b52");
        }
        switch(h.Use){
        case 1: case 8: case 12: {
            // Prep kitchen: enamel lids hang vertically above a folded ledge.
            Rail(1.43f,"#897153"); float rr=Min(.148f,b.W*.144f);
            for(int i=0;i<2;i++){
                float u=i==0?-.218f:.155f;float r=i==0?rr:rr*.75f,y=i==0?1.205f:1.258f;
                Rod(steel,u,y+r,.6f,u,1.426f,.45f,.007f,"#797e70",5);
                Plate(steel,u,y,.55f,r,i==0?"#87988d":"#9b9781");
                Hoop(steel,u,y,.61f,r,.008f,"#b0b0a0");
                Pl(wood,u,y,.88f,.086f,.031f,.2f,"#705943");
            }
            Pl(wood,0,.891f,.51f,.89f,.055f,.91f,"#988265");
            break;
        }
        case 2: case 11:{
            // A coiled service hose with a real coupling. Do not put an
            // implausibly tiny water barrel in a lane too thin for a carboy.
            float r=Min(.175f,b.W*.223f),ox=-.123f,cy=1.160f;
            Rail(1.40f,"#7d715c");
            Pl(steel,ox,cy+r+.018f,.47f,.234f,.047f,.55f,"#727b70");
            for(int j=0;j<3;j++)Hoop(pigment,ox,cy,.44f+.16f*j,r-.018f*j,.010f,h.Use==11?"#6c8c83":"#535d56",16);
            Rod(pigment,ox+.03f,cy-r,.70f,.17f,.904f,.61f,.010f,"#657d77");
            Rod(steel,.17f,.910f,.61f,.26f,.950f,.63f,.016f,"#9ca595");
            Pl(steel,.34f,1.101f,.42f,.092f,.110f,.46f,"#8c9487");
            Rod(steel,.31f,1.174f,.52f,.38f,1.174f,.52f,.013f,"#7a8b7a");
            break;
        }
        case 3: case 13:{
            Shutter(1.49f,.835f,"#79876e");
            Rod(steel,-.43f,1.47f,.71f,.43f,1.47f,.71f,.012f,"#696e60");
            int count=b.W<.61f?3:4;
            for(int i=0;i<count;i++){
                float u=-.34f+i*(.66f/(count-1));
                int packets=2+(h.Key/7+i)%3;
                for(int j=0;j<packets;j++){
                    float ht=1.386f-j*.100f;
                    Pl(cloth,u,ht,.71f,.126f,.104f,.10f,i%2==0?"#be8557":"#86956d");
                    Pl(pigment,u,ht+.021f,.811f,.086f,.019f,.054f,"#d6c995");
                }
            }
            Pl(wood,0,.840f,.48f,.94f,.062f,.89f,"#9b8363");break;
        }
        case 4:{
            Pl(wood,-.14f,1.239f,.31f,.480f,.435f,.40f,"#9c8368");
            Pl(steel,-.14f,1.243f,.55f,.417f,.366f,.122f,"#a1ae9e");
            Rail(.912f,"#8f7f62");Pl(wood,.28f,1.109f,.60f,.162f,.222f,.28f,"#7b8474");
            Rod(steel,.26f,1.213f,.67f,.22f,1.347f,.67f,.008f,"#939a8d");
            Rod(steel,.28f,1.213f,.67f,.34f,1.353f,.67f,.008f,"#a0a79a");break;
        }
        case 5:{
            // Small dry-goods hatch: hanging scoop plus analogue scale dial.
            Shutter(1.45f,.93f,"#9b8d69");float r=Min(.113f,b.W*.134f);
            Plate(pigment,-.206f,1.264f,.54f,r,"#c7c3a3");Hoop(steel,-.206f,1.264f,.69f,r,.007f,"#757b6a");
            Rod(steel,-.206f,1.264f,.83f,-.155f,1.305f,.83f,.006f,"#6d705e");
            Rod(wood,.203f,1.399f,.65f,.19f,1.189f,.66f,.014f,"#937552");
            Plate(steel,.180f,1.122f,.65f,r*.71f,"#a5a698");
            Pl(wood,0,.891f,.50f,.92f,.056f,.89f,"#927954");break;
        }
        case 6:{
            Rail(1.431f,"#849283");float wid=Min(.243f,b.W*.225f);
            for(int i=0;i<2;i++){
                float xx=X(i==0?-.205f:.238f),y=1.404f-.039f*i;
                var hook=new Vector3(xx,y,Z(.68f));var l=new Vector3(xx-wid*.49f,y-.126f,Z(.71f));
                var rr=new Vector3(xx+wid*.49f,y-.126f,Z(.71f));var dye=i==0?"#a0a790":"#929e94";
                steel.Beam(hook,l,.006f,dye,4);steel.Beam(l,rr,.006f,dye,4);steel.Beam(rr,hook,.006f,dye,4);
                Pl(cloth,i==0?-.205f:.238f,y-.229f,.59f,.129f,.199f,.13f,i==0?"#a48d78":"#82958f");
            }
            Pl(wood,.31f,.873f,.43f,.25f,.113f,.60f,"#8d795e");break;
        }
        case 7:{
            Shutter(1.423f,.953f,"#a58e71");
            for(int i=0;i<3;i++){
                float u=(i-1)*.257f;
                Rod(steel,u,1.267f,.22f,u,1.267f,.84f,.009f,"#9e9c8b");
                Rod(cloth,u,1.267f,.42f,u,1.267f,.74f,Min(.041f,b.W*.062f),
                  i==0?"#8b6872":i==1?"#738c86":"#a28b57",8);
                Pl(wood,u,1.268f,.79f,.105f,.087f,.079f,"#8c7858");
            }
            Pl(cloth,.10f,1.015f,.54f,.487f,.073f,.24f,"#798a82");break;
        }
        case 9:{
            Shutter(1.455f,.943f,"#927b66");
            for(int i=0;i<4;i++){
                float x0=(i-1.5f)*.190f;
                Rod(steel,x0,1.367f,.64f,x0+.017f,1.130f+(i%2)*.037f,.64f,.012f,"#939a8b");
                Rod(steel,x0-.028f,1.377f,.64f,x0,1.362f,.64f,.008f,"#a4aa9b");
                Rod(steel,x0+.028f,1.377f,.64f,x0,1.362f,.64f,.008f,"#a4aa9b");
            }break;
        }
        case 10:{
            Shutter(1.429f,.876f,"#859482");
            for(int j=0;j<2;j++){
                Pl(wood,0,1.010f+j*.180f,.48f,.83f,.044f,.57f,"#a59274");
                for(int i=0;i<3;i++)Pl(pigment,-.24f+i*.23f,1.062f+j*.180f,.51f,.17f,.093f,.080f,i%2==0?"#ae865e":"#bdad70");
            }
            Pl(steel,.265f,.923f,.64f,.181f,.030f,.206f,"#66786f");break;
        }
        default:return false;
        }
        return true;
    }
}
