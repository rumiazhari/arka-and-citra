using Godot;
using static Godot.Mathf;
namespace ArkaAndCitra.Population;

// Cloth that hangs round both legs, solved in closed form instead of simulated.
// Cloth hardly stretches, it folds (Cerda, Mahadevan & Pasini 2004, PNAS 101:
// 1806-10, doi 10.1073/pnas.0307160101). So at every distance s down the legs:
//   1. the section is the convex hull of the two leg circles: two arcs and the
//      two straight spans between them, walked by arc length so that columns of
//      cloth stay evenly spread however far the legs part;
//   2. the garment has a fixed girth. What the hull does not use becomes folds,
//      whose depth follows from the surplus, and which open as a stride grows.
// Folds only ever stand outward from the hull, so a layer cannot enter a leg,
// and a wider layer cannot enter a narrower one. manusia-kain.gdshaderinc holds
// the same formula for the GPU.
public struct Kerangka
{
    public Vector3 H0,H1,K0,K1,A0,A1,X,Y,Ayun; // hips, knees, ankles, pelvis axes, sway
    public float Tinggi,Jarak; // stature; resting distance between the legs over stature
    public Vector4[] Paket()=>[new(H0.X,H0.Y,H0.Z,Ayun.X),new(H1.X,H1.Y,H1.Z,Ayun.Y),new(K0.X,K0.Y,K0.Z,Ayun.Z),new(K1.X,K1.Y,K1.Z,Tinggi),
        new(A0.X,A0.Y,A0.Z,Jarak),new(A1.X,A1.Y,A1.Z,0),new(X.X,X.Y,X.Z,0),new(Y.X,Y.Y,Y.Z,0)];
}
// Ring at the waist (W,D,Z,N), clearance round a leg at three knots, how far down
// it reaches, deepest fold, number of folds, where folds begin (Mulai..Penuh),
// girth of the cloth at hip and hem, lapped front pleat, and lap thickness.
public readonly record struct Lapis(float W,float D,float Z,float N,float R0,float Rk,float Rh,float Ujung,float Lipit,int Jumlah,float Fase,float Mulai,float Penuh,float KelilingAtas,float KelilingBawah,float Wiru,float Pangku)
{
    public Vector4[] Paket()=>[new(W,D,Z,N),new(R0,Rk,Rh,Pangku),new(Lipit,Jumlah,Fase,Wiru),new(Mulai,Penuh,KelilingAtas,KelilingBawah)];
}

