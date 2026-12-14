"""Render the Act I contract as an SVG plan. No third-party dependencies."""
import json
import sys
from pathlib import Path
from html import escape

root = Path(__file__).resolve().parents[1]
survey = json.loads((root/'geography/act1.json').read_text())
output = root/'docs/qa/riverbank/elevations.svg'
svg = ['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1440 1580" width="1440" height="1580">',
       '<title>Act I | Riverbank levels and access</title>',
       '<rect width="100%" height="100%" fill="#faf7ed"/>',
       '<g font-family="DejaVu Sans, sans-serif" fill="#193c40">']
add = svg.append
ink = '#193c40'
rust = '#b34427'

def label(x, z, content, size=14, fill=ink, anchor='middle', weight=600):
    add(f'<text x="{x:g}" y="{z:g}" font-size="{size}" text-anchor="{anchor}" fill="{fill}" font-weight="{weight}">{escape(content)}</text>')

def rect(x,z,w,d,fill,stroke="none"):
    add(f'<rect x="{10*x:g}" y="{10*z:g}" width="{10*w:g}" height="{10*d:g}" fill="{fill}" stroke="{stroke}"/>')

def path(points, color, width):
    pts = ' '.join(f'{10*x:g},{10*z:g}' for x,z in points)
    add(f'<polyline points="{pts}" fill="none" stroke="{color}" stroke-width="{width}" stroke-linejoin="round"/>')

label(56,58,'ACT I    /    KAMPUNG TEPI KALI',19,rust,'start')
label(56,112,'Riverbank levels and access',43,ink,'start')
label(1380,61,'ARKA & CITRA    •    P24–27',17,ink,'end')
label(1380,106,'Survey 01     /     Metres above the lower bank',18,ink,'end',400)
add('<g transform="translate(720 415)">')
for x,z,w,d,fill in [(-28,-25,56,52,'#e9c191'),(-56,27,112,14,'#e9c191'),
                     (-56,41,112,19,'#e0d6ac'),(-56,60,112,40,'#b3cfb2')]:
    rect(x,z,w,d,fill)
label(-660,-191,'+5.6 m',28,ink,'start')
label(-660,-161,'Upper streets',18,ink,'start')
label(-660,-136,'32 original sites',16,ink,'start',400)
label(-660,-112,'8 ridge plots',16,ink,'start',400)
label(423,-198,'N   /   −Z',16)
path([(416/10,-16),(42.3,-18),(43,-16),(42.3,-16.5),(41.6,-16)],ink,3)
rect(32.3,-11,10,.55,ink)
rect(42.3,-11,10,.55,'white',ink)
for i in range(3):
    label(323+i*100,-82,str(i*10)+' m',14)
for z,level,name in [(41,'+2.8','Mid'),(60,'0.0','Low')]:
    path([(-56,z),(56,z)],ink,3)
    label(-612,z*10+34,level,21)
    label(-612,z*10+56,name,15)
for z in (39,47.7,58.5,66.75,76):
    rect(-55,z-.78,110,1.56,'#fcf3da')
for x in (-25.16,-4.65,16.3):
    path([(x,24.6),(x,29.5)],rust,5)
for x,y,z in survey['exits'].values():
    rect(x-.57,z-.57,1.14,1.14,rust)
for p in survey['plots']:
    pts = p['polygon']
    poly = ' '.join(f'{10*x:g},{10*z:g}' for x,z in pts)
    name = p['id']
    is_new = name.startswith('ACT1-RB-')
    fill = '#fffaf0' if is_new else '#39585b'
    add(f'<polygon points="{poly}" fill="{fill}" stroke="{ink}"><title>{name}</title></polygon>')
    x,z = [sum(axis)*2.5 for axis in zip(*pts)]
    label(x,z+4,name[-2:] if is_new else name,16 if is_new else min(11,64/len(name)),ink if is_new else 'white')
    x,y,z = p['entrance']
    add(f'<circle cx="{10*x:g}" cy="{10*z:g}" r="3.7" fill="{rust}" stroke="white"/>')
for f in survey['stairs']:
    x,y,z = f['top']
    rect(x-f['width']/2,z,f['width'],6,ink)
    for i in range(2):
        for j in range(8):
            rect(x-.75,z+i*3.52+j*.31,1.5,.11,'white')
    label(x*10-16,z*10+33,f['id'],13,ink,'end')
for r in survey['ramps']:
    x,y,z = r[0]
    path([(40,z-1.6),(40,z),(52.8,z),(52.8,z+3),(40,z+3)],ink,15)
    label(462,z*10+20,'RAMP',12)
banks = {x:(a,b) for x,a,b in survey['banks'] if -56<=x<=56}
water = [*[(x,a) for x,(a,b) in banks.items()], *[(x,b) for x,(a,b) in reversed(list(banks.items()))]]
poly = ' '.join(f'{10*x:g},{10*z:g}' for x,z in water)
add(f'<polygon points="{poly}" fill="#377683" stroke="#235363" stroke-width="3"/>')
label(-92,856,'KALI   /   −1.4 m',20,'white')
for b in survey['bridges']:
    x,w = b['x'],b['width']
    a,end = banks[x]
    rect(x-w/2,a-.87,w,end-a+1.74,'#fff5d6',ink)
    label(10*x,981,b['id'].upper(),15)
add('</g>')
label(56,1470,'●   Entrance       ▪   Future link       01–28   ACT1-RB plots       S01–09   Stair pairs with landings',19,ink,'start')
label(56,1511,'Original sites in dark teal. Pale paths indicate public lanes. Background buildings and outer reaches omitted.',17,ink,'start',400)
label(56,1544,'The river continues 32 m beyond each side. Core levels are nominal. Use the survey for exact anchors.',17,ink,'start',400)
add('</g></svg>')
payload = '\n'.join(svg)+'\n'
if '--check' in sys.argv:
    assert output.read_text()==payload
else:
    output.write_text(payload)
