import * as T from 'three';
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js';
import {MeshoptDecoder} from 'three/addons/libs/meshopt_decoder.module.js';
import {installMaterials,shaderTime} from './materials.js';
import {makeSky} from './sky.js';
import './style.css';
const root=document.querySelector('#game'),stick=document.querySelector('#joystick'),thumb=document.querySelector('#thumb');
const renderer=new T.WebGLRenderer({antialias:true,powerPreference:'high-performance'});
renderer.setPixelRatio(Math.min(devicePixelRatio,1.4));renderer.outputColorSpace=T.SRGBColorSpace;renderer.toneMapping=T.ACESFilmicToneMapping;renderer.toneMappingExposure=1.1;renderer.shadowMap.enabled=true;renderer.shadowMap.type=T.PCFSoftShadowMap;root.prepend(renderer.domElement);
const scene=new T.Scene();scene.background=new T.Color('#bbcbd4');scene.fog=new T.FogExp2('#bbcbd4',.010);const sky=makeSky();scene.add(sky);
scene.add(new T.HemisphereLight('#dbe8f6','#655744',1.7));
const sun=new T.DirectionalLight('#fff1d9',2.5);sun.position.set(20,48,30);sun.castShadow=true;sun.shadow.mapSize.set(2048,2048);sun.shadow.camera.left=-25;sun.shadow.camera.right=25;sun.shadow.camera.top=25;sun.shadow.camera.bottom=-25;sun.shadow.camera.near=1;sun.shadow.camera.far=100;sun.shadow.bias=-.0004;sun.shadow.normalBias=.025;scene.add(sun,sun.target);renderer.shadowMap.autoUpdate=false;renderer.shadowMap.needsUpdate=true;
const camera=new T.PerspectiveCamera(75,1,.055,105);
const pos=new T.Vector3();let yaw=0,pitch=-.10,eye=1.55,ready=false,joy=new T.Vector2(),pointer=null,lookId=null,lookLast=null,keys=new Set(),grid=new Map(),triangles=0,shadowX=Infinity,shadowZ=Infinity;
const base=import.meta.env.BASE_URL;
function resize(){let w=root.clientWidth,h=root.clientHeight;camera.aspect=w/h;camera.fov=82;camera.updateProjectionMatrix();renderer.setSize(w,h,false);}
new ResizeObserver(resize).observe(root);resize();
function follow(){camera.position.set(pos.x,pos.y+eye,pos.z);camera.rotation.set(pitch,yaw,0,'YXZ');sky.position.copy(camera.position);if(Math.hypot(pos.x-shadowX,pos.z-shadowZ)>10){shadowX=pos.x;shadowZ=pos.z;sun.target.position.set(pos.x,0,pos.z);sun.position.copy(sun.target.position).add(new T.Vector3(20,48,30));sun.target.updateMatrixWorld();renderer.shadowMap.needsUpdate=true;}}
function input(e){const r=stick.getBoundingClientRect();joy.set((e.clientX-r.x-r.width/2)/42,(e.clientY-r.y-r.height/2)/42);if(joy.length()>1)joy.normalize();thumb.style.transform='translate('+joy.x*33+'px,'+joy.y*33+'px)';}
stick.addEventListener('pointerdown',e=>{pointer=e.pointerId;stick.setPointerCapture(pointer);input(e);});stick.addEventListener('pointermove',e=>{if(e.pointerId===pointer)input(e)});
function reset(){pointer=null;joy.set(0,0);thumb.style.transform='';}for(const event of ['pointerup','pointercancel','lostpointercapture'])stick.addEventListener(event,reset);
const canvas=renderer.domElement;canvas.addEventListener('pointerdown',e=>{lookId=e.pointerId;lookLast=[e.clientX,e.clientY];canvas.setPointerCapture(lookId);});
canvas.addEventListener('pointermove',e=>{if(e.pointerId!==lookId||!lookLast)return;yaw-=(e.clientX-lookLast[0])*.0045;pitch=T.MathUtils.clamp(pitch-(e.clientY-lookLast[1])*.0045,-1.4,1.4);lookLast=[e.clientX,e.clientY];});for(const event of ['pointerup','pointercancel','lostpointercapture'])canvas.addEventListener(event,()=>{lookId=null;lookLast=null;});
addEventListener('keydown',e=>keys.add(e.key.toLowerCase()));addEventListener('keyup',e=>keys.delete(e.key.toLowerCase()));addEventListener('blur',()=>{keys.clear();reset();lookId=null;});
function cell(x,z){return Math.floor(x/2)+','+Math.floor(z/2)}
function setupNav(d){for(const poly of d.polygons){for(let i=1;i<poly.length-1;i++){let a=d.vertices[poly[0]],b=d.vertices[poly[i]],c=d.vertices[poly[i+1]],t=[a,b,c];triangles++;let x0=Math.floor(Math.min(a[0],b[0],c[0])/2),x1=Math.floor(Math.max(a[0],b[0],c[0])/2),z0=Math.floor(Math.min(a[2],b[2],c[2])/2),z1=Math.floor(Math.max(a[2],b[2],c[2])/2);for(let x=x0;x<=x1;x++)for(let z=z0;z<=z1;z++){let k=x+','+z;if(!grid.has(k))grid.set(k,[]);grid.get(k).push(t);}}}}
function ground(x,z,y){let best=null,err=Infinity;for(const [a,b,c] of grid.get(cell(x,z))||[]){const den=(b[2]-c[2])*(a[0]-c[0])+(c[0]-b[0])*(a[2]-c[2]);if(Math.abs(den)<1e-8)continue;const u=((b[2]-c[2])*(x-c[0])+(c[0]-b[0])*(z-c[2]))/den,v=((c[2]-a[2])*(x-c[0])+(a[0]-c[0])*(z-c[2]))/den,w=1-u-v;if(Math.min(u,v,w)<-.0001)continue;let h=u*a[1]+v*b[1]+w*c[1],d=Math.abs(h-y);if(d<err&&d<.38){best=h;err=d;}}return best;}
function move(x,z){let y=ground(x,z,pos.y);if(y===null)return false;pos.set(x,y,z);return true;}
let last=performance.now();
function frame(now){requestAnimationFrame(frame);shaderTime.value=now*.001;let dt=Math.min((now-last)/1000,.05);last=now;if(ready){let x=joy.x+(keys.has('d')||keys.has('arrowright')?1:0)-(keys.has('a')||keys.has('arrowleft')?1:0),y=joy.y+(keys.has('s')||keys.has('arrowdown')?1:0)-(keys.has('w')||keys.has('arrowup')?1:0);let l=Math.hypot(x,y);if(l>.12){x/=Math.max(1,l);y/=Math.max(1,l);let sx=(Math.cos(yaw)*x+Math.sin(yaw)*y)*dt*2.65,sz=(-Math.sin(yaw)*x+Math.cos(yaw)*y)*dt*2.65;move(pos.x+sx,pos.z+sz)||move(pos.x+sx,pos.z)||move(pos.x,pos.z+sz);}follow();Object.assign(window.__showcase,{position:pos.toArray(),yaw,pitch,draws:renderer.info.render.calls});}renderer.render(scene,camera);}
window.__showcase={ready:false,position:null,triangles:0};
try{const [d,meta,g]=await Promise.all([fetch(base+'world.json').then(r=>r.json()),fetch(base+'materials.json').then(r=>r.json()),new GLTFLoader().setMeshoptDecoder(MeshoptDecoder).loadAsync(base+'world.glb')]);scene.add(g.scene);g.scene.updateMatrixWorld(true);const shaders=await installMaterials(g.scene,meta,base);pos.set(13,-5.5,85);eye=d.eye;setupNav(d);let sy=ground(pos.x,pos.z,pos.y);if(sy!==null)pos.y=sy;else{let best=Infinity;for(let v of d.vertices){let dist=(v[0]-pos.x)**2+(v[2]-pos.z)**2+v[1]**2;if(dist<best){best=dist;sy=v}}if(sy)pos.fromArray(sy);}follow();renderer.compile(scene,camera);ready=true;window.__showcase={ready:true,position:pos.toArray(),triangles,lots:d.lots,shaders,source:d.source,camera:'perspective',yaw,pitch};requestAnimationFrame(frame);}catch(e){console.error(e);window.__showcase.error=String(e);}


