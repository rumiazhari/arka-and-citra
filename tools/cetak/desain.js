// Every printed or painted thing on the street, drawn from scratch as SVG.
// Names, slogans and numbers are invented; no brand, photo or real person.
const ukur=document.createElement('canvas').getContext('2d');
const F={anton:'Anton',bang:'Bangers',bebas:'Bebas Neue',slab:'Alfa Slab One',osw:'Oswald',rob:'Roboto Condensed',spidol:'Permanent Marker',paci:'Pacifico',lob:'Lobster',arc:'Archivo Black',mono:'Rubik Mono One',kuas:'Caveat Brush',tulis:'Kalam',teko:'Teko',stensil:'Black Ops One'};
let gid=0;
const esc=s=>String(s).replace(/&/g,'&amp;').replace(/</g,'&lt;');
// text fitted to a width; shadow = hard offset copy the way sign painters do it
function T(x,y,t,o={}){
  let {f='anton',s=60,c='#111',w=1e9,a='middle',st=null,sw=0,sh=null,sx=4,sy=4,b=400,k=0,r=0,ls=0,op=1}=o;
  ukur.font=`${b} ${s}px "${F[f]}"`;let m=ukur.measureText(t).width+ls*t.length;if(m>w)s*=w/m;
  const base=`font-family="${F[f]}" font-size="${s}" font-weight="${b}" text-anchor="${a}" letter-spacing="${ls}"`;
  const tr=`transform="translate(${x} ${y}) rotate(${r}) skewX(${k})"`;
  return `<g ${tr} opacity="${op}">`+(sh?`<text x="${sx}" y="${sy}" ${base} fill="${sh}" ${sw?`stroke="${sh}" stroke-width="${sw}" stroke-linejoin="round"`:''}>${esc(t)}</text>`:'')+
    (sw?`<text ${base} fill="none" stroke="${st}" stroke-width="${sw}" stroke-linejoin="round">${esc(t)}</text>`:'')+`<text ${base} fill="${c}">${esc(t)}</text></g>`;
}
const R=(x,y,w,h,c,r=0,e='')=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" fill="${c}" rx="${r}" ${e}/>`;
const C=(x,y,r,c,e='')=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${c}" ${e}/>`;
const P=(d,c,e='')=>`<path d="${d}" fill="${c}" ${e}/>`;
const L=(d,c,w,e='')=>`<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round" ${e}/>`;
const G=(x,y,s,q,r=0)=>`<g transform="translate(${x} ${y}) rotate(${r}) scale(${s})">${q}</g>`;
function grad(a,b,v=true){const i='g'+gid++;return [`<defs><linearGradient id="${i}" x1="0" y1="0" x2="${v?0:1}" y2="${v?1:0}"><stop offset="0" stop-color="${a}"/><stop offset="1" stop-color="${b}"/></linearGradient></defs>`,`url(#${i})`];}
function sinar(w,h,cx,cy,a,b,n=18){let s=R(0,0,w,h,a);const q=w+h;for(let i=0;i<n;i++){const t=i*2*Math.PI/n,u=t+Math.PI/n;s+=P(`M${cx} ${cy}L${cx+q*Math.cos(t)} ${cy+q*Math.sin(t)}L${cx+q*Math.cos(u)} ${cy+q*Math.sin(u)}Z`,b);}return s;}
const bintang=(x,y,r,q,n,c)=>{let d='';for(let i=0;i<n*2;i++){const a=i*Math.PI/n,z=i%2?q:r;d+=(i?'L':'M')+(x+z*Math.sin(a)).toFixed(1)+' '+(y-z*Math.cos(a)).toFixed(1);}return P(d+'Z',c);};

