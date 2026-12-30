using Godot;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using ArkaAndCitra.Population;
using static System.MathF;
namespace ArkaAndCitra;

// One register for everybody. A person met in the lane is a particular
// resident of a particular house, and is missing there for as long.
public partial class PainterlyBenchmark
{
    private readonly ConcurrentDictionary<(int rumah,int benih),bool> wargaUbah=new(); // went out (true) or came home since the start
    private readonly HashSet<(int rumah,int benih)> wargaTerikat=new();                // walking about as a body right now
    private void DnPergi(Persil h,List<Penghuni> semua){
        var a=new Dadu(Benih(h.Key,43));int maks=(int)(semua.Count*.2f);
        foreach(var p in semua){
            float peluang=h.Use>0?0:p.Umur>59?.03f:p.Umur<18?.10f:.16f; // hot afternoon: home
            p.Laku="siap";if(maks>0&&a.P(peluang)){p.Laku="keluar";maks--;}
            if(wargaUbah.TryGetValue((h.Key,p.Benih),out bool luar))p.Laku=luar?"keluar":"siap";
        }
    }
    // The next resident who is out this afternoon and not yet seen in the street.
    private Resident WargaLuar(int i,Func<Penghuni,bool>? cocok=null){
        if(parcels.Count>0&&parcels.Any(h=>h.People>0))for(int k=0;k<4000;k++){
            var h=parcels[(int)(Benih(i,771,k)%(uint)parcels.Count)];if(h.Use!=0||h.People==0)continue;
            var semua=DnKeluarga(h);DnPergi(h,semua);
            foreach(var p in semua)if(p.Laku=="keluar"&&(cocok==null||cocok(p))&&wargaTerikat.Add((h.Key,p.Benih)))return Warga.Buat(p.Benih,p.Umur,p.Wanita);
        }
        return Warga.Buat(40000+i);
    }
    // Is this place in view? In front of the camera, and no house in between.
    // The wide form also counts what a turn of the head would show: any way at
    // all within 30 m, since a flick of the mouse takes a single frame.
    private bool Tampak(Vector2 q,bool luas=false){
        var at=GroundAt(q);float jauh=at.DistanceTo(camera.GlobalPosition);
        if(!firstPerson)return camera.IsPositionInFrustum(at)||camera.IsPositionInFrustum(at+Vector3.Up*1.5f);
        if(jauh>75)return false;if(luas){if(jauh>30){var maju=-camera.GlobalBasis.Z;if(new Vector2(maju.X,maju.Z).Normalized().Dot((q-new Vector2(camera.GlobalPosition.X,camera.GlobalPosition.Z)).Normalized())<.30f)return false;}}
        else if(!(camera.IsPositionInFrustum(at+Vector3.Up*.2f)||camera.IsPositionInFrustum(at+Vector3.Up*1.6f)))return false;
        var a=new Vector2(camera.GlobalPosition.X,camera.GlobalPosition.Z);if(Indoors&&!DiAtas&&visitPlan is {} p&&p.Home.Buka<.05f)return false;
        if(camera.GlobalPosition.Y>at.Y+3.2f)return true; // from a gallery one sees over the roofs' edges
        if(jauh<3)return true;foreach(var u in hunian)if(u.H.Buka<.05f&&u.H!=visitPlan?.Home&&Geometry2D.IsPointInPolygon(q,u.H.V))return false;
        if(TampakGaris(a,q,4))return true;if(!luas)return false;
        // A place just behind a corner shows after half a step: keep clear of it.
        var tepi=a.DirectionTo(q).Orthogonal()*.7f;return TampakGaris(a,q,7)||TampakGaris(a,q+tepi,6)||TampakGaris(a,q-tepi,6)||TampakGaris(a+tepi,q,6)||TampakGaris(a-tepi,q,6);
    }
    // True unless the line runs through at least so many steps of solid house.
    private bool TampakGaris(Vector2 a,Vector2 q,int tebal){
        int n=(int)(a.DistanceTo(q)/.4f),padat=0;for(int i=2;i<n;i++){var s=a.Lerp(q,i/(float)n);if(TkIsiDi(s)!=null){if(++padat>=tebal)return false;}else padat=0;}
        return true;
    }
}
