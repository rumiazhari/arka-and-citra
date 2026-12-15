import fs from 'node:fs';
const [input,out,meta]=process.argv.slice(2);
const b=fs.readFileSync(input),len=b.readUInt32LE(12),g=JSON.parse(b.subarray(20,20+len).toString()),m=JSON.parse(fs.readFileSync(meta));
const nodes=g.nodes,root=nodes[g.scenes[0].nodes[0]],keep=new Set();
const player=root.children.find(i=>nodes[i].extensions?.OMI_physics_body?.motion?.type==='kinematic' && Math.abs(nodes[i].translation[0]-m.spawn[0])<.01);
if(player===undefined)throw Error('player missing');
nodes[player].name='ShowcasePlayer';keep.add(player);
function desc(i){return [i,...(nodes[i].children||[]).flatMap(desc)]}
for(const i of desc(player))if(nodes[i].name?.match(/Hips|Spine|Head|Thigh|Shin|Foot|Arm|Elbow|Hand/))keep.add(i);
for(const l of m.lots){
 const i=root.children.find(i=>nodes[i].name===l.name);if(i===undefined)throw Error(l.name);
 keep.add(i);
 for(const k of nodes[i].children||[]){
  const n=nodes[k];
  if(n.name?.startsWith('Cover')){n.name=l.name+'_Cover';keep.add(k);}
  if(n.name?.startsWith('Storey')){
   const f=Math.round((n.translation?.[1]||0)/3);n.name=l.name+'_Storey'+f;keep.add(k);
   for(const c of n.children||[]){let part=nodes[c];const s=['Floor','Rear','Foreground','Interior'].find(t=>part.name?.startsWith(t));if(s){part.name=l.name+'_'+f+'_'+s;keep.add(c);}}
  }
 }
}
for(let i=0;i<nodes.length;i++)if(!keep.has(i))delete nodes[i].name;
let json=Buffer.from(JSON.stringify(g));let pad=Buffer.alloc((4-json.length%4)%4,32);json=Buffer.concat([json,pad]);const tail=b.subarray(20+len);const h=Buffer.alloc(20);h.write('glTF');h.writeUInt32LE(2,4);h.writeUInt32LE(20+json.length+tail.length,8);h.writeUInt32LE(json.length,12);h.write('JSON',16);fs.writeFileSync(out,Buffer.concat([h,json,tail]));console.log('named groups',keep.size);