// ---- little pictures, about 100 units across, centred on 0,0
const I={
 mangkuk:c=>L('M-26 -30q-8 -12 2 -22M0 -32q-8 -14 2 -26M26 -30q-8 -12 2 -22','#fff',5)+P('M-46 -14q10 -16 46 -16t46 16z','#f2c14a')+L('M-34 -18q8 8 16 0t16 0 16 0 16 0','#d08a1c',4)+C(-14,-20,9,'#9b4a2a')+C(12,-22,9,'#9b4a2a')+P('M-50 -12h100q-4 48 -34 52h-32q-30 -4 -34 -52z',c||'#e8e4da')+L('M-44 6q44 16 88 0','#c4281f',6),
 nasi:()=>P('M-52 18a52 18 0 0 0 104 0z','#efece2')+P('M-34 14q4 -40 34 -40t34 40z','#fffdf5')+P('M-52 18a52 10 0 0 1 104 0z','#dcd7c8')+P('M-30 4q6 -30 30 -30t30 30q-30 10 -60 0z','#fffdf5')+C(32,0,11,'#e9b63a')+P('M-40 4q-10 -16 6 -24q14 10 -6 24z','#3f8a3a')+C(20,-16,8,'#b5301f'),
 kopi:()=>P('M-24 -34h48l-6 72h-36z','#e9e3d3')+P('M-22 -16h44l-4 52h-36z','#4a2410')+P('M-22 -16h44l-1 10h-42z','#a8713f')+L('M24 -20q24 2 16 24q-4 12 -20 10','#e9e3d3',6)+L('M-8 -42q-8 -12 2 -20M8 -42q-8 -12 2 -20','#fff',5),
 gunting:()=>L('M-36 -40L22 26M36 -40L-22 26','#dfe5ea',9)+C(-28,34,13,'none','stroke="#c4281f" stroke-width="8"')+C(28,34,13,'none','stroke="#c4281f" stroke-width="8"')+C(0,0,4,'#333'),
 beras:()=>P('M-34 -34q34 -14 68 0l8 74q-42 14 -84 0z','#f0ead8')+P('M-34 -34q34 -14 68 0l2 12q-36 -10 -72 0z','#c9b98d')+P('M0 -8q18 16 0 40q-18 -24 0 -40z','#4f8b35')+L('M0 -6v40','#e7d469',4),
 cuci:()=>R(-38,-46,76,92,'#eef2f4',8)+R(-38,-46,76,18,'#b9c6cf',8)+C(0,8,27,'#6b7f8c')+C(0,8,21,'#7fc4e8')+L('M-18 10q9 -10 18 0t18 0','#fff',5)+C(-26,-37,4,'#d33')+C(-14,-37,4,'#3a6'),
 jahit:()=>P('M-48 26h96v14h-96z','#5a3a20')+P('M-40 26v-52h66q18 0 18 18v34h-16v-26h-44v26z','#1c1c20')+L('M-32 -26v52','#d9b45a',3)+C(38,-12,11,'#d9b45a')+R(-34,-38,10,14,'#c4281f',2)+L('M-29 -4v30','#ddd',4),
 motor:()=>C(-32,24,17,'none','stroke="#222" stroke-width="8"')+C(34,24,17,'none','stroke="#222" stroke-width="8"')+P('M-44 0q14 -16 30 -10h26l16 -22 8 4 -4 14 14 26 -10 2 -12 -18 -10 18h-34q-8 -14 -24 -14z','#c4281f')+P('M-46 -8h34l-4 -8h-24z','#26221f')+L('M22 -34l14 -4','#222',6),
 hp:()=>R(-24,-46,48,92,'#1b1f28',9)+R(-19,-37,38,70,'#4db3e6',2)+C(0,40,3.5,'#99a')+P('M-10 -8l22 -14 -6 14h10l-22 18 6 -16z','#ffe14a'),
 galon:()=>P('M-12 -46h24v12q22 6 22 20v46q0 10 -10 10h-48q-10 0 -10 -10v-46q0 -14 22 -20z','#58aee0')+R(-14,-50,28,8,'#e9f4fb',3)+L('M-32 -4h64M-32 14h64','#9fd6f5',5)+P('M-24 -12q-4 30 0 46','none','stroke="#cdeafb" stroke-width="5"'),
 kue:()=>P('M-46 0h92l-8 38h-76z','#e58aa8')+P('M-46 0q46 -30 92 0z','#fff3dc')+[-28,0,28].map(x=>C(x,-16,8,'#c4281f')).join('')+L('M-40 14h80','#fff3dc',6),
 warung:()=>P('M-46 -30h92l8 24h-108z','#c4281f')+[-1,1].map(i=>P(`M${i*24-10} -30h20l3 24h-26z`,'#fff')).join('')+R(-44,-6,88,44,'#ecd9ae')+R(-34,2,30,20,'#5aa0c8')+R(8,2,26,36,'#7a4a28'),
 kunci:()=>G(0,0,1,P('M-40 28l44 -44q-6 -22 16 -28l-8 18 12 10 18 -8q-4 22 -28 18l-44 44q-14 2 -10 -10z','#cfd6db'),0),
 obat:()=>R(-14,-40,28,80,'#1c8a4c')+R(-40,-14,80,28,'#1c8a4c'),
 buku:()=>P('M0 -26q-22 -12 -46 -4v58q24 -8 46 4q22 -12 46 -4v-58q-24 -8 -46 4z','#fffaf0')+L('M0 -26v58M-36 -18q14 -4 28 2M-36 -4q14 -4 28 2M36 -18q-14 -4 -28 2M36 -4q-14 -4 -28 2','#45617a',4),
 kubah:()=>P('M-40 34v-22q0 -10 8 -12q0 -24 32 -44q32 20 32 44q8 2 8 12v22z','#2d8a5a')+C(0,-52,5,'#e9c84a')+P('M-10 34v-16q10 -14 20 0v16z','#fff'),
 badut:()=>C(0,2,34,'#ffe0c2')+C(-34,-10,16,'#e23b2a')+C(34,-10,16,'#2d7dd2')+C(-22,-24,13,'#f4b81e')+C(22,-24,13,'#3aa655')+P('M-16 -34l16 -30 16 30z','#8a3ac0')+C(0,-64,6,'#fff')+C(0,6,9,'#e2231a')+C(-13,-6,5,'#222')+C(13,-6,5,'#222')+L('M-18 18q18 18 36 0','#c0201a',6),
 kucing:()=>P('M-30 -20l-2 -28 20 14h24l20 -14 -2 28q8 34 -30 38q-38 -4 -30 -38z','#c9812f')+C(-13,-6,5,'#1c1c1c')+C(13,-6,5,'#1c1c1c')+P('M-5 4h10l-5 6z','#7a2f2a')+L('M-20 6l-22 -4M-20 12l-22 4M20 6l22 -4M20 12l22 4','#3a2412',2.5)+L('M-14 -26v-10M0 -28v-10M14 -26v-10','#8a4f16',5),
 anjing:()=>P('M-24 -30q24 -14 48 0l20 -6 -2 34q-10 6 -16 -2q0 34 -26 42q-26 -8 -26 -42q-6 8 -16 2l-2 -34z','#3b2a1f')+C(-11,-8,5,'#fff')+C(11,-8,5,'#fff')+C(-11,-7,2.5,'#c00')+C(11,-7,2.5,'#c00')+P('M-9 6h18l-9 9z','#111')+P('M-18 20h36l-6 14h-24z','#fff')+L('M-10 20v8M0 20v8M10 20v8','#3b2a1f',2.5),
 kok:()=>P('M-16 6l-22 -46q38 -16 76 0l-22 46z','#fbfbf6')+L('M-10 4l-14 -44M0 4v-50M10 4l14 -44M-26 -14q26 -8 52 0','#b9c2c8',3)+P('M-17 4h34q0 26 -17 28q-17 -2 -17 -28z','#d43a2a'),
 mik:()=>C(0,-24,20,'#c9ced4')+L('M-16 -30h32M-18 -20h36M-8 -42v36M8 -42v36','#6d757c',2.5)+P('M-13 -6h26l-7 54h-12z','#1a1a1f'),
 tinja:()=>R(-50,-20,60,40,'#e2a21a',6)+P('M12 -20h22l14 18v22h-36z','#c4281f')+P('M18 -14h13l9 13h-22z','#bfe3f3')+C(-32,24,10,'#1c1c1c')+C(30,24,10,'#1c1c1c')+L('M-50 0h-8q-6 16 4 24','#222',6),
 rumah:()=>P('M-46 0l46 -40 46 40z','#c4281f')+R(-34,0,68,40,'#f4ead2')+R(-8,12,18,28,'#5a3a20')+R(-28,8,14,14,'#5aa0c8'),
 api:()=>P('M0 -48q34 34 26 62q-6 26 -26 28q-20 -2 -26 -28q-4 -18 10 -30q2 14 10 14q12 -14 6 -46z','#e2451a')+P('M0 -6q16 18 12 32q-4 14 -12 14q-8 0 -12 -14q-2 -12 12 -32z','#ffc83a'),
 bus:()=>R(-44,-34,88,60,'#1e9a4a',8)+R(-36,-26,72,24,'#cfeaf5',3)+C(-24,28,9,'#222')+C(24,28,9,'#222'),
};
function wajah(x,y,s,o){ // a made-up candidate, drawn flat
  const {kulit='#c98f63',peci=true,jilbab=null,baju='#f4f4f0',kumis=false}=o;
  return G(x,y,s,P('M-70 120q4 -52 44 -60h52q40 8 44 60z',baju)+P('M-14 40h28v30q-14 12 -28 0z',kulit)+
   (jilbab?P('M-46 0q0 -56 46 -56t46 56q4 40 24 78q-70 34 -140 0q20 -38 24 -78z',jilbab):'')+P('M-32 -8q0 -40 32 -40t32 40q0 44 -32 56q-32 -12 -32 -56z',kulit)+
   (jilbab?'':peci?P('M-36 -20q-2 -34 6 -40q30 -10 60 0q8 6 6 40q-36 -12 -72 0z','#17171b'):P('M-35 -12q-4 -44 35 -46q39 2 35 46q-10 -22 -35 -24q-25 2 -35 24z','#1c1614'))+
   L('M-22 -10q8 -6 15 0M7 -10q8 -6 15 0','#2a1a12',4)+C(-14,-1,3.6,'#1a1210')+C(14,-1,3.6,'#1a1210')+L('M0 0l-4 14h8','#8f5a38',3)+(kumis?P('M-15 21q15 -10 30 0q-15 0 -30 0z','#1c1614'):'')+L('M-13 26q13 11 26 0','#8a2f28',4));
}

const D=[];const add=(id,w,h,svg,x={})=>D.push({id,w,h,svg,...x});

