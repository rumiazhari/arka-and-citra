using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;

namespace ArkaAndCitra;

// All authoring dimensions are centimetres. Consumers receive metres.
// Coordinates are deliberately absent. A site transform belongs to the spatial manifest.
public static class RiverCatalogue
{
    public enum Use { Family, Rental, Commerce, Workshop, Community, Water, Service }
    public enum Zone { Approach, Terrace, Bank, Court }
    public enum Kit { Shop, Cycle, Books, Nets, Cook, Linen, Tea, Filter, Store, Loom, Wash, Nursery, Cold, Vacant }
    public record Plot(int Number,string Title,Zone District,Use Function,int Beds,
        int Width,int Depth,int Storeys,int Risers,int Jamb,string Roof,string Paint,
        Kit Trade,bool Open,string History)
    {
        public string Id=>$"ACT1-RB-{Number:00}";
        public float W=>Width*.01f;
        public float D=>Depth*.01f;
        public float Lift=>Risers*.16f;
        public float Run=>Risers*.29f;
        public float Landing=>District==Zone.Bank?1.24f:.98f;
        public float Entry=>Jamb*.01f;
        // Open describes the original published interiors and is kept intact.
        // These pilots reuse the surveyed residential rooms or public washhouse
        // footprint without changing the dwelling/shop classifications.
        public bool PilotResidential=>Number is 6 or 9;
        public bool Batch2Residential=>Number is 2 or 10 or 12 or 13;
        public bool StandardResidential=>Number is 15 or 20 or 21 or 26 or 27 or 28;
        public bool FinalResidential=>Number is 5 or 14 or 19 or 22;
        public bool ResidentialInterior=>PilotResidential || Batch2Residential || StandardResidential || FinalResidential;
        public bool PilotMck=>Number==25;
        public bool Enterable=>Open || ResidentialInterior || PilotMck;
        // These rentals use their surveyed, already guarded side landings.
        public bool UpperSideDoor=>ResidentialInterior && (Number is 2 or 12 or 22);
        // The cast roof is a cap rather than an accessible dak on these homes.
        public bool SealedRoofStairEnd=>FinalResidential && Roof=="dak";
        public const float SideDoorZ=-5.52f, SideDoorWidth=1.06f;
        public bool Flight=>Number is 2 or 12 or 22;
        public float RightReserve=>Flight?1.35f:.15f;
        public float Drop=>Number is 19 or 20 or 21 or 23?.32f:0;
        public float Rear=>District==Zone.Bank?1.12f:.54f;
        public float Front=>Math.Max(Landing+Run,Awning+.09f);
        public float Awning=>Function is Use.Commerce or Use.Water?1.38f:Landing+(Number%2==0?.045f:.18f);
        public Vector3 Threshold=>new(Entry,Lift,0);
        public Vector3 Toe=>new(Entry,0,Landing+Run);
        public Vector3 Floor(int level)=>Vector3.Up*(Lift+3*level);
        public float Opening=>Function==Use.Commerce?2.12f:1.16f;
    }
    private const Zone A=Zone.Approach,T=Zone.Terrace,B=Zone.Bank,C=Zone.Court;
    private const Use F=Use.Family,R=Use.Rental,S=Use.Commerce,W=Use.Water,V=Use.Service;
    public static readonly Plot[] Modules=[
        new(1,"Gapura onderdil",A,S,3,660,815,2,2,252,"limas","#bc7046",Kit.Cycle,true,"Parts counter below a rebuilt flat"),
        new(2,"Petak terminal",A,R,10,528,860,2,1,184,"seng","#7f998a",Kit.Linen,false,"Subdivided rental rooms under a replacement roof"),
        new(3,"Gudang gerobak",A,V,0,481,660,1,1,156,"seng","#947455",Kit.Store,false,"Cart store with salvaged corrugated gates"),
        new(4,"Rumah jilid",A,F,4,598,759,2,3,219,"genteng","#58858b",Kit.Books,true,"Binding bench in a former reception room"),
        new(5,"Kamar loteng",A,R,12,555,902,2,2,204,"dak","#c6a584",Kit.Cold,false,"Older masonry rooms subdivided for shift workers"),
        new(6,"Teras bibit",A,F,4,481,694,1,3,328,"limas","#9eaf79",Kit.Nursery,false,"Low tile roof and seedling rack"),
        new(7,"Rumah setrika",A,F,5,588,745,1,2,233,"seng","#91acaa",Kit.Linen,true,"Ironing room raised above the old sill"),
        new(8,"Kos kisi biru",A,R,9,535,811,3,3,192,"genteng","#6992a2",Kit.Books,true,"Study ledges behind deep sun screens"),
        new(9,"Dapur sambung",T,F,4,536,693,2,3,361,"seng","#b88960",Kit.Cook,false,"Cooking bay under a reused sheet"),
        new(10,"Petak pintu lipat",T,R,6,426,787,2,2,149,"genteng","#b28981",Kit.Loom,false,"Shuttered rental and sewing returns"),
        new(11,"Rumah benang",T,F,4,627,790,2,3,236,"limas","#bf9d66",Kit.Loom,true,"Thread stock beside the family stair"),
        new(12,"Kontrakan bambu",T,R,6,472,765,2,1,314,"seng","#94a286",Kit.Store,false,"Packing crates and an added sleeping floor"),
        new(13,"Rumah talang",T,F,3,508,712,1,3,166,"genteng","#728684",Kit.Wash,false,"Leaking eave repaired above a wash ledge"),
        new(14,"Kos tinggi",T,R,11,605,895,2,2,403,"dak","#ab7864",Kit.Linen,false,"Patched drying balconies in a concrete frame"),
        new(15,"Rumah roti",T,F,5,557,740,2,1,189,"limas","#9da0a1",Kit.Cook,false,"Steam-stained vent band above cooking pots"),
        new(16,"Petak jala",T,R,6,532,769,2,3,203,"seng","#6d9992",Kit.Nets,true,"Net repair under a high flood refuge"),
        new(17,"Rumah panggung",T,F,4,608,781,1,3,241,"genteng","#b37952",Kit.Wash,true,"Laundry platform on a second line of piers"),
        new(18,"Pompa tepi",T,W,0,411,525,1,3,259,"seng","#73979e",Kit.Filter,false,"Isolated pump enclosure with reused drums"),
        new(19,"Bilik tikar",B,R,5,436,735,2,3,152,"limas","#9f9c72",Kit.Loom,false,"Woven screen and replacement lower boards"),
        new(20,"Rumah keranjang",B,F,4,466,700,1,3,302,"seng","#b59c7e",Kit.Store,false,"Raised sorting platform for reused crates"),
        new(21,"Rumah tambal",B,F,3,529,738,2,3,185,"genteng","#72958f",Kit.Nets,false,"Patched nets and salt-scaled piers"),
        new(22,"Petak bekas es",B,R,8,540,793,2,3,339,"seng","#adc2b5",Kit.Cold,false,"Former ice counter with sleeping floors"),
        new(23,"Los tertutup",B,V,0,458,613,1,3,164,"genteng","#997a66",Kit.Vacant,false,"Boarded boat store with a failed shutter"),
        new(24,"Warung pelataran",B,S,2,649,832,2,1,244,"genteng","#b76547",Kit.Tea,true,"Tea glasses and bulk jars at the court"),
        new(25,"MCK bersama",B,W,0,506,572,1,2,177,"dak","#99b4ac",Kit.Wash,false,"Repaired public washhouse with high vents"),
        new(26,"Rumah sajadah",B,F,4,504,733,2,2,323,"limas","#99a975",Kit.Linen,false,"Freshly washed prayer rugs facing the court"),
        new(27,"Kos serambi",B,R,7,558,780,2,3,208,"seng","#b4976c",Kit.Shop,false,"Covered rental stoop and refill shelf"),
        new(28,"Rumah pot",B,F,4,592,716,1,1,373,"genteng","#658e95",Kit.Nursery,false,"Salvaged tubs planted along the communal edge")
    ];

