using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void KaFurnishBankWork(KaBankRoom a,Persil home,KaBankMaterials s,
        Func<float,float,float,Vector3>P,Func<float,float>D,float fy,string timber)
    {
        // Objects sit on structural aprons and align with the actual bend, not
        // world-axis boxes floating on a second, decorative copy of the shore.
        float len=a.L;int key=a.Key;float limit=.75f*D(.5f);
        void Beam(Joinery j,float u,float d,float y,float v,float e,float yy,float w,string color,int n=5)=>
            j.Beam(P(u,d,fy+y),P(v,e,fy+yy),w,color,n);
        void Top(Joinery j,float u,float v,float d,float e,float y,float t,string color){
            var q=new[]{P(u,d,fy+y),P(v,d,fy+y),P(v,e,fy+y),P(u,e,fy+y)};var up=Vector3.Up*t;
            var c=new Color(color);KaUpQuad(j.Shape,q[0]+up,q[1]+up,q[2]+up,q[3]+up,c);
            for(int i=0;i<4;i++)j.Shape.FlatQuad(q[i],q[(i+1)&3],q[(i+1)&3]+up,q[i]+up,c.Darkened(.12f));
        }
        void Table(float q,float end,float back,float front,float top,string color){
            foreach(float u in new[]{q+.018f,end-.018f})foreach(float d in new[]{back+.026f,front-.026f})
                Beam(s.Timber,u,d,.006f,u,d,top,.035f,timber);
            Top(s.Timber,q,end,back,front,top,.051f,color);
        }
        void Bowl(Joinery j,float u,float dep,float y,float radius,string color)
        {
            Spin(j,P(u,dep,fy+y),color,(.43f*radius,0),(.94f*radius,.43f*radius),
                (radius,.54f*radius),(.90f*radius,.56f*radius),(.49f*radius,.12f*radius),(0,.10f*radius));
        }
        switch(a.Use){
        case "gudang":{
            float end=a.Partner!=0?.88f:.73f;
            Table(.09f,end,.11f,Min(.93f,limit),.32f,"#996f48");
            // Bamboo slats, sacking seams and different loading levels: high, dry
            // cargo is legible from the bridge without dumping bags in the lane.
            int count=Math.Min(5,Math.Max(2,(int)(len*.81f)));float at=.48f*Min(.93f,limit)+.055f;
            for(int i=0;i<count;i++){
                float u=Mathf.Lerp(.17f,end-.07f,(i+.2f)/count);
                float rx=Min(.22f,len*.65f/count*.48f),rz=Min(.202f,.32f*limit);
                var centre=P(u,at+((i&1)==0?.07f:0),fy+.373f);
                var dye=new Color(i%2==0?"#b6a781":"#a99d70");
                Vector3 Sack(int endRing,int step){
                    float off=(endRing-2)*.5f,taper=endRing is 0 or 4?.43f:endRing is 1 or 3?.86f:1f;
                    float an=Tau*step/8f;
                    return centre+new Vector3(rz*off,.125f+taper*.12f*Sin(an),rx*taper*Cos(an));
                }
                for(int ring=0;ring<4;ring++)for(int step=0;step<8;step++)
                    s.Cloth.Shape.Quad(Sack(ring,step),Sack(ring+1,step),Sack(ring+1,step+1),Sack(ring,step+1),dye);
                foreach(int rim in new[]{0,4})for(int step=1;step<7;step++)
                    s.Cloth.Shape.Tri(Sack(rim,0),Sack(rim,step),Sack(rim,step+1),dye.Darkened(.09f));
                s.Cloth.Beam(centre+new Vector3(-rz*.62f,.220f,-rx*.24f),centre+new Vector3(rz*.65f,.213f,-rx*.22f),.009f,"#766e53",4);
            }
            Beam(s.Timber,.10f,limit*.78f,.16f,end,limit*.78f,.16f,.044f,"#755c42");break;}
        case "jemur":{
            float lip=Min(limit,.90f);
            Top(s.Clay,.065f,.36f,.13f,lip,.55f,.056f,"#9da899");
            Top(s.Clay,.074f,.097f,.145f,lip-.018f,0,.55f,"#a8a894");
            Top(s.Clay,.329f,.351f,.145f,lip-.018f,0,.55f,"#a8a894");
            Bowl(s.Clay,.22f,(lip+.13f)*.5f,.605f,Min(.223f,len*.095f),"#91a39b");
            // Captured gray water is a closed receiver; no discharge pipe to kali.
            var bin=P(.47f,.32f,fy+.015f);
            Spin(s.Iron,bin,"#547a78",(.139f,0),(.164f,.03f),(.168f,.36f),(.176f,.398f),(.157f,.423f),(0,.423f));
            Beam(s.Iron,.08f,.22f,0,.08f,.22f,1.10f,.020f,"#727d7c",6);
            Beam(s.Iron,.08f,.22f,1.10f,.22f,.39f,1.10f,.020f,"#727d7c",6);
            bool hero=key==547145;float h=hero?1.84f:1.65f+(key%6)*.045f;
            float da=D(.1f)*.72f,db=D(.91f)*.75f;Beam(s.Timber,.09f,da,0,.09f,da,h,.034f,timber,6);
            Beam(s.Timber,.91f,db,0,.91f,db,h+.045f,.034f,timber,6);
            Vector3 Line(float u,float downward=0,float front=0){
                float t=(u-.09f)/.82f;return P(u,Mathf.Lerp(da,db,t)+front,fy+h+.045f*t-.074f*Sin(t*PI)-downward);}
            for(int k=0;k<8;k++)s.Iron.Beam(Line(.09f+.82f*k/8),Line(.09f+.82f*(k+1)/8),.009f,"#726956",4);
            int pieces=Math.Min(6,Math.Max(2,(int)(len*.77f)));for(int i=0;i<pieces;i++){
                float u=.125f+i*.77f/pieces,w=.75f/pieces*(i%3==1?.59f:.77f),drop=.40f+((key+i*3)%6)*.059f;
                Color dye=new(((i+key)%4) switch {0=>"#9e9baa",1=>"#b5ad8d",2=>"#879f9a",_=>"#b18773"});
                for(int k=0;k<4;k++){float aa=u+w*k/4,bb=u+w*(k+1)/4;
                    var q=Line(aa,drop+.018f*(k%2),.044f*(k%2));var r=Line(bb,drop+.018f*((k+1)%2),.044f*((k+1)%2));
                    s.Cloth.Shape.FlatQuad(Line(aa),Line(bb),r,q,k%2==0?dye:dye.Darkened(.10f));}
                foreach(float x in new[]{u+.018f,u+w-.018f})s.Timber.Beam(Line(x,-.016f),Line(x,.041f,.011f),.011f,"#947553",4);
            }
            break;}
        case "kerja":{
            float rack=Min(.72f,limit);Table(.10f,.70f,.10f,rack,.71f,"#9e845f");
            Top(s.Timber,.12f,.44f,.115f,rack*.94f,.21f,.042f,"#877454");
            if(home.Use==7){
                var pin=P(.47f,rack*.61f,fy+.771f);Spin(s.Cloth,pin,"#7c8495",(0,0),(.09f,0),(.09f,.236f),(0,.237f));
                Top(s.Cloth,.16f,.43f,.15f,rack*.8f,.765f,.045f,"#b29a8c");
            }else{
                Top(s.Iron,.24f,.38f,.20f,rack*.75f,.766f,.10f,"#6b766f");
                Beam(s.Iron,.31f,.23f,.88f,.42f,.24f,.89f,.018f,"#535e60");
                Beam(s.Timber,.73f,.16f,0,.73f,.18f,.66f,.033f,timber);
                Beam(s.Timber,.68f,.20f,.52f,.86f,.20f,.52f,.042f,timber);
            }break;}
        case "dapur":{
            float dep=Min(.83f,limit);Table(.14f,.81f,.11f,dep,.79f,"#b7a18a");
            Top(s.Clay,.14f,.81f,.11f,dep,.84f,.034f,"#b9b69b");
            var c=P(.36f,dep*.58f,fy+.875f);Spin(s.Iron,c,"#707871",(0,0),(.138f,0),(.156f,.107f),(.148f,.157f),(.06f,.192f),(0,.19f));
            Bowl(s.Clay,.64f,dep*.64f,.875f,.112f,"#9aafab");
            Bowl(s.Clay,.64f,dep*.64f,.915f,.110f,"#a3b6a9");break;}
        default:{
            // Wallward sitting ledge, a dry workbag on one end and an open,
            // usable-looking foreground. Avoid identical bench+table everywhere.
            float bench=.16f+Min(.39f,limit*.48f);
            Table(.10f,.77f,.12f,bench,.36f,(key&1)==0?"#8b795e":"#aa8f64");
            if(key%3==0){var pin=P(.70f,bench*.60f,fy+.412f);
                Spin(s.Clay,pin,"#a97857",(.087f,0),(.111f,.137f),(.124f,.161f),(.112f,.172f),(.080f,.032f),(0,.031f));}
            else if(key%3==1){
                for(int i=0;i<4;i++){float u=.84f+i*.033f;Beam(s.Timber,u,.15f,.05f,u,D(u)*.36f,.87f,.032f,"#9a805c",4);}
            }
            break;}
        }
    }
    private async void KaProveRiverBanks()
    {
        try{
            // Landward working reservations and the original cross-river guard
            // are independent. A 25m dry-weather crossing really walks from
            // side to side; an interior point .55m beyond either bank is closed.
            int swept=0,blocked=0,bad=0;
            foreach(float z in KAJembatan)foreach(float dz in new[]{-.65f,0,.65f}){
                var start=new Vector2(Kali(z+dz)+.49f,z+dz);var end=new Vector2(start.X-26f,z+dz);
                LeaveHouse();feet=start;lastBlock=new(-500,-500);StreamKota();
                bool ok=CanWalk(feet)&&StrideKota(end-feet)&&feet.DistanceTo(end)<.004f;
                if(ok)swept++;else {bad++;GD.PrintErr($"KAV2TEPI_BLOCK bridge={z} offset={dz} end={feet} target={end}");}
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            foreach(var r in kaBankRooms){
                var z=(r.Z0+r.Z1)*.5f;var p=new Vector2(Kali(z)+(r.Side==1?-25:0)+.55f*r.Side,z);
                if(!CanWalk(p))blocked++;else bad++;
            }
            bool distinct=kaBankRooms.Count>200&&kaBankRooms.Any(r=>r.Partner==254811&&r.Use=="gudang")&&kaBankRooms.Any(r=>r.Key==547145&&r.Use=="jemur");
            GD.Print($"KAV2_BANK_WALK crossings={swept}/{KAJembatan.Length*3} wet_edge_blocked={blocked}/{kaBankRooms.Count} distinct={distinct} vertices={kaBankVertices} spills={kaBankSpills} failed={bad}");
            GetTree().Quit(bad==0&&distinct&&kaBankSpills==0&&kaBankVertices>=9000?0:1);
        }catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}
