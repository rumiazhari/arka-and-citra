using Godot;
using System;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // A tiny diffuse sky return on the receding side of an actual open door.
    // One house is furnished at a time. Capture the portal ON interaction,
    // never per-frame/per-pixel ray-cast, and share it among cached dry finishes.
    private void KAV2DoorBounce(HousePlan? plan)
    {
        V2UpdateSashLight(plan);
        Vector4 mouth=Vector4.Zero,frame=Vector4.Zero;
        Vector3 reaches=Vector3.Zero;
        if(plan is not null && plan.Home.Open){
            var home=plan.Home;
            var inward=-home.Out;
            // Three conservative rays avoid bleeding through a dogleg or the
            // first closed partition/fixture. In this near-threshold estimate
            // anything tall enough to occupy the bay blocks indirect return;
            // a thin prayer mat, the walkable hatch area and floor tile do not.
            float Reach(float signedFraction){
                var origin=home.Door+inward.Orthogonal()*signedFraction*home.EntryWidth*.5f;
                float reach=0;
                for(int i=1;i<=19;i++){
                    float d=.12f*i;var p=origin+inward*d;
                    if(!Geometry2D.IsPointInPolygon(p,home.V))break;
                    bool hit=false;
                    foreach(var bay in plan.Levels[0]){
                        var q=bay.Local(p);
                        if(Mathf.Abs(q.X)>=bay.W*.5f || Mathf.Abs(q.Y)>=bay.L*.5f || bay.Kind=="Sajadah")continue;
                        // A closed room is all shade. Behind an open door we
                        // only carry sky along its real, narrow clear strip.
                        if(bay.Enclosed && bay.Open && Mathf.Abs(q.X)<bay.Gap*.45f &&
                            q.Y<bay.L*.5f-ServiceDepth(bay))continue;
                        hit=true;break;
                    }
                    if(hit)break;
                    if(plan.Flight is {} f){
                        var q=f.Local(p);
                        if(Mathf.Abs(q.X)<f.W*.5f && Mathf.Abs(q.Y)<f.L*.5f)break;
                    }
                    reach=d;
                }
                return reach;
            }
            reaches=new(Reach(-.76f),Reach(0),Reach(.76f));
            // Weather/sun altitude is the same state used by the real sun/sky.
            float day=Mathf.SmoothStep(-.08f,.30f,Sun.GlobalBasis.Z.Y);
            float fill=day*Mathf.Clamp(Atmosphere.AmbientLightEnergy*.72f,.18f,.66f);
            mouth=new(home.Door.X,plan.Base,home.Door.Y,fill);
            frame=new(inward.X,inward.Y,home.EntryWidth*.5f,2.25f);
        }
        void Set(ShaderMaterial m){
            m.SetShaderParameter("ka_entry",mouth);
            m.SetShaderParameter("ka_entry_frame",frame);
            m.SetShaderParameter("ka_entry_reach",reaches);
        }
        foreach(var m in dryFinishes.Values)Set(m);
        // Bare underside/ceiling is intentionally excluded; direct lamps still
        // light it normally. An upstairs room never gains a false doorway glow.
    }

    private void KAV2VerifyDoorBounce(Persil h,bool expectedOpen)
    {
        V2CheckSkySashes(h,expectedOpen);
        if(dryFinishes.Count==0)throw new InvalidOperationException("KAV2 no rendered room finish to inspect");
        foreach(var m in dryFinishes.Values){
            var mouth=m.GetShaderParameter("ka_entry").AsVector4();
            var frame=m.GetShaderParameter("ka_entry_frame").AsVector4();
            var reach=m.GetShaderParameter("ka_entry_reach").AsVector3();
            if(!expectedOpen){
                if(mouth!=Vector4.Zero || frame!=Vector4.Zero || reach!=Vector3.Zero)
                    throw new InvalidOperationException("KAV2 closed door still receives entry bounce");
                continue;
            }
            float sun=Sun.GlobalBasis.Z.Y;
            if(new Vector2(mouth.X,mouth.Z).DistanceTo(h.Door)>.001f ||
                Mathf.Abs(mouth.Y-visitPlan!.Base)>.001f ||
                new Vector2(frame.X,frame.Y).DistanceTo(-h.Out)>.001f ||
                Mathf.Abs(frame.Z-h.EntryWidth*.5f)>.001f || frame.W<2f ||
                (sun>.30f && mouth.W<.1f) || (sun<-.1f && mouth.W>.0001f) ||
                reach.Y<.119f || reach.Y>2.29f)
                throw new InvalidOperationException($"KAV2 entrance bound to wrong facade/sky: {h.Key}, mouth={mouth} frame={frame} reach={reach}");
        }
    }
}