// ===== shop fronts ==========================================================
// style 0 printed banner, 1 enamel hand lettering, 2 light box
const o1=c=>{const n=parseInt(c.slice(1).padEnd(6,c.slice(1)),16);return (n>>16)*.3+(n>>8&255)*.59+(n&255)*.11<110;};
function papan(use,nama,sub,ic,gaya,a,b,c2='#fff',f='anton'){
  const w=768,h=192;let s='';const [g,u]=grad(a,b,gaya!=1);
  const pic=G(96,100,1.42,I[ic]());
  if(gaya==0)s=g+R(0,0,w,h,u)+P(`M0 ${h}L0 ${h-26}Q${w*.4} ${h-62} ${w} ${h-14}V${h}Z`,c2=='#fff'?'#ffd21f':c2)+C(96,96,82,'#fff','opacity=".93"')+pic+T(474,104,nama,{f,s:104,c:'#fff',w:540,sh:'#000a',sw:9,st:'#0006'})+T(474,154,sub,{f:'osw',s:36,b:600,c:'#fff',w:540,sw:5,st:'#0008'});
  if(gaya==1)s=R(0,0,w,h,a)+R(12,12,w-24,h-24,'none',4,`stroke="${b}" stroke-width="5"`)+T(w/2,112,nama,{f,s:104,c:c2,w:690,sh:o1(c2)?'#fffbe6':b,sx:5,sy:5})+L(`M70 134h${w-140}`,b,4)+T(w/2,170,sub,{f:'kuas',s:36,c:c2,w:660});
  if(gaya==2)s=g+R(0,0,w,h,u)+R(0,0,w,h,'none',0,'stroke="#c9ccd0" stroke-width="16"')+pic+T(470,118,nama,{f,s:112,c:c2,w:540})+T(470,162,sub,{f:'rob',s:33,b:700,c:c2,w:530});
  add(`papan${use}.${D.filter(d=>d.id.startsWith('papan'+use+'.')).length}`,w,h,s);
}
papan(1,'WARTEG MBAK SRI','Ramesan • Telor Balado • Orek • Es Teh','nasi',0,'#1f6fc4','#0c3f86');
papan(1,'WARTEG BAHARI JAYA','sedia nasi rames, kopi, mie rebus','nasi',1,'#1c6aa8','#0b2f55','#fff4c8','lob');
papan(2,'CUCI MOTOR SALJU','Bersih • Kinclong • Semir Ban','motor',0,'#17a2b8','#0b4f7a');
papan(2,'STEAM MOTOR 3 PUTRA','buka 07.00 – 20.00','motor',1,'#e8c33a','#7a1f16','#1a1a1a','arc');
papan(3,'KOPI NONGKRONG','Kopi Hitam • Es Susu • Gorengan','kopi',2,'#2b1a10','#4a2a16','#ffd98a','paci');
papan(3,'ES TEH JUMBO SEGAR','teh • jeruk • kopi susu','kopi',0,'#4aa02c','#12632a');
papan(4,'PANGKAS RAPI','Dewasa • Anak • Cukur Jenggot','gunting',1,'#f3efe2','#b3231b','#1d3f8f','slab');
papan(4,'BARBER MAS DODO','potong • keramas • pijat','gunting',2,'#16181d','#2a2f3a','#fff');
papan(5,'TOKO BERAS SUMBER PADI','Pulen • Pera • Ketan • Eceran & Karungan','beras',0,'#2f8f3a','#0f5a26');
papan(5,'BERAS & SEMBAKO H. MAMAN','timbangan pas, insya Allah berkah','beras',1,'#efe2b6','#3a6b2a','#7a1c14','slab');
papan(6,'LAUNDRY KILOAN','Cuci • Kering • Setrika  /kg','cuci',0,'#e0559a','#7d2c94');
papan(6,'CUCI KILOAN BU YANTI','antar jemput dalam RW','cuci',2,'#f4f8fb','#bfe2f2','#124a8c','lob');
papan(7,'PENJAHIT RAPIH','Permak Levis • Pasang Sleting • Seragam','jahit',1,'#2d4b78','#101d33','#ffe9a6','slab');
papan(7,'VERMAK LEVIS KILAT','potong celana ditunggu','jahit',0,'#ef7d1a','#a3300f');
papan(8,'MIE AYAM PAK KUMIS','Bakso • Pangsit • Ceker','mangkuk',0,'#d8261c','#8f120f');
papan(8,'MIE AYAM & BAKSO WONOGIRI','rasa asli gerobak','mangkuk',1,'#f1d23a','#a3180f','#b01810','bang');
papan(9,'BENGKEL MOTOR BAROKAH','Tambal Ban • Ganti Oli • Servis','kunci',0,'#30343c','#b3201a');
papan(9,'TAMBAL BAN  TUBLES','press • las • angin','kunci',1,'#c5241a','#3b0a07','#fff');
papan(10,'PULSA & TOKEN','Paket Data • Listrik • Servis HP','hp',2,'#ffd400','#ff9a00','#b3101a','arc');
papan(10,'RAFA CELL','aksesoris • kuota • top up','hp',0,'#7a1fa2','#27136b');
papan(11,'AIR ISI ULANG TIRTA','RO • UV • Antar Galon','galon',0,'#29a7df','#0a5fa5');
papan(11,'DEPOT AIR MINUM SEHAT','bawa galon sendiri lebih murah','galon',2,'#eaf7fd','#a9dcf4','#0c57a0');
papan(12,'KUE BASAH BU NINGSIH','Risol • Lemper • Dadar Gulung','kue',0,'#f07aa5','#b52c62');
papan(12,'JAJAN PASAR','terima pesanan snack box','kue',1,'#fbf0d6','#9c3f1d','#8a1f2c','lob');
papan(13,'WARUNG BU TEJO','Rokok • Mie • Gas • Galon','warung',0,'#d92b20','#8d1410');
papan(13,'WARUNG MADURA 24 JAM','buka terus, kecuali lupa','warung',1,'#1d7a4f','#083a24','#fff6cf','slab');
function resmi(id,atas,nama,sub,ic,a='#1f6b52',f='osw'){add(id,768,192,R(0,0,768,192,a)+R(10,10,748,172,'none',6,'stroke="#f3e7b8" stroke-width="5"')+C(98,96,66,'#f6f0da')+G(98,96,1.0,I[ic]())+T(470,58,atas,{f,b:500,s:32,c:'#f3e7b8',w:540})+T(470,122,nama,{f,b:700,s:66,c:'#fff',w:550})+T(470,162,sub,{f:'rob',s:27,c:'#e8f0e2',w:540}));}
resmi('papan14.0','SELAMAT DATANG DI','PASAR SORE KALI ANYAR','buka 15.00 sampai habis','warung','#a62a1b');
resmi('papan15.0','PEMERINTAH KOTA','KANTOR KELURAHAN KALI ANYAR','Senin – Jumat  07.30 – 16.00','rumah','#24456e');
resmi('papan16.0','MUSALA','AL-IKHLAS','luruskan dan rapatkan saf','kubah');
resmi('papan17.0','SEKOLAH DASAR','SD NEGERI KALI ANYAR 03','belajar • bermain • berbudi','buku','#8f2a20');
resmi('papan18.0','KALI ANYAR','POS RW','tamu 1 x 24 jam wajib lapor','rumah','#30543a');
resmi('papan19.0','DINAS KESEHATAN','PUSKESMAS PEMBANTU','ambil nomor antrean dahulu','obat','#e9efe9'.replace('e9efe9','2b7f86'));
resmi('papan20.0','SERBAGUNA','BALAI WARGA','rapat • posyandu • hajatan','rumah','#6a4a1f');
resmi('papan21.0','APOTEK','SEHAT WARGA','resep • obat bebas • cek tensi','obat','#17703f');
resmi('papan22.0','TAMAN BACA MASYARAKAT','RUMAH BACA','pinjam gratis, kembalikan ya','buku','#3b4f8a');

