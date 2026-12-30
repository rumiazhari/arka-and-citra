using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private static float RimDistance(Vector2[] poly,Vector2 p){
        float min=float.MaxValue;
        var a=poly[^1];
        foreach(var b in poly){
            var edge=b-a;
            var foot=a+edge*Mathf.Clamp((p-a).Dot(edge)/Max(.0000001f,edge.LengthSquared()),0,1);
            min=Min(min,foot.DistanceSquaredTo(p));a=b;
        }
        return Sqrt(min);
    }

    // Centres and unit vectors are in world XZ. D points from the public
    // side of a piece towards its back; everything solid indoors is a Space:
    // partitions, door leaves, furniture and the residents themselves.
    private sealed record Space(string Kind,Vector2 C,Vector2 D,float W,float L){
        public Vector2 U=>D.Orthogonal();
        public Vector2 At(float x,float z)=>C+U*x+D*z;
        public Vector2 Local(Vector2 p)=>new((p-C).Dot(U),(p-C).Dot(D));
        public Vector2 Front=>At(0,-L/2);
        public Vector2 Pad=>Front-D*(Kind=="Tangga"?.49f:.4f);
        public Vector2 Landing=>At(0,L/2+.49f);
        public float Tinggi=.8f;      // solid height
        public bool Lunak;            // walked over: mats, prayer rugs, squat pan
        public int Muat;              // sleepers
        public int Ruang=-1;          // index of its room, -1 is the front room
        public uint Benih;
        public bool Pakai;            // its front has to stay reachable
        public Petak Kotak;           // in the frame of the front wall
        public bool Pintu=>Kind=="Pintu";
        public bool Sekat=>Kind=="Sekat";
        public string Nama="";        // the room behind a door
        public string Tutup="";
        public int Engsel=1;
        public bool Open=false;
        public Node3D? Leaf=null;
        public float Gap=>W;
        public bool Enclosed=>false;  // the first generation had walled bays; its kit still asks
        public bool Exterior(Persil h,Vector2 a,Vector2 b)=>false;
    }
    private sealed class HousePlan(Persil home){
        public readonly Persil Home=home;
        public readonly List<Space>[] Levels=Enumerable.Range(0,home.Floors).Select(_=>new List<Space>()).ToArray();
        public readonly Lantai[] Denah=new Lantai[home.Floors];
        public readonly List<Kisi> Kisi=new();
        public readonly List<Penghuni> Warga=new();
        public Space? Flight;
        public readonly List<StoreyView> Tampilan=new(); // what has been built of it
        public readonly List<Tempat>?[] Daftar=new List<Tempat>?[home.Floors];
        public int Perabotan;                              // floors already furnished
        public readonly List<Dictionary<Vector2,Vector2[]>> Routes=new();
        public bool Shared=>Home.Use<14 && !Denah.Any(l=>l.Ruang.Any(r=>r.Jenis=="WC"));
        public float Rise=>2.79f+(Home.Key%8)*.067f;
        public float Base;
        public bool Flood;
        public Vector2 Pojok,Sejajar,Masuk;
        public Vector2 Dunia(float x,float z)=>Pojok+Sejajar*x+Masuk*z;
        public (float x,float z) Lokal(Vector2 p)=>((p-Pojok).Dot(Sejajar),(p-Pojok).Dot(Masuk));
    }
}
