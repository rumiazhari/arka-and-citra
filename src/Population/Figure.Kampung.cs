using Godot;
using static Godot.Mathf;
namespace ArkaAndCitra.Population;

// Street clothing seen in a Jakarta kampung, layered on the existing bodies.
public enum Busana { Biasa, Ojol, Seragam, Singlet, Kaos, Koko, Jaket, Helm, Kuli, Caping, Bakul }
public enum Gerak { Berkendara, Dorong, Ngobrol, Pukul, Jahit, Merokok, Main }

public partial class Figure
{
    public Busana Wear { get; private set; }
    private Color KainAtas => Wear switch
    {
        Busana.Ojol => new Color("17783c"),
        Busana.Seragam => new Color("e6e1d3"),
        Busana.Singlet => new Color("cfc8b6"),
        Busana.Koko => new Color("dcd8c9"),
        Busana.Jaket => Dye.Darkened(.42f),
        _ => Dye
    };

    private void Lengkapi()
    {
        if (Wear is Busana.Biasa or Busana.Singlet or Busana.Kaos or Busana.Jaket) return;
        float size=child?1.21f:1, w=.057f*size*(.5f+.5f*Person.Jaw), d=.061f*size;
        float chin=shoulder+.046f, tall=.989f-chin, mid=chin+tall*.60f;
        Begin();
        if (Wear is Busana.Ojol or Busana.Helm)
        {
            // Half-face shell with a dark visor raised above the brow.
            var shell = Wear==Busana.Ojol ? new Color("1c8a45") : new Color(new[]{"232325","8f2320","c7c3b8","27466e"}[Person.Cm%4]);
            Loft(shell,20,new(mid-.036f,w*1.36f,d*1.20f,head,0,-.012f),new(mid,w*1.50f,d*1.36f,head,0,-.008f),
                new(chin+tall*.86f,w*1.46f,d*1.34f,head,0,-.004f),new(chin+tall*1.03f,w*1.08f,d*1.00f,head),new(chin+tall*1.11f,.002f,.002f,head));
            Oval(head,new("17191b"),0,chin+tall*.74f,d*1.02f,w*1.15f,.017f,.030f);
            foreach (int s in new[]{-1,1}) Oval(head,new("1d1c1b"),s*w*1.12f,chin+tall*.22f,.012f,.004f,tall*.24f,.006f);
            if (Wear==Busana.Ojol)
                foreach (int s in new[]{-1,1}) Loft(new Color("d9d8cc"),8,new(shoulder-.125f,.022f,.004f,chest,s*.06f*breadth,.091f*breadth),
                    new(shoulder-.112f,.022f,.004f,chest,s*.06f*breadth,.091f*breadth));
        }
        else if (Wear==Busana.Seragam)
        {
            var strip=Person.Age<13?new Color("8e1f23"):new Color("26355f");
            Loft(strip,10,new(shoulder-.15f,.012f,.004f,chest,0,.092f),new(shoulder-.02f,.007f,.005f,chest,0,.076f));
            Oval(chest,new Color(new[]{"2c4a83","9c2c4a","20603f"}[Person.Cm%3]),0,shoulder-.13f,-.105f,.095f,.115f,.048f);
            Oval(chest,new("1c1c22"),0,shoulder-.165f,-.150f,.066f,.047f,.016f);
        }
        else if (Wear==Busana.Koko)
        {
            var cap=new Color("191817");
            Loft(cap,20,new(chin+tall*.76f,w*1.14f,d*1.08f,head),new(1.012f,w*1.06f,d*.98f,head),new(1.016f,.001f,.001f,head));
        }
        else if (Wear==Busana.Kuli)
        {
            var cloth=new Color("c7b89a");
            foreach (int s in new[]{-1,1}) Loft(cloth,10,new(shoulder-.16f,.026f,.007f,chest,s*.062f,.094f),
                new(shoulder-.05f,.027f,.008f,chest,s*.060f,.090f),new(shoulder+.026f,.026f,.026f,chest,s*.047f,.03f));
            Loft(cloth.Darkened(.1f),14,new(shoulder+.012f,.068f,.060f,chest,0,-.012f),new(shoulder+.045f,.052f,.052f,chest,0,-.012f));
        }
        else if (Wear is Busana.Caping or Busana.Bakul)
        {
            if (Wear==Busana.Caping)
                Loft(new("b48f54"),18,new(chin+tall*.80f,w*3.3f,d*3.2f,head),new(chin+tall*.83f,w*3.25f,d*3.15f,head),new(chin+tall*1.24f,.004f,.004f,head));
            else // woven tray of cakes carried on the head
            {
                Loft(new("9d7443"),20,new(1.004f,w*1.7f,d*1.6f,head),new(1.045f,w*3.1f,d*2.9f,head),new(1.050f,w*3.0f,d*2.8f,head),new(1.036f,.002f,.002f,head));
                for (int i=0;i<9;i++) Oval(head,new Color(new[]{"cf8a2f","4f8a45","e4d9bf","9a3f2b"}[i%4]),w*1.7f*Cos(i*2.4f)*Sqrt(i/9f),1.052f,d*1.6f*Sin(i*2.4f)*Sqrt(i/9f),.022f,.015f,.022f);
            }
        }
        Finish("Perlengkapan");
    }