// ===== projecting blades ====================================================
function bilah(use,t,ic,a,c='#fff',g2){const w=192,h=384;const [g,u]=grad(a,g2||a);let s=g+R(0,0,w,h,u)+R(7,7,w-14,h-14,'none',4,`stroke="${c}" stroke-width="4"`)+C(96,92,68,'#fff')+G(96,96,1.12,I[ic]());
  const k=t.split(' ');const q=(h-176)/k.length;k.forEach((x,i)=>s+=T(96,176+q*i+q*.74,x,{s:Math.min(86,q*.9),c,w:166}));add(`bilah${use}`,w,h,s);}
bilah(1,'WARTEG BUKA','nasi','#1760a8');bilah(2,'CUCI MOTOR','motor','#0e7f97');bilah(3,'KOPI ES','kopi','#3a2012','#ffd98a');bilah(4,'POTONG RAMBUT','gunting','#f5f1e4','#b3231b');
bilah(5,'BERAS','beras','#257a35');bilah(6,'LAUNDRY 1 HARI','cuci','#a83a8f');bilah(7,'JAHIT PERMAK','jahit','#24406b','#ffe9a6');bilah(8,'MIE AYAM BAKSO','mangkuk','#c4211a','#ffe14a');
bilah(9,'TAMBAL BAN','kunci','#1d1f24','#ffd21f');bilah(10,'PULSA TOKEN','hp','#ffcf00','#b3101a');bilah(11,'ISI ULANG','galon','#1b8fd0');bilah(12,'KUE BASAH','kue','#c93a72');bilah(13,'WARUNG BUKA','warung','#b8221a','#fff4c0');bilah(21,'APOTEK','obat','#17703f');

// ===== billboards ===========================================================
add('reklame0',1024,480,sinar(1024,480,760,260,'#e2231a','#c4160f',22)+C(772,236,206,'#ffd21f')+G(772,262,3.7,I.mangkuk('#fff'))+T(300,150,'MI GULUNG',{f:'bang',s:150,c:'#fff',w:520,sh:'#5a0805',sx:8,sy:8})+T(300,280,'CAP KENDI',{f:'bang',s:150,c:'#ffe14a',w:520,sh:'#5a0805',sx:8,sy:8})+T(300,352,'Pedasnya nendang, dompetnya tenang',{f:'osw',b:600,s:44,c:'#fff',w:530})+R(70,388,460,62,'#ffe14a',31)+T(300,434,'ADA DI WARUNG TERDEKAT',{f:'arc',s:36,c:'#a3120c',w:420}));
{const [g,u]=grad('#0d3f8f','#29a7df');add('reklame1',1024,480,g+R(0,0,1024,480,u)+[0,1,2,3].map(i=>P(`M0 ${330+i*34}q128 -${50-i*6} 256 0t256 0 256 0 256 0V480H0Z`,['#1d7fc4','#2f9bd8','#57b8e8','#d9f1fb'][i])).join('')+G(196,214,3.7,I.galon())+T(640,150,'TIRTA JERNIH',{f:'arc',s:110,c:'#fff',w:620,sh:'#062a5e',sx:7,sy:7})+T(640,230,'air minum isi ulang keluarga Kali Anyar',{f:'osw',b:500,s:46,c:'#eaf8ff',w:600})+C(880,340,92,'#ffd21f')+T(880,330,'GRATIS',{f:'anton',s:54,c:'#b3101a'})+T(880,380,'antar 1 gang',{f:'rob',b:700,s:30,c:'#222'}));}
add('reklame2',1024,480,R(0,0,1024,480,'#f4efe0')+R(0,0,400,480,'#1f7a4c')+wajah(200,250,1.75,{jilbab:'#f2d25a',baju:'#e9e4d4'})+T(712,110,'AYO KE POSYANDU',{f:'arc',s:92,c:'#1f7a4c',w:560})+T(712,190,'Timbang • Ukur • Imunisasi',{f:'osw',b:600,s:50,c:'#333',w:560})+R(440,226,544,8,'#ffd21f')+T(712,300,'Rabu minggu pertama',{f:'osw',b:700,s:58,c:'#b3231b',w:540})+T(712,360,'Balai Warga • 08.00 – 11.00',{f:'rob',b:700,s:44,c:'#333',w:540})+R(440,398,544,54,'#1f7a4c',8)+T(712,437,'ANAK SEHAT, GANG RAMAI',{f:'arc',s:34,c:'#fff',w:500}));
add('reklame3',1024,480,sinar(1024,480,512,560,'#3b1670','#54228f',26)+T(512,120,'KREDIT MOTOR',{f:'anton',s:130,c:'#ffe14a',w:900,sh:'#1a0638',sx:7,sy:7})+G(250,300,3.3,I.motor())+T(720,250,'DP RINGAN',{f:'bang',s:110,c:'#fff',w:470})+T(720,330,'cicilan sepanjang gang',{f:'paci',s:52,c:'#ffd9f2',w:470})+R(470,372,500,70,'#e2231a',12)+T(720,424,'BACA DULU SEBELUM TEKEN',{f:'osw',b:700,s:42,c:'#fff',w:460}));

// ===== cloth banners ========================================================
function spanduk(i,t,sub,a,b,c='#fff',f='anton',ic){const w=1024,h=184;const [g,u]=grad(a,b,false);const x=ic?600:512,m=ic?800:960;add('spanduk'+i,w,h,g+R(0,0,w,h,u)+P(`M0 0H${w}V12H0ZM0 ${h}H${w}V${h-12}H0Z`,c=='#fff'?'#ffd21f':c)+(ic?C(100,92,70,'#fff')+G(100,94,1.15,I[ic]()):'')+T(x,102,t,{f,s:96,c,w:m,sw:o1(c)?10:8,st:o1(c)?'#fff6d8':'#0005',sh:o1(c)?'#fff6d8':'#0008'})+T(x,152,sub,{f:'osw',b:600,s:40,c,w:m}));}
spanduk(0,'DIKONTRAKKAN','2 petak • kamar mandi dalam • tanya Bu RT','#d8261c','#a81510','#fff','anton','rumah');
spanduk(1,'TERIMA KOS KARYAWAN','bulanan • parkir motor • bebas banjir (biasanya)','#1f5fb0','#123a75','#fff','osw','rumah');
spanduk(2,'KERJA BAKTI MINGGU PAGI','bawa sapu, cangkul, dan tetangga','#1f8a4a','#0e5a2d');
spanduk(3,'DIRGAHAYU KEMERDEKAAN','warga RW se-Kali Anyar','#c9201a','#f3efe6','#fff','slab');
spanduk(4,'NASI UDUK • LONTONG SAYUR','06.00 sampai ludes','#f0b51c','#e0701a','#7a120c','lob','nasi');
spanduk(5,'JUAL ES BATU KRISTAL','eceran • partai • antar','#28a3d8','#0d5a9c','#fff','bang');
spanduk(6,'KONVEKSI TERIMA JAHITAN','kaos • seragam • partai kecil boleh','#5a2a86','#8f3a7a','#fff','anton','jahit');
spanduk(7,'SELAMAT & SUKSES','khitanan massal Balai Warga','#f4d21c','#f4a01c','#1d6b3c','lob');
spanduk(8,'PENGAJIAN MALAM JUMAT','Musala Al-Ikhlas • ba’da Isya','#14603f','#0c3f2a','#ffe9a6','slab','kubah');
spanduk(9,'SEDOT WC MAMPET','langsung datang • tanpa bongkar','#ffd400','#ffb300','#161616','arc','tinja');

