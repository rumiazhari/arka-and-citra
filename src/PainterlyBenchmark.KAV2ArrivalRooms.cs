using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Regression: the public entry once looked into a wardrobe-like timber
    // slab in this house and straight into a corrugated canopy at the market.
    // The same entry proof cameras remain unchanged; test actual player space
    // beyond those historic frames independently, not just the entry contact.
    private void CheckV2ArrivalRooms(){
        traceRoutes=true;
        foreach(int id in new[]{915266,604423}){
            var h=parcels.First(v=>v.Key==id);
            LeaveHouse();feet=h.Door+h.Out*.49f;around.Clear();
            around.AddRange(parcels.Where(z=>z.Centre.DistanceSquaredTo(h.Centre)<26*26));
            if(h.Entry==null){DropHouse(h);h.Detail=true;RaiseHouse(h);}
            if(!CanWalk(feet) || CanWalk(h.Door))throw new InvalidOperationException($"Old entry not initially closed: {id}");
            UseLeaf();var plan=visitPlan!;
            if(!h.Open || plan?.Home!=h)throw new InvalidOperationException($"Reworked door did not open {id}");
            bool market=h.Use==14;float length=market?4.66f:1.86f;var dir=-h.Out;var axis=dir.Orthogonal();
            float depth(Vector2 p)=>(p-h.Door).Dot(dir);
            float across(Vector2 p)=>(p-h.Door).Dot(axis);
            void Move(Vector2 to){if(!StrideKota(to-feet)||feet.DistanceSquaredTo(to)>.002f*.002f)
                throw new InvalidOperationException($"Blocked {id} {(to-h.Door).Dot(dir):F2}m: {feet}");}
            Move(h.Door);Move(h.Door+dir*.42f);
            // Side sweeps bound the usable lane, not merely its centreline.
            foreach(float side in market?new[]{-.22f,0,.22f}:new[]{-.09f,0,.09f}){
                var off=axis*side;
                Move(h.Door+dir*.46f+off);Move(h.Door+dir*length+off);Move(h.Door+dir*.46f+off);
            }
            if(market){
                var fixture=storeys[0].Root.GetChildren().OfType<Node3D>().Where(n=>n.HasMeta("kav2_stall")).ToArray();
                int roles=fixture.Select(n=>n.GetMeta("kav2_stall").AsString()).Distinct().Count();
                if(fixture.Length<4 || roles<4)throw new InvalidOperationException($"Market roles {roles}/{fixture.Length}");
                foreach(var n in fixture){
                    var meshes=n.GetChildren().OfType<MeshInstance3D>().ToArray();
                    var box=meshes[0].GetAabb();foreach(var m in meshes.Skip(1))box=box.Merge(m.GetAabb());
                    if(!box.IsFinite() || !box.HasVolume() || box.End.Y>1.56f)
                        throw new InvalidOperationException("Market eye height cut by "+n.Name);
                }
                GD.Print($"KAV2_MARKET_LAYOUT id={id} ground_stalls={fixture.Length} roles={roles} floor_gallery={length:F2} guard=eyes_clear");
            }else{
                var list=plan.Levels[0];var sleep=list.First(b=>b.Kind=="Tirai");var wc=list.First(b=>b.Kind=="WC");
                var kitchen=list.First(b=>b.Kind=="Dapur");var sitting=list.First(b=>b.Kind=="Tamu");
                if(depth(sleep.C)<2.75f || depth(wc.C)<1.8f || Max(Abs(across(kitchen.C)),Abs(across(sitting.C)))<.32f)
                    throw new InvalidOperationException($"Rear corners or front household program lost in {id}");
                // Measure and publish distances rather than claim every target
                // is always visually unoccluded just because a path exists.
                GD.Print(FormattableString.Invariant($"KAV2_HOME_LAYOUT id={id} depth_sleep={depth(sleep.C):F2} depth_wc={depth(wc.C):F2} dapur_x={across(kitchen.C):F2} dapur_z={depth(kitchen.C):F2} tamu_x={across(sitting.C):F2} tamu_z={depth(sitting.C):F2} entry={length:F2}"));
            }
            Move(h.Door+h.Out*.49f);UseLeaf();
            if(h.Open||h.Inside!=null)throw new InvalidOperationException($"Reworked entry didn't reset {id}");
            LeaveHouse();around.Clear();
        }
        GD.Print("KAV2_ARRIVAL_ROOMS homes=1 markets=1 lanes=6 returned=2");
    }
}
