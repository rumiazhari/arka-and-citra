using Godot;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Front-room trades. Products sit on the worktop or on supported racks.
    // The public aisle runs along +X. Nothing protrudes into the door pocket.
    private void DressTrade(DenseSite site,float x,float z,Node3D room,Joinery wood,Joinery cloth,Joinery steel)
    {
        const float y=DenseHomeDeck;
        void Block(float dx,float dz,float w,float h,float d)=>
            Solid(room,new(x+dx,y+h/2,z+dz),new(w,h,d));
        if(site.Id=="DI-08"){
            // Narrow barber chair and footrest face the wall mirror.
            Block(0,0,.68f,.93f,.66f);
            Spin(steel,new(x,y,z),"#5e6963",(.29f,0),(.29f,.03f),(.074f,.09f),(.074f,.45f));
            cloth.Plank(x,y+.49f,z,.56f,.12f,.59f,"#773e32");
            cloth.Plank(x+.255f,y+.76f,z,.09f,.52f,.59f,"#854c3c");
            for(int i=-1;i<=1;i+=2)wood.Plank(x,y+.695f,z+i*.29f,.58f,.068f,.06f,"#564439");
            wood.Plank(.15f,1.36f,z,.075f,1.11f,.87f,"#79644d");
            steel.Plank(.196f,1.36f,z,.023f,1.01f,.78f,"#8baba9");
            return;
        }
        bool stock=site.Id is "DI-03" or "DI-10" or "DI-17" or "DI-30";
        bool water=site.Id is "DI-06" or "DI-12";
        int levels=stock?4:1;
        float top=water?.16f:stock?.21f:.78f;
        Block(0,0,.77f,stock?1.76f:top,1.73f);
        foreach(float dx in new[]{-.32f,.32f})
            foreach(float dz in new[]{-.79f,.79f}){
                float height=stock?1.79f:top;
                wood.Plank(x+dx,y+height/2,z+dz,.067f,height,.067f,"#715342");
            }
        for(int shelf=0;shelf<levels;shelf++){
            float baseY=y+top+shelf*.43f;
            wood.Plank(x,baseY-.039f,z,.76f,.078f,1.71f,"#946c4d");
            if(!stock)continue;
            for(int k=0;k<6;k++){
                if((k+shelf+site.Id[4])%7==0)continue;
                float v=z+(k-2.5f)*.265f;
                string dye=Pick(new[]{"#ae7844","#9f4833","#487678","#b39a60"},site.Id[4]+shelf+k/2);
                if(site.Id=="DI-10" || shelf%2==0){
                    cloth.Plank(x+.12f,baseY+.13f,v,.42f,.26f,.231f,site.Id=="DI-10"?"#aa865e":dye);
                    cloth.Plank(x+.335f,baseY+.14f,v,.013f,.077f,.134f,"#d9c392");
                }else Spin(steel,new(x+.2f,baseY,v),dye,(.078f,0),(.078f,.19f),(.041f,.23f),(.041f,.27f),(0,.27f));
            }
        }
        if(stock)return;
        float t=y+top;
        if(water){
            for(int i=-1;i<=1;i++){
                float v=z+i*.49f;
                Spin(steel,new(x,t,v),"#477878",(.17f,0),(.198f,.08f),(.198f,.39f),(.067f,.52f),(.067f,.59f),(0,.59f));
                Spin(steel,new(x,t+.57f,v),"#b4ae87",(.071f,0),(.071f,.04f),(0,.04f));
                Block(0,i*.49f,.39f,top+.61f,.39f);
            }
            if(site.Id=="DI-06")
                for(int j=0;j<5;j++)
                    for(int a=0;a<12;a++){
                        Vector3 Coil(float angle)=>new(.17f+j*.026f,1.23f+.31f*Mathf.Cos(angle),z+.31f*Mathf.Sin(angle));
                        steel.Beam(Coil(a*Mathf.Tau/12),Coil((a+1)*Mathf.Tau/12),.017f,"#394941",5);
                    }
        }else if(site.Id is "DI-14" or "DI-26"){
            for(int j=0;j<6;j++)
                cloth.Plank(x,t+.036f+j*.067f,z-.42f,.51f,.066f,.47f,j%2==0?"#647c79":"#b18d60");
            if(site.Id=="DI-14"){
                steel.Plank(x,t+.157f,z+.55f,.17f,.314f,.15f,"#384a43");
                steel.Plank(x,t+.31f,z+.36f,.16f,.13f,.49f,"#384a43");
                steel.Beam(new(x,t,z+.16f),new(x,t+.32f,z+.16f),.009f,"#b0b8a8");
            }else Spin(steel,new(x,t,z+.4f),"#a7a69a",(.13f,0),(.13f,.06f),(.065f,.14f),(0,.14f));
        }else if(site.Id=="DI-20"){
            for(int k=-1;k<=1;k++)
                Spin(steel,new(x,t,z+k*.49f),"#bdac85",(.15f,0),(.2f,.18f),(.21f,.205f),(.03f,.26f),(.03f,.29f),(0,.29f));
        }else{
            for(int i=0;i<5;i++)steel.Plank(x-.24f+i*.096f,t+.036f,z,.06f,.072f,1.32f,"#545756");
            steel.Plank(x+.23f,t+.09f,z+.5f,.18f,.18f,.27f,"#805441");
        }
    }

    // Shallow wall fittings leave the centre clear for the through route.
    // Larger rooms also get a counter in the unused front-right bay.
    private void FitStreetRoom(DenseSite site,Node3D room,float w,float d,float doorX,
        int seed,Joinery wood,Joinery fabric,Joinery metal)
    {
        bool shop=site.Signage.Length>0;
        float z=-d*.51f;
        string accent=site.Paint;
        // Layered louvres, a rolled-up textile shade, pull cord and wall trim.
        float x=w-.15f;
        float span=Mathf.Clamp(d*.32f,.81f,1.49f);
        wood.Plank(x,1.42f,z,.05f,.91f,span,"#494b3e");
        for(int j=0;j<9;j++)
            wood.Plank(x-.032f,1.078f+j*.084f,z,.054f,.06f,span-.058f,
                j%4==0?"#a28e68":"#79694d");
        foreach(int sign in new[]{-1,1}){
            wood.Plank(x-.067f,1.423f,z+sign*span*.5f,.09f,.96f,.063f,"#705942");
            wood.Plank(x-.065f,1.42f+sign*.44f,z,.09f,.073f,span+.14f,"#72563e");
        }
        fabric.Beam(new(x-.12f,1.91f,z-span*.54f),new(x-.12f,1.91f,z+span*.54f),.064f,accent,9);
        for(int j=0;j<6;j++)
            fabric.Plank(x-.105f,1.79f-j*.041f,z,.026f,.044f,span*.93f,j==4?"#bca26f":accent);
        metal.Beam(new(x-.122f,1.94f,z-span*.52f),new(x-.133f,1.15f,z-span*.52f),.006f,"#d5bd89",4);

        // Shirts and a shoulder bag on cleats over the bed or service station.
        float u=-d+.82f;
        wood.Plank(.154f,1.78f,u,.071f,.102f,1.17f,"#71553d");
        int count=site.Id=="DI-08"?0:shop?2:3;
        for(int j=0;j<count;j++){
            float v=u+(j-1)*.348f, drop=.43f+.21f*Fr(seed,5,j);
            metal.Beam(new(.17f,1.78f,v),new(.27f,1.81f,v),.017f,"#72543a");
            string dye=Pick(ScrapCloth,seed+j);
            for(int fold=0;fold<7;fold++){
                float depth=v+(fold-3)*.044f;
                float length=drop+.04f*Sin(fold*2+seed);
                fabric.Plank(.21f+.014f*(fold%2),1.63f-length/2,depth,.035f,length,.046f,dye);
                fabric.Beam(new(.243f,1.81f,v),new(.21f,1.63f,depth),.023f,dye,4);
            }
        }
        if(d<3.94f || w<3.30f)return;
        float cx=w-.44f,cz=-1.18f;
        if(cx-.29f<doorX+.78f)return;
        const float height=.79f;
        Solid(room,new(cx,DenseHomeDeck+height/2,cz),new(.56f,height,1.34f));
        wood.Plank(cx,DenseHomeDeck+.36f,cz,.51f,.72f,1.28f,accent);
        for(int j=-1;j<=1;j++){
            wood.Plank(cx-.259f,.39f,cz+j*.41f,.026f,.62f,.39f,"#7d6349");
            metal.Plank(cx-.283f,.56f,cz+j*.41f,.025f,.032f,.16f,"#aa9978");
        }
        float top=DenseHomeDeck+height;
        wood.Plank(cx,top-.037f,cz,.56f,.074f,1.34f,"#ba996e");
        if(shop){
            // Outgoing orders and a carbon-copy receipt pad.
            for(int j=0;j<3;j++){
                float v=cz-.45f+j*.315f;
                fabric.Plank(cx,top+.089f,v,.39f,.178f,.27f,j==0?accent:"#b18a54");
                fabric.Plank(cx,top+.093f,v,.394f,.186f,.017f,"#d7c395");
            }
            fabric.Plank(cx,top+.02f,cz+.45f,.254f,.04f,.161f,"#e2cd95");
        }else{
            metal.Plank(cx,top+.056f,cz-.32f,.43f,.112f,.49f,"#5c7674");
            Spin(metal,new(cx,top+.112f,cz-.32f),"#b2aa8b",(.13f,0),(.166f,.12f),(.175f,.165f),(.036f,.206f),(.036f,.237f),(0,.237f));
            Spin(metal,new(cx,top,cz+.29f),"#578379",(.15f,0),(.17f,.32f),(.061f,.42f),(.061f,.48f),(0,.48f));
        }
    }
}
