using Godot;
using static Godot.Mathf;
namespace ArkaAndCitra.Population;

public partial class Figure
{
    private Color SkinTone => new(new[]{"e3ab81","d99868","bb7752","995a39","78402b"}[Person.Tone]);
    private Color Dye => new(Person.Dye);
    private static readonly Color Ink = new("302928"), Thread = new("dcc5a1");

    private void Dress()
    {
        bool rain = Outfit==Kit.Raincoat;
        bool longSleeve = Wear is Busana.Ojol or Busana.Jaket or Busana.Koko || Wear is not (Busana.Singlet or Busana.Seragam or Busana.Kaos) && (rain || Person.Top is Shirt.Work or Shirt.Jacket or Shirt.Blouse || Person.Hair==Hair.Hijab);
        bool dress = Person.Top==Shirt.Daster;
        bool shorts = Person.Bottom==Lower.Shorts;
        var cloth = rain ? new Color("b19d49") : KainAtas;
        var pants = Person.Bottom switch
        {
            Lower.Jeans => new Color("41596a"), Lower.Sarong => new Color("465c4d"),
            _ => new Color("5c554b")
        };
        if (Wear==Busana.Seragam) pants = Person.Age<13 ? new Color("8e1f23") : new Color("26355f");
        else if (Person.Bottom==Lower.Sarong) pants = new Color(new[]{"5a2b2f","2e4a6e","35583c","6a4a26"}[Person.Cm%4]);
        float b=breadth, waist = hip+.059f;
        Begin();
        for (int i=0;i<2;i++)
        {
            int s=i*2-1, thigh=thighs[i], shin=shins[i], foot=feet[i];
            float x=s*legX,k=hip-stride;
            Loft(pants,16,new(shorts?k+.022f:.049f,shorts?.049f:.037f*b,shorts?.051f:.039f,shorts?thigh:shin,x),
                new(shorts?k+.03f:.062f,shorts?.048f:.038f*b,shorts?.052f:.04f,shorts?thigh:shin,x),
                new(shorts?k+.045f:k-.08f,shorts?.048f:.042f*b,shorts?.053f:.047f,shorts?thigh:shin,x,-.005f),
                new(shorts?k+.07f:k,.045f*b,.05f,thigh,x,.004f,shin,shorts?0:.5f),
                new(k+.11f,.054f*b,.064f,thigh,x),
                new(hip-.063f,.055f*b,.061f,thigh,x,0,root,.12f),
                new(hip-.018f,.051f*b,.056f,thigh,x*.91f,0,root,.62f),
                new(hip+.017f,.037f*b,.044f,root,x*.74f));
            if (shorts) Loft(SkinTone,14,new(.036f,.021f,.027f,shin,x),new(k-.085f,.034f,.04f,shin,x,-.007f),
                new(k,.033f,.036f,shin,x,.002f,thigh,.5f),new(k+.046f,.032f,.034f,thigh,x));
            Loft(Ink,16,new(.002f,.035f,.075f,foot,x,.03f),new(.011f,.039f,.081f,foot,x,.03f),
                new(.017f,.038f,.079f,foot,x,.03f),new(.018f,.001f,.001f,foot,x,.03f));
            Oval(foot,Person.Sandals ? SkinTone : new Color("584c3f"),x,.031f,.026f,.037f,.028f,.074f);
            Oval(foot,Person.Sandals ? new Color("433429") : pants,x,.044f,.047f,.039f,.017f,.017f);
            Oval(foot,Person.Sandals?SkinTone:Ink,x,.052f,-.004f,.032f,.041f,.038f);
            for(int stitch=0;stitch<3;stitch++)
                Oval(foot,Thread,x+.012f*(stitch-1),.061f,.047f,.003f,.002f,.008f);
        }
        Finish("LegsAndShoes");

        if (dress || Person.Bottom==Lower.Sarong)
        {
            Begin();
            // Paired cloth panels follow each leg through a stride.
            for(int i=0;i<2;i++)
            {
                float x=(i*2-1)*legX;
                Loft(dress?Dye:pants,24,new(hip-stride-.08f,.079f*b,.082f,shins[i],x),
                    new(hip-stride,.073f*b,.079f,thighs[i],x,0,shins[i],.5f),
                    new(hip-.1f,.069f*b,.083f,thighs[i],x),
                    new(hip-.031f,.056f*b,.058f,root,x*.85f),new(hip+.014f,.036f*b,.041f,root,x*.68f));
            }
            Finish("Drape",dress?1:2);
        }

        Begin();
        float hem = hip-(rain?.046f:.027f);
        if (Person.Top==Shirt.Tee) hem+=.011f;
        float cut = rain || dress ? 1.08f : Person.Top==Shirt.Tee ? .95f : 1;
        followHips = true;
        Loft(cloth,24,new(hem,.132f*b,.104f,root),new(hem+.013f,.13f*b,.101f,root),
            new(waist,.107f*b*cut,.085f*b*cut,root,0,0,chest,.52f),
            new(shoulder-.115f,.112f*b,.087f*b,chest,0,.006f),
            new(shoulder-.05f,.122f*b,.086f,chest),
            new(shoulder-.006f,.12f*b,.066f,chest),new(shoulder+.018f,.064f,.052f,chest),
            new(shoulder+.021f,.026f,.027f,chest));
        followHips = false;
        for(int i=0;i<2;i++)
        {
            int s=i*2-1, a=arms[i],e=elbows[i];
            float x=s*(armX+.02f);
            if (longSleeve) Loft(cloth,16,new(shoulder-.325f,.031f,.033f,e,x),
                new(shoulder-.302f,.032f,.032f,e,x),new(shoulder-.233f,.038f,.041f,e,x),
                new(shoulder-.187f,.035f,.039f,e,x,0,a,.5f),new(shoulder-.086f,.043f,.048f,a,x-s*.011f));
            Loft(Wear==Busana.Singlet?SkinTone:cloth,16,new(shoulder-.129f,.038f,.042f,a,x-s*.006f),new(shoulder-.116f,.039f,.043f,a,x-s*.008f),
                new(shoulder-.041f,.042f,.049f,a,s*armX),new(shoulder-.019f,.037f,.045f,a,s*armX),
                new(shoulder-.002f,.026f,.035f,a,s*(armX-.016f)),new(shoulder+.004f,.001f,.001f,a,s*(armX-.034f)));
        }
        Finish("Shirt",!rain && (Person.Top==Shirt.Batik || dress)?1:0);

        Begin();
        if (rain || Person.Top is Shirt.Work or Shirt.Polo or Shirt.Jacket or Shirt.Batik)
        {
            Loft(cloth.Darkened(.2f),18,new(shoulder-.016f,.074f,.078f,chest),
                new(shoulder+.029f,.05f,.044f,chest),new(shoulder+.03f,.03f,.03f,chest));
            for(int j=0;j<(Person.Top==Shirt.Polo?2:5);j++)
                Oval(chest,Thread,0,shoulder-.04f-j*.043f,.089f+(b-1)*.056f,.005f,.005f,.004f);
        }
        if (rain || Person.Top is Shirt.Work or Shirt.Jacket)
            foreach(int s in new[]{-1,1})
            {
                // Flat reinforced placket follows the change in chest depth.
                Loft(cloth.Darkened(.22f),8,new(waist,.006f,.004f,chest,s*.005f,.086f*b),
                    new(shoulder-.115f,.006f,.005f,chest,s*.005f,.094f*b),
                    new(shoulder-.05f,.006f,.005f,chest,s*.005f,.087f),
                    new(shoulder-.009f,.007f,.004f,chest,s*.006f,.071f));
                if (Person.Top==Shirt.Work && s==1)
                    Loft(cloth.Lightened(.18f),8,new(shoulder-.12f,.024f,.009f,chest,.041f*b,.088f*b),
                        new(shoulder-.074f,.026f,.009f,chest,.041f*b,.085f),
                        new(shoulder-.066f,.026f,.009f,chest,.041f*b,.085f));
            }
        if (rain || Person.Top is Shirt.Work or Shirt.Polo or Shirt.Batik)
            foreach(int side in new[]{-1,1})
                Loft(cloth.Lightened(.14f),8,new(shoulder-.058f,.002f,.002f,chest,.039f*side,.088f),
                    new(shoulder-.014f,.028f,.008f,chest,.033f*side,.072f),
                    new(shoulder+.016f,.017f,.012f,chest,.031f*side,.044f));
        if (Person.Top==Shirt.Tee && !rain)
            Loft(cloth.Darkened(.35f),18,new(shoulder+.008f,.089f,.064f,chest),
                new(shoulder+.021f,.064f,.053f,chest));
        if (Person.Id==3 && !rain)
        {
            // Hendra's work jacket. Keep the faded twin bands visible from either side.
            for (int i=0;i<2;i++)
            {
                float x=(i*2-1)*(armX+.014f);
                foreach (float y in new[]{shoulder-.091f,shoulder-.108f})
                    Loft(Thread.Darkened(.18f),16,new(y,.043f,.047f,arms[i],x),
                        new(y+.007f,.044f,.048f,arms[i],x));
            }
        }
        Loft(SkinTone,14,new(shoulder,.039f,.04f,chest),new(shoulder+.08f,.034f,.038f,head));
        for(int i=0;i<2;i++)
        {
            int s=i*2-1,e=elbows[i],hand=hands[i];
            float x=s*(armX+.02f), wrist=shoulder-.328f;
            Loft(SkinTone,14,new(wrist-.014f,.02f,.023f,hand,x),new(wrist+.045f,.023f,.027f,e,x),
                new(shoulder-.222f,.031f,.034f,e,x),new(shoulder-.187f,.028f,.03f,e,x,0,arms[i],.5f),
                new(shoulder-.091f,.034f,.036f,arms[i],x-s*.009f));
            Color palm=Outfit==Kit.WorkGloves?new Color("654b36"):SkinTone;
            Oval(hand,palm,x,wrist-.023f,0,.017f,.036f,.025f);
            Oval(hand,palm,x-s*.012f,wrist-.032f,.021f,.01f,.023f,.01f);
            for(int f=0;f<4;f++) Oval(hand,palm,x,wrist-.06f+.003f*Abs(f-2),f*.011f-.016f,.008f,.021f,.006f);
            if (longSleeve)
                Loft(cloth.Darkened(.25f),14,new(wrist-.003f,.031f,.034f,e,x),new(wrist+.024f,.034f,.035f,e,x));
            if (Health==Condition.Bandaged && i==0)
                Loft(Thread,16,new(wrist,.034f,.035f,e,x),new(wrist+.047f,.037f,.038f,e,x));
        }
        Finish("Details");
    }