// ===== posters 256 x 368 ====================================================
let np=0;const poster=(svg)=>add('poster'+np++,256,368,svg);
poster(R(0,0,256,368,'#ffd21a')+R(0,0,256,96,'#141414')+T(128,72,'SEDOT WC',{s:74,c:'#ffd21a',w:236})+G(128,158,1.7,I.tinja())+T(128,270,'24 JAM',{s:64,c:'#c4160f',w:230})+T(128,300,'mampet • penuh • bau',{f:'rob',b:700,s:24,c:'#111',w:230})+R(14,316,228,40,'#c4160f',4)+T(128,346,'0800-0000-24',{f:'arc',s:28,c:'#fff',w:214}));
poster(sinar(256,368,128,170,'#ff7ab8','#ff9fcd',16)+T(128,60,'BADUT',{f:'bang',s:84,c:'#fff',w:230,sw:8,st:'#7a1fa2'})+T(128,98,'ULANG TAHUN',{f:'bang',s:40,c:'#ffe14a',w:220,sw:6,st:'#7a1fa2'})+G(128,204,1.75,I.badut())+T(128,318,'sulap • balon • lucu',{f:'kuas',s:30,c:'#4a106a',w:230})+T(128,350,'pesan: Kak Udin',{f:'osw',b:700,s:26,c:'#fff',w:220,sw:5,st:'#7a1fa2'}));
poster(R(0,0,256,368,'#e9efe8')+R(0,0,256,132,'#b3161a')+wajah(128,150,1.05,{peci:true,kumis:true,baju:'#fff'})+R(0,252,256,116,'#b3161a')+T(128,44,'COBLOS',{s:40,c:'#fff'})+C(212,46,34,'#fff')+T(212,64,'2',{s:52,c:'#b3161a'})+T(128,296,'H. SOLEH',{f:'arc',s:42,c:'#fff',w:230})+T(128,326,'CALON KETUA RW',{f:'osw',b:700,s:26,c:'#ffe14a',w:230})+T(128,354,'Selokan Lancar, Warga Bugar',{f:'rob',b:700,s:19,c:'#fff',w:236}));
poster(R(0,0,256,368,'#1d4f91')+R(0,0,256,20,'#ffd21f')+wajah(128,148,1.05,{jilbab:'#ffd21f',baju:'#1a3a6a'})+R(0,252,256,116,'#ffd21f')+C(212,60,34,'#ffd21f')+T(212,78,'1',{s:52,c:'#1d4f91'})+T(128,298,'BU RATMI',{f:'arc',s:44,c:'#1d4f91',w:230})+T(128,328,'CALON KETUA RW',{f:'osw',b:700,s:26,c:'#b3161a',w:230})+T(128,354,'Dapur Ngebul, Gang Akur',{f:'rob',b:700,s:20,c:'#1a1a1a',w:236}));
poster(R(0,0,256,368,'#fbf6e6')+R(8,8,240,352,'none',0,'stroke="#1d6b3c" stroke-width="4"')+T(128,58,'PENGUMUMAN',{f:'slab',s:34,c:'#b3231b',w:224})+T(128,92,'KERJA BAKTI',{f:'osw',b:700,s:38,c:'#1d6b3c',w:220})+['Hari   : Minggu','Jam    : 06.30','Tempat : sepanjang gang','Bawa   : sapu & karung'].map((t,i)=>T(24,140+i*32,t,{f:'tulis',s:22,c:'#222',a:'start',w:210})).join('')+T(128,288,'yang tidak datang',{f:'tulis',s:21,c:'#222',w:220})+T(128,314,'sediakan gorengan',{f:'tulis',s:24,c:'#b3231b',w:220})+T(188,348,'Ketua RT',{f:'kuas',s:22,c:'#1d3f8f'}));
poster(R(0,0,256,368,'#0f1230')+[...Array(26)].map((_,i)=>C((i*97)%256,(i*61)%210,1.5+i%3,'#ffe9a6')).join('')+T(128,58,'LAYAR TANCAP',{f:'bang',s:52,c:'#ffd21f',w:236})+P('M40 86h176v112h-176z','#f0ead8')+P('M128 104q34 6 30 36t-30 40q-26 -10 -30 -40t30 -36z','#3b2a5a')+C(116,140,6,'#c4281f')+C(140,140,6,'#c4281f')+L('M40 198v40M216 198v40','#7a6a4a',7)+T(128,272,'HANTU JEMURAN',{f:'arc',s:34,c:'#ff5a4a',w:236})+T(128,302,'malam minggu • lapangan RW',{f:'osw',b:500,s:23,c:'#fff',w:236})+T(128,350,'GRATIS',{s:40,c:'#ffd21f'}));
poster(sinar(256,368,128,190,'#1f9a5a','#1a8a4e',20)+T(128,54,'TURNAMEN',{f:'teko',b:700,s:62,c:'#ffe14a',w:236})+T(128,96,'BULU TANGKIS',{f:'teko',b:700,s:52,c:'#fff',w:236})+G(128,194,1.9,I.kok())+T(128,304,'ANTAR RT',{f:'arc',s:42,c:'#fff',w:230})+T(128,340,'hadiah: kambing + piala',{f:'osw',b:600,s:24,c:'#ffe14a',w:230}));
poster(sinar(256,368,128,150,'#7a0f3a','#94164a',18)+T(128,50,'GEBYAR DANGDUT',{f:'bang',s:48,c:'#ffe14a',w:240,sw:6,st:'#2a0414'})+G(128,150,1.9,I.mik(),14)+bintang(52,120,20,9,5,'#ffd21f')+bintang(204,196,16,7,5,'#ffd21f')+T(128,272,'OM IRAMA KALI',{f:'lob',s:44,c:'#fff',w:234})+T(128,312,'hajatan Pak Kardi',{f:'osw',b:600,s:27,c:'#ffd9e8',w:230})+T(128,350,'SABTU 20.00',{s:32,c:'#ffe14a'}));
poster(R(0,0,256,368,'#ffffff')+T(128,54,'DICARI',{f:'arc',s:56,c:'#c4160f',w:230})+R(38,72,180,150,'#d9e2dc')+G(128,160,1.5,I.kucing())+T(128,254,'si OYEN',{f:'spidol',s:38,c:'#111',w:220})+T(128,284,'ekor bengkok, galak',{f:'tulis',s:23,c:'#222',w:226})+T(128,312,'hilang dekat musala',{f:'tulis',s:23,c:'#222',w:226})+T(128,346,'imbalan nasi uduk',{f:'spidol',s:23,c:'#1d3f8f',w:226}));
poster(R(0,0,256,368,'#eaf6ff')+R(0,0,256,78,'#1d6fb8')+T(128,54,'LES PRIVAT',{f:'arc',s:42,c:'#fff',w:230})+G(128,134,1.25,I.buku())+['calistung','matematika SD–SMP','bahasa Inggris','mengaji Iqra'].map((t,i)=>T(38,214+i*28,'✓ '+t,{f:'rob',b:700,s:23,c:'#17344f',a:'start',w:206})).join('')+R(0,322,256,46,'#ffd21f')+T(128,354,'Kak Nisa, gang 4',{f:'osw',b:700,s:27,c:'#17344f',w:230}));
poster(R(0,0,256,368,'#f6e9c8')+T(128,62,'LOWONGAN',{f:'slab',s:42,c:'#a3180f',w:236})+T(128,104,'PENJAHIT OBRAS',{f:'osw',b:700,s:36,c:'#1c1c1c',w:230})+G(128,170,1.3,I.jahit())+T(128,252,'borongan, bisa langsung kerja',{f:'rob',b:700,s:21,c:'#222',w:232})+T(128,282,'makan siang ditanggung',{f:'tulis',s:23,c:'#222',w:226})+R(20,304,216,44,'#a3180f',4)+T(128,336,'datang saja',{f:'arc',s:27,c:'#fff',w:200}));
poster(sinar(256,368,128,170,'#ffd21f','#ffc400',18)+T(128,66,'PROMO',{f:'bang',s:80,c:'#c4160f',w:220,sw:7,st:'#fff'})+G(128,170,1.6,I.kopi())+T(128,280,'2 GELAS',{s:50,c:'#1d6b3c',w:220})+T(128,326,'10 RIBU',{s:44,c:'#c4160f',w:220})+T(128,352,'es kopi susu gang',{f:'kuas',s:26,c:'#222',w:220}));
poster(R(0,0,256,368,'#1c7a4a')+R(10,10,236,348,'none',0,'stroke="#ffe9a6" stroke-width="3"')+G(128,84,1.05,I.kubah())+T(128,166,'JUMAT BERKAH',{f:'slab',s:32,c:'#ffe9a6',w:224})+T(128,204,'nasi bungkus gratis',{f:'osw',b:600,s:26,c:'#fff',w:220})+T(128,238,'ba’da Jumatan',{f:'lob',s:28,c:'#fff',w:220})+['kotak amal di pintu','titip lauk ke Bu Haji'].map((t,i)=>T(128,284+i*30,t,{f:'tulis',s:22,c:'#e4f5e6',w:220})).join(''));
poster(R(0,0,256,368,'#fafafa')+R(0,0,256,70,'#c4160f')+T(128,50,'AWAS DBD!',{f:'arc',s:42,c:'#fff',w:236})+G(128,126,1,P('M-6 -20h12v40h-12z','#222')+L('M0 -10l-40 -24M0 0l-46 0M0 10l-38 28M0 -10l40 -24M0 0l46 0M0 10l38 28M0 -20v-20','#222',4)+P('M4 -16q40 -30 46 -6q-20 14 -46 10z','#9fb6c4')+P('M-4 -16q-40 -30 -46 -6q20 14 46 10z','#9fb6c4'))+C(128,126,60,'none','stroke="#c4160f" stroke-width="9"')+L('M86 84l84 84','#c4160f',9)+['KURAS bak mandi','TUTUP tempayan','KUBUR kaleng bekas'].map((t,i)=>T(128,230+i*36,t,{f:'osw',b:700,s:27,c:'#1c1c1c',w:226})).join('')+T(128,346,'Puskesmas Kali Anyar',{f:'rob',b:700,s:20,c:'#1d6b3c'}));
poster(R(0,0,256,368,'#2a2a2e')+T(128,72,'KREDIT',{s:74,c:'#fff',w:230})+T(128,122,'TANPA RIBET',{f:'osw',b:700,s:36,c:'#ffd21f',w:230})+R(28,142,200,110,'#3a8a4a',8)+C(128,197,36,'#2a6a38')+T(128,214,'Rp',{f:'arc',s:42,c:'#d9f2d0'})+T(128,292,'panci • kipas • kasur',{f:'rob',b:700,s:24,c:'#fff',w:230})+T(128,336,'cicil harian',{f:'lob',s:38,c:'#ffd21f',w:220}));
poster(R(0,0,256,368,'#f7f3ea')+R(0,0,256,368,'none',0,'stroke="#1d3f8f" stroke-width="14"')+T(128,76,'JADWAL RONDA',{f:'slab',s:30,c:'#1d3f8f',w:212})+['Senin','Selasa','Rabu','Kamis','Jumat','Sabtu','Minggu'].map((t,i)=>R(28,98+i*33,200,30,i%2?'#e4e0d2':'#d3dcec')+T(36,120+i*33,t,{f:'rob',b:700,s:20,c:'#222',a:'start'})+T(218,120+i*33,['Udin, Joko','Asep, Budi','Tono, Ali','Dedi, Rian','Hasan, Eko','Ujang, Rudi','bergilir'][i],{f:'tulis',s:18,c:'#333',a:'end'})).join('')+T(128,346,'telat = kopi',{f:'spidol',s:18,c:'#b3231b'}));

