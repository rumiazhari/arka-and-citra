using Godot;
using System;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private void FurnishBay(HousePlan plan,BayFit b,int f,Node3D root,Node3D full,Node3D low){
        var h=plan.Home;
        var baseNode=LocalRoom(root,b.Kind,b.C,b.D);
        var k=new KitRoom(this,baseNode);
        float w=b.W-.04f,l=b.L-.04f,back=l/2;
        int pick=(h.Key+f+h.RT*7+h.RW*3)%6;
        string dye=Awnings[pick],wood=pick%2==0?"#945536":"#794935",cream="#f4d699";
        const FinishKind cloth=FinishKind.Fabric,iron=FinishKind.Iron,tile=FinishKind.Ceramic;
        if(b.Enclosed){
            bool wet=b.Kind is "WC" or "Wudu",curtain=b.Kind=="Tirai";
            float thick=wet?.10f:.08f,gap=b.Gap,run=(w-gap)/2;
            var screen=wet?FinishKind.Limewash:curtain?cloth:FinishKind.Wood;
            string paint=wet?"#a3c4b9":curtain?dye:"#c49765";
            void Walls(Node3D owner,float tall,bool detail){
                var wall=new KitRoom(this,LocalRoom(owner,"Sekat "+b.Kind,b.C,b.D));
                wall.Box(0,tall/2,back-thick/2,w,tall,thick,paint,screen);
                foreach(int i in new[]{-1,1}){
                    wall.Box(i*(w-thick)/2,tall/2,0,thick,tall,l-2*thick,paint,screen);
                    wall.Box(i*(gap+run)/2,tall/2,-back+thick/2,run,tall,thick,paint,screen);
                    if(detail){
                        wall.Box(i*(gap/2+.022f),1.04f,-back+.055f,.04f,2.08f,.108f,"#633823");
                        if(wet)wall.Box(i*(w/2-thick-.006f),.51f,0,.012f,1.02f,l-2*thick,"#568f97",tile);
                    }
                }
                if(detail){
                    wall.Box(0,2.115f,-back+.05f,gap+.08f,.07f,.096f,wood);
                    if(!curtain)for(int j=0;j<3;j++)wall.Box(0,2.18f+.08f*j,-back+.04f,gap,.042f,.07f,wood);
                }
                wall.Finish();
            }
            Walls(full,curtain?2.15f:2.42f,true);Walls(low,.41f,false);
            var leaf=b.Leaf=LocalRoom(root,"Geser "+b.Kind,b.C,b.D);
            var panel=new KitRoom(this,leaf);
            for(int j=0;j<9;j++)panel.Box((j-4)*gap/9,1.034f,-back+.036f+(j%2)*.008f,gap/9,2.06f,.035f,
                j%3==1?dye:wet?"#5e9b9f":"#aa694c",curtain?cloth:FinishKind.Wood);
            panel.Box(gap*.34f,1,-back+.05f,.043f,.19f,.094f,cream,iron);panel.Finish();
            w-=2*thick+.03f;back-=thick+.01f;
            l=ServiceDepth(b)-thick-.05f;
            if(wet){
                k.Box(0,.009f,0,w,.016f,b.L-.27f,"#5899a1",tile);
                // A squat pan, footrests, a tiled bak with an open top and a dipper.
                if(b.Kind=="WC"){
                    float x=-w*.235f,z=back-.247f;
                    k.Box(x,.044f,z,.396f,.062f,.445f,"#f3edd7",tile);
                    k.Box(x,.079f,z,.154f,.018f,.27f,"#273e3e",tile);
                    foreach(int side in new[]{-1,1})for(int j=0;j<6;j++)
                        k.Box(x+.137f*side,.092f,z-.134f+.052f*j,.088f,.024f,.027f,"#c4d6c7",tile);
                }
                float bx=w*.242f;
                k.Box(bx,.349f,back-.25f,.41f,.68f,.462f,"#6b9e94",tile);
                k.Box(bx,.695f,back-.25f,.343f,.02f,.386f,"#335e76",FinishKind.Glass);
                k.Rod(new(bx,.71f,back-.22f),new(bx,.82f,back-.22f),.084f,"#ef8e37",FinishKind.Paint);
                k.Rod(new(bx,.8f,back-.22f),new(bx-.195f,.82f,back-.27f),.02f,"#ef8e37");
                for(int i=0;i<(b.Kind=="Wudu"?3:1);i++){
                    float tap=bx-i*w*.29f;
                    k.Rod(new(tap,1.08f,back),new(tap,1.08f,back-.17f),.03f,"#aec5bc");
                    k.Rod(new(tap,1.08f,back-.17f),new(tap,1,back-.17f),.022f,"#aec5bc");
                    k.Box(tap,1.135f,back-.07f,.09f,.035f,.04f,"#b84327",iron);
                }
            }else if(w<1.5f && b.Kind!="Periksa"){
                // Fold the bedding onto a shelf by day in the narrowest
                // screened bays. Keep the entire doorway clear.
                k.Box(0,.25f,back-l/2,w,.06f,l,wood);
                for(int i=0;i<4;i++)
                    k.Box(0,.346f+i*.134f,back-l/2,w-.04f,.13f,l-.016f,i%2==0?dye:cream,cloth);
                k.Box(0,.879f,back-l/2,w*.69f,.14f,l-.02f,"#f3ddba",cloth);
            }else{
                bool exam=b.Kind=="Periksa";
                bool bunk=!exam && h.People>4 && w>1.62f && f>0;
                foreach(int z in new[]{-1,1})foreach(int x in new[]{-1,1})
                    k.Box(x*(w/2-.05f),bunk?.87f:.22f,back-l/2+z*(l/2-.05f),.07f,bunk?1.74f:.44f,.07f,wood);
                for(int i=0;i<=(bunk?1:0);i++){
                    float y=.33f+i*1.17f;
                    k.Box(0,y,back-l/2,w,.102f,l,wood);
                    k.Box(0,y+.128f,back-l/2,w-.04f,.15f,l-.03f,exam?"#9dbeb4":"#e7debb",cloth);
                    k.Box(-w*.322f,y+.25f,back-l/2,w*.24f,.102f,l*.74f,"#f1dcbc",cloth);
                    k.Box(w*.198f,y+.238f,back-l/2,w*.54f,.058f,l-.04f,exam?"#357d88":dye,cloth);
                    for(int j=0;j<3;j++)k.Box(w*(.01f+.044f*j),y+.269f,back-l/2,.026f,.006f,l-.063f,cream,cloth);
                }
                if(exam){
                    k.Box(0,1.56f,back-.041f,.52f,.51f,.067f,"#d1ddd1",tile);
                    k.Box(0,1.56f,back-.08f,.1f,.4f,.013f,"#28796f",iron);
                    k.Box(0,1.56f,back-.08f,.4f,.1f,.013f,"#28796f",iron);
                }
            }
        }else if(b.Kind=="Dapur" || b.Kind=="Cuci"){
            float y=.85f;
            k.Box(0,.41f,0,w-.02f,.82f,l-.02f,"#467575");
            k.Box(0,y,0,w,.058f,l,"#ead2aa",tile);
            k.Box(-w*.24f,y+.036f,0,w*.43f,.023f,l*.74f,"#273c49",iron);
            k.Box(-w*.24f,y+.052f,0,w*.34f,.015f,l*.59f,"#608087",iron);
            k.Rod(new(-w*.24f,y,back*.88f),new(-w*.24f,y+.37f,back*.88f),.022f,"#bbc1ae");
            k.Rod(new(-w*.24f,y+.37f,back*.88f),new(-w*.24f,y+.37f,0),.022f,"#bbc1ae");
            if(b.Kind=="Dapur"){
                float x=w*.232f;
                k.Box(x,y+.076f,0,w*.42f,.096f,l*.77f,"#425064",iron);
                k.Rod(new(x,y+.125f,0),new(x,y+.15f,0),Min(.164f,w*.17f),"#262627");
                k.Rod(new(x,y+.15f,0),new(x,y+.33f,0),Min(.13f,w*.17f),"#b85036");
                k.Box(0,1.58f,back-.119f,w,.058f,.225f,wood);
                for(int j=0;j<4;j++)k.Box(w*(j-1.5f)*.22f,1.714f,back-.109f,Min(.11f,w*.175f),.209f,.12f,j%2==0?cream:dye,tile);
            }
        }else if(b.Kind=="Lipat"){
            k.Box(0,.099f,0,w,.198f,l,dye,cloth);
            k.Box(-w*.23f,.246f,0,w*.42f,.094f,l*.83f,cream,cloth);
            k.Box(0,1.03f,back-.017f,w,1.58f,.032f,dye,cloth);
        }else if(b.Kind=="Tamu"){
            k.Box(0,.014f,0,w,.023f,l,"#c49f5a",cloth);
            foreach(int i in new[]{-1,1})k.Box(i*w*.395f,.027f,0,.043f,.006f,l*.99f,dye,cloth);
            if(l>.6f){
                k.Box(0,.22f,0,w*.61f,.069f,l*.55f,wood);
                foreach(int i in new[]{-1,1})k.Box(i*w*.258f,.108f,0,.067f,.182f,l*.48f,wood);
                k.Rod(new(0,.26f,0),new(0,.39f,0),.067f,cream,tile);
            }else k.Box(0,.088f,0,w*.61f,.128f,l*.81f,dye,cloth);
        }else FurnishBusiness(plan,b,k,w,l,dye);
        k.Finish();
    }
}
