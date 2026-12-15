import * as T from 'three';
export const shaderTime={value:0};
const names=['Paint','Limewash','Brick','Concrete','Ceramic','Clay','Zinc','Asphalt','Wood','Glass','Fabric','Leaf','Iron','Glass'];
export async function installMaterials(scene,meta,base){
 const loader=new T.TextureLoader();
 const maps=await Promise.all(names.map((n,i)=>i===0?Promise.resolve(null):loader.loadAsync(base+'surfaces/'+n+'.webp').then(t=>{t.wrapS=t.wrapT=T.RepeatWrapping;t.colorSpace=T.NoColorSpace;t.anisotropy=4;return t;})));
 const sky=await loader.loadAsync(base+'sky.png');sky.colorSpace=T.NoColorSpace;sky.flipY=false;
 const seen=new Set();let count=0;
 scene.traverse(o=>{if(!o.isMesh)return;o.castShadow=true;o.receiveShadow=true;
 for(const m of (Array.isArray(o.material)?o.material:[o.material])){
  if(!m||seen.has(m))continue;seen.add(m);const p=meta[m.name];if(!p)continue;
  const kind=p.shader;if(!kind.includes('settlement')&&!kind.includes('kali')&&!kind.includes('water'))continue;
  const water=kind.includes('kali')||kind.includes('water'),surface=p.surface,tex=maps[surface]||maps[1];
  m.roughness=water?.28:surface===9?.23:surface===6||surface===12?.62:surface===4?.51:.86;
  m.metalness=water?0:surface===6||surface===12?.48:0;
  m.onBeforeCompile=s=>{
   s.uniforms.clock=shaderTime;s.uniforms.stock={value:tex};s.uniforms.skyField={value:sky};s.uniforms.surfaceId={value:surface};s.uniforms.wear={value:p.wear};s.uniforms.decay={value:new T.Vector4(...p.decay)};s.uniforms.waterSurface={value:water?1:0};
   s.vertexShader=s.vertexShader.replace('#include <common>','#include <common>\nvarying vec3 vSite;').replace('#include <worldpos_vertex>',`#include <worldpos_vertex>
   vec4 sitePosition=vec4(transformed,1.);
   #ifdef USE_BATCHING
     sitePosition=batchingMatrix*sitePosition;
   #endif
   #ifdef USE_INSTANCING
     sitePosition=instanceMatrix*sitePosition;
   #endif
   vSite=(modelMatrix*sitePosition).xyz;`);
   s.fragmentShader=s.fragmentShader.replace('#include <common>',`#include <common>
   varying vec3 vSite;
   uniform sampler2D stock;uniform sampler2D skyField;uniform int surfaceId;uniform float wear;uniform vec4 decay;uniform int waterSurface;uniform float clock;
   vec2 seed(vec2 cell){vec3 h=fract(cell.xyx*vec3(.1031,.11369,.13787));h+=dot(h,h.yzx+19.19);return fract((h.xx+h.yz)*h.zy);}
   float wash(vec2 p){vec2 i=floor(p),t=smoothstep(vec2(0.),vec2(1.),fract(p));return mix(mix(seed(i).x,seed(i+vec2(1,0)).x,t.x),mix(seed(i+vec2(0,1)).x,seed(i+1.).x,t.x),t.y);}
   float mineral(vec2 p){mat2 turn=mat2(vec2(1.72,1.29),vec2(-1.29,1.72));float value=0.,weight=.46;for(int i=0;i<3;i++){value+=weight*wash(p);p=turn*p+13.7;weight*=.56;}return value+.5*weight*(1.+.56+.56*.56);}
   vec3 masonry(vec2 uv,float grain,float grit,float aa){vec2 course=uv/vec2(.242,.081);course+=vec2(.09,.21)*(grain-.5)+vec2(.026,.068)*(grit-.5);float row=floor(course.y);course.x+=.5*mod(row,2.)+.31*seed(vec2(row,1.)).x;course.x+=.17*wash(vec2(course.x*.84,row));vec2 id=floor(course),tile=fract(course)-.5,rnd=seed(id);tile.y+=tile.x*(rnd.x-.5)*.17;vec2 e=abs(tile)*vec2(.242,.081)-vec2(.107,.028);float dist=length(max(e,vec2(0.)))+min(max(e.x,e.y),0.)-.007;float face=1.-smoothstep(-.003,.001+aa*.28,dist);vec3 clay=mix(vec3(.165,.042,.023),vec3(.63,.205,.077),rnd.y);clay=mix(clay,vec3(.57,.312,.142),smoothstep(.79,.98,rnd.x));vec3 mortar=vec3(.30,.29,.272)*(.46+grain);return mix(vec3(.34,.138,.072),mix(mortar,clay,face)*(1.-.38*exp(-abs(dist+.001)*390.)),1.-smoothstep(.017,.064,aa));}
   `).replace('#include <color_fragment>',`#include <color_fragment>
   vec3 n=normalize(abs(cross(dFdx(vSite),dFdy(vSite))));bool flatLand=n.y>max(n.x,n.z);vec2 uv=flatLand?vSite.xz:(n.x>n.z?vSite.zy:vSite.xy);float aa=length(fwidth(uv));
   vec3 q=vSite/(surfaceId==11?.38:(surfaceId==10?.64:1.65));vec3 field=surfaceId==0?vec3(.5):texture2D(stock,flatLand?q.xz:(n.x>n.z?q.zy:q.xy)).rgb;
   float grain=field.r,grit=field.g,age=decay.x,elevation=vSite.y;
   vec3 base=diffuseColor.rgb*(1.+.42*(grain-.5));
   int substrate=surfaceId==2?1:(surfaceId==1?2:(surfaceId==12?3:(surfaceId==6?4:0)));
   float tide=decay.z-elevation+.044*(grain-.5);float band=step(.001,decay.z)*(1.-smoothstep(-.08,.02,-tide));float saturation=decay.y*(1.-smoothstep(.04,1.24,elevation))+.48*band;
   if((substrate==1||substrate==2)&&!flatLand){
    float seep=mineral(uv*vec2(14.,1.4));float damp=1.-smoothstep(.03,.87,elevation+.65*(grain-.5));
    float deposit=mineral(uv*1.19)+.38*(grain-.5)+.22*(seep-.5)+.092*(grit-.5);
    float erosion=deposit+age*(.12+.18*saturation+.09*decay.w)+.103*damp+.12*(wear-.36);
    float loss=smoothstep(.68,.79,erosion),breach=smoothstep(.83,.93,erosion);
    vec3 cement=mix(vec3(.185,.178,.152),vec3(.53,.506,.47),grain),coat=mix(diffuseColor.rgb,vec3(.65,.608,.526),.14);
    coat*=.86+.25*seep+.12*(grain-.5);
    if(substrate==1){coat=vec3(.735,.73,.702);loss=smoothstep(.27,.37,deposit);breach=smoothstep(.36,.415,deposit);}
    base=mix(mix(coat,cement,loss),masonry(uv,grain,grit,aa),breach);
    base*=1.-.24*damp-.15*smoothstep(.62,.86,seep);base*=1.-.12*4.*loss*(1.-loss);
   }else if(substrate==3||substrate==4){
    float sheet=floor(uv.x/.78),runoff=mineral(uv*vec2(18.,1.6));float oxide=.54*mineral(uv*2.6)+.46*runoff+.21*(grain-.5)+.12*(grit-.5)+age*(.18+.11*saturation)+.21*(seed(vec2(sheet,9.)).x-.5);
    float rust=smoothstep(.64,.74,oxide+.16*(wear-.43));vec3 patina=mix(vec3(.45,.142,.047),vec3(.09,.026,.016),smoothstep(.61,.775,oxide));
    if(substrate==4){float rib=sin(uv.x*67.)*(1.-smoothstep(.02,.065,aa));base*=.73+.155*rib+.52*runoff;}base=mix(base,patina,rust);
   }
   bool timber=surfaceId==8;
   if(timber||substrate==1||substrate==2||surfaceId==3||surfaceId==5){vec2 stroke=timber&&flatLand?uv.yx:uv;stroke.y+=stroke.x*(timber?.024:.21)+.082*(grain-.5);vec2 drag=texture2D(stock,stroke*vec2(.57,timber?1.65:2.15)).rg;float pickup=smoothstep(.27,.73,.7*drag.x+.3*drag.y)-.5;base*=1.+pickup*(1.-smoothstep(.014,.093,aa))*(timber?vec3(.19,.25,.28):vec3(.14,.10,.042));}
   float plane=smoothstep(.32,.68,grain);base*=mix(vec3(.935,.956,.99),vec3(1.064,1.04,1.01),plane);
   if(surfaceId>=1&&surfaceId<=3){float moss=(1.-smoothstep(0.,.48,elevation))*smoothstep(.49,.68,grain+.13*(grit-.5));base=mix(base,vec3(.084,.112,.047),moss*.64);}
   if(age>0.){float bloom=smoothstep(.38,.7,grain+grit*.23)*clamp(saturation,0.,1.);if((surfaceId<=4||surfaceId==8)&&!flatLand){base=mix(base,vec3(.082,.093,.045),age*bloom*.57);base*=1.-age*band*(.22+.24*decay.w);}base=mix(base,vec3(.305,.247,.177),age*n.y*(.1+.23*grain));}
   float eddy=.5,current=.5,ripples=.5;if(waterSurface==1){vec2 p=vSite.xz;float t=clock*.32;eddy=wash(p*vec2(.41,.8)+vec2(t*.27,0.));current=wash(p*vec2(1.4,4.1)+vec2(t,eddy));ripples=wash(p*vec2(3.,14.)+vec2(t*1.46,current));base=mix(vec3(.072,.063,.035),vec3(.19,.132,.068),eddy)*(.82+.34*current);}
   vec4 sky=texture2D(skyField,vSite.xz/64.+.5);float lev=clamp(floor((vSite.y+.035)/3.),0.,3.);float access=lev<.5?sky.r:lev<1.5?sky.g:lev<2.5?sky.b:sky.a;
   if(abs(vSite.x)>32.||abs(vSite.z)>32.)access=1.;diffuseColor.rgb=base*mix(.67,1.,sqrt(access));
   `).replace('#include <roughnessmap_fragment>',`#include <roughnessmap_fragment>
   roughnessFactor=waterSurface==1?.68+.18*current:clamp(roughnessFactor+.22*(field.b-.5),.16,.98);`).replace('#include <normal_fragment_maps>',`#include <normal_fragment_maps>
    float relief=(field.g-.5)*.0028;
    vec3 px=dFdx(-vViewPosition),py=dFdy(-vViewPosition);
    vec3 rx=cross(py,normal),ry=cross(normal,px);float det=dot(px,rx);
    vec3 slope=sign(det)*(dFdx(relief)*rx+dFdy(relief)*ry)/max(abs(det),.0000001);
    normal=normalize(normal-slope*inversesqrt(1.+dot(slope,slope)));if(waterSurface==1)normal=normalize(normal+vec3(.11*(current-.5),0.,.21*(ripples-.5)));`);
  };
  m.customProgramCacheKey=()=> 'arka-surface-v2';m.needsUpdate=true;count++;
 }
 });
 return count;
}

