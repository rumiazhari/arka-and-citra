using Godot;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private enum Scrap { Sack, Bag, Sachet, Noodles, Bottle, Cup, Box, Carton, Cloth, Diaper, Sandal,
        Peel, Leaf, Sludge, Brick, Tile, Tire, Stool, Fan, Pail }
    private static ArrayMesh Offcut(Scrap item)
    {
        var j=new Joinery();var s=j.Shape;
        const string dark="#292d30",red="#ba472a",cream="#e7d6ab",aqua="#649891",wood="#88583a";
        void Ring(Vector3 at,float r,float thick,string tint,bool upright=false){
            Vector3 Point(int k)=>at+(upright?new Vector3(Cos(k*Mathf.Pi/8),Sin(k*Mathf.Pi/8),0):Radial(k*Mathf.Pi/8))*r;
            for(int i=0;i<16;i++)j.Beam(Point(i),Point(i+1),thick,tint,6);
        }
        switch(item){
            case Scrap.Sack: case Scrap.Bag: case Scrap.Sludge:
                bool sludge=item==Scrap.Sludge;
                s.Tube([new(0,0,0),new(0,.05f,0),new(.016f,.14f,0),new(-.014f,.23f,0),new(.04f,.29f,0)],
                    [.105f,.161f,.172f,.118f,.025f],new(item==Scrap.Sack?dark:sludge?"#51422b":"#977766"),11,.19f);
                if(!sludge){
                    for(int k=0;k<9;k++){
                        var d=Radial(k*.69813f);
                        j.Beam(new Vector3(.016f,.14f,0)+d*.169f,
                            new Vector3(-.014f,.23f,0)+d*.12f,.007f,item==Scrap.Sack?"#494345":"#b8a88b",3);
                    }
                    j.Beam(new(.04f,.282f,0),new(.043f,.306f,0),.031f,"#cec499");
                    foreach(float sign in new[]{-1,1}){
                        var tie=new Vector3(.04f,.304f,0);
                        s.Leaf(tie,tie+new Vector3(sign*.079f,.042f,.03f),.038f,new("#706c5e"));
                    }
                }
                break;
            case Scrap.Sachet:case Scrap.Noodles:case Scrap.Cloth:case Scrap.Diaper:
                bool rag=item==Scrap.Cloth;
                s.Flex=p=>Max(0,p.Y-.009f)*.44f;
                Vector3 P(int i,int k)=>new((i-4)*.021f,.016f+.012f*Sin(i*1.7f+k)+.023f*Sin(k*Mathf.Pi/6), (k-3)*.021f);
                for(int i=0;i<8;i++)for(int k=0;k<6;k++){
                    string ink=item switch{
                        Scrap.Diaper=>i is 1 or 6?aqua:"#ddd2a6",
                        Scrap.Cloth=>k%2==0?"#6f4052":"#996466",
                        Scrap.Noodles=>k is 0 or 5?red:i==3?aqua:"#ddaa49",
                        _=>i is 0 or 7?cream:k==2?"#fec147":red};
                    s.FlatQuad(P(i,k),P(i+1,k),P(i+1,k+1),P(i,k+1),new(ink));
                }
                if(!rag)for(int i=0;i<6;i++)j.Beam(P(i,0),P(i+1,0),.003f,cream,3);
                break;
            case Scrap.Bottle:
                Vector3 A(float x)=>new(x,.044f,0);
                s.Tube([A(-.117f),A(-.095f),A(-.06f),A(.046f),A(.082f),A(.113f)],
                    [.03f,.043f,.036f,.041f,.017f,.014f],new("#86a5a2"),9);
                j.Beam(A(-.058f),A(.014f),.043f,"#24668b",9);
                j.Beam(A(.104f),A(.126f),.019f,red);
                break;
            case Scrap.Cup:case Scrap.Pail:
                string body=item==Scrap.Pail?"#8c4630":cream;
                s.Tube([Vector3.Zero,new(0,.113f,0)],[.036f,.057f],new(body),10);
                j.Beam(new(0,.113f,0),new(0,.114f,0),.051f,"#574531",10);
                Ring(new(0,.114f,0),.055f,.004f,body);
                if(item==Scrap.Cup)j.Beam(new(0,.113f,0),new(.038f,.178f,0),.003f,red);
                break;
            case Scrap.Box:case Scrap.Carton:
                string stock=item==Scrap.Box?"#ded3b8":"#9a754c";
                j.Plank(0,.009f,0,.18f,.016f,.122f,stock);
                foreach(float side in new[]{-1,1}){
                    j.Plank(side*.088f,.026f,0,.006f,.048f,.123f,stock);
                    j.Plank(0,.026f,side*.059f,.179f,.048f,.006f,stock);
                }
                s.Quad(new(-.09f,.05f,-.06f),new(.09f,.05f,-.06f),new(.09f,.082f,-.126f),new(-.09f,.065f,-.126f),new(stock));
                j.Plank(.024f,.035f,.063f,.067f,.014f,.003f,red);
                break;
            case Scrap.Sandal:
                s.LoftX([-.12f,-.084f,0,.09f,.123f],[0,0,0,0,.01f],[.017f,.02f,.017f,.019f,.027f],
                    [.027f,.043f,.034f,.048f,.031f],new(aqua));
                j.Beam(new(-.04f,.015f,.031f),new(.07f,.049f,0),.008f,cream);
                break;
            case Scrap.Leaf:case Scrap.Peel:
                for(int i=0;i<(item==Scrap.Peel?4:1);i++)
                    s.Leaf(Vector3.Zero,Radial(i*1.65f)*.147f+Vector3.Up*.034f,.037f,new(item==Scrap.Peel?"#cb8c24":"#71692c"));
                break;
            case Scrap.Brick:case Scrap.Tile:
                j.Plank(0,.028f,0,.17f,.055f,.075f,item==Scrap.Tile?"#777664":"#98452e");
                j.Plank(.043f,.061f,0,.062f,.014f,.071f,"#b1a68d");
                break;
            case Scrap.Tire:
                Ring(new(0,.066f,0),.217f,.067f,dark);
                Ring(new(0,.101f,0),.19f,.021f,"#454443");
                break;
            case Scrap.Stool:
                for(int k=-2;k<=2;k++)j.Plank(k*.061f,.022f,0,.057f,.038f,.31f,wood);
                foreach(float x in new[]{-.12f,.12f})j.Plank(x,.14f,.12f,.036f,.21f,.037f,wood);
                break;
            case Scrap.Fan:
                j.Plank(0,.03f,0,.29f,.05f,.21f,"#939682");
                j.Beam(new(0,.04f,0),new(0,.272f,0),.042f,aqua);
                Ring(new(0,.293f,0),.182f,.012f,dark,true);
                for(int i=0;i<9;i++){
                    var d=new Vector3(Cos(i*Mathf.Tau/9),Sin(i*Mathf.Tau/9),0);
                    j.Beam(new(0,.293f,.024f),new Vector3(0,.293f,0)+d*.18f,.003f,dark,4);
                    if(i%3==0)j.Beam(new(0,.293f,0),new Vector3(0,.293f,0)+d*.115f,.035f,aqua);
                }
                break;
        }
        return s.Finish();
    }
    private readonly Dictionary<Scrap,ArrayMesh> library=new();
    private readonly Dictionary<(Scrap,Vector2I),List<Transform3D>> scatter=new();
    private void Drop(Scrap item,Vector3 p,float yaw,float scale,float squash=1)
    {
        if(item==Scrap.Sludge)squash*=.23f;
        var key=(item,new Vector2I(Mathf.FloorToInt(p.X/22),Mathf.FloorToInt(p.Z/22)));
        if(!scatter.TryGetValue(key,out var list))scatter[key]=list=new();
        list.Add(new Transform3D(new Basis(Vector3.Up,yaw).Scaled(new Vector3(1,squash,1)*scale),p));
    }
    private readonly Dictionary<(Scrap,Vector2I),MultiMeshInstance3D> scrapPool=new();
    private void IssueScraps()
    {
        var mat=Mat("#dcd4bb",.41f,FinishKind.Paint);
        if(!movingMaterials.Contains(mat))movingMaterials.Add(mat);
        foreach(var (key,poses) in scatter){
            if(poses.Count==0){
                scrapPool[key].Visible=false;
                continue;
            }
            if(!scrapPool.TryGetValue(key,out var batch)){
                var item=key.Item1;
                if(!library.TryGetValue(item,out var mesh))library[item]=mesh=Offcut(item);
                var instances=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=mesh};
                batch=new MultiMeshInstance3D{Multimesh=instances,MaterialOverride=mat,
                    VisibilityRangeEnd=mobileBudget?39:52,CastShadow=item is Scrap.Sack or Scrap.Bag?
                        GeometryInstance3D.ShadowCastingSetting.On:GeometryInstance3D.ShadowCastingSetting.Off};
                scrapPool[key]=batch;
                surfaceLayer!.AddChild(batch);
            }
            var m=batch.Multimesh;
            if(m.InstanceCount<poses.Count)m.InstanceCount=(int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)poses.Count);
            for(int i=0;i<poses.Count;i++)m.SetInstanceTransform(i,poses[i]);
            m.VisibleInstanceCount=poses.Count;
            batch.Visible=true;
        }
    }

    private void Pile(int i,bool left)
    {
        var (l,a,b)=bridges[i];var c=sanitation.Cells[i];
        var rng=new System.Random(1900+l.Style);
        float N()=>rng.NextSingle();
        float space=left?a:l.W-b;
        if(space<.61f)return;
        float X(float offset)=>left?offset:l.W-offset;
        if(l.Id=="Ujung"){
            Drop(Scrap.Fan,l.Point(l.W-.93f,.004f,.83f),.34f,1.1f);
            Drop(Scrap.Stool,l.Point(l.W-1.33f,.006f,.87f),-.2f,1);
            Drop(Scrap.Pail,l.Point(l.W-1.66f,.007f,.82f),.4f,1.8f);
        }
        if(l.Id=="Bengkel")Drop(Scrap.Tire,l.Point(l.W-.44f,.008f,1.82f),0,1);
        int count=System.Math.Min(mobileBudget?39:72,(int)(c.Mass*3.8));
        // A small mobile fraction rides the water film upstream of the jam.
        int rafting=System.Math.Min(count/4,(int)(c.Flood*90));
        for(int k=0;k<rafting;k++){
            float x=X(.42f+N()*(space-.74f));
            var type=k%3==0?Scrap.Bottle:k%3==1?Scrap.Leaf:Scrap.Sachet;
            Drop(type,l.Point(x,.073f+(float)c.Flood,.64f+N()*.32f),N()*Mathf.Tau,.9f);
        }
        count-=rafting;
        float[] tops=new float[15];
        for(int k=0;k<count;k++){
            int col=k%5,row=k/5%3;
            float offset=.23f+col*Min(.28f,(space-.48f)/4);
            float x=X(offset+.08f*(N()-.5f)),z=.31f+.196f*row+.09f*(N()-.5f);
            int slot=row*5+col;
            if(l.Id is "Jahit" or "Ujung" && row==2 && col<2)continue;
            float floor=row==0?.101f:row==1?.076f:.008f;
            float y=floor+tops[slot];
            bool heavy=k%9==0 || row==2&&col==3;
            var type=heavy?(k%18==0?Scrap.Sack:Scrap.Bag):(Scrap)rng.Next(2,16);
            if(type is Scrap.Peel or Scrap.Sludge && c.Organic<.08)type=Scrap.Sachet;
            if(l.Shop && k%5==3)type=Scrap.Box;
            if(k%11==6)type=Scrap.Bottle;
            if(k%11==5)type=Scrap.Noodles;
            heavy=type is Scrap.Bag or Scrap.Sack;
            float size=.71f+.35f*N();
            if(type is Scrap.Carton or Scrap.Cloth or Scrap.Diaper)size*=1.37f;
            float compaction=1-.33f*(float)c.Block;
            if(heavy&&row==2)size*=1.14f;
            if(c.Flood>0&&!heavy && row>0){
                z+=N()*.38f;
                y=Max(y,.076f+(float)c.Flood);
            }
            Drop(type,l.Point(x,y-.006f,z),N()*Mathf.Tau,size,compaction);
            tops[slot]+=size*compaction*(heavy?.236f:type is Scrap.Cup or Scrap.Bottle?.067f:.034f);
        }
    }

    private void CollectionPoints()
    {
        foreach(var (id,cart) in new[]{("Jahit",false),("Bengkel",true),("Ujung",false)}){
            var l=lots.Single(t=>t.Id==id);
            var n=Group("TPS",new(l.W-(cart?1.01f:.35f),0,cart?1.03f:.855f),l.Root);
            var j=new Joinery();
            float w=cart?1.14f:.44f,d=cart?.63f:.42f,h=cart?.34f:.044f;
            string paint=cart?"#726937":"#446754";
            j.Plank(0,h,0,w,.057f,d,paint);
            foreach(int sign in new[]{-1,1}){
                j.Plank(sign*w/2,h+.268f,0,.044f,.55f,d,paint);
                for(int k=0;k<5;k++){
                    float span=sign==1&&k==4?w*.61f:w;
                    j.Plank((span-w)/2,h+.061f+k*.108f,sign*d/2,span,.102f,.037f,k==3?"#9c7e47":paint);
                }
                j.Plank(sign*w/2,h+.28f,d/2,.041f,.594f,.05f,"#593b2a");
                if(!cart)continue;
                float z=sign*.394f;
                Vector3 Rim(int k)=>new(.08f+.263f*Cos(k*Mathf.Pi/12),.29f+.263f*Sin(k*Mathf.Pi/12),z);
                for(int k=0;k<24;k++){
                    j.Beam(Rim(k),Rim(k+1),.032f,"#29262a");
                    if(k%2==0)j.Beam(new(.08f,.29f,z),Rim(k),.008f,"#af9373");
                }
                j.Beam(new(-.52f,.37f,z),new(-1.16f,.67f,z),.03f,"#68533b");
            }
            if(!cart){
                j.Plank(0,h+.62f,-.2f,w,.17f,.03f,"#3a5745");
                Sign(n,"RT 04",new(0,h+.29f,d/2+.022f),.072f);
            }
            Place(j,"#b9ad90",n,.81f,FinishKind.Iron);
            Solid(n,new(0,(h+.55f)/2,0),new(w+.04f,h+.55f,d+.04f));
        }
    }
}
