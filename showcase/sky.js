import * as T from 'three';
export function makeSky(){
 const mat=new T.ShaderMaterial({side:T.BackSide,depthWrite:false,depthTest:true,uniforms:{},vertexShader:`varying vec3 ray;void main(){ray=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,fragmentShader:`
 varying vec3 ray;
 float hash21(vec2 p){vec3 a=fract(p.xyx*vec3(.1031,.103,.0973));a+=dot(a,a.yzx+33.33);return fract((a.x+a.y)*a.z);}
 float cloud(vec2 p){vec2 cell=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hash21(cell),hash21(cell+vec2(1,0)),f.x),mix(hash21(cell+vec2(0,1)),hash21(cell+1.),f.x),f.y);}
 void main(){vec3 r=normalize(ray),sun=normalize(vec3(.336,.799,.499));float cover=.9;float mu=clamp(dot(r,sun),-1.,1.),h=max(r.y,0.),air=1./(h+.12);
 vec3 tau=exp(-vec3(.095,.16,.26)*air);float phase=.75*(1.+mu*mu),haze=.12/pow(1.64-1.6*mu,1.5);
 vec3 blue=mix(vec3(.08,.16,.32),vec3(.43,.61,.78),cover),dusk=mix(vec3(1.,.31,.12),vec3(.82,.85,.87),smoothstep(.01,.37,sun.y));
 vec3 atmosphere=blue*phase*tau+(1.-tau)*dusk+min(haze,4.)*dusk*.14;
 vec2 path=r.xz/max(h,.035),p=path*1250./620.,high=path*3700./1700.;
 float density=.57*cloud(p)+.24*cloud(p*2.63)+.13*cloud(p*6.4)+.06*cloud(p*14.);
 float veil=smoothstep(.8-cover*.62,1.-cover*.62,density);veil=mix(veil,cover,1.-smoothstep(.01,.12,h));float reach=smoothstep(.015,.23,h);
 vec3 layer=mix(vec3(.87,.84,.76),vec3(.25,.31,.37),density)*mix(dusk,vec3(1.),.65);
 atmosphere=mix(atmosphere,layer,veil*.94*reach);atmosphere+=reach*.075*cloud(high*vec2(.8,3.))*cover;
 atmosphere=mix(dusk*.84,atmosphere,smoothstep(-.06,.19,r.y));
 gl_FragColor=vec4(mix(vec3(.155,.17,.16),atmosphere,smoothstep(-.18,.01,r.y)),1.);
 #include <tonemapping_fragment>
 #include <colorspace_fragment>
 }`});
 const mesh=new T.Mesh(new T.SphereGeometry(96,32,16),mat);mesh.frustumCulled=false;mesh.renderOrder=-999;return mesh;
}