// ===== small notices 224 x 144 ==============================================
let nt=0;const nota=(svg)=>add('nota'+nt++,224,144,svg);
const kertas=(t,b,c='#fbf8ee',i='#1c1c1c',f='spidol')=>nota(R(0,0,224,144,c)+T(112,b?66:86,t,{f,s:50,c:i,w:204})+(b?T(112,112,b,{f,s:32,c:i,w:204}):''));
kertas('AWAS','ANJING GALAK','#ffd21f','#b3101a','arc');
kertas('DILARANG','BUANG SAMPAH','#c4160f','#fff','arc');
kertas('TERIMA KOS','putri • 1 kamar');
kertas('DIJUAL','tanpa perantara','#fff');
kertas('PELAN-PELAN','banyak anak kecil','#ffd21f','#111','osw');
kertas('MOTOR HARAP','DITUNTUN','#fff','#c4160f','arc');
kertas('PARKIR','jangan depan pintu');
kertas('AWAS','LISTRIK','#ffd21f','#111','arc');
kertas('TITIP PAKET','di warung depan','#fdf3a8','#1d3f8f');
kertas('GAS HABIS','besok datang','#fff','#111');
kertas('TUTUP','pulang kampung','#fdf3a8','#b3101a');
kertas('CCTV 24 JAM','(kadang nyala)','#1c1c1c','#fff','osw');
kertas('KENCING DI SINI','= PUSH UP','#fbf8ee','#b3101a');
nota(R(0,0,224,144,'#1f7a4c')+T(112,56,'TITIK KUMPUL',{f:'arc',s:30,c:'#fff',w:206})+G(112,100,.62,C(0,-30,10,'#fff')+P('M-14 -16h28v34h-28z','#fff')+L('M-60 0h26M60 0h-26','#fff',9)+L('M-44 -12l12 12-12 12M44 -12l-12 12 12 12','#fff',7)));
nota(R(0,0,224,144,'#1f7a4c')+T(76,62,'JALUR',{f:'arc',s:36,c:'#fff',w:130})+T(76,102,'EVAKUASI',{f:'arc',s:30,c:'#fff',w:132})+L('M154 72h50M184 46l24 26-24 26','#fff',13));
nota(R(0,0,224,144,'#1d4f91')+R(6,6,212,132,'none',4,'stroke="#fff" stroke-width="4"')+T(112,64,'TAMU WAJIB LAPOR',{f:'osw',b:700,s:40,c:'#fff',w:196})+T(112,108,'1 x 24 JAM',{f:'osw',b:700,s:38,c:'#ffd21f',w:196}));
nota(R(0,0,224,144,'#fff')+R(0,0,224,40,'#c4160f')+T(112,30,'REKENING LISTRIK',{f:'osw',b:700,s:24,c:'#fff',w:204})+[0,1,2,3].map(i=>R(14,54+i*20,120+((i*37)%60),7,'#9a9a96')).join('')+R(150,98,60,32,'#ffd21f'));
nota(R(0,0,224,144,'#e8efe0')+T(112,40,'BELI GABAH LAMA',{f:'osw',b:700,s:30,c:'#224',w:200})+T(112,82,'BESI • KARDUS • AKI',{f:'arc',s:24,c:'#a3180f',w:204})+T(112,120,'timbang di tempat',{f:'tulis',s:24,c:'#222',w:200}));

