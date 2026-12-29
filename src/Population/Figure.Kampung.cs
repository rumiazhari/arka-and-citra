using Godot;
using static Godot.Mathf;
namespace ArkaAndCitra.Population;

// Street clothing seen in a Jakarta kampung, layered on the existing bodies.
public enum Busana { Biasa, Ojol, Seragam, Singlet, Kaos, Koko, Jaket, Helm, Kuli, Caping, Bakul }
public enum Gerak { Berkendara, Dorong, Ngobrol, Pukul, Jahit, Merokok, Main }

public partial class Figure
{
    public Busana Wear { get; private set; }
    // Extra clips that reuse the seated/standing leg solution of Pose().
    public void Beraksi(Gerak act, float t)
    {
        bicara=act==Gerak.Ngobrol;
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
