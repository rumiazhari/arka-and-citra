using Godot;
using System.Linq;
using static System.MathF;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Register after OrganicYards: adapt a real existing forecourt instead
    // of claiming an empty rectangle or building another vending stall.
    private void PlaceFarWashVariation(){
        var chosen=organicYards.Where(v=>v.use=="forecourt"&&
                Abs(v.area.GetCenter().X+18.80f)<.20f&&Abs(v.y-Low)<.01f&&
                v.area.Position.Y>97.83f&&v.area.End.Y<99.73f)
            .Select(v=>(Rect2?)v.area).FirstOrDefault();
        if(chosen is not {} r)return;
        var reserved=YardReservations(ShoreFarApproachYards());
        if(reserved.Any(v=>Abs(v.y-Low)<.01f&&v.area.Intersects(r)))return;
        // Check all live houses, not only the seven whose long approaches
        // already register yard reservations. Test their actual plan-space
        // landing/toe/lane transformed to the world, including side rails.
        bool ConflictsHome(){
            foreach(var home in ShoreInteriorRoutes.Values){
                var lane=home.Plan.ToGlobal(home.Lane);
                if(lane.Z<85)continue;
                var a=home.Plan.ToGlobal(home.Landing);
                var b=home.Plan.ToGlobal(home.Toe);
                Vector2 V(Vector3 p)=>new(p.X,p.Z);
                var box=new Rect2(V(a),Vector2.Zero).Expand(V(b)).Expand(V(lane)).Grow(.70f);
                if(box.Intersects(r))return true;
            }
            return false;
        }
        if(ConflictsHome()){
            GD.Print("FAR WASH NOOK retained existing layout: entry sweep nearby");
            return;
        }
        var root=Group("PojokCuciBersama",Vector3.Zero,districtRoot);
        var c=r.GetCenter();
        float w=r.Size.X,d=r.Size.Y;
        Vector3 P(float u,float h,float v)=>new(c.X+w*u,Low+h,c.Y+d*v);
        var wood=new Joinery();var stone=new Joinery();var cloth=new Joinery();var metal=new Joinery();
        void Plank(Joinery j,float u,float h,float v,float width,float height,float depth,string pigment){
            var p=P(u,h,v);j.Plank(p.X,p.Y,p.Z,width,height,depth,pigment);
        }
        // Dry seating set against the rear of the same courtyard. The
        // laundry line, wash basin and front standing space stay intact.
        foreach(float u in new[]{.086f,.365f})foreach(float v in new[]{.315f,.448f}){
            wood.Beam(P(u,.054f,v),P(u,v>.4f?.832f:.403f,v),.038f,
                v>.4f?"#735c46":"#8f7554",6);
        }
        for(int j=0;j<4;j++)
            Plank(wood,.226f,.422f,.304f+j*.042f,w*.347f,.055f,d*.041f-.003f,
                j==2?"#917756":"#a18361");
        for(int j=0;j<3;j++)
            Plank(wood,.225f,.603f+j*.071f,.456f,w*.319f,.049f,.045f,j==1?"#92714f":"#856b50");
        wood.Beam(P(.083f,.19f,.323f),P(.367f,.23f,.455f),.023f,"#796347",6);
        // One folded sarong placed at the end leaves the rest of the seat
        // visibly usable. Color here describes daily care, not more damage.
        for(int j=0;j<3;j++)
            Plank(cloth,.332f,.453f+j*.016f,.36f,.249f-j*.008f,.018f,.159f-j*.009f,
                j==1?"#ba9462":"#627e78");
        for(int j=0;j<5;j++)
            Plank(cloth,.332f,.494f,.333f+j*.012f,.212f,.004f,.008f,j%2==0?"#bd9e6f":"#7c8b79");

        // A ribbed wringing board serves the enamel washbasin that is
        // already at the left front. Stand in the empty middle between it
        // and the old outside bucket. This is support scenery, not a new
        // usable water supply or a sitting animation.
        foreach(float u in new[]{-.357f,-.176f}){
            wood.Beam(P(u,.058f,-.030f),P(u,.37f,-.03f),.033f,"#8f7354",6);
            wood.Beam(P(u,.058f,.096f),P(u,.465f,.096f),.033f,"#715c48",6);
            wood.Beam(P(u,.369f,-.037f),P(u,.469f,.105f),.030f,"#8d7154",6);
        }
        for(int j=0;j<8;j++)
            Plank(wood,-.263f,.372f+j*.013f,-.036f+j*.019f,.61f,.023f,d*.021f,
                j%3==1?"#a28866":"#987c5a");
        Plank(metal,-.188f,.479f,.102f,.16f,.023f,.087f,"#67877f");
        Plank(stone,-.188f,.495f,.102f,.086f,.022f,.057f,"#dacaa0");

        // Patched ceramic only where splash and feet would wear it. No
        // landmark texture across the clear east/west lane, no solids.
        for(int i=0;i<8;i++)for(int j=0;j<4;j++){
            if(i>5&&j==0 || i==0&&j==3)continue;
            float u=-.434f+i*.071f,v=-.398f+j*.113f;
            Plank(stone,u,.050f,v,w*.069f-.004f,.009f,d*.110f-.004f,
                (i+j*2)%5==0?"#92856b":(i+j)%3==0?"#9aab9a":"#b3b0a0");
        }
        Plank(metal,-.366f,.057f,-.368f,.17f,.011f,.153f,"#626d61");
        for(int j=0;j<5;j++)
            Plank(metal,-.366f+(j-2)*.010f,.064f,-.368f,.009f,.003f,.118f,"#38473e");

        Place(wood,"#b1a284",root,.55f,FinishKind.Wood);
        Place(stone,"#baa995",root,.31f,FinishKind.Ceramic);
        Place(metal,"#9a9e83",root,.40f,FinishKind.Iron);
        Place(cloth,"#c8baa0",root,.45f,FinishKind.Fabric);
        GD.Print($"FAR WASH NOOK existing court={r} stand={P(0,.02f,-.21f)}");
    }
}
