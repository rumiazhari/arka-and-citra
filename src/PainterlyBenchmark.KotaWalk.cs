using Godot;
using ArkaAndCitra.Population;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static System.MathF;
namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private sealed record Junction(Vector2 Point,int[] Next);
    private sealed class Passer(Figure model){
        public readonly Figure Actor=model;
        public int From,To;
        public float Distance;
        public bool Stationary;
        public KAV2ActivitySlot? Station;
        public float NextWalkProbe,Samping,Ingin;
        public Activity StandingPose;
        public Gerak? Kerja;
        public Passer? Kawan;
        // Traffic: who directs this person, and how a dodge is going.
        public object? Kendali;public Kaki? Kaki;public Vector2 Laju;public Vector2? Geser;
        public bool Sementara,Gabung;public (int,int) Siapa;public float Coba;public int Buntu; // walked out of a known house; freed again once out of sight
        public Vector2 Terdorong;public float Oyong;public float Fase,Lengah,Ancam,Hindar,TungguHindar,Lompat,Sakit;public float Cepat=1.1f;
    }
    private readonly List<Junction> junctions=new();
    private readonly List<Passer> neighbours=new();
    private readonly List<(int from,int to)> nearbyStreets=new();

    private void ReadWalkways(JsonElement map){
        foreach(var row in map.GetProperty("walk").EnumerateArray()){
            var point=new Vector2(row[0].GetSingle(),row[1].GetSingle());
            junctions.Add(new(point,row.EnumerateArray().Skip(2).Select(n=>n.GetInt32()).ToArray()));
        }
        // Join the later footbridges to the footpath on either bank.
        foreach(float z in KAJembatan.Skip(2)){
            float x=Kali(z);int timur=Enumerable.Range(0,junctions.Count).MinBy(i=>junctions[i].Point.DistanceSquaredTo(new(x,z)));
            var tepi=new Vector2(x-26.6f,z);int a=-1,b=-1;float dekat=9;
            for(int i=0;i<junctions.Count;i++)foreach(int j in junctions[i].Next)if(j>i){
                float d=Geometry2D.GetClosestPointToSegment(tepi,junctions[i].Point,junctions[j].Point).DistanceTo(tepi);
                if(d<dekat){dekat=d;a=i;b=j;}
            }
            if(dekat>.6f)throw new InvalidOperationException($"Jembatan {z} tidak bertemu jalan barat");
            // The west road may already have a junction right at the bridge head.
            int ada=junctions[a].Point.DistanceTo(tepi)<.3f?a:junctions[b].Point.DistanceTo(tepi)<.3f?b:-1;
            if(ada>=0){
                junctions[ada]=junctions[ada] with{Next=junctions[ada].Next.Append(timur).ToArray()};
                junctions[timur]=junctions[timur] with{Next=junctions[timur].Next.Append(ada).ToArray()};continue;
            }
            int baru=junctions.Count;junctions.Add(new(tepi,[a,b,timur]));
            void Sambung(int di,int lama){var n=junctions[di].Next.Where(k=>k!=lama).Append(baru).ToArray();junctions[di]=junctions[di] with{Next=n};}
            Sambung(a,b);Sambung(b,a);Sambung(timur,-1);
        }
    }
    private void LocalStreets(Vector2I block){
        nearbyStreets.Clear();
        var centre=new Vector2(block.X*24+12,block.Y*24+12);
        for(int i=0;i<junctions.Count;i++){
            var a=junctions[i];
            foreach(int j in a.Next){
                if(j<=i)continue;
                var b=junctions[j].Point;
                if(a.Point.DistanceSquaredTo(b)<1)continue;
                if(Geometry2D.GetClosestPointToSegment(centre,a.Point,b).DistanceTo(centre)<59)
                    nearbyStreets.Add((i,j));
            }
        }
        LlHitungRuas();
    }

    // Nobody is set down where the player is looking, except on arrival.
    private bool tibaOrang=true;
    private bool Sembunyi(Vector2 p)=>tibaOrang||!Tampak(p,true);
    private void PlaceNeighbour(Passer person,int index){
        var actor=person.Actor;
        actor.Visible=false;
        person.Station=null;
        person.NextWalkProbe=0;
        person.StandingPose=Activity.Stand;
        person.Kerja=null;person.Kawan=null;person.Kendali=null;person.Kaki=null;person.Geser=null;person.Laju=Vector2.Zero;
        person.Lengah=person.Ancam=person.Hindar=person.Lompat=person.Samping=person.Ingin=person.Sakit=0;
        if (index%3==0 && TryKAV2Station(person)) return;
        bool inMarket=feet.DistanceTo(destinations[0])<35;
        // Keep a few residents at local shop counters or sweeping their stoops.
        if(index%4==0){
            var fronts=around.Where(h=>h.Detail && h.Shell!=null && h.Width>3 &&
                h.Door.DistanceTo(feet)<27 && (h.Use>0 || index%8==0)).ToArray();
            if(fronts.Length>0){
                int start=rng.Next(fronts.Length);
                for(int k=0;k<fronts.Length;k++){
                    var h=fronts[(start+k)%fronts.Length];
                    // Working poses belong at a surveyed usable end of
                    // the counter, not in the centre of a public entrance.
                    if(h.Use>0 && KAV2TradeStance(h,out var work,out var face,out var pose) &&
                        RoomForPerson(work) && Sembunyi(work)){
                        actor.Position=GroundAt(work,.076f);
                        actor.Rotation=new(0,Atan2(face.X,face.Y),0);
                        person.StandingPose=pose;
                        actor.Visible=person.Stationary=true;
                        return;
                    }
                    if(h.Use>0)continue;
                    var pt=h.Door+h.Out*(h.RoadWidth>3?1.1f:.52f);
                    if(!RoomForPerson(pt)||!Sembunyi(pt))continue;
                    actor.Position=GroundAt(pt,.076f);
                    actor.Rotation=new(0,Atan2(-h.Out.X,-h.Out.Y),0);
                    // Doorstep work and idling are what the lane is for.
                    actor.Rotation=new(0,Atan2(h.Out.X,h.Out.Y)+.6f*Sin(index*1.7f),0);
                    switch((index/4)%7){
                        case 0:person.StandingPose=Activity.Sweep;break;
                        case 1:person.Kerja=Gerak.Merokok;break;
                        case 2:person.Kerja=Gerak.Pukul;break;
                        case 3:person.StandingPose=Activity.Fold;break;
                        case 4:person.StandingPose=Activity.Crouch;break;
                        default:person.Kerja=Gerak.Ngobrol;break;
                    }
                    actor.Visible=person.Stationary=true;
                    return;
                }
            }
        }
        // Standing talk: join a passer-by who already stopped nearby.
        if(index%7==5 && index>0 && neighbours[index-1] is {} mate && mate.Actor.Visible && mate.Station==null && mate.Kawan==null){
            var m=new Vector2(mate.Actor.Position.X,mate.Actor.Position.Z);
            for(int k=0;k<8;k++){
                var side=Vector2.FromAngle(k*Tau/8)*.94f;
                if(!RoomForPerson(m+side)||!Sembunyi(m+side))continue;
                actor.Position=GroundAt(m+side,.076f);actor.Rotation=new(0,Atan2(-side.X,-side.Y),0);
                if(!mate.Stationary)mate.Actor.Rotation=new(0,Atan2(side.X,side.Y),0);
                person.Kawan=mate;mate.Kawan=person;
                person.Kerja=Gerak.Ngobrol;if(!mate.Stationary)mate.Kerja=Gerak.Ngobrol;
                actor.Visible=person.Stationary=mate.Stationary=true;
                return;
            }
        }
        person.Stationary=false;
        for(int attempt=tibaOrang?0:52;attempt<80 && nearbyStreets.Count>0;attempt++){
            var (i,j,_)=LlRuasAcak(0);
            if(rng.Next(2)==0)(i,j)=(j,i);
            var a=junctions[i].Point;var b=junctions[j].Point;
            var p=a.Lerp(b,R(.05f,.95f));
            float limit=barang?attempt<45 && index<neighbours.Count*3/5?15:29:attempt<45 && index<(inMarket?48:34)?19:39;
            if(p.DistanceTo(feet)>limit || !RoomForPerson(p) || !Sembunyi(p))continue;
            person.From=i;person.To=j;person.Distance=a.DistanceTo(p);
            actor.Position=GroundAt(p,.076f);
            actor.Visible=true;
            return;
        }
    }
    private bool KAV2StationReserved(KAV2ActivitySlot slot) =>
        neighbours.Any(p=>p.Actor.Visible && p.Station is {} other &&
            (other==slot || other.RenderP.DistanceSquaredTo(slot.RenderP)<.36f ||
                other.P.DistanceSquaredTo(slot.P)<.36f));

    private bool TryKAV2Station(Passer person){
        KAV2ActivitySlot? best=null;
        float distance=26*26;
        foreach(var slot in kav2ActivitySlots){
            float d=slot.P.DistanceSquaredTo(feet);
            if(d>=distance || KAV2StationReserved(slot) || !RoomForPerson(slot.P) || HidupDekat(slot.RenderP) || !KAV2CanWorkHere(slot,person.Actor) || !Sembunyi(slot.RenderP))continue;
            distance=d;best=slot;
        }
        if(best is not {} found)return false;
        var face=found.Face;
        var actor=person.Actor;
        actor.Position=KAV2StationRoot(found,actor);
        actor.Rotation=new(0,Atan2(face.X,face.Y),0);
        person.Station=found;
        actor.Visible=person.Stationary=true;
        return true;
    }

    private int CheckKAV2CrowdStop(){
        var used=neighbours.Where(p=>p.Actor.Visible && p.Station!=null).ToArray();
        if(used.Select(p=>p.Station).Distinct().Count()!=used.Length ||
           used.Any(p=>!CanWalk(p.Station!.P) || p.Actor.CollisionLayer!=0 ||
                      p.Actor.Position.DistanceSquaredTo(KAV2StationRoot(p.Station!,p.Actor))>.0001f))
            throw new InvalidOperationException("KAV2 residents obstruct the route or duplicate an activity");
        return used.Length;
    }

    private void CheckKAV2Crowd(int occupied){
        // Piggyback the existing twelve destination visits. No second reload
        // of the same blocks just to count the actors that stood on their pads.
        if(kav2ActivitySlots.Count<6 || kav2ActivitySlots.Any(s=>s.Face.LengthSquared()<.25f) ||
           kav2ActivitySlots.Select(s=>s.P).Distinct().Count()!=kav2ActivitySlots.Count)
            throw new InvalidOperationException("KAV2 activity station data incomplete");
        if(occupied==0)throw new InvalidOperationException("KAV2 no actor reached a local station");
        GD.Print($"KAV2_CROWD stasiun={kav2ActivitySlots.Count} pemakaian_uji={occupied}");
    }

    private bool RoomForPerson(Vector2 pt){
        if(pt.DistanceTo(feet)<(firstPerson?3.6f:1.7f) || !CanWalkLuar(pt))return false;
        if(HidupDekat(pt)||LlAdaKendaraan(pt,.34f)!=null)return false;
        var point=GroundAt(pt,.076f);
        return neighbours.All(p=>!p.Actor.Visible || p.Actor.Position.DistanceSquaredTo(point)>.68f);
    }
    private static readonly float[] langkahSamping=[.34f,-.50f,.58f,-.78f,1.05f,-1.25f,1.5f,-1.75f];
    private void StreetCrowd(float dt){
        // A freshly streamed stop fills actual work/seating positions before
        // decorative passers-by can reserve the only clear approach.
        if(dt==0){
            for(int i=0;i<neighbours.Count;i+=3)
                if(!neighbours[i].Actor.Visible)TryKAV2Station(neighbours[i]);
        }
        tibaOrang=dt==0;
        for(int i=neighbours.Count-1;i>=0;i--)if(neighbours[i] is {Sementara:true,Kendali:null,Kawan:null} s&&(!s.Actor.Visible||LlDi(s).DistanceTo(feet)>22&&!Tampak(LlDi(s),true)||LlDi(s).DistanceTo(feet)>76)){
            neighbours.RemoveAt(i);wargaTerikat.Remove(s.Siapa);s.Actor.QueueFree();}
        for(int i=0;i<neighbours.Count;i++){
            var person=neighbours[i];var actor=person.Actor;
            float jauhOrang=actor.Position.DistanceTo(walker.Position);
            if(!person.Sementara&&(!actor.Visible&&(tibaOrang||idleTime>=person.Coba) || actor.Visible&&jauhOrang>(barang?34:46)&&(tibaOrang||jauhOrang>75||!Tampak(LlDi(person),true)))){
                if(person.Kendali!=null&&actor.Visible)continue;
                PlaceNeighbour(person,i);person.Coba=idleTime+.35f+.02f*(i%23);
            }
            if(!actor.Visible)continue;
            if(person.Kendali!=null){person.Laju=Vector2.Zero;continue;}
            if(person.Stationary){
                person.Laju=Vector2.Zero;
                if(dt>0&&person.Station==null&&person.Geser==null){var di=LlDi(person);var keluar=LlRenggang(person,i,LlTerdesak(di,dt),dt);if(keluar!=di)actor.Position+=new Vector3(keluar.X-di.X,0,keluar.Y-di.Y);}
                if(person.Geser is {} geser){if(LlPergi(person.Kaki!,geser,dt,1.25f)){person.Geser=null;if(person.Gabung){person.Gabung=false;LlGabung(person);}}continue;}
                if(person.Oyong>0){person.Oyong=Max(0,person.Oyong-dt*1.6f);actor.Berdiri(0,.03f,idleTime+i);actor.Terkejut(person.Oyong*.8f);continue;}
                if(person.Station is {} slot){
                    if(slot.Pose!=Activity.Sit && !Indoors && slot.RenderP.DistanceSquaredTo(feet)<.30f){
                        // Make room for the player on foot, not by vanishing.
                        person.Station=null;LlGabung(person);continue;
                    }
                    KAV2PoseStation(slot,actor,idleTime+i);
                } else if(person.Kerja is {} work)actor.Beraksi(work,idleTime+i);
                else actor.Pose(person.StandingPose,idleTime+i);
                continue;
            }
            bool kid=actor.Person.Age is >0 and <13 && i%2==1;
            float jarakLama=person.Distance,cepat=(kid?2.3f:.86f+.084f*(i%7))*(person.Sakit>0?.55f:1);person.Sakit=Max(0,person.Sakit-dt);var posLama=LlDi(person);
            if(person.Hindar>0)cepat*=.12f;person.Distance+=dt*cepat;
            var a=junctions[person.From].Point;var b=junctions[person.To].Point;int ruasLama=person.From;
            while(person.Distance>=a.DistanceTo(b)){
                person.Distance-=a.DistanceTo(b);
                var exits=junctions[person.To].Next;
                int pick=rng.Next(exits.Length);
                if(exits.Length>1 && exits[pick]==person.From)pick=(pick+1)%exits.Length;
                person.From=person.To;person.To=exits[pick];
                a=b;b=junctions[person.To].Point;
            }
            var axis=a.DirectionTo(b);
            if(dt>0&&person.From!=ruasLama&&Abs(person.Samping)>.05f)LlLurus(person,posLama+axis*dt*cepat);
            var at=a+axis*person.Distance;
            // Ease back to the centre on tight corners. Opposing walkers
            // keep left along straight stretches, including the two bridges.
            float inset=Min(.16f,Min(person.Distance,at.DistanceTo(b))*.45f);
            // Shoulder past people and goods: look one stride ahead, lean to
            // whichever side is free, and turn back where neither is.
            bool hindar=dt>0&&LlSadar(person,i,dt,a,axis,inset);
            if(hindar)person.Samping=Mathf.MoveToward(person.Samping,person.Ingin,dt*person.Cepat);
            else if(barang && dt>0 && at.DistanceSquaredTo(feet)<24*24){
                // Shoulder to shoulder: the later of the two waits half a step.
                for(int j=0;j<i;j++){var o=neighbours[j];if(o.Actor.Visible&&!o.Stationary&&new Vector2(o.Actor.Position.X-actor.Position.X,o.Actor.Position.Z-actor.Position.Z).LengthSquared()<.13f){person.Distance=Max(-1.5f,person.Distance-dt*(kid?2.3f:.86f+.084f*(i%7)));at=a+axis*person.Distance;break;}}
                bool Penuh(float s,bool giliran=false){var q=at+axis*.55f+axis.Orthogonal()*(inset+s);if(!DiAtas&&!Indoors&&q.DistanceSquaredTo(feet)<.30f||BrgAda(q,.20f)||LlAdaKendaraan(q)!=null)return true;
                    foreach(var o in pemain)if(o.Tubuh.Visible&&o.Lantai==0&&o.At.DistanceSquaredTo(q)<.18f)return true;
                    for(int j=0;j<(giliran?i:neighbours.Count);j++){var o=neighbours[j];if(o==person||!o.Actor.Visible||giliran&&o.Stationary||o==person.Kawan||o.Kawan==person)continue;var di=new Vector2(o.Actor.Position.X,o.Actor.Position.Z);if(di.DistanceSquaredTo(q)<.16f&&axis.Dot(di-at)>.12f)return true;}return false;}
                if(idleTime>=person.NextWalkProbe){
                    float pilih=0;if(Penuh(0)){pilih=9;foreach(float s in langkahSamping)if(!Penuh(s)&&CanWalkLuar(at+axis.Orthogonal()*(inset+s))&&CanWalkLuar(at+axis*.55f+axis.Orthogonal()*(inset+s))){pilih=s;break;}}
                    if(LlAdaKendaraan(at+axis*.8f,.45f) is {Kini:Tahap.Urus} parkir){if(parkir.Sembarang&&(pilih>8||Acak(i*31+parkir.Trip,81)<.4f))LlAdukan(parkir,person,null);else if(pilih>8){(person.From,person.To)=(person.To,person.From);LlLurus(person,posLama);person.NextWalkProbe=idleTime+.7f;actor.Berdiri(0,.02f,idleTime+i);continue;}if(person.Kendali!=null)continue;}
                    if(pilih>8){if(BrgAda(at+axis*.5f,.2f)||neighbours.Any(o=>o.Stationary&&o.Actor.Visible&&new Vector2(o.Actor.Position.X,o.Actor.Position.Z).DistanceSquaredTo(at+axis*.5f)<.12f)){(person.From,person.To)=(person.To,person.From);LlLurus(person,posLama);person.NextWalkProbe=idleTime+.7f;actor.Berdiri(0,.02f,idleTime+i);continue;}else if(Penuh(0,true))person.Distance=Max(-1.5f,person.Distance-dt*.9f);}
                    else person.Ingin=pilih;
                }
                person.Samping=Mathf.MoveToward(person.Samping,person.Ingin,dt*1.1f);
            }else person.Samping=Mathf.MoveToward(person.Samping,0,dt);
            at+=axis.Orthogonal()*(inset+person.Samping);
            // Nobody walks through metal: hold the step until there is room.
            if(dt>0&&LlAdaKendaraan(at,.12f) is {} badan&&(badan.At.DistanceSquaredTo(at)<badan.At.DistanceSquaredTo(posLama)||badan.Speed>0)&&LlAdaKendaraan(posLama,.12f)!=badan){person.Distance=Mathf.Clamp(jarakLama,0,junctions[person.From].Point.DistanceTo(junctions[person.To].Point));at=posLama;}
            // Spread clearance probes across actors; test only near the streamed player.
            // Keep NPC visual motion out of house walls without multiplying path checks every frame.
            if(idleTime>=person.NextWalkProbe && at.DistanceSquaredTo(feet)<23*23){
                person.NextWalkProbe=idleTime+.24f+.03f*(i%7);
                if(!CanWalkLuar(at)){
                    if(tibaOrang){actor.Visible=false;continue;}
                    (person.From,person.To)=(person.To,person.From);LlLurus(person,posLama);at=posLama;person.NextWalkProbe=idleTime+.5f;
                    if(++person.Buntu>6&&!Tampak(at,true)){person.Buntu=0;actor.Visible=false;continue;}
                }else person.Buntu=0;
            }
            actor.Position=GroundAt(at,.076f);
            if(dt>0){var keluar=LlTerdesak(at,dt);if(keluar!=at){var g=keluar-at;person.Samping+=g.Dot(axis.Orthogonal());person.Distance=Max(-1.5f,person.Distance+g.Dot(axis));at=keluar;actor.Position=GroundAt(at,.076f);}}
            if(dt>0){var lega=LlRenggang(person,i,at,dt);if(lega!=at){var g=lega-at;person.Samping=Mathf.Clamp(person.Samping+g.Dot(axis.Orthogonal()),-1.2f,1.2f);person.Distance=Max(-1.5f,person.Distance+g.Dot(axis));at=lega;actor.Position=GroundAt(at,.076f);}}
            // A push from Arka's shoulder carries on for a step; Arka's body stops theirs.
            if(dt>0&&person.Terdorong!=Vector2.Zero){var g=person.Terdorong*dt;person.Terdorong=person.Terdorong.MoveToward(Vector2.Zero,5*dt);if(CanWalkBebas(at+g)&&LlAdaKendaraan(at+g,.12f)==null){at+=g;person.Samping=Mathf.Clamp(person.Samping+g.Dot(axis.Orthogonal()),-1.2f,1.2f);person.Distance=Max(-1.5f,person.Distance+g.Dot(axis));actor.Position=GroundAt(at,.076f);}}
            if(dt>0){var henti=RagaTahan(person,posLama,at,dt);if(henti!=at){var g=henti-at;person.Samping=Mathf.Clamp(person.Samping+g.Dot(axis.Orthogonal()),-1.2f,1.2f);person.Distance=Max(-1.5f,person.Distance+g.Dot(axis));at=henti;actor.Position=GroundAt(at,.076f);}}
            // Whatever moved the target, legs carry a person no faster than a dash.
            if(dt>0&&!tibaOrang&&at.DistanceTo(posLama)>4.2f*dt+.01f){at=posLama.MoveToward(at,4.2f*dt);LlLurus(person,at);actor.Position=GroundAt(at,.076f);}
            var gerak=at-posLama;float tempuh=gerak.Length();person.Laju=dt>0&&tempuh<.5f?person.Laju.Lerp(gerak/dt,.35f):Vector2.Zero;
            // Turn with the step actually taken, and let the legs match it.
            float hadap=Atan2(axis.X,axis.Y);if(hindar&&tempuh>.004f)hadap=Atan2(gerak.X,gerak.Y);
            actor.Rotation=new(0,dt>0?Mathf.LerpAngle(actor.Rotation.Y,hadap,Min(1,dt*9)):hadap,0);person.Fase+=dt>0?Min(tempuh,.3f)/actor.LangkahMeter:i;
            if(person.Lompat>0){float u=1-person.Lompat/.45f;actor.Melangkah(person.Fase,true);actor.Terkejut(Sin(PI*Min(1,u*1.2f))*.8f);actor.Position+=Vector3.Up*.13f*Sin(PI*u);}
            else if(person.Lengah>0){actor.Melangkah(person.Fase);actor.Raih(0,actor.Mulut()+actor.GlobalBasis.Z*.17f-Vector3.Up*.14f,1);actor.Lihat(actor.Telapak(0),1);}
            else if(person.Oyong>0){person.Oyong=Max(0,person.Oyong-dt*1.6f);actor.Melangkah(person.Fase);actor.Terkejut(person.Oyong*.8f);}
            else if(person.Sakit>0)actor.Pincang(person.Fase);
            else if(dt>0&&tempuh<(hindar?.12f:.05f)*dt)actor.Berdiri(0,-.02f,idleTime+i);
            else if(kid)actor.Melangkah(person.Fase,true);
            else actor.Pose(i%5==1 && actor.Wear is not (Busana.Bakul or Busana.Seragam)?Activity.Carry:Activity.Walk,actor.Wear is not (Busana.Bakul or Busana.Seragam)&&i%5==1?person.Fase*2.2f:person.Fase);
        }
    }
}
