using Godot;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    private void CheckSettlementFormRoutes(){
        // Keep the new space tests separate from the full surveyed itinerary,
        // all houses, door handling, and both original bridge checks.
        (string label,Vector3 lane,Vector3 court)[] goals=[
            ("S03 diagonal landing",new(-3.78f,Mid,47.55f),new(-1.93f,Mid+.06f,48.08f)),
            ("S08 diagonal landing",new(9.22f,Low,66.45f),new(11.28f,Low+.05f,65.79f)),
            ("far wash enclosure",new(-18.80f,Low,97.03f),new(-18.80f,Low+.02f,98.42f))
        ];
        foreach(var (label,lane,court) in goals){
            bool inbound=PilotNav(lane,court,out var enter);
            bool outbound=PilotNav(court,lane,out var leave);
            using var ray=PhysicsRayQueryParameters3D.Create(court+Vector3.Up*.22f,court+Vector3.Down*.13f,1);
            bool ground=GetWorld3D().DirectSpaceState.IntersectRay(ray).Count>0;
            if(!(inbound&&outbound&&ground))
                GD.Print($"FORM ROUTE {label}: in={inbound} ({enter.Length}), out={outbound} ({leave.Length}), support={ground}");
            Expect(inbound&&outbound&&ground,$"settlement court {label} reachable both ways with actual floor");
        }
    }
}
