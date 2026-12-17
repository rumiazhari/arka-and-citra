"""Draw the door register from the same survey and live transforms as P03."""
import csv
from html import escape
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
QA = ROOT / "docs/qa/anc"
survey = json.loads((ROOT / "geography/act1.json").read_text())
with (QA / "act1-inventory.csv").open() as source:
    plots = list(csv.DictReader(source))
assert len({p["id"] for p in plots}) == 147

def xy(x, z):
    return round(780 + 13 * float(x)), round(134 + 13 * (float(z) - 27))

svg = ['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1560 1180" width="1560" height="1180">',
       '<rect width="100%" height="100%" fill="#faf5e9"/>',
       '<g font-family="DejaVu Sans, sans-serif" fill="#263b38">',
       '<text x="54" y="54" font-size="33" font-weight="bold">AnC   /   Act I    ·    From Jalan to the kali</text>',
       '<text x="56" y="93" font-size="19">115 sites   ·   Numbers identify entrances within each group. Stairways run downhill toward the river.</text>']

def polygon(vertices, fill):
    points = " ".join(f"{x},{z}" for x, z in vertices)
    svg.append(f'<polygon points="{points}" fill="{fill}"/>')

for start,end,tint in [(27,41,"#e9e4cb"),(41,60,"#e2d8b8"),(60,101,"#dac8a6")]:
    polygon([xy(x,z) for x,z in [(-56,start),(56,start),(56,end),(-56,end)]], tint)
for p in survey["plots"][32:]:
    polygon([xy(*v) for v in p["polygon"]], "#c2ae8b")
banks=[p for p in survey["banks"] if abs(p[0])<=56]
polygon([xy(x,z) for x,z,_ in banks]+[xy(x,z) for x,_,z in reversed(banks)],"#78aaa7")
for bridge in survey["bridges"]:
    x=bridge["x"]
    _,a,b=next(p for p in banks if p[0]==x)
    half=bridge["width"]/2
    polygon([xy(u,v) for u,v in [(x-half,a-1),(x+half,a-1),(x+half,b+1),(x-half,b+1)]],"#fbefce")
for s in survey["stairs"]:
    x,y=xy(s["top"][0],s["top"][2])
    for i in range(10):
        svg.append(f'<path d="M{x-10} {y+7*i}h20" stroke="#927951" stroke-width="4"/>')
    polygon([(x-11,y+68),(x+11,y+68),(x,y+80)],"#927951")

colors={"RB":"#774732","DI":"#30615a","Shop":"#994221","Kali":"#304763","Closed":"#626161"}
for p in plots:
    if p["area"]=="Original":
        continue
    x,z=xy(p["x_m"],p["z_m"])
    key=p["id"]
    group="Closed" if p["detail"]=="Closed" else "RB" if key.startswith("ACT") else "Kali" if key.startswith("Kali") else "DI" if p["use"]=="Residence" else "Shop"
    svg.append(f'<g transform="translate({x},{z})"><title>{escape(key+" · "+p["use"]+" · "+p["detail"])}</title>'
               f'<circle r="13" fill="{colors[group]}" stroke="#faf5e9"/>'
               f'<text text-anchor="middle" y="5" font-size="13" fill="white">{key[-2:]}</text></g>')
for i,(group,label) in enumerate(zip(colors,["RB  ·  River plots","DI  ·  Homes","DI  ·  Businesses","Kali  ·  Bank homes","RB  ·  Closed"])):
    x=75+i*300
    svg.append(f'<circle cx="{x}" cy="1140" r="11" fill="{colors[group]}"/><text x="{x+21}" y="1147" font-size="19">{label}</text>')
svg.append("</g></svg>")
(QA/"entrances.svg").write_text("\n".join(svg)+"\n")
