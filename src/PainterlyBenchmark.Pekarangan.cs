using Godot;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private enum Species { Pisang, Kelapa, Mangga, Pepaya, Bambu, Shrub, Grass, Vine, Moss }
    private readonly record struct Plant(Species Kind,Vector3 Root,float Size,float Yaw);
    private readonly List<StaticBody3D> woodyBodies=new();
    private readonly List<Plant> flora=new();
    private readonly List<MultiMeshInstance3D> groves=new();
    private static Vector3 Radial(float angle)=>new(Cos(angle),0,Sin(angle));

    // The crown is authored around a common root. Flex is in local metres
    // and the settlement shader supplies the gust phase and distance fade.
    private static ArrayMesh Specimen(Species kind,bool far)
    {
        var s=new Sculpt();
        var rng=new System.Random(1271+(int)kind);
        float N()=>rng.NextSingle();
        var up=Vector3.Up;
        var straw=new Color("#aa994c");
        var bark=new Color("#845e40");
        Color Green()=>new Color("#356347").Lerp(new("#b1b956"),N()*.84f);
        void Stem(Vector3 a,Vector3 b,float r,float end,Color tint)
            =>s.Tube([a,b],[r,end],tint,far?4:7,0);
        void Fan(Vector3 p,int n,float span){
            for(int j=0;j<n;j++){
                var d=Radial(j*2.4f);
                s.Leaf(p,p+(d*(.57f+.43f*N())+up*(N()-.38f))*span,span*.16f,Green());
            }
        }
        if(kind is Species.Pisang or Species.Kelapa){
            bool palm=kind==Species.Kelapa;
            float height=palm?6.5f:1.91f;
            var head=new Vector3(palm?.54f:.08f,height,0);
            int sections=far?4:palm?17:6;
            Vector3 Trunk(float t)=>head*t+Vector3.Right*(.14f*Sin(t*Mathf.Pi));
            for(int j=0;j<sections;j++){
                float t=j/(float)sections;
                Stem(Trunk(t),Trunk((j+1f)/sections),.19f-t*.088f,.177f-t*.088f,
                    (palm?bark:new Color("#938e48")).Lightened(j%2*.11f));
            }
            s.Flex=p=>.055f*Max(0,p.DistanceTo(head)-.21f);
            for(int i=0;i<(palm?14:10);i++){
                var d=Radial(i*2.4f);var side=up.Cross(d);
                float lift=.9f+i*.122f;
                Vector3 Mid(float t)=>head+d*t*(palm?2.27f:1.46f)+up*t*(lift-1.75f*t);
                int n=far?5:palm?19:12;
                var tint=i==0?straw:Green();
                for(int j=0;j<n;j++){
                    float t=j/(float)n,v=(j+1f)/n;
                    var a=Mid(t);var b=Mid(v);
                    if(!far)Stem(a,b,.019f,.014f,straw);
                    foreach(int sign in new[]{-1,1}){
                        Vector3 Edge(float u)=>Mid(u)+(side*sign-up*.43f+d*(palm?.72f:.07f))*
                            ((palm?.52f:.29f)*Sin(Mathf.Pi*u));
                        if(palm && !far)s.Leaf(a,Edge(t)+side*sign*.08f,.061f,tint);
                        else{
                            var cut=(!far && j%4==1)?up*.076f:Vector3.Zero;
                            s.Quad(a,b,Edge(v)-cut,Edge(t),tint.Darkened(sign>0?.085f:0));
                        }
                    }
                }
            }
            s.Flex=null;
            if(!far)for(int j=0;j<6;j++){
                var a=head+Radial(j)*.12f;
                Stem(a,a-up*.29f,.093f,.07f,palm?straw:Green());
            }
        }else if(kind==Species.Pepaya){
            var top=up*2.57f;
            Stem(Vector3.Down*.045f,top,.093f,.054f,new("#918656"));
            for(int i=0;i<12;i++){
                var d=Radial(i*2.4f);
                var tip=top+d*.71f+up*(i*.066f-.3f);
                Stem(top-up*.18f,tip,.017f,.01f,straw);
                s.Flex=p=>.16f*p.DistanceTo(tip);
                for(int k=-3;k<=3;k++)s.Leaf(tip,tip+Radial(i*2.4f+k*.51f)*(.49f-.056f*Abs(k))-up*.1f,.09f,Green());
                s.Flex=null;
                if(i<7)Stem(top-up*(.34f+i*.067f),top+d*.16f-up*(.45f+i*.067f),.052f,.085f,i==6?straw:Green());
            }
        }else if(kind==Species.Bambu){
            for(int i=0;i<(far?4:9);i++){
                var dir=Radial(i*2.4f);
                var a=dir*.19f;var b=dir*(.35f+.49f*N())+up*(3+N()*2.2f);
                s.Flex=p=>.005f*p.Y*p.Y;
                for(int k=0;k<10;k++){
                    var q=a.Lerp(b,k*.1f);
                    Stem(q,a.Lerp(b,(k+1)*.1f),.046f,.035f,new("#8e934b"));
                    if(k<5)continue;
                    var end=q+dir*.43f+up*.28f;
                    Stem(q,end,.018f,.004f,straw);
                    Fan(end,far?3:9,.4f);
                }
            }
        }else if(kind is Species.Mangga or Species.Shrub){
            bool tree=kind==Species.Mangga;
            float h=tree?2.48f:.21f;
            Stem(Vector3.Down*.07f,up*h,tree?.19f:.035f,tree?.12f:.024f,bark);
            for(int i=0;i<(tree?15:7);i++){
                var tip=up*(h+N()*(tree?1.73f:.39f))+Radial(i*2.4f)*(tree?1.17f:.27f);
                Stem(up*h*.84f,tip,tree?.083f:.017f,.012f,bark);
                s.Flex=p=>.083f*p.DistanceTo(tip);
                for(int k=0;k<(tree&&!far?14:3);k++){
                    var twig=tip+Radial(k*2.4f)*(tree?.54f:.1f)+up*(N()-.5f)*(tree?.94f:.18f);
                    if(!far)Stem(tip,twig,.015f,.005f,bark);
                    Fan(twig,far?5:10,tree?(far?.89f:.51f):.21f);
                }
                s.Flex=null;
            }
        }else if(kind==Species.Vine){
            for(int i=0;i<3;i++){
                Vector3 P(int k)=>new(.18f*i+.07f*Sin(k*.84f),.097f*k,0);
                for(int k=0;k<14-i*2;k++){
                    Stem(P(k),P(k+1),.009f,.006f,bark);
                    s.Flex=p=>.12f*Abs(p.Z);
                    s.Leaf(P(k),P(k)+new Vector3(k%2==0?.14f:-.14f,-.08f,.074f),.066f,Green());
                }
            }
        }else{
            bool moss=kind==Species.Moss;
            s.Flex=p=>moss?0:.19f*Max(0,p.Y);
            for(int i=0;i<(far?6:22);i++){
                var d=Radial(i*2.4f);
                var root=d*(N()*.13f)-up*.028f;
                s.Leaf(root,root+d*(.07f+.16f*N())+up*(moss?.063f:.14f+.23f*N()),
                    moss?.067f:.018f,i%6==0?straw:Green());
            }
        }
        return s.Finish();
    }

    private IEnumerable<Plant> Planting(int seed)
    {
        var rng=new System.Random(seed);
        float N()=>rng.NextSingle();
        var occupied=new List<Vector2>();
        bool Clear(float x,float z,float r){
            if(Abs(z-Jalan(x))<2.31f+r || PadClearance(x,z,.86f)<r)return false;
            var p=new Vector2(x,z);
            return bridges.All(b=>b.lot.Point(b.lot.Entry(0),0,.93f).DistanceTo(new(x,0,z))>r+.82f)
                && extensions.All(e=>!Geometry2D.IsPointInPolygon(p,e.plan));
        }
        foreach(var p in trunks){
            float x=p.X,z=p.Y;
            bool outside=Abs(x)>East || Abs(z)>South;
            float room=PadClearance(x,z,0);
            if(!outside && (PathMargin(x,z)<.14f || Abs(z-Jalan(x))<2.38f))continue;
            var kind=outside?(Species)rng.Next(5):room<.86f?Species.Pepaya:room<1.6f?Species.Pisang:
                Moisture(x,z)>.62f?Species.Bambu:room>2.4f?Species.Mangga:Species.Kelapa;
            float size=.83f+.23f*N();
            if(!outside)size=Min(size,room/(kind==Species.Pepaya?1.31f:kind==Species.Pisang?1.57f:2.92f));
            occupied.Add(p);
            yield return new(kind,new(x,GroundY(x,z),z),size,N()*Mathf.Tau);
        }
        // Open pockets away from paved routes can support suckers or fruit trees.
        for(int i=0;i<850;i++){
            float x=N()*50-25,z=N()*43-20;
            if(PathMargin(x,z)<1.11f || !Clear(x,z,1.32f) ||
               occupied.Any(q=>q.DistanceTo(new(x,z))<1.87f))continue;
            float moisture=Moisture(x,z);
            bool sun=PadClearance(x+1.1f,z-1.5f,0)>.5f;
            var kind=moisture>.66f?Species.Bambu:sun && moisture<.38f?Species.Pepaya:Species.Pisang;
            float size=.63f+.14f*N();
            occupied.Add(new(x,z));
            yield return new(kind,new(x,GroundY(x,z),z),size,N()*Mathf.Tau);
        }
        // Colony centres follow shaded walls and road shoulders. Small
        // offsets around a parent give runners and seedlings a shared habitat.
        for(int i=0;i<2600;i++){
            float x=N()*51-25,z=N()*44-20;
            float gap=PadClearance(x,z,.36f);
            if(gap<.18f || PathMargin(x,z)<.16f)continue;
            bool shade=PadClearance(x+.72f,z-1,0)<.15f;
            float wet=Moisture(x,z);
            if(N()>(shade?.63f:.38f)+wet*.26f)continue;
            for(int j=0;j<6;j++){
                float a=x+(N()-.5f)*.89f,b=z+(N()-.5f)*.89f;
                if(PathMargin(a,b)<.07f || !Clear(a,b,.14f))continue;
                var kind=shade && wet>.45f?Species.Moss:gap>.7f && j==0?Species.Shrub:Species.Grass;
                float size=(.39f+N()*.65f)*(gap<.46f?.63f:1);
                yield return new(kind,new(a,GroundY(a,b),b),size,N()*Mathf.Tau);
            }
        }
        foreach(var lot in lots.Where(l=>l.Style%3==0)){
            // Confine creepers to a blind rear corner below the eaves.
            var p=lot.Point(.38f,0,-lot.D-.034f);
            if(PadClearance(p.X,p.Z,0)<.012f)continue;
            yield return new(Species.Vine,p,.68f+N()*.34f,Mathf.Atan2(lot.Root.Basis.Z.X,lot.Root.Basis.Z.Z)+Mathf.Pi);
        }
    }

    private void Gardens()
    {
        flora.AddRange(Planting(1217));
        flora.AddRange(FieldMargins());
        var material=Mat("#d2ce9b",.38f,FinishKind.Leaf);
        movingMaterials.Add(material);
        foreach(var group in flora.GroupBy(p=>p.Kind)){
            bool large=group.Key<=Species.Bambu;
            if(large)foreach(var p in group){
                var stem=Group("Plant",p.Root,world);
                Solid(stem,Vector3.Up*p.Size,new(.28f*p.Size,2*p.Size,.28f*p.Size));
                woodyBodies.Add(stem.GetChild<StaticBody3D>(0));
            }
            foreach(bool far in new[]{false,true}){
                if(far&&!large)continue;
                var mesh=Specimen(group.Key,far);
                foreach(var tile in group.GroupBy(p=>new Vector2I(Mathf.FloorToInt(p.Root.X/14),Mathf.FloorToInt(p.Root.Z/14)))){
                    var instances=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=mesh,InstanceCount=tile.Count()};
                    int index=0;
                    foreach(var p in tile)instances.SetInstanceTransform(index++,new Transform3D(new Basis(Vector3.Up,p.Yaw).Scaled(Vector3.One*p.Size),p.Root));
                    var batch=new MultiMeshInstance3D{Name=group.Key.ToString(),Multimesh=instances,
                        MaterialOverride=material,VisibilityRangeBegin=far?42:0,VisibilityRangeEnd=far?86:42,
                        CastShadow=large&&!far?GeometryInstance3D.ShadowCastingSetting.On:GeometryInstance3D.ShadowCastingSetting.Off};
                    groves.Add(batch);
                    world.AddChild(batch);
                }
            }
        }
    }

    private void CheckGardens()
    {
        Expect(flora.SequenceEqual(Planting(1217).Concat(FieldMargins())),"deterministic ecology plan");
        Expect(flora.Select(p=>p.Kind).Distinct().Count()==9 && flora.All(p=>p.Size>0 &&
            Abs(p.Root.Y-PlantSeat(p.Root.X,p.Root.Z,GroundY(p.Root.X,p.Root.Z)))<.002f),$"flora rooted across nine groups {flora.Count}");
        Expect(groves.Count<270 && groves.All(g=>g.VisibilityRangeEnd<=86) &&
            groves.Sum(g=>g.Multimesh.InstanceCount)>=flora.Count,$"bounded flora batches {groves.Count}");
        bool TrunkHit(StaticBody3D body){
            var c=body.GlobalPosition;
            var box=(BoxShape3D)body.GetChild<CollisionShape3D>(0).Shape;
            var ray=PhysicsRayQueryParameters3D.Create(c+Vector3.Right*(box.Size.X*.5f+.025f),c);
            var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
            return hit.Count>0 && hit["collider"].AsGodotObject()==body;
        }
        Expect(woodyBodies.Count==flora.Count(p=>p.Kind<=Species.Bambu) && woodyBodies.All(TrunkHit),
            $"physical trunk contacts {woodyBodies.Count}");
        Expect(flora.Where(p=>p.Kind<=Species.Bambu).All(p=>bridges.All(b=>
            b.lot.Point(b.lot.Entry(0),0,.93f).DistanceTo(p.Root)>.76f)), "clear planted thresholds");
        foreach(var kind in flora.GroupBy(p=>p.Kind))GD.Print($"ECO {kind.Key} {kind.Count()}");
    }
}
