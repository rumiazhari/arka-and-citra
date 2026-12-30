using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

// Front doors: two leaves on real hinges. The outside skin of a leaf belongs
// to the shell and the inside skin to the furnished interior, so either may
// be streamed in or out while the door stands at any angle.
public partial class PainterlyBenchmark
{
    private readonly record struct Daun(Node3D Poros,float Arah,bool Luar);
    private const float PintuSudut=1.68f; // a little past square, flat to the jamb
    private readonly List<Persil> pintuGerak=new();
    private void PintuDaun(Persil h,Node3D poros,Vector2 sendi,bool luar){
        // From hinge to handle, turned about Y by +a, moves toward (z,-x).
        var a=h.Door-sendi;float arah=new Vector2(a.Y,-a.X).Dot(-h.Out)>0?1:-1;
        h.Daun.RemoveAll(d=>!IsInstanceValid(d.Poros));h.Daun.Add(new(poros,arah,luar));poros.Rotation=new(0,arah*PintuSudut*PintuHalus(h.Buka),0);
    }
    private static float PintuHalus(float u)=>u*u*(3-2*u);
    private void PintuKe(Persil h,bool buka,bool langsung=false){
        h.BukaKe=buka?1:0;if(langsung){h.Buka=h.BukaKe;PintuPose(h);return;}
        if(h.Buka!=h.BukaKe&&!pintuGerak.Contains(h)){pintuGerak.Add(h);PintuBunyi(h,buka);}
    }
    private static void PintuPose(Persil h){float s=PintuSudut*PintuHalus(h.Buka);foreach(var d in h.Daun)if(IsInstanceValid(d.Poros))d.Poros.Rotation=new(0,d.Arah*s,0);}
    private void PintuLangkah(float dt){
        for(int i=pintuGerak.Count-1;i>=0;i--){
            var h=pintuGerak[i];h.Buka=Mathf.MoveToward(h.Buka,h.BukaKe,dt/.62f);PintuPose(h);
            if(h.Buka==h.BukaKe)pintuGerak.RemoveAt(i);
        }
    }
    private AudioStreamPlayer3D? pintuSuara;private readonly AudioStreamWav?[] pintuRekam=new AudioStreamWav?[2];
    // A short hinge creak on opening, a wooden knock on closing.
    private void PintuBunyi(Persil h,bool buka){
        if(!pintuHidup||h.Door.DistanceSquaredTo(feet)>14*14)return;int k=buka?0:1;
        if(pintuRekam[k]==null){const int rate=22050;int n=(int)(rate*(k==0?.42f:.20f));var d=new byte[n*2];var r=new Random(7+k);float lp=0;
            for(int i=0;i<n;i++){float t=i/(float)rate,s;float acak=(float)r.NextDouble()*2-1;lp+=(acak-lp)*.18f;
                if(k==0){float e=Sin(PI*t/.42f);s=e*(.20f*Sin(Tau*(310+90*t)*t)*Max(0,Sin(Tau*31*t))+.10f*lp);}else s=Exp(-t*34)*(.75f*Sin(Tau*118*t)+.5f*lp)*(t<.004f?t/.004f:1);
                short q=(short)Mathf.Clamp(s*12000,-32000,32000);d[2*i]=(byte)q;d[2*i+1]=(byte)(q>>8);}
            pintuRekam[k]=new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=rate,Data=d};}
        if(pintuSuara==null){pintuSuara=new AudioStreamPlayer3D{MaxDistance=16,UnitSize=2.2f,VolumeDb=-10};world.AddChild(pintuSuara);}
        pintuSuara.Position=GroundAt(h.Door,1);pintuSuara.Stream=pintuRekam[k];pintuSuara.PitchScale=.9f+.2f*Acak(h.Key,83);pintuSuara.Play();
    }
}