// ===== paint straight on the wall (transparent) =============================
let ns=0;const cat=(w,h,svg)=>add('cat'+ns++,w,h,svg,{alfa:1});
cat(352,112,T(176,86,'SEDOT WC',{f:'stensil',s:84,c:'#1d1d1f',w:340}));
cat(352,112,T(176,60,'DILARANG KENCING',{f:'stensil',s:48,c:'#b3161a',w:340})+T(176,102,'KECUALI ANJING',{f:'stensil',s:40,c:'#b3161a',w:300}));
cat(352,112,T(176,88,'DIJUAL',{f:'spidol',s:96,c:'#1d3f8f',w:330}));
cat(352,112,T(176,84,'ANAK GANG 7',{f:'bang',s:84,c:'#e23b2a',w:320,sw:12,st:'#f6e6b0',r:-3}));
cat(224,224,L('M112 200V70M60 110L112 40l52 70','#c9c2ae',20)+T(112,221,'POS RW',{f:'stensil',s:34,c:'#c9c2ae'}));
cat(352,112,T(150,82,'GANG BUNTU',{f:'stensil',s:66,c:'#efe7cf',w:280})+L('M306 60h34M328 46l14 14-14 14','#efe7cf',9));
cat(352,176,G(70,100,1,L('M0 -40q30 0 30 34t-30 34t-30 -34t30 -34M-12 -10v4M12 -10v4M-14 12q14 14 28 0','#2a5fb0',7))+T(230,80,'dedek',{f:'tulis',s:60,c:'#c4281f',r:-6})+T(226,140,'❤ mama',{f:'tulis',s:52,c:'#2a8a4a',r:4}));
cat(352,112,T(176,86,'FC KALI ANYAR',{f:'anton',s:78,c:'#1f8a4a',w:330,sw:7,st:'#f2efe2'}));

// ===== plates and digits ====================================================
add('platRT',288,176,R(0,0,288,176,'#1f6b4c',12)+R(8,8,272,160,'none',8,'stroke="#f6efcf" stroke-width="5"')+T(84,64,'RT',{f:'osw',b:700,s:48,c:'#ffe9a6'})+T(204,64,'RW',{f:'osw',b:700,s:48,c:'#ffe9a6'})+L('M144 26v124','#f6efcf',4));
add('platNo',192,128,R(0,0,192,128,'#1d3f78',10)+R(7,7,178,114,'none',7,'stroke="#fff" stroke-width="4"')+T(40,42,'No.',{f:'osw',b:600,s:26,c:'#fff'}));
'0123456789'.split('').forEach(d=>add('angka'+d,64,88,T(32,82,d,{f:'osw',b:700,s:92,c:'#fff'}),{alfa:1}));
add('jalan0',512,128,R(0,0,512,128,'#1c6b3e',8)+R(7,7,498,114,'none',6,'stroke="#fff" stroke-width="5"')+T(256,86,'Jl. KALI ANYAR RAYA',{f:'osw',b:700,s:62,c:'#fff',w:460}));
add('jalan1',512,128,R(0,0,512,128,'#1c6b3e',8)+R(7,7,498,114,'none',6,'stroke="#fff" stroke-width="5"')+T(256,86,'GANG MELATI',{f:'osw',b:700,s:66,c:'#fff',w:450}));
add('jalan2',512,128,R(0,0,512,128,'#1c6b3e',8)+R(7,7,498,114,'none',6,'stroke="#fff" stroke-width="5"')+T(256,86,'GANG KENARI',{f:'osw',b:700,s:66,c:'#fff',w:450}));
add('jalan3',512,128,R(0,0,512,128,'#1c6b3e',8)+R(7,7,498,114,'none',6,'stroke="#fff" stroke-width="5"')+T(256,86,'GANG SAWO',{f:'osw',b:700,s:66,c:'#fff',w:450}));
add('rambu0',192,192,C(96,96,92,'#c4160f')+C(96,96,70,'#fff')+T(96,136,'P',{f:'arc',s:112,c:'#161616'})+L('M44 44l104 104','#c4160f',17),{alfa:1});
add('rambu1',192,192,P('M96 6L186 96L96 186L6 96Z','#f4c31c')+P('M96 18L174 96L96 174L18 96Z','none','stroke="#161616" stroke-width="6"')+C(96,62,13,'#161616')+L('M96 78v36M96 88l-24 14M96 88l24 14M96 114l-18 34M96 114l20 32','#161616',10),{alfa:1});
add('rambu2',192,192,R(8,8,176,176,'#1d5fb0',14)+T(96,142,'P',{f:'arc',s:128,c:'#fff'}),{alfa:1});
add('menu',256,320,R(0,0,256,320,'#22332b',4)+R(0,0,256,320,'none',4,'stroke="#8a5f34" stroke-width="16"')+T(128,58,'MENU',{f:'kuas',s:48,c:'#ffe9a6'})+['nasi rames  12','telor dadar  5','mie rebus   8','es teh      4','kopi        4','gorengan    1'].map((t,i)=>T(32,98+i*35,t,{f:'tulis',s:26,c:'#f3f1e6',a:'start',w:196})).join(''));
add('harga',256,192,R(0,0,256,192,'#ff5a1f')+bintang(128,96,140,112,18,'#ffe14a')+T(128,66,'MULAI',{f:'arc',s:30,c:'#1a1a1a'})+T(128,140,'5.000',{f:'anton',s:70,c:'#c4160f',w:200}));

