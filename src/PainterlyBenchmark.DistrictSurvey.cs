using Godot;
using System.Linq;
using System.Collections.Generic;

namespace ArkaAndCitra;

public partial class PainterlyBenchmark
{
    private readonly Dictionary<string,string> workSurfaces=new();

    // Export the realised transforms after the navigation bake. A kitchen
    // wing, attic store or second doorway does not create another household.
    private void CheckDistrictSurvey(){
        var rows=new SortedDictionary<string,string>(System.StringComparer.Ordinal);
        void Record(string id,string area,string role,Vector3 point,int floors,string use){
            var work=workSurfaces.GetValueOrDefault(id,use);
            if(work=="Everyday" && role!="Residence")work="Service counter";
            rows.Add(id,System.FormattableString.Invariant($"{id},{area},{role},{point.X:F3},{point.Y:F3},{point.Z:F3},{floors},{work}"));
        }
        foreach(var p in District.Plots.Take(32))
            Record(p.Id,"Original",p.Function,p.Door,p.Floors,p.Access);
        foreach(var p in RiverCatalogue.Modules){
            var l=riverLots.Single(l=>l.Id==p.Id);
            Record(p.Id,p.District.ToString(),p.Title,l.Point(p.Entry,0,0),p.Enterable?p.Storeys:0,
                p.Enterable?p.Trade.ToString():"Closed");
        }
        foreach(var h in denseHomeInteriors){
            var p=DenseSites.Single(s=>s.Id==h.Id);
            Record(h.Id,p.Y==Low?"Lower":p.Y==Mid?"Terrace":"Approach",
                p.Signage.Length==0?"Residence":p.Signage,h.Plan.ToGlobal(h.Closed),1,
                h.Kitchen!=null?"Bamboo kitchen":"Furnished room");
        }
        foreach(var h in shoreInteriors.Values)
            Record(h.Id,h.Id.StartsWith("Kali-1-")?"Near bank":"Far bank","Residence",
                h.Plan.ToGlobal(h.Closed),1,"Hand-set family table");
        Expect(rows.Count==147 && extensionFinishes.All(s=>rows.ContainsKey(s.id)),
            "district survey links 147 unique plots to all extension finishes");
        if(!OS.GetCmdlineUserArgs().Contains("--anc-inventory"))return;
        System.IO.File.WriteAllLines(ReviewFile("act1-inventory.csv"),
            rows.Values.Prepend("id,area,use,x_m,y_m,z_m,accessible_storeys,detail"));
    }
}
