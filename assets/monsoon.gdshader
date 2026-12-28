shader_type sky;
uniform float cloud_cover=.4;
uniform float drift=0.;
uniform float daylight=1.;
// Particulate + humid haze over a coastal megacity; 0 keeps the old sky.
uniform float smog=0.;
float hash21(vec2 p){
    vec3 a=fract(p.xyx*vec3(.1031,.103,.0973));
    a+=dot(a,a.yzx+33.33);
    return fract((a.x+a.y)*a.z);
}
float cloud(vec2 p){
    vec2 cell=floor(p),f=fract(p);
    f=f*f*(3.-2.*f);
    return mix(mix(hash21(cell),hash21(cell+vec2(1,0)),f.x),
        mix(hash21(cell+vec2(0,1)),hash21(cell+1.),f.x),f.y);
}
void sky(){
    vec3 ray=normalize(EYEDIR);
    vec3 sun=normalize(LIGHT0_DIRECTION);
    float mu=clamp(dot(ray,sun),-1.,1.);
    float h=max(ray.y,0.);
    float air=1./(h+.12);
    vec3 tau=exp(-vec3(.095,.16,.26)*air);
    float phase=.75*(1.+mu*mu);
    float haze=.12/pow(1.64-1.6*mu,1.5);
    vec3 blue=mix(vec3(.08,.16,.32),vec3(.43,.61,.78),cloud_cover);
    vec3 dusk=mix(vec3(1.,.31,.12),vec3(.82,.85,.87),smoothstep(.01,.37,sun.y));
    vec3 atmosphere=blue*phase*tau+(1.-tau)*dusk+min(haze,4.)*dusk*.14;
    vec2 path=ray.xz/max(h,.035);
    vec2 wind=vec2(.86,.51)*drift;
    vec2 p=(path*1250.-wind)/620.;
    vec2 high=(path*3700.-wind*1.45)/1700.;
    float density=.57*cloud(p)+.24*cloud(p*2.63)+.13*cloud(p*6.4)+.06*cloud(p*14.);
    float veil=smoothstep(.8-cloud_cover*.62,1.-cloud_cover*.62,density);
    veil=mix(veil,cloud_cover,(1.-smoothstep(.01,.12,h)));
    float reach=smoothstep(.015,.23,h);
    vec3 layer=mix(vec3(.87,.84,.76),vec3(.25,.31,.37),density)*mix(dusk,vec3(1.),.65);
    atmosphere=mix(atmosphere,layer,veil*.94*reach);
    atmosphere+=reach*.075*cloud(high*vec2(.8,3.))*cloud_cover;
    atmosphere=mix(dusk*.84,atmosphere,smoothstep(-.06,.19,ray.y));
    vec3 murk=mix(vec3(.50,.435,.345),vec3(.52,.495,.45),smoothstep(0.,.45,ray.y))*mix(dusk,vec3(1.),.75);
    atmosphere=mix(atmosphere,murk,smog*mix(.58,1.,exp(-h*2.4)));
    float radius=.004625;
    float disc=1.-smoothstep(radius-.0005,radius+.0005,length(ray-sun));
    atmosphere+=disc*dusk*14.*(1.-veil*.97)*smoothstep(-.01,.025,sun.y);
    COLOR=mix(vec3(.155,.17,.16),atmosphere,smoothstep(-.18,.01,ray.y))*daylight;
}
