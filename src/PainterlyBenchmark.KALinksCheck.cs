using Godot;
using System;
using System.Linq;

namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Only called by the validation path, not a per-frame subsystem.
    private void KALinksCheck()
    {
        KAV2SocialCheck();
        KAV2FrontCheck();
        KAV2CheckNiches();
        KAV2CheckTradeStances();
        KAV2CheckBenches();
        LeaveHouse();
        feet=KALinksWalk[0]; lastBlock=new(-500,-500); StreamKota();
        void WalkTo(Vector2 target)
        {
            if(!StrideKota(target-feet) || feet.DistanceTo(target)>.003f)
                throw new InvalidOperationException($"Kali Anyar: rute gang–pasar terhalang di {feet}, menuju {target}");
        }
        void CrossFront(int key)
        {
            var home=parcels.Single(h=>h.Key==key);
            var exterior=feet;
            UseLeaf();
            if(visitPlan?.Home!=home || !home.Open)
                throw new InvalidOperationException($"Kali Anyar: pintu depan salah di persil {key}");
            WalkTo(home.Door-home.Out*.40f);
            if(!Indoors)throw new InvalidOperationException($"Kali Anyar: gagal masuk {key}");
            WalkTo(exterior);
            UseLeaf();
            if(home.Open)throw new InvalidOperationException($"Kali Anyar: pintu {key} tidak menutup");
        }
        CrossFront(915266);
        foreach(var target in KALinksWalk.Skip(1)){
            // Maintain the same neighbourhood/fixtures as normal play along
            // the long street, and use actual body sweeps, not teleports.
            Vector2 start=feet;
            int n=Math.Max(1,(int)Math.Ceiling(start.DistanceTo(target)/3f));
            for(int i=1;i<=n;i++){StreamKota(); WalkTo(start.Lerp(target,(float)i/n));}
        }
        CrossFront(604423);
        KAV2CheckMassing();
        GD.Print("KALINKS rute_rumah_pasar=terbuka pintu=2");
    }
}
