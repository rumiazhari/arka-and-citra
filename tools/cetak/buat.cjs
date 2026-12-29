// node tools/cetak/buat.cjs <folder with unpacked @fontsource/* packages> <out.png>
// Draws kali-cetak.png (atlas; stored as assets/kali-cetak.webp, quality 90) and assets/kali-cetak.json (where each piece sits).
const {chromium}=require('playwright');const fs=require('fs'),path=require('path');
const fonts=process.argv[2],akar=path.resolve(__dirname,'../..'),S=4096,H=4608;
(async()=>{
  const b=await chromium.launch();const p=await b.newPage({viewport:{width:S,height:H},deviceScaleFactor:1});
  let css='';const nama={anton:'Anton',bangers:'Bangers','bebas-neue':'Bebas Neue','alfa-slab-one':'Alfa Slab One',oswald:'Oswald','roboto-condensed':'Roboto Condensed','permanent-marker':'Permanent Marker',pacifico:'Pacifico',lobster:'Lobster','archivo-black':'Archivo Black','rubik-mono-one':'Rubik Mono One','caveat-brush':'Caveat Brush',kalam:'Kalam',teko:'Teko','black-ops-one':'Black Ops One'};
  for(const [d,n] of Object.entries(nama))for(const w of [400,500,600,700]){const f=path.join(fonts,d,'files',`${d}-latin-${w}-normal.woff2`);if(fs.existsSync(f))css+=`@font-face{font-family:"${n}";font-weight:${w};src:url(data:font/woff2;base64,${fs.readFileSync(f).toString('base64')})}`;}
  await p.setContent(`<style>${css}*{margin:0}body{background:transparent}svg{position:absolute;overflow:hidden}</style><body></body>`);
  await p.evaluate(async()=>{await Promise.all([...document.fonts].map(f=>f.load()));});
  await p.addScriptTag({path:path.join(__dirname,'desain.js')});
  const peta=await p.evaluate(S=>{
    const pad=8,rak=[];let y=0;const peta={};
    for(const d of [...D].sort((a,b)=>b.h-a.h||b.w-a.w)){
      let r=rak.find(r=>r.x+d.w+pad<=S&&r.h>=d.h&&r.h<=d.h*1.22+20);if(!r){r={x:0,y,h:d.h};y+=d.h+pad;rak.push(r);}
      const e=document.createElementNS('http://www.w3.org/2000/svg','svg');e.setAttribute('width',d.w);e.setAttribute('height',d.h);e.setAttribute('viewBox',`0 0 ${d.w} ${d.h}`);
      e.style.left=r.x+'px';e.style.top=r.y+'px';e.innerHTML=d.svg;document.body.appendChild(e);
      peta[d.id]=[r.x,r.y,d.w,d.h,d.alfa?1:0];r.x+=d.w+pad;
    }
    return {peta,y};
  },S);
  console.log(Object.keys(peta.peta).length,'pieces, height',peta.y);if(peta.y>H)throw new Error('atlas full');
  await p.screenshot({path:process.argv[3]||'kali-cetak.png',omitBackground:true});
  fs.writeFileSync(path.join(akar,'assets/kali-cetak.json'),JSON.stringify({ukuran:[S,H],isi:peta.peta}).replace(/\],/g,'],\n')+'\n');
  await b.close();
})().catch(e=>{console.error(e);process.exit(1);});