public static class Kain
{
    public const float Slack=.0020f;
    private static float S(float a,float b,float x){x=Clamp((x-a)/(b-a),0,1);return x*x*(3-2*x);}
    private static Vector3 Kaki(Vector3 h,Vector3 k,Vector3 a,float s)
    {
        float t=(s-.5f)/.06f;
        if(Abs(t)>=1)return s<.5f?h.Lerp(k,s*2):k.Lerp(a,s*2-1);
        float u=t*.5f+.5f;return h.Lerp(k,.88f)*((1-u)*(1-u))+k*(2*u*(1-u))+k.Lerp(a,.12f)*(u*u);
    }
    public static float Superelips(float x,float n)=>Sign(x)*Pow(Abs(x)+1e-6f,2/n);
    public static float Jari(in Lapis l,float s)=>Lerp(Lerp(l.R0,l.Rk,S(0,.5f,s)),l.Rh,S(.45f,1,s));
    // Deepest reach of a fold beyond the hull, whatever the pose.
    public static float Tonjol(in Lapis l,float s)=>l.Lipit*S(l.Mulai,l.Penuh,s)+l.Wiru*S(.02f,.14f,s);
    // Hanging folds: round crests, sharp valleys; q runs -.5 .. .5 from the front.
    public static float Lipatan(in Lapis l,float q)
    {
        float t=q+.010f*Sin(2*Tau*q)*Sin(l.Fase),g=Abs(Sin(Pi*l.Jumlah*t));
        return Sqrt(g)*Sqrt(Sqrt(g))*(.74f+.26f*Sin(Tau*3*q+l.Fase));
    }
    private static float Lapisan(float q)=>S(-.10f,.050f,q)*(1-S(.050f,.062f,q)); // lap of a wrapped sarong
    public static Vector3 Titik(in Kerangka r,in Lapis l,float a,float s)
    {
        float h=r.Tinggi,q=a/Tau-Round(a/Tau),sn=Sin(a),cs=Cos(a);var turun=-r.Y;
        var c0=Kaki(r.H0,r.K0,r.A0,s);var c1=Kaki(r.H1,r.K1,r.A1,s);
        var t1=(r.K0-r.H0+r.K1-r.H1).Normalized();var t2=(r.A0-r.K0+r.A1-r.K1).Normalized();
        var t=turun.Lerp(t1,S(0,.14f,s)).Lerp(t2,S(.40f,.60f,s)).Normalized();
        var x=(r.X-t*r.X.Dot(t)).Normalized();var f=t.Cross(x);
        var c=c1-c0;float dx=Max(c.Dot(x),1e-4f*h),df=c.Dot(f),L=Sqrt(dx*dx+df*df);var d=(x*dx+f*df)/L;var n=(f*dx-x*df)/L;
        float rho=(Jari(l,s)+Slack)*h,P=Tau*rho+2*L,sg=q<0?-1:1,p=Abs(q)*P;
        float along=Min(p,L*.5f)-Clamp(p-L*.5f-Pi*rho,0,L*.5f),th=Clamp((p-L*.5f)/rho,0,Pi);
        var u=n*Cos(th)+d*(sg*Sin(th));
        // A leg that leans away from the mean direction is cut obliquely: its
        // circle becomes an ellipse, longer by 1/cos of the lean.
        float miring=(1/Clamp((r.K0-r.H0).Normalized().Dot(t1),.7f,1)-1)*(1-S(.40f,.62f,s));
        var o=u*rho;var hull=(c0+c1)*.5f+d*(sg*along)+o+f*(o.Dot(f)*miring);
        var ring=(c0+c1)*.5f+(x*(l.W*Superelips(sn,l.N))+f*(l.D*Superelips(cs,l.N)+l.Z))*h;
        // In a lap the front of the hem rests on top of the thighs,
        // and its top edge is drawn in against the belly.
        float lipat=Max(0,cs)*Clamp(1-t1.Dot(turun),0,1)*h;ring+=r.Y*(lipat*l.Pangku*1.15f)-f*(lipat*.042f);
        var hasil=ring.Lerp(hull,S(0,.14f,s));
        // Below the belly and the seat cloth hangs plumb; it does not follow the
        // body back in until the legs carry it.
        hasil+=u*(Max(0,(ring-hull).Dot(u))*S(0,.14f,s)*(1-S(.16f,.62f,s))*(1-S(.10f,.45f,1-t1.Dot(turun))));
        // Surplus girth C/P-1 buckles into folds of depth 2P/(pi N) sqrt(C/P-1).
        float C=Lerp(l.KelilingAtas,l.KelilingBawah,s)*h,dalam=Min(l.Lipit*h,2*P/(Pi*l.Jumlah)*Sqrt(Max(0,C/P-1)));
        hasil+=u*(dalam*Lipatan(l,q)*S(l.Mulai,l.Penuh,s)+l.Wiru*h*Lapisan(q)*S(.02f,.14f,s)+Max(0,r.Ayun.Dot(u))*s*s);
        // Under a horizontal thigh the seat presses cloth flat, and on top its
        // own weight lays it on the lap: Pangku is the leg plus the layers below.
        float duduk=S(.55f,.95f,1-t1.Dot(turun))*(1-S(.45f,.6f,s))*S(.02f,.12f,s),tinggi=(hasil-(c0+c1)*.5f).Dot(r.Y),muat=l.Pangku*h;
        return hasil+r.Y*((Clamp(tinggi,-muat,muat)-tinggi)*duduk);
    }
}
