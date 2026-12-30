using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private float windClock,windSpeed,windBend;
    private readonly List<ShaderMaterial> movingMaterials=new();
    private readonly List<RigidBody3D> looseItems=new();
    private void Hanging(Node3D parent,Vector3 pin,bool flag)
    {
        var panel=new Sculpt();
        float drop=flag?.52f:1.14f;
        panel.Flex=p=>flag?.14f*p.X:.043f*p.Y*p.Y;
        Vector3 P(int i,int j){
            float u=i/12f,v=j/8f;
            return new(u*(flag?.84f:.46f),-drop*v-(flag?.14f*u*u:0),
                (flag?.046f*u:.025f)*Sin(i*1.6f+v));
        }
        for(int i=0;i<12;i++)for(int j=0;j<8;j++)
            panel.Quad(P(i,j),P(i+1,j),P(i+1,j+1),P(i,j+1),
                new Color(flag?(j<4?"#bb3030":"#f1ebd8"):(i%4==0?"#ac7951":"#67928b")));
        Authored(panel,pin,"#fcf1df",parent,kind:FinishKind.Fabric);
    }

    private static readonly StringName sDrift="drift",sBreeze="breeze";
    private void Breeze(float dt)
    {
        // Damped angular response of hanging cloth, integrated in bounded steps.
        if(shot>=0 || checking || stillWeather)return;
        float remaining=Min(dt,.1f);
        while(remaining>0){
            float step=Min(remaining,1/90f);
            windClock+=step;
            float gust=.55f+.32f*Sin(windClock*.79f)+.17f*Sin(windClock*2.31f);
            windSpeed+=step*(19*(gust-windBend)-6*windSpeed);
            windBend+=windSpeed*step;
            remaining-=step;
        }
        skyPaint.SetShaderParameter(sDrift,windClock*5f);
        // Use the same observer for main and shadow passes, including orthographic views.
        var focus=walker.GlobalPosition;
        var sample=new Vector4(windClock,windBend,focus.X,focus.Z);
        foreach(var mat in movingMaterials)mat.SetShaderParameter(sBreeze,sample);
    }

    private void WaterCan(Node3D parent,Vector3 pos,bool pail)
    {
        float r=pail?.145f:.075f,h=pail?.27f:.28f;
        var body=new RigidBody3D{Name=pail?"Ember":"Botol",Position=pos+Vector3.Up*(h/2+.016f),
            Mass=pail?.72f:.32f,CanSleep=true,LinearDamp=.65f,AngularDamp=1.25f,ContinuousCd=true};
        parent.AddChild(body);
        body.AddChild(new CollisionShape3D{Shape=new CylinderShape3D{Radius=r,Height=h}});
        Cylinder(Vector3.Zero,r*.84f,h,pail?"#508681":"#9aaba1",body,r);
        Cylinder(Vector3.Up*h*.5f,r*1.04f,.018f,"#374945",body);
        if(!pail)Cylinder(Vector3.Up*(h*.5f+.024f),.035f,.037f,"#ba6042",body);
        looseItems.Add(body);
    }

    private void Nudge()
    {
        foreach(var item in looseItems){
            var d=item.GlobalPosition-walker.GlobalPosition;
            if(d.Length()>1.25f || Abs(d.Y)>.65f)continue;
            var ray=PhysicsRayQueryParameters3D.Create(walker.GlobalPosition+Vector3.Up*.56f,item.GlobalPosition);
            ray.Exclude=[walker.GetRid()];
            var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
            if(hit.Count==0 || hit["collider"].AsGodotObject()!=item)continue;
            item.ApplyCentralImpulse(new Vector3(d.X,.14f,d.Z).Normalized()*item.Mass*1.32f);
            break;
        }
    }
}