// ===== washing (transparent; hangs from its top edge) =======================
const bj=(id,w,h,svg)=>add('kain.'+id,w,h,svg,{alfa:1});
const lipat=(w,h)=>[...Array(5)].map((_,i)=>L(`M${w*(.2+.15*i)} ${h*.12}q${i%2?6:-6} ${h*.4} ${i%2?-4:5} ${h*.8}`,i%2?'#0000001e':'#ffffff22',5)).join('');
function kaos(id,c,k,deko='',lengan){const w=256,h=272;const d='M76 14Q128 44 180 14L250 58L222 116L192 100V262H64V100L34 116L6 58Z';const i='c'+gid++;bj(id,w,h,`<defs><clipPath id="${i}"><path d="${d}"/></clipPath></defs><g clip-path="url(#${i})">${R(0,0,w,h,c)}${deko}${lengan?P('M6 58L76 14L64 100L34 116ZM250 58L180 14L192 100L222 116Z',lengan):''}${lipat(w,h)}${L('M64 100V262M192 100V262','#00000030',4)}${L('M64 254H192','#00000028',3)}</g>${L('M76 14Q128 44 180 14',k,10)}`);}
kaos('kaosMerah','#c4302a','#7c1814',T(128,170,'07',{f:'anton',s:92,c:'#fff'}));
kaos('kaosGaris','#e9e4d4','#24406b',[0,1,2,3,4,5,6].map(i=>R(0,70+i*28,256,13,'#24406b')).join(''));
kaos('kaosHijau','#2f7a4c','#17452a',T(128,150,'KALI ANYAR',{f:'anton',s:36,c:'#ffe9a6',w:112})+T(128,178,'warga asli',{f:'kuas',s:26,c:'#fff',w:110}),'#ffe9a6');
kaos('kaosPutih','#e6e2d8','#b9b4a6',T(128,160,'KERJA BAKTI',{f:'osw',b:700,s:30,c:'#1d6b3c',w:112}));
kaos('kaosHitam','#2a2a30','#111',G(128,152,.9,bintang(0,0,48,20,5,'#d9a41c')));
{const [g,u]=grad('#f0a030','#c23a5a');kaos('kaosSenja','#e07040','#7c1814',g+R(0,0,256,272,u));}
function kemeja(id,c,g,pola=''){const w=256,h=280;const d='M84 8L128 26L172 8L250 62L226 128L194 108V272H62V108L30 128L6 62Z';const i='c'+gid++;bj(id,w,h,`<defs><clipPath id="${i}"><path d="${d}"/></clipPath></defs><g clip-path="url(#${i})">${R(0,0,w,h,c)}${pola}${lipat(w,h)}${R(121,26,14,250,g,0,'opacity=".55"')}</g>${[60,100,140,180,220].map(y=>C(128,y,4,'#f2efe4')).join('')}${P('M84 8L128 40L104 58L78 14ZM172 8L128 40L152 58L178 14Z',g)}${R(146,96,36,40,g,3,'opacity=".6"')}`);}
kemeja('sekolah','#e8e6de','#cfccc0');
const kotak=(a,b,n=9)=>[...Array(n)].map((_,i)=>R(0,i*32+6,256,9,a,0,'opacity=".7"')+R(i*32+6,0,9,288,b,0,'opacity=".7"')).join('');
kemeja('kotak','#b8443a','#7c241e',kotak('#2a1a1a','#f0d9b0'));
kemeja('batikCoklat','#7a4a24','#3c200e',[...Array(48)].map((_,i)=>{const x=(i%6)*48+((i/6|0)%2)*24,y=(i/6|0)*36+8;return [0,1,2,3].map(k=>G(x,y,1,P('M0 0q9 -12 0 -20q-9 8 0 20z','#e3bf78'),k*90)).join('')+C(x,y,3.4,'#1c0e06');}).join(''));
kemeja('koko','#5f93a8','#3f6c80',L('M112 40V200M144 40V200','#e9e2c8',4,'stroke-dasharray="6 7"'));
function celana(id,c,g,h=300){bj(id,192,h,P(`M22 8H170L186 ${h-8}H108L96 116L84 ${h-8}H6Z`,c)+R(22,8,148,20,g)+L(`M96 28V112M40 34q-6 34 -22 40M152 34q6 34 22 40`,g,4)+L(`M48 60L36 ${h-20}M146 60L158 ${h-20}`,'#ffffff20',7)+L(`M8 ${h-20}H86M106 ${h-20}H184`,g,3));}
celana('jeans','#3a567e','#22364f');celana('celanaSD','#b3231f','#6f110f',178);celana('celanaCoklat','#8a7450','#5a4a30');celana('kolor','#2f8a7a','#185046',160);
bj('sarung',288,320,(()=>{let s=R(4,4,280,312,'#5a1f2e');for(let i=0;i<6;i++)s+=R(4,14+i*54,280,20,'#d9b45a',0,'opacity=".55"')+R(4,24+i*54,280,4,'#f4e6c0');for(let i=0;i<6;i++)s+=R(16+i*48,4,18,312,'#2b5a4a',0,'opacity=".6"')+R(24+i*48,4,3,312,'#f4e6c0',0,'opacity=".8"');return s+R(110,4,66,312,'#2a0c16',0,'opacity=".5"')+lipat(288,320);})());
bj('sarungBiru',288,320,(()=>{let s=R(4,4,280,312,'#23467c');for(let i=0;i<8;i++)s+=R(4,10+i*40,280,12,'#e6e0cc',0,'opacity=".5"')+R(12+i*36,4,11,312,'#101f3a',0,'opacity=".6"');return s+lipat(288,320);})());
bj('handuk',192,320,R(4,4,184,312,'#4f9aa0')+[40,56,250,266].map(y=>R(4,y,184,8,'#e6ecdf')).join('')+L([...Array(23)].map((_,i)=>`M${10+i*8} 306v12`).join(''),'#4f9aa0',3)+lipat(192,320));
bj('handukJingga',192,300,R(4,4,184,292,'#d9702e')+[0,1,2,3,4,5].map(i=>bintang(34+(i%2)*110,54+(i/2|0)*92,26,10,6,'#f6d79a')).join('')+lipat(192,300));
bj('seprai',416,320,R(4,4,408,312,'#d9c7d2')+[...Array(35)].map((_,i)=>{const x=(i%7)*62+((i/7|0)%2)*31+16,y=(i/7|0)*64+30;return [0,1,2,3,4].map(k=>C(x+13*Math.cos(k*1.257),y+13*Math.sin(k*1.257),9,i%3?'#b0476a':'#4a6fa8')).join('')+C(x,y,7,'#e8c84a')+P(`M${x+18} ${y+16}q18 0 20 16q-18 2 -20 -16z`,'#4f8a4a');}).join('')+lipat(416,320));
bj('jilbab',256,240,P('M8 6H248L236 226Q128 250 20 226Z','#8a3f6a')+L('M20 216Q128 240 236 216','#e8c0d2',5)+lipat(256,240));
bj('daster',256,336,(()=>{const d='M92 8q36 40 72 0l22 8q34 24 42 62l-44 14l36 236H36L72 92L28 78q8 -38 42 -62z';const i='c'+gid++;return `<defs><clipPath id="${i}"><path d="${d}"/></clipPath></defs><g clip-path="url(#${i})">${R(0,0,256,336,'#d98a2a')}${[...Array(42)].map((_,k)=>{const x=(k%6)*48+((k/6|0)%2)*24,y=(k/6|0)*50+20;return P(`M${x} ${y}q14 -18 0 -30q-14 12 0 30zM${x} ${y}q18 14 30 0q-12 -14 -30 0zM${x} ${y}q-18 14 -30 0q12 -14 30 0z`,'#5a1f1a')+C(x,y,4,'#ffe9a6');}).join('')}${lipat(256,336)}</g>`+L('M92 8q36 40 72 0','#5a1f1a',8);})());
bj('rok',224,280,P('M58 8H166L214 270H10Z','#7a2024')+[0,1,2,3,4].map(i=>L(`M${70+i*21} 26L${36+i*38} 268`,'#4c0f13',4)).join('')+R(58,8,108,18,'#4c0f13'));
bj('jaket',256,272,P('M80 12h96l74 54l-26 176l-30 -4l4 -104v128H58V134l4 104l-30 4L6 66Z','#34506a')+P('M80 12h96l-20 34h-56z','#d9a441')+L('M128 46v214','#e9e2c8',5)+R(70,158,44,40,'#28405a',4)+R(142,158,44,40,'#28405a',4)+L('M60 252h136','#d9a441',10));
bj('bayi',160,136,P('M50 8q30 20 60 0l42 28l-18 32l-22 -10v68H48V58L26 68L8 36Z','#f2c6d2')+C(80,84,17,'#fff')+C(73,80,2.6,'#333')+C(87,80,2.6,'#333')+L('M73 90q7 6 14 0','#333',3));
// fabric and film without a shape of their own
add('goni',256,256,R(0,0,256,256,'#b59563')+[...Array(32)].map((_,i)=>R(0,i*8,256,3,'#8f7044',0,'opacity=".5"')+R(i*8,0,3,256,'#d8bd8a',0,'opacity=".4"')).join('')+T(128,120,'BERAS',{f:'stensil',s:66,c:'#1f6b3c'})+T(128,170,'50 KG',{f:'stensil',s:50,c:'#a3231b'}));
