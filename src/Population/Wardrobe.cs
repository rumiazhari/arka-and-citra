using Godot;
using static Godot.Mathf;
namespace ArkaAndCitra.Population;

public partial class Figure
{
    private void Equipment()
    {
        float y=shoulder-.36f,x=-armX-.02f;
        Begin();
        Oval(hands[0],new("926337"),x,y-.19f,0,.008f,.42f,.008f);
        Loft(new("c09659"),18,new(y-.48f,.072f,.039f,hands[0],x),new(y-.36f,.013f,.014f,hands[0],x));
        broom=Finish("Broom");
        Begin();
        if(study)
        {
            // Both palms carry a small woven food basket. Keep the rim level with the chest.
            Loft(new("986e43"),32,new(.564f,.001f,.001f,chest,0,.213f),
                new(.565f,.078f,.065f,chest,0,.213f),new(.632f,.098f,.08f,chest,0,.213f),
                new(.642f,.098f,.08f,chest,0,.213f),new(.645f,.001f,.001f,chest,0,.213f));
            Loft(new("583d2b"),32,new(.632f,.099f,.081f,chest,0,.213f),
                new(.64f,.1f,.082f,chest,0,.213f),new(.644f,.097f,.08f,chest,0,.213f));
        }
        else Loft(new("9e764f"),24,new(y-.064f,.137f,.079f,hands[0],x+.101f),new(y+.04f,.145f,.074f,hands[0],x+.101f),
            new(y+.055f,.001f,.001f,hands[0],x+.101f));
        parcel=Finish("Bundle",2);
        Begin();
        Oval(hands[0],new("a46454"),x+.104f,y,0,.136f,.018f,.064f);
        towel=Finish("Linen",1);
    }
}
