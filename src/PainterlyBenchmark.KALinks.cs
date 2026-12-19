using Godot;
using System;
using System.Linq;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    // Surveyed on the fictional Kali Anyar layout. The dead end is never
    // connected through a parcel: return via the same mouth to road 8.
    private static readonly Vector2[] KALinksWalk = [
        new(-104.7798f,526.8435f),
        new(-104.8700f,526.5200f),
        new(-106.9610f,527.0720f),
        new(-109.2090f,527.1650f),
        new(-109.2990f,525.0000f),
        new(-109.1070f,520.0000f),
        new(-108.5650f,515.0000f),
        new(-107.7240f,510.0000f),
        new(-107.2600f,507.8660f),
        new(-106.6370f,505.0000f),
        new(-105.3640f,500.0000f),
        new(-105.0770f,498.9690f),
        new(-104.7400f,497.7570f),
        new(-103.9740f,495.0000f),
        new(-102.5490f,490.0000f),
        new(-101.1820f,485.0000f),
        new(-100.4610f,481.9950f),
        new(-88.4610f,483.5340f),
        new(-83.5830f,484.1590f),
        new(-71.4680f,486.7680f),
        new(-58.6093f,489.5366f),
        new(-58.1041f,487.1902f)
    ];

    private void KALinksInstall()
    {
        var nearHome = parcels.FirstOrDefault(h=>h.Key==915266);
        var market = parcels.FirstOrDefault(h=>h.Key==604423 && h.Use==14);
        if (nearHome==null || market==null || marketCourt.Length<2 ||
            marketCourt[0].DistanceTo(KALinksWalk[2])>.025f ||
            (nearHome.Door + nearHome.Out*.4f).DistanceTo(KALinksWalk[0])>.05f ||
            (market.Door + market.Out*.65f).DistanceTo(KALinksWalk[^1])>.05f) return;

        // Inlaid repaired thresholds, not a painted navigation stripe. No colliders,
        // rigid bodies, blockers or changes to house/furniture/navigation data.
        var mesh = new Sculpt();
        void Paver(Vector2 p, Vector2 forward, float width, float depth, string pigment)
        {
            Vector2 along=forward.Normalized()*depth*.5f, side=forward.Normalized().Orthogonal()*width*.5f;
            mesh.FlatQuad(GroundAt(p-along-side,.091f),GroundAt(p-along+side,.091f),
                          GroundAt(p+along+side,.091f),GroundAt(p+along-side,.091f),new Color(pigment));
        }
        void Sill(Persil h,int count,float depth)
        {
            var side=h.V[0].DirectionTo(h.V[1]);
            float tile=Mathf.Min(h.EntryWidth*.86f,1f)/count;
            for(int i=0;i<count;i++)
                Paver(h.Door + side*((i-(count-1)*.5f)*tile) + h.Out*(.09f+depth*.5f),
                      h.Out,tile-.012f,depth,i%3==0?"#93674d":"#b58768");
        }
        Sill(nearHome,4,.26f); Sill(market,6,.48f);
        // A short paired aggregate repair at the alley mouth. Inset into the
        // public side of the path; preserve the unbroken centre for walking.
        var u=marketCourt[0].DirectionTo(marketCourt[1]); var n=u.Orthogonal();
        for(int i=0;i<5;i++)
            Paver(marketCourt[0]+u*(.35f+i*.21f)+n*.53f,u,.19f,.196f,i%2==0?"#a77c60":"#926d55");
        Authored(mesh,Vector3.Zero,"#d5c4aa",Group("KALinksAmbangPasar",Vector3.Zero),.68f,FinishKind.Paver);

        // Trace on M map only, below the red current-position pin. Same origin
        // and world-to-atlas conversion as KotaInput (not texture pixel units).
        Line2D Layer(string name,float width,string rgb,int index)
        {
            var x=new Line2D{ Name=name, Width=width, DefaultColor=new Color(rgb), Antialiased=true };
            atlas.AddChild(x); atlas.MoveChild(x,index); return x;
        }
        var outline=Layer("KALinksPetaTepi",5f,"#263530",0);
        var centre=Layer("KALinksPetaJalur",2.5f,"#9ae4cb",1);
        void Fit()
        {
            float scale=atlas.Size.X/860f;
            var xy=KALinksWalk.Select(p=>(p+new Vector2(480,25))*scale).ToArray();
            outline.Points=xy; centre.Points=xy;
        }
        atlas.Resized+=Fit; Fit();
        kotaLegend.Text+="\nToska    Jalan kaki: rumah ke pasar";
    }
}

