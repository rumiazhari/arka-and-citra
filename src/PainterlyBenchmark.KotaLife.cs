using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // River platforms stand outside the public towpath. Keep both bridge
    // mouths free even at the bends, where the two shores run diagonally.
    private void BuildRiverLife(){
        var bamboo=new Joinery();var zinc=new Joinery();var fabric=new Joinery();var green=new Sculpt();
        foreach(int side in new[]{-1,1}){
            for(int i=4;i<844;i+=5){
                if(Abs(i-224)<6 || Abs(i-601)<6)continue;
                float z=i+.16f,len=R(3.17f,4.71f),reach=R(1.04f,2.59f);
                float height=R(1.85f,2.71f);int use=(i/5+side+2)%7;
                Vector3 P(float u,float y,float d)=>new(Kali(z+u)+(side<0?0:-25)+d*side,-5.6f+y,z+u);
                if(use==0){
                    var outlet=P(.44f,-.63f,.92f);
                    zinc.Beam(P(.44f,-.63f,0),outlet,.14f,"#867660",10);
                    zinc.Beam(outlet,P(.44f,-.63f,.95f),.118f,"#262e26",10);
                    for(int j=0;j<26;j++){
                        float a=R(1,4.65f);
                        green.Leaf(P(a,-1.75f,.18f),P(a+.19f,R(-1.35f,-.41f),R(.21f,.71f)),.115f,new("#778947"));
                    }
                    continue;
                }
                for(int j=0;j<3;j++){
                    float u=j*len/2;
                    bamboo.Beam(P(u,-2.12f,reach),P(u,use<3?.81f:height-.19f,reach),.052f,"#69503b");
                    bamboo.Beam(P(u,-1.19f,reach),P(u,-.12f,.06f),.042f,"#82634a");
                    bamboo.Beam(P(u,-.21f,0),P(u,-.21f,reach+.15f),.078f,"#634939");
                    if(use>=3)bamboo.Beam(P(u,-.25f,.07f),P(u,height,.07f),.046f,"#81613f");
                }
                for(float u=0;u<len-.13f;u+=.158f)
                    bamboo.Shape.FlatQuad(P(u,-.126f,0),P(u+.149f,-.126f,0),P(u+.149f,-.126f,reach+.11f),P(u,-.126f,reach+.11f),new(Pick(ScrapWood,i+(int)(u*11))));
                bamboo.Beam(P(0,.68f,reach),P(len,.68f,reach),.04f,"#785735");
                if(use>=3){
                    for(int j=0;j<8;j++){
                        float u=len*j/8,v=len*(j+1)/8;
                        var dye=new Color(use==4?"#9f754d":Pick(ScrapMetal,i+j/3));
                        zinc.Shape.FlatQuad(P(u,height,0),P(v,height+.026f,0),P(v,height-.23f,reach+.24f),P(u,height-.26f,reach+.24f),dye);
                        if(use==5||use==6){
                            float top=j is 3 or 4?.78f:height-.24f;
                            bamboo.Shape.FlatQuad(P(u,-.15f,reach),P(v,-.15f,reach),P(v,top,reach),P(u,top,reach),new(Pick(ScrapWood,i+j)));
                        }
                    }
                    foreach(float u in new[]{0f,len})
                        bamboo.Shape.FlatQuad(P(u,-.14f,0),P(u,-.14f,reach),P(u,height-.24f,reach),P(u,height,0),new("#94724e"));
                }
                if(use is 1 or 3 or 4){
                    float y=use==1?.72f:1.58f;
                    bamboo.Beam(P(0,y,reach),P(len,y,reach),.012f,"#56422f");
                    for(int j=0;j<5;j++){
                        float a=len*(.05f+.18f*j),b=a+.146f*len;
                        float bottom=y-R(.42f,.79f);
                        fabric.Shape.FlatQuad(P(a,y,reach),P(b,y,reach),P(b,bottom,reach+.11f),P(a,bottom+.025f,reach+.12f),new(Pick(ScrapCloth,i+j)));
                    }
                }
                if(use is 2 or 6){
                    var pin=P(len*.89f,0,.23f);
                    bamboo.Beam(pin,pin+Vector3.Up*4.1f,.05f,"#755b40");
                    for(int j=0;j<17;j++){
                        float a=j*2.4f;
                        var tip=pin+Vector3.Up*(4.1f-j*.06f);
                        green.Leaf(tip,tip+new Vector3(Cos(a)*1.63f,R(-.78f,1.2f),Sin(a)*1.6f),.44f,new(j%2==0?"#6e9049":"#486842"));
                    }
                }
            }
        }
        Place(bamboo,"#b7a688",world,.56f,FinishKind.Wood);Place(zinc,"#ada49a",world,.5f,FinishKind.Zinc);
        Place(fabric,"#e7d5b9",world,.37f,FinishKind.Fabric);Authored(green,Vector3.Zero,"#acba83",world,.43f,FinishKind.Leaf);
    }

    private void Pasar(Persil h,Node3D root,Joinery shop){
        float span=h.RoadWidth;
        if(span<4)return;
        // The entrance truss and its fabric valance span the market street.
        // Keep the ground clear for walkers, with both posts against the shops.
        float x=-h.Width*.45f;
        const string teal="#245752", gold="#ddad55";
        foreach(float z in new[]{.18f,span-.18f}){
            shop.Plank(x,2.13f,z,.13f,4.26f,.13f,teal);
            shop.Beam(new(x,2.76f,z),new(x,3.59f,Mathf.Lerp(z,span*.5f,.35f)),.06f,gold);
        }
        shop.Plank(x,3.68f,span*.5f,.118f,.68f,span-.27f,teal);
        foreach(float y in new[]{3.34f,4.02f})
            shop.Plank(x,y,span*.5f,.137f,.054f,span-.13f,gold);
        foreach(int side in new[]{-1,1}){
            var sign=Group("Gapura",new(x+.08f*side,3.68f,span*.5f),root);
            sign.RotateY(side*PI/2);
            Sign(sign,"PASAR SORE  •  KALI ANYAR",Vector3.Zero,.303f);
        }
        for(int i=0;i<21;i++){
            float z=.2f+(span-.4f)*i/21f;
            shop.Shape.FlatTri(new(x,3.33f,z),new(x,3.33f,z+.23f),new(x-.034f,3.05f,z+.115f),
                new(i%2==0?"#bd3927":"#f9e6ba"));
        }
    }

    private static void Produce(Joinery j,float x,float width,int key){
        string[] colors=["#b95632","#7b9b43","#e9ab43","#993d29"];
        for(int i=0;i<3;i++){
            float cx=x+width*(i-1)*.322f;
            for(int row=0;row<2;row++)
                j.Plank(cx,.925f+row*.069f,.65f,width*.31f,.053f,.03f,"#b28c57");
            for(int k=0;k<3;k++)for(int l=0;l<3;l++){
                float r=Min(width*.046f,.076f);
                var p=new Vector3(cx+(k-1)*width*.098f,.926f+(k==1?.066f:0),.22f+.157f*l);
                j.Beam(p,p+Vector3.Up*r*1.45f,r,colors[(key+i)%4],7);
            }
        }
    }

    private static void Terpal(Joinery j,float width,float reach,int seed){
        // Separate, sagging sheets follow the front posts of each stall.
        float half=Min(width*.48f,3.92f);
        Vector3 P(int i,float z){
            float f=i/10f;
            return new((2*f-1)*half,3.41f-.29f*z-.22f*Sin(PI*f),reach*z);
        }
        for(int i=0;i<10;i++){
            var a=P(i,1);var b=P(i+1,1);
            j.Shape.FlatQuad(P(i,0),P(i+1,0),b,a,new(i%5==0?"#ddc99b":Awnings[seed%6]));
            j.Beam(a,b,.018f,"#5f4b3a");
        }
        foreach(int i in new[]{0,10})
            j.Beam(P(i,1),P(i,0)-Vector3.Up*1.31f,.031f,"#79684e");
    }
    private void StreetTrade(Persil h,Node3D owner){
        var pos=h.Door;float w=h.Width;
        h.Fixture=null;
        if(w<2.55f)return;
        var root=Group("Serambi",GroundAt(pos,.063f),owner);
        root.Rotation=new(0,Atan2(h.Out.X,h.Out.Y),0);
        var pieces=new Joinery();var canvas=new Joinery();var timber=new Joinery();
        var pots=new Joinery();var foliage=new Joinery();var hardware=new Joinery();
        bool market=pos.DistanceTo(destinations[0])<31 && h.RoadWidth>4.2f;
        if(h.Use==14)Pasar(h,root,pieces);
        if(market && h.Use>0 && h.Use!=16 && h.Use!=19 && h.Key%3!=1)Terpal(canvas,w,1.64f+.14f*(h.Key%5),h.Key/7);
        float x=(h.Key%2==0?1:-1)*(w*.5f-.48f);
        // Local +X is the reverse of the parcel perimeter direction.
        if(h.Use>0 && w>3.6f && h.RoadWidth>=2.2f){
            float sign=Mathf.Sign(x);
            float span=Min(w*.5f-.95f,2.29f);
            x=sign*(.84f+span/2);
            if(h.Use is 13 or 16 or 19)KACivicFront(h.Use,x,span,timber,hardware,pieces);
            else{
            for(int j=0;j<9;j++)timber.Plank(x+span*(j/9f-.444f),.414f,.36f,span/9-.005f,.828f,.62f,Pick(ScrapWood,h.Key+j));
            timber.Plank(x,.846f,.36f,span+.06f,.066f,.71f,"#af8450");
            if(h.Use==14 || market && h.Key%3==0)Produce(pieces,x,span,h.Key);
            else if(h.Use is 1 or 8 or 12){
                for(int j=0;j<3;j++){
                    float a=x+span*(j-1)*.306f;
                    Spin(hardware,new(a,.88f,.35f),j==1?"#af8862":"#aeb4a5",(.118f,0),(.171f,.165f),(.183f,.21f),(.034f,.261f),(0,.303f));
                }
            }else{
                for(int j=0;j<5;j++){
                    float a=x+span*(j-2)*.18f;
                    Spin(pieces,new(a,.881f,.4f),Pick(Awnings,h.Key+j),(.075f,0),(.085f,.24f),(.046f,.3f),(.046f,.341f),(0,.341f));
                }
            }
            foreach(int s in new[]{-1,1})pieces.Plank(x+s*span*.49f,1.19f,.69f,.048f,2.37f,.048f,"#6e523d");
            pieces.Plank(x,1.82f,.69f,span,.07f,.062f,"#664831");
            for(int j=0;j<6;j++)
                pieces.Plank(x+span*(j/6f-.42f),1.66f,.69f,span*.14f,.265f,.033f,Pick(Awnings,h.Key+j/2));
            }
            KADenseShopStock(h,x,span,timber,canvas,hardware,pieces);
        }else if(w>4.6f && h.Key%4==0 && h.RoadWidth>=2.6f){
            Bike(root,new(Mathf.Sign(x)*(w/2-1.06f),0,.45f),PI/2+.08f);
        }else if(h.RoadWidth>1.55f || h.Key%3==1){
            Spin(pots,new(x,0,.247f),"#9d6844",(.137f,0),(.206f,.32f),(.216f,.373f),(0,.373f));
            for(int j=0;j<14;j++){
                float angle=j*2.4f;
                foliage.Shape.Leaf(new(x,.37f,.247f),new(x+.29f*Sin(angle),.62f+.039f*j,.34f+.21f*Cos(angle)),.092f,new(j%2==0?"#718949":"#45654b"));
            }
        }
        if(h.RoadWidth>=4.2f && w>4.55f && (h.Key%4!=0||h.Use>0)){
            float cx=(h.Use>0?-Mathf.Sign(x):1)*(w*.5f-1.06f);
            float cz=.74f;
            var fixture=h.Door+h.Out*cz-h.V[0].DirectionTo(h.V[1])*cx;
            bool clear=true;
            foreach(var other in around){
                if(other.Door.DistanceSquaredTo(fixture)>5)continue;
                var delta=other.Door+other.Out*.21f-fixture;
                if(Abs(delta.Dot(h.Out))<.8f && Abs(delta.Dot(h.Out.Orthogonal()))<1.26f){clear=false;break;}
            }
            if(clear){
                h.Fixture=fixture;
                if((h.Key%5==0 && h.Use!=16 && h.Use!=19) || h.Use==14)Pushcart(root,cx,cz,h.Key);
                else Bike(root,new(cx,0,cz),PI/2+.17f*Sin(h.Key));
            }
        }
        if(h.Families>0){
            pieces.Plank(.958f,1.72f,.047f,.51f,.228f,.073f,"#345e59");
            Sign(root,$"RT {h.RT:00}",new(.958f,1.72f,.095f),.105f);
        }
        pieces.Plank(-.86f,1.8f,.08f,.27f,.36f,.14f,"#747468");
        pieces.Plank(-.86f,1.83f,.16f,.18f,.11f,.032f,"#363b36");
        pieces.Beam(new(-.86f,1.96f,.05f),new(-.86f,2.88f,.05f),.016f,"#383732");
        if(h.Key%3==1){
            var top=new Vector3(.72f,3.68f,.73f);
            pieces.Beam(new(.72f,1.98f,.05f),top,.019f,"#685238");
            for(int j=0;j<2;j++){
                float y=3.67f-j*.245f;
                canvas.Shape.FlatQuad(new(.72f,y,.73f),new(1.38f,y-.07f,.89f),new(1.38f,y-.315f,.89f),new(.72f,y-.245f,.73f),new(j==0?"#c92c24":"#fff1d4"));
            }
        }
        Place(canvas,"#dfd0ba",root,.4f,FinishKind.Fabric);
        Place(timber,"#cd9a65",root,.57f,FinishKind.Wood);
        Place(pots,"#ba805b",root,.35f,FinishKind.Ceramic);
        Place(foliage,"#629047",root,.42f,FinishKind.Leaf);
        Place(hardware,"#bfb9a1",root,.29f,FinishKind.Iron);
        Place(pieces,"#d2bd9f",root,.43f,FinishKind.Paint);
    }

    // Reuse the market-counter envelope: no extra footprint enters the gang.
    // x and z are in Serambi's local frame (+z points out from the facade).
    private static void KACivicFront(int use,float x,float span,Joinery wood,Joinery iron,Joinery painted){
        const string green="#447970",ink="#344044",birch="#b98b61",cream="#eee1be";
        if(use==16){ // Sandals are left outside. No shoes on the prayer carpet.
            float w=Min(span,1.46f);
            foreach(float y in new[]{.13f,.38f,.65f})
                wood.Plank(x,y,.26f,w,.038f,.32f,birch);
            foreach(int s in new[]{-1,1})wood.Plank(x+s*(w/2-.026f),.35f,.26f,.044f,.69f,.32f,"#684f44");
            // Pairs of slip-ons on two shelves; leave some cubbies empty.
            for(int i=0;i<3;i++)for(int side=-1;side<=1;side+=2){
                float a=x+(i-1)*w*.274f+side*.054f,y=i==1?.411f:.161f;
                float z=.259f+side*.011f;
                painted.Plank(a,y,z,.089f,.024f,.21f,i==1?"#474e5c":ink);
                painted.Beam(new(a-.033f,y+.013f,z+.032f),new(a,y+.05f,z+.060f),.012f,cream,5);
                painted.Beam(new(a,y+.05f,z+.060f),new(a+.033f,y+.013f,z+.032f),.012f,cream,5);
            }
        }else if(use==19){ // Street-side waiting bench, rather than merchandise.
            float w=Min(span,1.75f);
            foreach(int s in new[]{-1,1}){
                iron.Plank(x+s*w*.40f,.21f,.36f,.055f,.42f,.32f,ink);
                iron.Plank(x+s*w*.40f,.59f,.17f,.045f,.67f,.049f,ink);
            }
            for(int j=0;j<3;j++)wood.Plank(x,.451f,.225f+j*.112f,w,.058f,.099f,birch);
            for(int j=0;j<2;j++)painted.Plank(x,.65f+.133f*j,.167f,w,.103f,.043f,green);
            // Wall notice in a rain cover; a functional prop, not a real sign/facsimile.
            painted.Plank(x,1.28f,.066f,w*.49f,.49f,.04f,green);
            painted.Plank(x,1.27f,.095f,w*.41f,.35f,.018f,cream);
            for(int j=0;j<3;j++)
                painted.Plank(x,1.35f-.076f*j,.111f,w*(.27f-.04f*j),.018f,.012f,ink);
        }else{ // Warung: side hatch with a narrow hinged ledge and biscuit jars.
            float w=Min(span,1.62f);const string red="#95523d";
            wood.Plank(x,.43f,.156f,w,.85f,.22f,"#76563e");
            for(int j=0;j<5;j++)wood.Plank(x+(j-2)*w*.18f,.45f,.28f,w*.16f,.68f,.028f,birch);
            wood.Plank(x,.891f,.30f,w,.064f,.48f,birch);
            foreach(int s in new[]{-1,1})
                iron.Beam(new(x+s*w*.36f,.57f,.22f),new(x+s*w*.36f,.855f,.49f),.022f,ink,6);
            for(int j=0;j<3;j++){
                float a=x+(j-1)*w*.26f,r=Min(.092f,w*.085f);
                painted.Beam(new(a,.926f,.30f),new(a,1.139f,.30f),r,j==1?cream:"#c59366",10);
                iron.Beam(new(a,1.139f,.30f),new(a,1.165f,.30f),r+.006f,red,10);
            }
        }
    }

    // All objects below are above existing counters/benches or flush with the
    // wet-zone floor. They reuse the reserved bay and do not create collision.
    private static void KACivicInside(HousePlan p,Space b,int floor,KitRoom k){
        if(floor!=0)return;
        float w=b.W-.04f,l=b.L-.04f;
        const FinishKind metal=FinishKind.Iron,paint=FinishKind.Paint,paper=FinishKind.Fabric;
        const string cream="#f1e2bc",ink="#364449",green="#447970";
        if(p.Home.Use==13 && b.Kind=="Usaha"){
            float x=-.022f*w,z=-.33f*l,a=Min(.21f,.18f*w),d=Min(.16f,.23f*l);
            k.Box(x,1.164f,z,a,.022f,d,"#8c4938"); // Buku bon on glass counter.
            k.Box(x,1.179f,z,a*.91f,.008f,d*.91f,cream,paper);
            k.Box(x-a*.34f,1.187f,z,.012f,.006f,d*.83f,ink,paint);
        }else if(p.Home.Use==16 && b.Kind=="Wudu"){
            // Flush drain under the two taps not occupied by the bak.
            float inner=b.W-.23f,back=b.L/2-.11f,cx=-inner*.25f,strip=Min(.63f,inner*.35f);
            k.Box(cx,.024f,back-.23f,strip,.010f,.13f,"#465e5d",metal);
            for(int i=-3;i<=3;i++)k.Box(cx+i*strip*.135f,.032f,back-.23f,.014f,.005f,.113f,"#a6bab1",metal);
        }else if(p.Home.Use==19 && b.Kind=="Daftar"){
            // Paperwork to the side of the existing monitor, inside the counter.
            float x=-w*.31f,z=-.245f*l,d=Min(.23f,l*.25f),a=Min(.29f,w*.24f);
            k.Box(x,.884f,z,a,.035f,d,green,paint);
            k.Box(x,.907f,z,a*.86f,.012f,d*.86f,cream,paper);
            k.Box(x,.917f,z+d*.28f,a*.32f,.008f,.02f,ink,metal);
        }else if(p.Home.Use==19 && b.Kind=="Tunggu"){
            float z=-l*.14f;
            foreach(int s in new[]{-1,1})k.Box(s*w*.39f,.59f,z,.038f,.34f,.039f,ink,metal);
            k.Box(0,.723f,z,w*.93f,.17f,.043f,green,paint);
        }
    }

    private void Pushcart(Node3D root,float x,float z,int seed){
        var n=Group("Gerobak",new(x,0,z),root);
        var wood=new Joinery();var iron=new Joinery();var shade=new Joinery();
        string dye=Awnings[seed%6];
        foreach(int side in new[]{-1,1}){
            for(int k=0;k<18;k++){
                Vector3 Rim(int j)=>new(-.22f+.285f*Cos(j*Tau/18),.3f+.285f*Sin(j*Tau/18),side*.34f);
                iron.Beam(Rim(k),Rim(k+1),.029f,"#272624",5);
                if(k%2==0)iron.Beam(new(-.22f,.3f,.34f*side),Rim(k),.009f,"#958c71",4);
            }
            wood.Plank(.48f,.25f,.24f*side,.044f,.5f,.046f,"#64462b");
            wood.Plank(0,.62f,.29f*side,1.28f,.42f,.053f,dye);
            wood.Plank(.46f,.73f,.26f*side,.78f,.046f,.056f,"#875637");
            foreach(float u in new[]{-.61f,.09f})wood.Plank(u,1.135f,.26f*side,.048f,.6f,.045f,"#886447");
        }
        wood.Plank(0,.849f,0,1.29f,.055f,.67f,"#a37a4c");
        wood.Plank(-.25f,1.39f,0,.803f,.058f,.69f,dye);
        wood.Plank(-.25f,1.11f,0,.71f,.027f,.57f,"#a59274");
        for(int i=0;i<4;i++)for(int j=0;j<2;j++)
            Spin(iron,new(-.51f+i*.17f,.88f+j*.25f,.11f),"#c59c62",(.063f,0),(.073f,.054f),(.042f,.095f),(0,.105f));
        Spin(iron,new(.366f,.88f,0),"#b9aea2",(.19f,0),(.211f,.244f),(.23f,.26f),(.043f,.34f),(0,.37f));
        wood.Beam(new(-.5f,.83f,-.2f),new(-.5f,2.26f,-.2f),.023f,"#705342");
        for(int j=0;j<12;j++){
            Vector3 Edge(int i)=>new(-.5f+.883f*Cos(i*Tau/12),1.95f,-.2f+.794f*Sin(i*Tau/12));
            shade.Shape.FlatTri(new(-.5f,2.26f,-.2f),Edge(j),Edge(j+1),new(j%2==0?dye:"#d5bb83"));
        }
        Sign(n,seed%2==0?"BAKSO":"SIOMAY",new(0,.63f,.324f),.181f);
        Place(wood,"#bf996d",n,.41f,FinishKind.Wood);
        Place(iron,"#b8a997",n,.29f,FinishKind.Iron);
        Place(shade,"#ddba91",n,.37f,FinishKind.Fabric);
    }
}
