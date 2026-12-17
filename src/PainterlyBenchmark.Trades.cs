using Godot;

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
}
