using Godot;
using System;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private void FurnishSpace(HousePlan plan,Space b,int f,Node3D root,Node3D full,Node3D low){
        var h=plan.Home;
        var baseNode=LocalRoom(root,b.Kind,b.C,b.D);
        var k=new KitRoom(this,baseNode);
        float w=b.W-.04f,l=b.L-.04f,back=l/2;
        int pick=(h.Key+f+h.RT*7+h.RW*3)%6;
        string dye=Awnings[pick],wood=pick%2==0?"#945536":"#794935",cream="#f4d699";
        const FinishKind cloth=FinishKind.Fabric,iron=FinishKind.Iron,tile=FinishKind.Ceramic;
        if(h.Use==14 && b.Kind=="Lapak"){V2MarketBay(plan,b,f,baseNode,k);k.Finish();return;}
        if(KAV2RoomPiece(plan,b,f,baseNode,k,wood,dye)){k.Finish();return;}
        KAResidentialNote(plan,b,f,baseNode);
        if(KAResidentialDress(plan,b,f,k,dye,wood)){k.Finish();return;}
        if(b.Enclosed){
            w=b.W;l=b.L;back=l/2;
            bool wet=b.Kind is "WC" or "Wudu",curtain=b.Kind=="Tirai";
            float thick=wet?.10f:.08f,gap=b.Gap,run=(w-gap)/2;
            var screen=wet?FinishKind.Limewash:curtain?cloth:FinishKind.Wood;
            string paint=wet?"#a3c4b9":curtain?dye:"#c49765";
            void Walls(Node3D owner,float tall,bool detail){
                var wall=new KitRoom(this,LocalRoom(owner,"Sekat "+b.Kind,b.C,b.D));
                if(curtain && detail){
                    V2CurtainFrame(wall,b,h,dye,wood);wall.Finish();return;
                }
                bool exterior=b.Exterior(h,b.At(-w/2,back),b.At(w/2,back));
                if(!exterior)wall.Box(0,tall/2,back-thick/2,w,tall,thick,paint,screen);
                foreach(int i in new[]{-1,1}){
                    if(!b.Exterior(h,b.At(i*w/2,-back),b.At(i*w/2,back)))
                        wall.Box(i*(w-thick)/2,tall/2,exterior?thick/2:0,thick,tall,l-(exterior?thick:2*thick),paint,screen);
                    wall.Box(i*(gap+run)/2,tall/2,-back+thick/2,run,tall,thick,paint,screen);
                    if(detail){
                        wall.Box(i*(gap/2+.022f),1.04f,-back+.055f,.04f,2.08f,.108f,"#633823");
                        if(wet)wall.Box(i*(w/2-thick-.006f),.51f,0,.012f,1.02f,l-2*thick,"#568f97",tile);
                    }
                }
                if(detail){
                    wall.Box(0,(tall+2.08f)/2,-back+thick/2,gap,tall-2.08f,thick,paint,screen);
                    wall.Box(0,2.115f,-back+.05f,gap+.08f,.07f,.096f,wood);
                    wall.Box(0,tall-.044f,-back+.015f,w,.088f,.047f,wood);
                }
                wall.Finish();
            }
            Walls(full,plan.Rise-.065f,true);Walls(low,.41f,false);
            var leaf=b.Leaf=LocalRoom(root,"Geser "+b.Kind,b.C,b.D);
            var panel=new KitRoom(this,leaf);
            if(curtain)V2CurtainLeaf(panel,b,dye);
            else{
            for(int j=0;j<9;j++)panel.Box((j-4)*gap/9,1.034f,-back+.036f+(j%2)*.008f,gap/9,2.06f,.035f,
                j%3==1?dye:wet?"#5e9b9f":"#aa694c",curtain?cloth:FinishKind.Wood);
            panel.Box(gap*.34f,1,-back+.05f,.043f,.19f,.094f,cream,iron);
            }
            panel.Finish();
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
                if(b.Kind=="WC")KADenseWashShelf(h,k,w,l,back);
            }else if(b.Kind=="Periksa"){
                // Freestanding examination couch with enamelled frame,
                // rubber shoes, a thin vinyl pad and separate chart desk.
                float cx=-w*.5f+1.04f,cz=back-.55f;
                foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1}){
                    float x=cx+.84f*side,z=cz+.285f*end;
                    k.Box(x,.37f,z,.045f,.73f,.045f,"#e5ebe6",iron);
                    k.Box(x,.038f,z,.073f,.075f,.073f,"#313b43",FinishKind.Rubber);
                    k.Box(x,.26f,cz,.041f,.044f,.59f,"#b8d0d5",iron);
                }
                k.Box(cx,.72f,cz,1.95f,.075f,.76f,"#e7f3f2",iron);
                k.Box(cx,.81f,cz,1.91f,.11f,.73f,"#42a596",cloth);
                k.Box(cx-.68f,.896f,cz,.38f,.061f,.62f,"#ecede7",cloth);
                k.Box(cx,.285f,cz,1.76f,.038f,.51f,"#bdcdd3",iron);
                if(w>3.14f){
                    float x=w/2-.5f;
                    k.Box(x,.79f,cz,.98f,.06f,.66f,"#d1eadf",iron);
                    foreach(int side in new[]{-1,1})k.Box(x+side*.42f,.39f,cz,.046f,.78f,.61f,"#518a89",iron);
                    k.Box(x,.836f,cz,.35f,.029f,.42f,"#155872");
                    k.Box(x,.859f,cz,.31f,.019f,.38f,"#efe4c3",cloth);
                    k.Rod(new(x+.29f,.82f,cz),new(x+.29f,1.02f,cz),.067f,"#577c81");
                }
                var medical=new KitRoom(this,LocalRoom(full,"Rel tirai dan tanda",b.C,b.D));
                medical.Box(cx,1.62f,b.L/2-.04f,.56f,.56f,.05f,"#edeee5",tile);
                medical.Box(cx,1.62f,b.L/2-.073f,.108f,.42f,.024f,"#168577",iron);
                medical.Box(cx,1.62f,b.L/2-.073f,.42f,.108f,.024f,"#168577",iron);
                medical.Rod(new(-w/2,2.22f,cz-.54f),new(w/2,2.22f,cz-.54f),.023f,"#b2c4c4");
                foreach(int sign in new[]{-1,1})for(int i=0;i<8;i++){
                    float x=sign*(w/2-.052f-i*.068f);
                    medical.Box(x,1.25f,cz-.54f+i%2*.032f,.071f,1.88f,.046f,i%2==0?"#449696":"#92b8b2",cloth);
                    medical.Box(x,.5f,cz-.573f+i%2*.032f,.07f,.08f,.028f,"#d2edda",cloth);
                }
                medical.Finish();
            }else if(KAHabited(h) && b.Kind is "Kamar" or "Tirai"){
                V2MakeSleep(k,h,b,f,baseNode,w,l,back,wood,dye);
            }else{
                bool bunk=h.People>4 && f>0;
                float width=Min(w,1.98f),cx=(width-w)*.5f;
                l=Min(l,1.06f);
                foreach(int z in new[]{-1,1})foreach(int x in new[]{-1,1})
                    k.Box(cx+x*(width/2-.05f),bunk?.87f:.22f,back-l/2+z*(l/2-.05f),.07f,bunk?1.74f:.44f,.07f,wood);
                for(int i=0;i<=(bunk?1:0);i++){
                    float y=.33f+i*1.17f;
                    k.Box(cx,y,back-l/2,width,.102f,l,wood);
                    k.Box(cx,y+.128f,back-l/2,width-.04f,.15f,l-.03f,"#e7debb",cloth);
                    k.Box(cx-width*.322f,y+.25f,back-l/2,width*.24f,.102f,l*.74f,"#f1dcbc",cloth);
                    k.Box(cx+width*.198f,y+.238f,back-l/2,width*.54f,.058f,l-.04f,dye,cloth);
                    for(int j=0;j<3;j++)k.Box(cx+width*(.01f+.044f*j),y+.269f,back-l/2,.026f,.006f,l-.063f,cream,cloth);
                }
                if(w-width>.59f){
                    float x=w/2-.28f;
                    k.Box(x,.78f,back-.29f,.55f,1.56f,.55f,wood);
                    foreach(int i in new[]{-1,1}){
                        k.Box(x+.132f*i,.78f,back-.58f,.25f,1.48f,.037f,"#bb8557");
                        k.Box(x+.051f*i,.85f,back-.62f,.03f,.17f,.036f,cream,iron);
                    }
                }
            }
        }else if(b.Kind=="Dapur" || b.Kind=="Cuci"){
            KADenseService(h,b,k,w,l,dye,wood);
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
        }else if(b.Kind is "RakDinding" or "BangkuDinding" or "MejaSamping"){
            KADenseWallFurniture(k,b,h.Key+f*17,dye,wood);
        }else FurnishBusiness(plan,b,k,w,l,dye);
        KACivicInside(plan,b,f,k);
        KADenseCivic(plan,b,f,k,baseNode,full);
        if(f==0 && h.Use==13 && b.Kind=="Usaha")baseNode.SetMeta("ka_den_groups","rak dua tingkat;botol;kotak stok;paket gantung;buku bon;etalase");
        if(f==0 && h.Use==19 && b.Kind=="Daftar")baseNode.SetMeta("ka_den_groups","meja daftar;nomor antrean;rak berkas;kotak formulir;pompa sabun;monitor");
        k.Finish();
    }
}