    private void SculptHead()
    {
        float size=child?1.21f:1, w=.057f*size*(.5f+.5f*Person.Jaw), d=.061f*size;
        float chin=shoulder+.046f, tall=.989f-chin;
        Begin();
        Ring[] rings = new Ring[27];
        for(int j=0;j<rings.Length;j++)
        {
            float t=j/26f, span=Pow(Max(.001f,4*t*(1-t)),.37f);
            float jaw=Lerp(Person.Jaw*.87f,1,SmoothStep(.08f,.5f,t));
            rings[j]=new(chin+t*tall,w*span*jaw,d*span,head,0,.010f*(1-t));
        }
        Loft(SkinTone,48,rings);
        Finish("Likeness",3);
        Begin();
        Hair style = Person.Hair;
        Color hair = Person.Age>=65 ? new("a29b8c") : new("251e1e");
        float mid=chin+tall*.51f;
        foreach(int s in new[]{-1,1})
        {
            Oval(head,SkinTone,s*w*.965f,mid,0,.009f,.018f,.012f);
            if (style is Hair.Hijab or Hair.Bob or Hair.Long or Hair.Bun or Hair.Pony or Hair.Braid or Hair.Braids)
                Oval(head,style==Hair.Hijab?Dye:hair,s*w*.94f,mid,-.008f,.016f,tall*.424f,d*.7f);
        }
        if (style!=Hair.Bald)
        {
            Color crown=style==Hair.Hijab ? Dye : hair;
            Oval(head,crown,0,mid+.014f,-.023f,w*1.06f,tall*.497f,d*.86f);
            Oval(head,crown,0,chin+.82f*tall,0,w*1.015f,tall*.22f,d*.89f);
            if (style==Hair.Hijab)
                Loft(Dye,24,new(shoulder-.105f,.092f,.099f,chest,0,.014f),new(shoulder-.059f,.121f,.105f,chest),new(shoulder+.012f,.091f,.086f,chest),
                    new(chin+.026f,w*1.2f,d*.94f,head,0,-.01f));
            if (style is Hair.Peci or Hair.Cap)
            {
                var cap = Person.Id==28?Thread:style==Hair.Peci?Ink:new Color("75373b");
                Loft(cap,20,new(chin+tall*.74f,w*1.16f,d*1.1f,head),new(1.01f,w*1.09f,d,head),new(1.014f,.001f,.001f,head));
                if(style==Hair.Cap) Oval(head,cap,0,.971f,.075f,.066f,.006f,.051f);
            }
            if (style==Hair.Crop && Person.Id==3)
                foreach(int side in new[]{-1,1}) Oval(head,new("77736a"),side*w*.9f,mid+.024f,-.008f,.009f,.022f,.029f);
            if(style is Hair.Curl or Hair.Wave or Hair.Spikes or Hair.Fringe or Hair.Bowl or Hair.Pixie)
                for(int j=0;j<17;j++)
                {
                    float a=j*2.4f;
                    Oval(head,hair,w*.8f*Sin(a),chin+tall*(.82f+.065f*Cos(j*4)),d*.74f*Cos(a),
                        .017f,style==Hair.Spikes?.032f:.023f,.018f);
                }
            if(style is Hair.Pony or Hair.Bun or Hair.Long or Hair.Braid or Hair.Braids or Hair.Fringe || Person.Id==13)
            {
                foreach(int s in style==Hair.Braids?new[]{-1,1}:new[]{0})
                {
                    int count=style==Hair.Bun || Person.Id==13?1:6;
                    for(int k=0;k<count;k++)
                    {
                        float r=count==1?.036f:.022f-.0014f*k;
                        // Down its length a plait follows the back more than the nod of the head.
                        float hx=s*w*.88f+.005f*Sin(3*k),hy=mid+.02f-.025f*k,hz=-d-.007f-.01f*k,ikut=count==1?0:k*.17f;
                        Ring R(float t,float scale)=>new(hy+r*1.35f*t,r*scale,r*scale,head,hx,hz,chest,ikut);
                        Loft(hair,12,R(-1,.01f),R(-.7f,.71f),R(0,1),R(.7f,.71f),R(1,.01f));
                    }
                }
            }
        }
        if(Person.Moustache) Oval(head,Person.Age>=55?new("786e64"):Ink,0,chin+.335f*tall,d+.009f,.024f,.004f,.003f);
        if(Person.Beard) Oval(head,hair,0,chin+.089f*tall,d*.74f,.022f,.016f,.011f);
        Finish("HairAndEars");
    }

    private void Equipment()
    {
        if(Outfit==Kit.Satchel)
        {
            Begin();
            Oval(chest,new("785840"),0,shoulder-.125f,-.108f,.103f,.128f,.057f);
            Oval(chest,new("a4885b"),0,shoulder-.09f,-.149f,.094f,.057f,.023f);
            foreach(int s in new[]{-1,1})
                Oval(chest,new("524739"),s*.076f,shoulder-.092f,.055f,.012f,.12f,.024f);
            Finish("SalvagedPack");
        }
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
