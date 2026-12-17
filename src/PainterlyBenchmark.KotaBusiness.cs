using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private void FurnishBusiness(HousePlan plan,BayFit b,KitRoom k,float w,float l,string dye){
        int use=b.Kind=="Usaha"?plan.Home.Use:0;
        const FinishKind metal=FinishKind.Iron,glass=FinishKind.Glass,cloth=FinishKind.Fabric;
        const string timber="#8a4e32",ivory="#f3d697",teal="#356667";
        string[] labels=["#c4412e","#427d59","#e3b33e","#7eabac","#d57938","#7c2938"];
        void Top(float y,float depth,float z=0){
            k.Box(0,y,z,w,.069f,depth,timber);
            foreach(int s in new[]{-1,1})k.Box(s*(w/2-.054f),y/2,z,.077f,y,depth*.8f,teal);
        }
        void Board(float y,string color){
            k.Box(0,y,l*.415f,w*.97f,.85f,.052f,timber);
            k.Box(0,y,l*.415f-.035f,w*.92f,.76f,.02f,color,FinishKind.Paint);
        }
        if(b.Kind=="Sajadah"){
            // Rotate the woven rows within the reserved rectangle. Local
            // geographic north is -Z, Jakarta's qibla bearing is ~295°.
            var toMecca=new Vector2(-.9063f,-.4226f);
            float c=toMecca.Dot(b.D),s=toMecca.Dot(b.U);
            float size=Min(w/(Abs(c)+Abs(s)*1.55f),l/(Abs(s)+Abs(c)*1.55f));
            k.Box(0,.013f,0,w,.022f,l,"#32695a",cloth);
            void Weave(float x,float z,float width,float depth,string color,float y){
                Vector3 P(float i,float j)=>new((c*(x+i)+s*(z+j))*size,y,(-s*(x+i)+c*(z+j))*size);
                k.Part(cloth).Shape.FlatQuad(P(-width,-depth),P(width,-depth),P(width,depth),P(-width,depth),new(color));
            }
            Weave(0,0,.49f,.76f,"#dea951",.026f);
            Weave(0,0,.44f,.71f,"#17524b",.03f);
            for(int i=-5;i<=5;i++)Weave(i*.067f,.56f-.039f*Abs(i),.035f,.042f,ivory,.034f);
            return;
        }
        if(b.Kind is "Tunggu" or "Murid" or "Baca" or "Meja"){
            if(b.Kind!="Tunggu")Top(.74f,l*.55f,l*.2f);
            Top(.415f,l*.31f,-l*.29f);
            if(b.Kind=="Baca")for(int j=0;j<4;j++)k.Box(0,.8f+j*.039f,.1f,w*.39f,.034f,.22f,labels[j],cloth);
            return;
        }
        if(b.Kind is "Buku" or "Obat" or "Lemari" || use is 5 or 13){
            bool meds=b.Kind=="Obat";
            k.Box(0,.965f,l*.418f,w,1.93f,.05f,meds?"#c5ddcc":timber);
            foreach(int i in new[]{-1,1})k.Box(i*(w/2-.03f),.965f,0,.056f,1.93f,l,timber);
            int count=use==5?3:9;
            for(int j=0;j<4;j++){
                float y=.19f+.46f*j;
                k.Box(0,y,0,w,.052f,l,meds?teal:timber);
                for(int i=0;i<count;i++){
                    float x=w*((i+.5f)/count-.5f)*.86f;
                    float height=use==5?.34f:.21f+.039f*((i+3*j)%5);
                    k.Box(x,y+.03f+height/2,0,w*.77f/count,height,l*.65f,use==5?ivory:labels[(i+j)%6],cloth);
                    k.Box(x,y+.16f,-l*.337f,w*.63f/count,.058f,.019f,ivory,FinishKind.Paint);
                }
            }
            if(meds)k.Box(0,.93f,-l*.43f,w,.08f,l*.13f,ivory,FinishKind.Ceramic);
            return;
        }
        if(b.Kind=="Kelas" || b.Kind=="Loket" || b.Kind=="Daftar"){
            Top(.83f,l*.69f,-l*.12f);Board(1.56f,teal);
            for(int j=0;j<5;j++)k.Box(w*(j-2)*.155f,1.63f-j*.036f,l*.415f-.06f,w*.125f,b.Kind=="Kelas"?.024f:.34f,.016f,ivory,FinishKind.Paint);
            if(b.Kind!="Kelas"){
                k.Box(0,.41f,-l*.45f,w*.82f,.82f,.06f,teal);
                k.Box(0,1.08f,0,.54f,.35f,.061f,"#132730",glass);
                k.Box(0,.945f,0,.07f,.21f,.07f,timber);
            }
            return;
        }
        if(use is 2 or 4 or 6 or 9 or 11){
            if(use==4){
                Board(1.52f,"#9dbed1");
                k.Box(0,.435f,-l*.14f,w*.55f,.19f,l*.5f,"#502823",cloth);
                k.Rod(new(0,.01f,-l*.14f),new(0,.39f,-l*.14f),.089f,"#bbc2b5");
                k.Box(0,.84f,l*.126f,w*.55f,.71f,.07f,"#682c23",cloth);
            }else if(use==11){
                k.Box(0,.924f,0,w*.91f,1.84f,l*.79f,"#477b93",glass);
                for(int j=0;j<3;j++){
                    float x=w*(j-1)*.284f;
                    k.Rod(new(x,.2f,-l*.39f),new(x,.86f,-l*.39f),Min(.093f,Min(w*.108f,l*.095f)),"#567dbe",glass);
                    k.Rod(new(x,.86f,-l*.39f),new(x,.96f,-l*.39f),.035f,"#bb4946");
                }
            }else if(use==6){
                k.Box(0,.53f,0,w*.96f,1.06f,l*.84f,"#b4c2bc",metal);
                k.Rod(new(0,.53f,-l*.42f),new(0,.53f,-l*.49f),Min(.31f,w*.41f),"#163345",glass);
            }else{
                Top(.73f,l*.7f,l*.09f);
                Board(1.37f,use==2?"#428e92":"#493b35");
                for(int j=-2;j<=2;j++)k.Box(w*j*.18f,1.4f,l*.41f-.064f,.032f,.41f,.038f,"#b8b7a1",metal);
                k.Rod(new(0,.28f,-l*.27f),new(0,.28f,-l*.42f),Min(w*.42f,.272f),"#293638",FinishKind.Rubber);
                k.Rod(new(0,.28f,-l*.42f),new(0,.28f,-l*.45f),Min(w*.26f,.16f),"#94a4ab");
            }
            return;
        }
        Top(.82f,l>.99f?l*.54f:l*.85f);
        if(use==7){
            k.Box(0,.91f,0,w*.79f,.092f,l*.62f,"#242930",metal);
            k.Box(w*.2f,1.13f,0,w*.14f,.43f,l*.55f,"#234044",metal);
            k.Box(0,1.31f,0,w*.54f,.135f,l*.55f,"#234044",metal);
            k.Rod(new(-.19f*w,1,0),new(-.19f*w,1.29f,0),.012f,"#bac6b7");return;
        }
        // Street food counter with lidded dishes, glazed case and low bench.
        k.Box(0,.42f,-l*.19f,w*.82f,.78f,.045f,dye);
        k.Box(0,1.39f,.04f,w,.048f,l*.61f,teal);
        foreach(int i in new[]{-1,1})k.Box(i*w*.45f,1.12f,0,.037f,.52f,l*.62f,"#9bb5ba",glass);
        for(int j=0;j<5;j++){
            float x=w*(j-2)*.167f;
            if(use==10){
                k.Box(x,1.04f,0,w*.126f,.29f,.045f,"#172430",metal);
                k.Box(x,1.055f,-.025f,w*.102f,.212f,.009f,labels[j],glass);
                continue;
            }
            if(use==12){
                k.Box(x,.884f,0,w*.16f,.037f,l*.51f,ivory,FinishKind.Ceramic);
                for(int row=-1;row<=1;row++)
                    k.Box(x,.954f,l*row*.16f,w*.13f,.094f,l*.144f,labels[(row+j+1)%6],cloth);
                continue;
            }
            k.Rod(new(x,.86f,0),new(x,use==3?1.21f:.98f,0),Min(.106f,w*.075f),ivory,FinishKind.Ceramic);
            k.Rod(new(x,.99f,0),new(x,1.038f,0),Min(.09f,w*.07f),labels[j],FinishKind.Paint);
        }
        if(l>1){
            k.Box(0,.41f,-l*.4f,w,.06f,.18f,timber);
            foreach(int side in new[]{-1,1})k.Box(w*.335f*side,.19f,-l*.4f,.048f,.38f,.12f,teal);
        }
    }
}
