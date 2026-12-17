using Godot;
using System.Linq;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private void PlaceThresholdVariation()
    {
        var maintained=riverLots.FirstOrDefault(l=>l.Id=="ACT1-RB-15");
        if(maintained is not null){
            // Rumah roti, beside the upper S08 landing. All new mesh is on
            // the house's existing veranda at +Z, not on the gang or slope.
            var l=maintained;
            var n=Group("MaintainedThreshold",Vector3.Zero,l.Levels[0].near);
            float door=RiverCatalogue.Modules.Single(p=>p.Id==l.Id).Entry;
            var paving=new Joinery();var wood=new Joinery();var woven=new Joinery();
            // One household repairs just the worn path between the jambs:
            // a flush strip at the existing landing top, not a second step.
            for(int i=0;i<7;i++){
                float x=door+(i-3)*.141f;
                paving.Plank(x,.006f,.165f,.138f,.012f,.323f,
                    i is 1 or 4?"#aaa694":"#939287");
            }
            paving.Plank(door,.008f,.332f,.996f,.008f,.032f,"#655d50");
            // Below the house number, a dry side alcove for brushing shoes.
            // Back cleat visibly meets the existing facade, clear of entry.
            float side=door-1.23f;
            wood.Plank(side,.303f,.037f,.515f,.065f,.092f,"#77634a");
            wood.Plank(side,.325f,.136f,.535f,.056f,.242f,"#a18962");
            foreach(float dx in new[]{-.196f,.196f})
                wood.Beam(new(side+dx,.149f,.031f),new(side+dx,.302f,.224f),.024f,"#6c604c");
            for(int i=0;i<11;i++)
                woven.Plank(side+(i-5)*.033f,.367f,.143f,.029f,.021f,.157f,
                    i is 2 or 8?"#726c4e":"#aa976d");
            woven.Plank(side-.16f,.386f,.137f,.129f,.045f,.074f,"#795d43");
            Place(paving,"#c3baa9",n,.31f,FinishKind.Concrete);
            Place(wood,"#b3a487",n,.41f,FinishKind.Wood);
            Place(woven,"#bbac8a",n,.49f,FinishKind.Wood);
        }

        var working=riverLots.FirstOrDefault(l=>l.Id=="ACT1-RB-24");
        if(working is not null){
            // Warung pelataran. The tea prep top uses the actual existing
            // frontage rack and its collision footprint, not a new obstruction.
            var l=working;
            var n=Group("WarungTeaPass",Vector3.Zero,l.Levels[0].near);
            float x=l.W-1.18f;
            const float z=.46f,top=1.055f;
            var wood=new Joinery();var enamel=new Joinery();var fabric=new Joinery();
            foreach(float dx in new[]{-.515f,.515f})
                wood.Plank(x+dx,.831f,z,.068f,.401f,.318f,"#745d45");
            wood.Plank(x,top-.036f,z,1.236f,.072f,.402f,"#9d8059");
            wood.Plank(x,top+.007f,z+.198f,1.235f,.028f,.021f,"#584c3b");
            // Separate wet and dry corners on the same work surface.
            wood.Plank(x-.333f,top+.018f,z-.027f,.407f,.035f,.242f,"#76664d");
            for(int i=0;i<3;i++)
                Spin(enamel,new(x-.427f+i*.094f,top+.035f,z-.026f),"#96aaa3",
                    (.035f,0),(.043f,.014f),(.041f,.072f),(.039f,.076f),(.036f,.072f),(.034f,.022f));
            Spin(enamel,new(x+.296f,top,z-.041f),"#a4a18e",
                (.072f,0),(.098f,.026f),(.094f,.114f),(.056f,.170f),(.027f,.175f));
            enamel.Beam(new(x+.36f,top+.15f,z-.047f),new(x+.457f,top+.173f,z-.048f),.020f,"#aaa790");
            fabric.Plank(x+.422f,top+.011f,z+.113f,.204f,.021f,.110f,"#66807a");
            for(int i=0;i<3;i++)fabric.Plank(x+.385f+i*.034f,top+.025f,z+.116f,.008f,.004f,.097f,"#b1a697");
            Place(wood,"#b7a685",n,.46f,FinishKind.Wood);
            Place(enamel,"#c9c9ba",n,.37f,FinishKind.Ceramic);
            Place(fabric,"#c6c1aa",n,.46f,FinishKind.Paint);
        }
    }
}
