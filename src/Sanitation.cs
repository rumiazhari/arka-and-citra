using System;
using System.Linq;
using static System.Math;

namespace ArkaAndCitra;

// One-hour control volumes. Water in m³, solids in kg, lengths in m.
public enum Service { Maintained, Neglected, Abandoned }
public readonly record struct Frontage(string Id, Service Care, double Area, double Length,
    double Slope, int Junction, double Activity, double Stock);
public readonly record struct Exposure(double Wetness, double FloodMetres, double Contamination,
    double Deterioration, bool Stagnant);
public sealed record SanitationRates(double Capacity=4, double LitterPerDay=.23,
    double GreywaterPerDay=.31, double OrganicDecay=.022, double Drying=.002);

public sealed class Sanitation
{
    public sealed class Cell(Frontage site)
    {
        public Frontage Site { get; }=site;
        public double Reserve {get;internal set;}=site.Stock;
        public double Water,Film,Pipe,Organic,Plastic,Trapped,Silt,Discharge,Damage;
        public int StillHours; public double PeakFlood;
        internal int Street=-1;
        public double Mass=>Organic+Plastic+Trapped+Silt;
        public double Block=>Min(.93,(Trapped+.22*Organic+Silt)/9);
        public double Volume=>Site.Length*.26*.068;
        public double Flood=>Max(0,Water-Volume)/(Site.Length*1.48);
        public double Depth=>Min(.068,Water/(Site.Length*.26));
        public Exposure Read()=>new(Clamp(Film/(Site.Area*.001)+Flood*20,0,1),Flood,
            Clamp((Organic+Silt)*.06+StillHours/72.0+Depth*2,0,1),Damage,StillHours>=6);
    }

    public readonly Cell[] Cells;
    public readonly double[] Main, Suspended;
    public readonly SanitationRates Rates;
    public double RainMm {get;private set;}
    public int Hours {get;private set;}
    public double Supplied,Evaporated,Exported,Overflow,Consumed,Collected,Decayed,WashedOut;
    public double WaterError=>Supplied-Evaporated-Exported-Overflow-Main.Sum()-Cells.Sum(c=>c.Water+c.Pipe+c.Film);
    public double WasteError=>Consumed-Collected-Decayed-WashedOut-Suspended.Sum()-Cells.Sum(c=>c.Mass);
    public Sanitation(Frontage[] sites,int junctions,SanitationRates? rates=null)
    {
        Rates=rates??new();
        if(new[]{Rates.Capacity,Rates.LitterPerDay,Rates.GreywaterPerDay,Rates.OrganicDecay,Rates.Drying}
            .Any(x=>!double.IsFinite(x)||x<0)||junctions<1||sites.Any(s=>s.Area<=0||s.Length<=0||
            s.Junction<0||s.Junction>=junctions||s.Slope<=0||s.Stock<0||s.Activity<0))
            throw new ArgumentOutOfRangeException();
        Cells=sites.Select(s=>new Cell(s)).ToArray();
        Main=new double[junctions];
        Suspended=new double[junctions];
        foreach(var c in Cells.Where(c=>c.Site.Care==Service.Abandoned)){
            // Legacy refuse, charged once to the opening stock.
            double legacy=Min(7,c.Reserve);
            c.Reserve-=legacy;Consumed+=legacy;
            c.Plastic=legacy*.6;c.Organic=legacy*.3;c.Silt=legacy*.1;
        }
    }
    public double Capacity(Cell c)=>Rates.Capacity*Sqrt(c.Site.Slope/.0022)*Pow(1-c.Block,2);
    public void Clean(int i,double fraction=1)
    {
        if(!double.IsFinite(fraction)||fraction<0||fraction>1)throw new ArgumentOutOfRangeException();
        var c=Cells[i];
        Collected+=fraction*c.Mass;
        c.Organic*=1-fraction;c.Plastic*=1-fraction;c.Trapped*=1-fraction;c.Silt*=1-fraction;
    }

    public void Step(double rainMm,double wind=0)
    {
        if(!double.IsFinite(rainMm)||rainMm<0||!double.IsFinite(wind))throw new ArgumentOutOfRangeException();
        RainMm=rainMm;
        for(int i=0;i<Cells.Length;i++){
            var c=Cells[i];var s=c.Site;
            double use=s.Care==Service.Abandoned?0:s.Activity;
            double addition=Min(c.Reserve,use*Rates.LitterPerDay/24);
            Consumed+=addition;c.Reserve-=addition;
            c.Organic+=addition*.42;c.Plastic+=addition*.53;c.Silt+=addition*.05;
            double decay=c.Organic*(1-Exp(-Rates.OrganicDecay/24));
            c.Organic-=decay;Decayed+=decay;
            double entrained=c.Plastic*Min(.8,.012+.004*Abs(wind)+rainMm*.013);
            double drift=c.Street<0?0:entrained*Min(.21,.12*Abs(wind));
            if(drift>0)Cells[c.Street].Trapped+=drift;
            c.Plastic-=entrained;c.Trapped+=entrained-drift;
            if(s.Care==Service.Maintained && Hours%24==23)Clean(i,.88);

            double rainfall=rainMm*.001*s.Area;
            double grey=use*Rates.GreywaterPerDay/24;
            Supplied+=rainfall+grey;
            double retained=Min(rainfall*.18,Max(0,s.Area*.001-c.Film));
            c.Film+=retained;
            c.Water+=rainfall-retained+grey;
            double dry=rainMm>0?0:Min(c.Film,Rates.Drying);
            Evaporated+=dry;c.Film-=dry;
            double loss=Min(c.Water,rainMm>0?0:.00025*s.Length);
            c.Water-=loss;Evaporated+=loss;

            // A shallow low-flow pocket remains behind the sill. A full
            // lateral throttles its inlet until the next collector transfer.
            double send=Min(Max(0,c.Water-.009*s.Length),Min(Capacity(c),Max(0,4-c.Pipe)));
            c.Discharge=send;c.Water-=send;c.Pipe+=send;
            double transfer=Min(c.Pipe,Min(3.9,Max(0,16-Main[s.Junction])));
            c.Pipe-=transfer;Main[s.Junction]+=transfer;
            double flushed=c.Trapped*Min(.4,send*Min(rainMm,50)*.002);
            c.Trapped-=flushed;
            Suspended[s.Junction]+=flushed;
            double spill=Max(0,c.Water-c.Volume-s.Length*1.48*.14);
            c.Water-=spill;Overflow+=spill; c.PeakFlood=Max(c.PeakFlood,c.Flood);
            c.StillHours=c.Water>.002&&send<.001?c.StillHours+1:0;
            c.Damage=Min(1,c.Damage+(c.Block+c.Flood*5+c.Read().Wetness*.1)/8760);
        }
        // Route in increasing X, allowing through-flow within the hour.
        for(int i=0;i<Main.Length;i++){
            double q=Min(14/(1+Suspended[i]*.35),Main[i]);
            if(i+1<Main.Length){q=Min(q,Max(0,16-Main[i+1]));Main[i+1]+=q;}
            else Exported+=q;
            double solids=Main[i]>0?Suspended[i]*(q/Main[i]):0;
            Suspended[i]-=solids;
            if(i+1<Main.Length)Suspended[i+1]+=solids;
            else WashedOut+=solids;
            Main[i]-=q;
        }
        Hours++;
    }
}
