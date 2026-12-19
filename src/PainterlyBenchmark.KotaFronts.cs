using Godot;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // All frontage dimensions are in metres from the centre of the surveyed
    // door. Keep the opening full width, including on the smallest petak.
    private static void Face(Joinery batch,float left,float right,float bottom,float top,float z,string color){
        batch.Shape.FlatQuad(new(left,bottom,z),new(right,bottom,z),new(right,top,z),new(left,top,z),new(color));
    }

    private void FrontDoor(Persil h,Node3D front,string accent){
        var leaf=h.Entry=Group("Pintu depan",Vector3.Zero,front);
        float r=h.EntryWidth/2;
        var door=new Joinery();
        Face(door,-r,r,0,2.25f,.007f,"#332b24");
        bool folding=h.Use is >0 and <15;
        int count=folding?9:2;
        float width=h.EntryWidth/count;
        for(int i=0;i<count;i++){
            float x=-r+(i+.5f)*width;
            door.Plank(x,1.122f,.027f,width-.009f,2.235f,.03f,accent);
            if(folding){
                door.Plank(x+.027f,1.12f,.051f,.012f,2.21f,.017f,"#68695b");
            }else{
                Face(door,x-width/2+.052f,x+width/2-.052f,.12f,.81f,.047f,"#645342");
                Face(door,x-width/2+.052f,x+width/2-.052f,.91f,2.12f,.047f,
                    h.Key%2==0?"#354747":"#86694b");
                if(h.Key%2==0)for(int j=1;j<=3;j++)
                    door.Plank(x,.91f+j*.3f,.058f,width-.095f,.028f,.018f,accent);
            }
        }
        door.Plank(.082f,1.03f,.078f,.033f,.185f,.059f,"#c3aa78");
        Place(door,"#987a56",leaf,.32f,folding?FinishKind.Iron:FinishKind.Wood);
        leaf.Visible=!h.Open;
    }

    private static void FrontWindow(Joinery trim,Joinery glass,float x,float y,float w,float z,
        int style,string accent){
        float l=x-w/2,r=x+w/2;
        Face(trim,l,r,y,y+1.17f,z+.017f,"#3b302b");
        Face(glass,l+.047f,r-.047f,y+.048f,y+1.12f,z+.031f,style==0?"#274249":"#55726d");
        trim.Plank(x,y,z+.048f,w+.073f,.069f,.107f,"#b2a58a");
        if(style==1){
            // Timber jalousies with staggered painted slats.
            for(int j=0;j<9;j++){
                float at=y+.062f+j*.117f;
                trim.Shape.FlatQuad(new(l,at,z+.109f),new(r,at,z+.109f),
                    new(r,at+.096f,z+.042f),new(l,at+.096f,z+.042f),new(accent));
            }
        }else{
            int bars=style==0?2:System.Math.Max(3,(int)(w/.196f));
            for(int j=1;j<bars;j++)
                trim.Plank(l+w*j/bars,y+.58f,z+.055f,style==0?.048f:.016f,1.14f,.033f,accent);
            trim.Plank(x,y+(style==0?.82f:.45f),z+.061f,w,.036f,.031f,accent);
        }
    }

    private static void Shade(Joinery batch,Joinery frame,float x,float width,float y,
        float reach,string color,bool canvas){
        float left=x-width/2;
        int strips=System.Math.Max(2,(int)Ceiling(width/(canvas?.38f:.73f)));
        float drop=reach*(canvas?.30f:.21f);
        for(int i=0;i<strips;i++){
            float l=left+width*i/strips,r=left+width*(i+1)/strips;
            string tint=canvas && i%3==0?"#dac8a3":color;
            batch.Shape.FlatQuad(new(l,y,.008f),new(r,y,.008f),
                new(r,y-drop,reach),new(l,y-drop,reach),new(tint));
            if(!canvas)frame.Beam(new(l,y,.008f),new(l,y-drop,reach),.014f,"#695949",4);
            Face(batch,l,r,y-drop-(canvas?.126f:.053f),y-drop,reach,tint);
        }
        frame.Plank(x,y-drop-.029f,reach-.045f,width,.062f,.053f,"#574637");
        foreach(int sign in new[]{-1,1}){
            float at=x+sign*width*.46f;
            frame.Beam(new(at,y-.405f,0),new(at,y-drop-.04f,reach*.88f),.022f,"#574637",4);
        }
    }

    private static void UpperFront(Persil h,int f,Joinery trim,Joinery glass,Joinery cloth,
        Joinery sheets,string accent,float reach){
        int seed=h.Key+f*11;
        float w=h.Width,y=h.Rise*f;
        float span=Min(w-.21f,h.Families>1?w*.83f:2.38f+w*.23f);
        float x=(w-span)*(seed%2==0?.38f:-.38f);
        bool bay=h.Use<14 && (h.Flood || h.Families>1) && seed%3!=0;
        float z=bay?reach*.8f:0;
        trim.Plank(0,y+.018f,.036f,w,.135f,.11f,"#aa9980");
        if(bay){
            // Lightweight upper room over a masonry shop or a low-lying house.
            var cladding=seed%2==0?sheets:trim;
            float height=h.Rise-.04f-z*.21f;
            cladding.Plank(x,y+height/2,z/2,span,height,z,seed%2==0?"#878881":accent);
            for(int j=0;j<=4;j++)
                trim.Plank(x+span*(j*.25f-.5f),y+.42f,z+.018f,.029f,.79f,.035f,"#66523c");
            trim.Plank(x,y,z/2,span+.09f,.148f,z+.09f,"#695645");
            Shade(sheets,trim,x,span+.08f,y+h.Rise-.04f,reach,"#888377",false);
        }
        int count=System.Math.Max(2,(int)(span/1.31f));
        for(int j=0;j<count;j++){
            float centre=x+span*((j+.5f)/count-.5f);
            FrontWindow(trim,glass,centre,y+.86f,span/count*.79f,z,seed%3,accent);
        }
        if(bay || h.Use>=14 || seed%4==0)return;
        float balcony=Min(reach,.84f);
        trim.Plank(x,y,balcony/2,span,.115f,balcony,"#847865");
        trim.Plank(x,y+.91f,balcony,span,.052f,.046f,"#504b40");
        for(float at=-span/2;at<=span/2;at+=.21f)
            trim.Plank(x+at,y+.45f,balcony,.025f,.89f,.025f,accent);
        foreach(int side in new[]{-1,1})
            trim.Plank(x+side*span/2,y+.91f,balcony/2,.04f,.045f,balcony,"#504b40");
        if(seed%3==1)return;
        for(int j=0;j<2+seed%2;j++){
            float at=x-span*.45f+j*.64f;
            float hem=y+.25f+.084f*((seed+j)%4);
            cloth.Shape.FlatQuad(new(at,y+.93f,balcony+.03f),new(at+.53f,y+.93f,balcony+.03f),
                new(at+.51f,hem,balcony+.082f),new(at+.02f,hem-.021f,balcony+.06f),
                new(Pick(ScrapCloth,seed+j)));
        }
    }

    private void KotaFront(Persil h,Node3D front,Joinery trim,Joinery glass,Joinery sheets,
        Joinery cloth,Joinery tile,string accent){
        FrontDoor(h,front,accent);
        int seed=h.Key;
        float w=h.Width,half=w*.5f,jamb=h.EntryWidth*.5f;
        bool trade=h.Use is >0 and <15;
        bool civic=h.Use>=15;
        bool kiosk=trade && (h.RoadWidth<2.2f || w<=3.6f);
        float reach=Min(Max(1,h.RoadWidth)*.41f,trade?1.24f:.81f);
        float openingSide=(seed%2==0?1:-1)*(trade?1:-1);
        string skirt=h.Flood?"#71968a":seed%2==0?"#967b5c":"#839287";
        float sill=h.Flood?.78f:.54f;
        const float threshold=.44f;
        float apron=Min(half-.09f,jamb+.095f*(2+seed%4));
        // The shallow tiled ramp meets the approach used by WalkingPoint.
        float road=h.RoadWidth>=3.15f?.048f:.029f;
        float lip=Grade(h.Door+h.Out*threshold)+road-h.FloorY;
        tile.Shape.FlatQuad(new(-apron,0,0),new(apron,0,0),new(apron,lip,threshold),
            new(-apron,lip,threshold),new(skirt));
        foreach(int sign in new[]{-1,1}){
            float edge=sign*apron;
            tile.Shape.FlatTri(new(edge,0,0),new(edge,lip,threshold),new(edge,lip,0),new(skirt));
            float l=sign<0?-half:jamb,r=sign<0?-jamb:half;
            float centre=(l+r)/2;
            float width=r-l-.24f;
            trim.Plank(sign*(jamb+.035f),1.126f,.04f,.07f,2.252f,.085f,"#675240");
            if(h.Flood || seed%3==0 || civic){
                Face(tile,l,r,-.22f,sill,.011f,skirt);
                trim.Plank(centre,sill,.032f,r-l,.043f,.057f,"#b8b69a");
            }
            if(width<.32f)continue;
            if(h.Use==16){
                // Three arched lights in the musala wall, above a tiled sill.
                float span=Min(width,2.52f)/3;
                for(int j=-1;j<=1;j++){
                    float at=centre+j*span,radius=span*.435f;
                    Face(glass,at-radius,at+radius,.85f,1.78f,.038f,"#325552");
                    for(int k=0;k<8;k++){
                        Vector3 Arc(int n)=>new(at-radius*Cos(PI*n/8),1.78f+.44f*Sin(PI*n/8),.038f);
                        glass.Shape.FlatTri(new(at,1.78f,.038f),Arc(k),Arc(k+1),new("#325552"));
                        trim.Beam(Arc(k),Arc(k+1),.047f,accent,5);
                    }
                    for(int k=-1;k<=1;k++)trim.Plank(at+k*radius,1.31f,.056f,.053f,.94f,.045f,accent);
                    trim.Plank(at,.85f,.061f,radius*2+.08f,.078f,.12f,accent);
                }
            }else if(h.Use==18 || h.Use==20 && sign==openingSide){
                // Neighbourhood notices on the Pos RW and balai warga walls.
                float span=Min(width,2.1f);
                trim.Plank(centre,1.52f,.049f,span,1.19f,.088f,accent);
                Sign(front,"PENGUMUMAN",new(centre,1.95f,.10f),.15f);
                for(int j=0;j<5;j++){
                    float at=centre+span*(j-2)*.181f,y=1.22f+(j*7%3)*.11f;
                    trim.Plank(at,y,.10f,span*.155f,.42f,.012f,j%2==0?"#dfd5b6":"#94b6b1");
                    for(int k=0;k<4;k++)
                        Face(trim,at-.11f,at+.11f,y+.07f*k-.095f,y+.07f*k-.08f,.109f,"#5b5651");
                }
            }else if(h.Use is 2 or 9 && sign==openingSide){
                // Motor workshops leave one shutter partway up over a tool rail.
                Face(trim,l+.08f,r-.08f,0,2.18f,.024f,"#383935");
                Face(sheets,l+.08f,r-.08f,1.81f,2.18f,.044f,"#968d7e");
                trim.Plank(centre,1.42f,.056f,width,.061f,.06f,accent);
                for(int j=0;j<5;j++){
                    float x=centre+(j-2)*width*.187f;
                    float len=.19f+j*.052f;
                    trim.Plank(x,1.42f-len/2,.099f,.032f,len,.024f,"#acaaa2");
                    trim.Plank(x,1.42f-len,.099f,.064f,.084f,.03f,accent);
                }
            }else if(trade && sign==openingSide){
                // Display behind a shallow counter. Wider streets have the
                // separate timber counter and goods produced by StreetTrade.
                Face(trim,centre-width/2,centre+width/2,.84f,2.13f,.027f,"#302d26");
                if(kiosk)trim.Plank(centre,.86f,.107f,width+.04f,.065f,.215f,"#ad8557");
                for(int j=0;j<3;j++){
                    float y=1.02f+j*.305f;
                    trim.Plank(centre,y,.063f,width,.03f,.098f,"#8f704c");
                    int n=System.Math.Max(2,(int)(width/.154f));
                    for(int i=0;i<n;i++){
                        float x=centre-width/2+width*(i+.5f)/n;
                        Face(cloth,x-width*.425f/n,x+width*.425f/n,y+.017f,
                            y+.145f+.033f*((i+seed)%4),.084f,Pick(ScrapCloth,seed+i/2+j));
                    }
                }
            }else if(trade){
                Face(trim,l+.08f,r-.08f,-.07f,2.18f,.034f,accent);
                for(int j=1;j<13;j++)trim.Plank(centre,j*.165f,.058f,width+.08f,.021f,.028f,"#5b5547");
            }else if(!civic && sign==openingSide && seed%4==1){
                // A ventilated roster panel on the private side of the door.
                int n=System.Math.Max(2,(int)(width/.22f));
                Face(trim,centre-width/2,centre+width/2,1.24f,1.99f,.022f,"#585048");
                for(int i=0;i<n;i++)for(int j=0;j<3;j++){
                    float x=centre+width*((i+.5f)/n-.5f),y=1.365f+j*.25f;
                    float dx=width*.45f/n;
                    Face(trim,x-dx,x+dx,y-.114f,y+.114f,.041f,"#c49369");
                    trim.Shape.FlatQuad(new(x-dx*.76f,y,.044f),new(x,y+.09f,.044f),
                        new(x+dx*.76f,y,.044f),new(x,y-.09f,.044f),new("#332f27"));
                }
            }else{
                float win=Min(width,civic?2.3f:1.38f);
                FrontWindow(trim,glass,centre,.89f,win,0,civic?0:(seed+(sign>0?1:0))%3,accent);
            }
        }
        trim.Plank(0,2.257f,.047f,h.EntryWidth+.16f,.068f,.095f,"#675240");
        if(h.Families>0 && seed%5==0){
            trim.Plank(0,2.387f,.026f,.51f,.17f,.048f,"#345e59");
            Sign(front,$"RT {h.RT:00}",new(0,2.387f,.054f),.096f);
        }else for(int j=-2;j<=2;j++)
            Face(trim,j*.168f-.063f,j*.168f+.063f,2.314f,2.41f,.026f,"#403d32");

        float widthShade=h.Use>0?w-.1f:Min(w-.1f,1.64f+(seed%4)*.77f);
        float offset=h.Use>0?0:(w-widthShade)*.31f*openingSide;
        bool fabric=trade || !civic && seed%5==0;
        float projection=reach*(h.Use>0?1:.65f+.11f*(seed%4));
        Shade(fabric?cloth:sheets,trim,offset,widthShade,2.69f,projection,
            fabric?accent:"#948579",fabric);
        if(h.Use>0){
            float signWidth=Min(w-.21f,5.42f);
            float signZ=projection+.055f;
            trim.Plank(0,2.57f,signZ,signWidth,.416f,.065f,civic && h.Use is not (17 or 18)?"#296355":accent);
            trim.Plank(0,2.36f,signZ,signWidth,.037f,.083f,"#d2b16c");
            Sign(front,Toko[h.Use],new(0,2.57f,signZ+.039f),Min(.25f,signWidth*1.28f/Toko[h.Use].Length));
        }
        for(int f=1;f<h.Floors;f++)UpperFront(h,f,trim,glass,cloth,sheets,accent,reach);
        if(seed%3!=0){
            float x=(trade?-openingSide:openingSide)*(half-.089f);
            float head=h.Rise*h.Floors-.06f;
            trim.Beam(new(x,-.062f,.072f),new(x,head,.072f),.042f,"#817f73",6);
            trim.Beam(new(x,head,.072f),new(x,head,0),.044f,"#716f66",6);
            for(int f=0;f<h.Floors;f++)
                trim.Plank(x,.67f+h.Rise*f,.067f,.116f,.046f,.132f,"#615b50");
        }
    }
}
