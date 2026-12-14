using Godot;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Each strip has a surveyed front and back line. Interpolate the shared
    // boundaries, never place individual boxes by independent angle or jitter.
    private int roadFronts;
    private void NeighbouringRT()
    {
        var rt=Group("NeighbouringRT",Vector3.Zero);
        var plaster=new Joinery();var seams=new Joinery();var openings=new Joinery();
        var clay=new Joinery();var zinc=new Joinery();var trim=new Joinery();
        int id=0;
        void Block(Vector2 a,Vector2 b,Vector2 c,Vector2 d,string types,params int[] widths){
            // Reuse the former south backdrop across the water.
            bool far=a.Y>=30 || (a.X>=26 && a.Y>=26);
            if(far){
                Vector2 shift=new(0,87);
                a+=shift;b+=shift;c+=shift;d+=shift;
            }
            exteriorBlocks.Add(new[]{a,b,d,c});
            int sum=0;foreach(int size in widths)sum+=size;
            int start=0;
            for(int k=0;k<widths.Length;k++){
                float lo=(float)start/sum,hi=(float)(start+=widths[k])/sum;
                char type=types[k];
                if(type==' ')continue;
                id++;
                float h=(char.IsUpper(type)?6.01f:3.03f)+.16f*(id*7%5);
                if(type=='T')h+=2.82f;
                // Keep projecting galleries inside the surveyed frontage on Jalan.
                bool street=exteriorBlocks.Count<=8;
                float setback=(street?.091f:0)+.018f*(id*3%5);
                if(street)roadFronts++;
                Vector3 P(float u,float v,float y){
                    float t=Mathf.Lerp(lo,hi,u);
                    var p=a.Lerp(b,t).Lerp(c.Lerp(d,t),v);
                    return new(p.X,y+(far?District.Datum:0),p.Y);
                }
                var paint=new Color(new[]{"#e4deca","#acbcc0","#ebbc92","#b1ccc1","#e0ded4","#b3a99c","#dca39b"}[id%7]);
                void Wall(float x,float z,float xx,float zz,float top){
                    plaster.Shape.FlatQuad(P(x,z,0),P(xx,zz,0),P(xx,zz,top),P(x,z,top),paint);
                }
                float rear=.985f;
                Wall(0,setback,1,setback,h);Wall(1,setback,1,rear,h);
                Wall(1,rear,0,rear,h);Wall(0,rear,0,setback,h);
                void Panel(Joinery batch,float u,float end,float y,float high,float z,Color col){
                    batch.Shape.FlatQuad(P(u,z,y),P(end,z,y),P(end,z,high),P(u,z,high),col);
                }
                // Build in the quadrilateral's own coordinates, including splayed lots.
                void Return(Joinery batch,float x,float end,float low,float high,float depth,Color tint){
                    float z=setback-depth;
                    Panel(batch,x,end,low,high,z,tint);
                    foreach(float edge in new[]{x,end})
                        batch.Shape.FlatQuad(P(edge,z,low),P(edge,setback,low),P(edge,setback,high),P(edge,z,high),tint.Darkened(.16f));
                    foreach(float y in new[]{low,high})
                        batch.Shape.FlatQuad(P(x,z,y),P(end,z,y),P(end,setback,y),P(x,setback,y),tint);
                }
                if(street){
                    foreach(float x in new[]{.012f,.942f})Return(trim,x,x+.046f,0,h,.016f,paint.Lightened(.09f));
                    Return(plaster,.004f,.996f,.011f,.087f,.082f,paint.Darkened(.26f));
                    float leader=id%2==0?.915f:.078f;
                    seams.Beam(P(leader,setback-.014f,.11f),P(leader,setback-.014f,h),.044f,"#889290");
                    seams.Beam(P(leader,setback-.014f,h),P(leader,setback,h+.05f),.047f,"#889290");
                }
                for(float top=h;top>2;top-=3){
                    Panel(trim,0,1,top-.18f,top,setback-.008f,paint);
                    Panel(trim,0,1,top-.18f,top,.99f,paint);
                    bool ground=top<4;
                    int count=widths[k]>=6?3:2;
                    int entry=(id%2)*(count-1);
                    float sill=ground?.06f:top-2.96f;
                    Panel(trim,0,1,ground?0:top-3,top-2.42f,setback-.002f,paint.Darkened(.22f));
                    for(int j=0;j<count;j++){
                        float x=(j+.19f)/count,end=(j+.81f)/count;
                        bool door=ground&&j==entry;
                        float head=ground?2.26f:top-.72f;
                        float bottom=door?sill:ground?1.01f:top-1.98f;
                        float mid=(x+end)/2;
                        if(!door&&(id+j)%5==0){
                            // High ventilation slots over the back kitchen.
                            for(int v=0;v<3;v++)
                                Panel(openings,x,end,top-.99f+v*.15f,top-.91f+v*.15f,setback-.005f,Colors.White);
                            continue;
                        }
                        Panel(openings,x,end,bottom,head,setback-.005f,Colors.White);
                        Panel(trim,mid-.008f,mid+.008f,bottom,head,setback-.009f,paint);
                        Panel(trim,x,end,head-.34f,head-.27f,setback-.009f,paint);
                        if((j+id)%3!=0){
                            Panel(openings,x,end,top-1.71f,top-.93f,.992f,Colors.White);
                            Panel(trim,mid-.009f,mid+.009f,top-1.71f,top-.93f,.995f,paint);
                        }
                        Return(trim,x-.015f,end+.015f,head,head+.112f,.023f,paint.Lightened(.15f));
                        if(street){
                            foreach(float u in new[]{x,end})Return(trim,u-.012f,u+.012f,bottom,head,.013f,paint);
                            if(!door)Return(trim,x-.017f,end+.017f,bottom-.081f,bottom,.022f,paint);
                            if(door && id%3!=0){
                                // Folding shop shutters sit in a deep track below the transom.
                                int panels=id%3==1?6:4;
                                for(int r=0;r<panels;r++){
                                    float pos=x+r*(end-x)/panels;
                                    var enamel=new Color(id%2==0?"#43766a":"#995a40");
                                    Return(trim,pos+.004f,pos+(end-x)/panels-.004f,.092f,head-.37f,.011f,enamel);
                                }
                            }else if(!door && (id+j)%2==0){
                                for(int r=0;r<7;r++)
                                    Panel(trim,x+.014f,mid-.016f,bottom+.036f+r*.119f,bottom+.119f+r*.119f,setback-.012f,paint);
                            }
                        }
                    }
                    if(!ground&&id%3==1){
                        float z=setback-.085f;
                        Return(trim,.04f,.96f,sill-.14f,sill,.085f,paint);
                        foreach(float u in new[]{.045f,.955f}){
                            openings.Beam(P(u,z,sill+.88f),P(u,setback,sill+.88f),.037f);
                            openings.Beam(P(u,z,sill-.12f),P(u,setback,sill-.53f),.048f);
                            trim.Shape.FlatQuad(P(u,z,sill),P(u,z,sill+.44f),P(u,setback,sill+.44f),P(u,setback,sill),paint);
                        }
                        Panel(trim,.04f,.96f,sill,sill+.44f,z,paint);
                        openings.Beam(P(.04f,z,sill+.88f),P(.96f,z,sill+.88f),.037f);
                        for(int bar=0;bar<=8;bar++){
                            float u=.04f+.115f*bar;
                            openings.Beam(P(u,z,sill+.44f),P(u,z,sill+.88f),.023f);
                        }
                    }
                }
                void Sheet(float from,float to,float y0,float y1){
                    var color=new Color(new[]{"#c7c3ad","#88a6ac","#d4c6ba","#b38567","#afaaa4"}[id%5]);
                    for(int j=0;j<18;j++){
                        float u=j/18f,v=(j+1)/18f;
                        zinc.Shape.FlatQuad(P(u,from,y0),P(v,from,y0),P(v,to,y1),P(u,to,y1),color.Darkened(j%2*.115f));
                    }
                    seams.Beam(P(0,from,y0),P(1,from,y0),.049f);
                }
                if(id%4!=0){
                    float lip=setback-(id%2==0?.073f:.041f);
                    Sheet(lip,setback,2.28f,2.61f);
                    foreach(float u in new[]{.062f,.938f}){
                        seams.Beam(P(u,setback,2.59f),P(u,lip,2.26f),.039f);
                        seams.Beam(P(u,setback,2.03f),P(u,lip,2.26f),.032f);
                    }
                }
                float front=id%3==0?.26f:setback;
                if(front>setback){
                    Sheet(setback,front,h,h+.43f);
                    Panel(plaster,0,1,h,h+.43f,front,paint);
                    foreach(float u in new[]{0f,1f})
                        plaster.Shape.FlatTri(P(u,setback,h),P(u,front,h),P(u,front,h+.43f),paint);
                }
                char kind=char.ToLowerInvariant(type);
                if(kind=='d'||kind=='t'){
                    plaster.Shape.FlatQuad(P(0,front,h),P(1,front,h),P(1,rear,h),P(0,rear,h),new Color("#aaa69c"));
                    if(street){
                        Panel(trim,0,1,h,h+.28f,rear,paint);
                        if(front==setback)Panel(trim,0,1,h,h+.28f,front,paint);
                    }
                    foreach(float x in new[]{.02f,.98f})
                        trim.Beam(P(x,front,h+.1f),P(x,rear,h+.1f),.12f);
                    if(id%3!=1){
                        var point=P(.59f,.69f,h);
                        trim.Beam(point,point+Vector3.Up*1.22f,.54f,"#f17323",12);
                        openings.Beam(point+Vector3.Up*1.22f,point+Vector3.Up*1.34f,.28f);
                    }
                    if(id%2==0){
                        Sheet(front,.55f,h+.64f,h+1.11f);
                        foreach(float u in new[]{.03f,.97f}){
                            seams.Beam(P(u,front,h),P(u,front,h+.64f),.04f);
                            seams.Beam(P(u,.55f,h),P(u,.55f,h+1.11f),.04f);
                        }
                    }
                }else if(kind=='s'){
                    Sheet(front,.63f,h,h+.81f);Sheet(.63f,rear,h+.81f,h);
                    foreach(float x in new[]{0f,1f})plaster.Shape.FlatTri(P(x,front,h),P(x,.63f,h+.81f),P(x,rear,h),paint);
                }else{
                    bool cross=kind=='p';
                    Vector3 Rafter(float u,float v,float lift)=>cross?P(v,Mathf.Lerp(front,rear,u),h+lift):P(u,Mathf.Lerp(front,rear,v),h+lift);
                    float hip=kind=='l'?.29f:0;
                    float rise=1.15f+.17f*(id%4);
                    var l=Rafter(hip,.48f,rise);var r=Rafter(1-hip,.48f,rise);
                    var color=new Color(new[]{"#f69965","#cb6745","#eb8950","#c68b69","#d56b39","#b05439"}[id%6]);
                    foreach(float side in new[]{0f,1f}){
                        var left=Rafter(0,side,0);var right=Rafter(1,side,0);
                        for(int j=0;j<12;j++){
                            float f=j/12f,g=(j+1)/12f;
                            var lip=Vector3.Up*.035f;
                            clay.Shape.FlatQuad(left.Lerp(l,f)+lip,right.Lerp(r,f)+lip,right.Lerp(r,g),left.Lerp(l,g),color.Darkened(.05f*(j%3)));
                            seams.Beam(left.Lerp(l,f),right.Lerp(r,f),.023f);
                        }
                        var end=side==0?l:r;
                        var face=hip>0?clay:plaster;
                        face.Shape.FlatTri(Rafter(side,0,0),Rafter(side,1,0),end,hip>0?color:paint);
                        clay.Beam(left,l,.083f);clay.Beam(right,r,.083f);
                    }
                    clay.Beam(l,r,.125f);
                }
            }
        }
        // Frontage on the two approaches fans out as the road changes bearing.
        Block(new(-69,-4),new(-49,1.9f),new(-65,-13),new(-44,-7),"lPdg",5,4,6,5);
        Block(new(-48,2),new(-28.9f,5.32f),new(-44,-7),new(-26,-4),"Dspl",4,5,4,6);
        Block(new(-69,2.62f),new(-49,7.9f),new(-71,11),new(-52,16),"sLgD",6,5,4,6);
        Block(new(-48,7.8f),new(-29,12.55f),new(-52,16),new(-28,18),"gSlpD",5,3,4,5,4);
        Block(new(28.9f,11.14f),new(48,8.32f),new(27.1f,3),new(46,-2),"lDdPG",4,4,3,5,4);
        Block(new(48,8.32f),new(69,1.3f),new(46,-2),new(65,-8),"slGP",5,6,5,4);
        Block(new(28.7f,16.8f),new(48,13.7f),new(26.2f,25),new(50,21),"pSdLg",5,4,4,4,5);
        Block(new(48,13.7f),new(69,6.7f),new(50,21),new(71,16),"gdPl",5,6,5,5);
        // The inner end of each strip backs directly onto a boundary wall.
        Block(new(-42,-9),new(-27,-5.6f),new(-40,-19),new(-26,-14),"gsD",5,4,6);
        Block(new(-64,-15),new(-44,-9.6f),new(-61,-24),new(-42,-19),"Dpls",6,4,5,4);
        Block(new(-60,-34),new(-36,-27),new(-61,-24),new(-40,-19),"gDTps",5,4,5,6,4);
        Block(new(-36,-27),new(-25.5f,-24),new(-40,-19),new(-26,-14),"lSp",5,4,4);
        Block(new(28,-6),new(45,-12),new(27.3f,1.65f),new(46,-3.3f),"pGdl",5,4,4,5);
        Block(new(45,-12),new(65,-19),new(46,-3.3f),new(65,-9.3f),"DgsP",6,4,5,4);
        Block(new(28,-7.3f),new(45,-13.3f),new(29,-20),new(41,-24),"slD",5,6,5);
        Block(new(45,-13.3f),new(65,-20.3f),new(41,-24),new(61,-30),"gpDS",5,6,4,6);
        Block(new(-52,17.6f),new(-28,19.6f),new(-53,28),new(-29,26),"DgpSl",6,5,4,5,4);
        Block(new(-71,12.4f),new(-52,17.6f),new(-70,23),new(-53,28),"pgDs",5,4,7,5);
        Block(new(26,35),new(53,30),new(26,26.4f),new(50,22.5f),"dLgsTP",5,4,6,5,4,5);
        Block(new(53,30),new(70,26),new(50,22.5f),new(71,17),"sPlD",4,4,5,5);
        // North and south cross alleys, with breaks for pedestrian connections.
        Block(new(-25,-30),new(2,-28),new(-24,-20.85f),new(2,-22.25f),"lPgSDg",5,4,5,3,4,6);
        Block(new(2,-28),new(11,-34),new(2,-22.25f),new(9,-25.6f),"dP",4,5);
        Block(new(11,-34),new(32,-31),new(9,-25.6f),new(27.9f,-21.5f),"gDsGl",4,5,3,4,5);
        Block(new(-28,32),new(-9,36),new(-26.8f,22.5f),new(-9,27),"pLdg",5,6,4,5);
        Block(new(-9,36),new(12,33),new(-9,27),new(12,26.9f),"sTlpG",4,5,4,4,5);
        Block(new(12,33),new(25,35),new(12,26.9f),new(25,26.4f),"pDL",5,4,4);
        for(int j=0;j<3;j++){
            float z=-36-11*j;
            Block(new(-66,z),new(-25,z+4),new(-66,z-9),new(-26,z-5),j switch{0=>"lgDsPGpl",1=>"SLgpgDls",_=>"pgSGdlLd"},5,6,4,5,4,6,5,5);
            Block(new(-25,z+4),new(13,z),new(-26,z-5),new(14,z-9),j switch{0=>"pSlgTDgs",1=>"gGlDSgpl",_=>"DsplgSPd"},5,4,6,4,5,4,6,5);
            Block(new(14,z),new(66,z+6),new(15,z-9),new(66,z-3),j switch{0=>"sDLpsgPdLg",1=>"gdsTlpSLpg",_=>"lpSdlDgpGs"},5,6,5,4,5,6,5,5,6,4);
            float south=38+11*j;
            Block(new(-66,south-7),new(-9,south),new(-66,south+2),new(-9,south+9),j switch{0=>"pDsGlgpSdLp",1=>"GslPdgDplgs",_=>"dlPSgglsGdp"},5,5,4,6,5,4,5,5,6,4,6);
            Block(new(-9,south),new(66,south-2),new(-9,south+9),new(66,south+7),j switch{0=>"lPDglgSdPsDgpL",1=>"gpDssLglSpGdPl",_=>"sGdlpDgPslDgpl"},5,6,5,6,6,4,5,5,6,4,5,5,6,5);
        }
        Place(plaster,"#c9c2b5",rt,kind:FinishKind.Limewash);Place(clay,"#cc704a",rt,kind:FinishKind.Clay);Place(zinc,"#aaa999",rt,kind:FinishKind.Zinc);
        Place(seams,"#755545",rt);Place(openings,"#394745",rt,kind:FinishKind.Glass);Place(trim,"#d2c6aa",rt);
    }
}
