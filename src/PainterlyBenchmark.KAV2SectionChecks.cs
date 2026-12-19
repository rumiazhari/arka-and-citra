using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
namespace ArkaAndCitra;
public partial class PainterlyBenchmark
{
    // Functional geometry measurements complement (never replace) the fixed
    // camera A/B. Read the rendered mesh vertices, not the design variables.
    private async void KAV2RunSectionChecks(){
        try{
            LeaveHouse();int checks=0;
            foreach(int id in new[]{11718,4221,1833}){
                var c=kav2Courts[id];
                feet=c.Seed.Toward;lastBlock=new(-500,-500);StreamKota();
                var start=feet;var approach=feet.Lerp(c.Seed.P,.19f);
                if(!StrideKota(approach-feet)||!CanWalk(feet)||c.Root==null)
                    throw new InvalidOperationException($"KAV2 ruas bukti tak bisa dimasuki {id}");
                string nodes=id switch{11718=>"LapakSayurBertingkat",4221=>"SudutBacaDanPengembalian",_=>"TatakanKeramikMiring"};
                var obj=c.Root.GetNodeOrNull<Node3D>(nodes)??throw new InvalidOperationException($"KAV2 isi {id} hilang");
                var meshes=obj is MeshInstance3D geo?[geo]:obj.GetChildren().OfType<MeshInstance3D>().ToArray();
                var pts=new List<Vector3>();int tris=0,draw=0;
                foreach(var mi in meshes){
                    var m=mi.Mesh;draw+=m.GetSurfaceCount();tris+=m.GetFaces().Length/3;
                    for(int s=0;s<m.GetSurfaceCount();s++){
                        using var array=m.SurfaceGetArrays(s);
                        var v=array[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
                        foreach(var p in v)pts.Add(c.Root.ToLocal(mi.ToGlobal(p)));
                    }
                }
                if(tris<40 || tris>26000 || draw<1 || draw>6)
                    throw new InvalidOperationException($"KAV2 anggaran isi {id}: {tris} segitiga, {draw} permukaan");
                bool Has(float x0,float x1,float y0,float y1,float z0,float z1,int min)=>
                    pts.Count(p=>p.X>=x0&&p.X<=x1&&p.Y>=y0&&p.Y<=y1&&p.Z>=z0&&p.Z<=z1)>=min;
                if(id==11718){
                    // Visible hanging fruit and raised greens on opposite
                    // sides. Plain pegboard or tabletop-only goods fail this.
                    if(!Has(-.62f,-.27f,1.48f,1.78f,-.36f,-.12f,130) ||
                       !Has(.06f,.52f,1.11f,1.71f,-.5f,-.08f,140))
                        throw new InvalidOperationException("KAV2 hasil panen/alas sayur terlalu datar");
                }else if(id==4221){
                    // Paper-filled upright bookcase left, reading spread on
                    // lower writing leaf right. No object clogs the middle lane.
                    if(!Has(-.62f,.05f,1.18f,1.52f,-.555f,-.25f,55) ||
                       !Has(.15f,.55f,.75f,.830f,-.385f,-.105f,45))
                        throw new InvalidOperationException("KAV2 rak tinggi dan meja buku tidak terbaca");
                }else{
                    // Washboard climbs toward the right, whereas the bowl's
                    // front lip is below a child's field of view. Water must
                    // stay beneath that lip rather than covering the board.
                    if(!Has(-.53f,.10f,.588f,.612f,-.155f,-.078f,18) ||
                       !Has(.35f,.54f,.73f,.85f,-.515f,-.081f,14))
                        throw new InvalidOperationException("KAV2 papan bilas tidak punya beda ketinggian");
                    if(c.Root.GetNodeOrNull<MeshInstance3D>("AirKranMengalir") is not {} water)
                        throw new InvalidOperationException("Kran uji tak terlihat");
                    var aabb=water.GetAabb();if(aabb.End.X>.079f||aabb.Position.X>-.42f)
                        throw new InvalidOperationException("Bidang air keluar ke papan gosok");
                }
                if(!StrideKota(start-feet)||feet.DistanceTo(start)>.003f)
                    throw new InvalidOperationException($"KAV2 pengunjung tak bisa keluar {id}");
                GD.Print($"KAV2SECTION lahan={id} profil={nodes} segitiga={tris} permukaan={draw} pulang=ok");
                checks++;
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            GD.Print($"KAV2SECTIONS terukur={checks}");GetTree().Quit();
        }catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