    public static (Use use,int capacity) Existing(string id)=>id switch {
        "Jahit" or "Atelier" or "Kulsum" or "Serambi" or "Mangga" or "Pojok" or "Biru" or "Teras" or
        "Melati" or "Kebun" or "Anggrek" or "DapurBarat" or "Utara" or "Paviliun" or "Pipa" or
        "Kenanga" or "Belimbing" or "Ujung" or "Lurik" or "Pagar" or "Tiga" or "Jambu" => (F,4),
        "Kost" or "KosTimur" => (R,10),
        "Warung" or "Kios" or "Apotek" => (S,2),
        "Bengkel" or "TambalBan" or "TukangKayu" => (Use.Workshop,1),
        "Mushola" or "PosRonda" => (Use.Community,0),
        _=>throw new ArgumentException(id)
    };
    public static void Validate(IEnumerable<string> surveyed)
    {
        var old=surveyed.Distinct().Select(Existing).ToList();
        var all=old.Concat(Modules.Select(p=>(p.Function,p.Beds))).ToList();
        if(old.Count!=32 || Modules.Length!=28 || !Modules.Select(p=>p.Number).SequenceEqual(Enumerable.Range(1,28))
           || Modules.Count(p=>p.Open)!=8 || Modules.Count(p=>p.Enterable)!=25 ||
           all.Sum(x=>x.Item2)!=250 ||
           !Enum.GetValues<Use>().Select(u=>all.Count(x=>x.Item1==u)).SequenceEqual([34,12,5,3,2,2,2]))
            throw new InvalidDataException($"District counts {all.Count} / {all.Sum(x=>x.Item2)}");
        foreach(var p in Modules){
            // The straight stair ends at 1.35 + 4.20 m. Keep a 0.95 m clear
            // turning bay besides the 0.15 m rear wall in the compact pilot.
            if(p.ResidentialInterior && (p.Function is not (Use.Family or Use.Rental) ||
                p.Storeys>2 || p.Storeys==2 && p.D-(1.35f+4.20f+.15f)<.95f))
                throw new InvalidDataException(p.Id+" compact residential pilot");
            if(p.UpperSideDoor && (!p.Flight || p.Storeys!=2 || p.RightReserve<1.30f))
                throw new InvalidDataException(p.Id+" upper return lacks its surveyed outside stair");
            if(p.PilotMck && (p.Function!=Use.Water || p.Storeys!=1))
                throw new InvalidDataException(p.Id+" public washhouse pilot");
            if(p.W<4 || p.D<5 || p.Entry-p.Opening/2<.47f || p.Entry+p.Opening/2>p.W-.47f ||
                p.Storeys is <1 or >4 || p.Open && p.D<7 || p.Risers is <1 or >6 || !Color.HtmlIsValid(p.Paint))
                throw new InvalidDataException(p.Id);
        }
    }
}