    // Extra clips that reuse the seated/standing leg solution of Pose().
    public void Beraksi(Gerak act, float t)
    {
        Pose(act switch { Gerak.Berkendara or Gerak.Jahit => Activity.Sit, Gerak.Merokok or Gerak.Pukul => Activity.Crouch,
            Gerak.Dorong => Activity.Walk, Gerak.Main => Activity.Run, _ => Activity.Stand }, t);
        for (int i=0;i<2;i++)
        {
            int s=i*2-1;
            switch (act)
            {
                case Gerak.Berkendara:
                    Turn(thighs[i],-1.22f,0,s*.20f);Turn(shins[i],1.42f);Turn(feet[i],-.18f);
                    Turn(arms[i],-1.02f,0,s*.12f);Turn(elbows[i],-.42f);Turn(hands[i],.25f);
                    Turn(chest,.17f+.012f*Sin(t*7));Turn(head,-.12f,.22f*Sin(t*.4f)*Sin(t*.13f));
                    break;
                case Gerak.Dorong:
                    Turn(arms[i],-1.05f,0,s*.05f);Turn(elbows[i],-.32f);Turn(chest,.24f);Turn(head,-.18f);
                    break;
                case Gerak.Ngobrol:
                    float wave=Max(0,Sin(t*.9f+i*2.2f+Person.Id));
                    Turn(arms[i],-.30f-.42f*wave,0,s*.10f);Turn(elbows[i],-.75f-.55f*wave-.12f*Sin(t*5.1f)*wave);
                    Turn(head,.02f*Sin(t*2.3f),.24f*Sin(t*.6f+Person.Id));
                    break;
                case Gerak.Pukul:
                    if(i==0){float hit=Pow(Abs(Sin(t*2.8f)),2);Turn(arms[i],-1.2f-.35f*hit);Turn(elbows[i],-.55f-1.0f*hit);}
                    Turn(head,.30f);
                    break;
                case Gerak.Jahit:
                    Turn(arms[i],-.82f,0,-s*.16f);Turn(elbows[i],-.92f-.05f*Sin(t*8+i*3));Turn(head,.36f);Turn(chest,.18f);
                    break;
                case Gerak.Merokok:
                    if(i==0){float puff=SmoothStep(.55f,.9f,Sin(t*.55f+Person.Id));Turn(arms[i],-.88f-.12f*puff);Turn(elbows[i],-.79f-1.35f*puff);}
                    break;
                case Gerak.Main:
                    Turn(arms[i],-.4f+s*.9f*Sin(t*10),0,s*.55f);
                    break;
            }
        }
    }
}
