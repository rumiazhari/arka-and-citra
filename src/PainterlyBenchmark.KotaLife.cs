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

    private void StreetTrade(Persil h,Node3D owner){
        var pos=h.Door;float w=h.Width;
        h.Fixture=null;
        if(w<2.55f)return;
        var root=Group("Serambi",GroundAt(pos,.063f),owner);
        root.Rotation=new(0,Atan2(h.Out.X,h.Out.Y),0);
        var pieces=new Joinery();
        float x=(h.Key%2==0?1:-1)*(w*.5f-.48f);
        // Local +X is the reverse of the parcel perimeter direction.
        if(h.Use>0 && w>3.6f){
            float sign=Mathf.Sign(x);
            float span=Min(w*.5f-.95f,2.29f);
            x=sign*(.84f+span/2);
            for(int j=0;j<9;j++)pieces.Plank(x+span*(j/9f-.444f),.414f,.36f,span/9-.005f,.828f,.62f,Pick(ScrapWood,h.Key+j));
            pieces.Plank(x,.846f,.36f,span+.06f,.066f,.71f,"#af8450");
            if(h.Use is 1 or 8 or 12 or 14){
                for(int j=0;j<3;j++){
                    float a=x+span*(j-1)*.306f;
                    Spin(pieces,new(a,.88f,.35f),j==1?"#af8862":"#aeb4a5",(.118f,0),(.171f,.165f),(.183f,.21f),(.034f,.261f),(0,.303f));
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
        }else if(w>4.6f && h.Key%4==0){
            Bike(root,new(Mathf.Sign(x)*(w/2-1.06f),0,.45f),PI/2+.08f);
        }else{
            Spin(pieces,new(x,0,.247f),"#9d6844",(.137f,0),(.206f,.32f),(.216f,.373f),(0,.373f));
            for(int j=0;j<14;j++){
                float angle=j*2.4f;
                pieces.Shape.Leaf(new(x,.37f,.247f),new(x+.29f*Sin(angle),.62f+.039f*j,.34f+.21f*Cos(angle)),.092f,new(j%2==0?"#718949":"#45654b"));
            }
        }
        if(h.RoadWidth>=4.2f && w>4.55f && (h.Key%4!=0||h.Use>0)){
            float cx=(h.Use>0?-Mathf.Sign(x):1)*(w*.5f-1.06f);
            float cz=.74f;
            h.Fixture=h.Door+h.Out*cz-h.V[0].DirectionTo(h.V[1])*cx;
            if(h.Key%3==0 || h.Use==14)Pushcart(root,cx,cz,h.Key);
            else Bike(root,new(cx,0,cz),PI/2+.17f*Sin(h.Key));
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
                pieces.Shape.FlatQuad(new(.72f,y,.73f),new(1.38f,y-.07f,.89f),new(1.38f,y-.315f,.89f),new(.72f,y-.245f,.73f),new(j==0?"#c92c24":"#fff1d4"));
            }
        }
        Place(pieces,"#d2bd9f",root,.43f,FinishKind.Paint);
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
