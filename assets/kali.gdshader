shader_type spatial;
render_mode cull_disabled;
varying vec3 at;
void vertex(){at=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
float sample_point(vec2 p){
    vec3 q=fract(p.xyx*vec3(.1031,.11369,.13787));
    q+=dot(q,q.yzx+19.19);
    return fract((q.x+q.y)*q.z);
}
float swash(vec2 p){
    vec2 i=floor(p);
    vec2 f=smoothstep(vec2(0.),vec2(1.),fract(p));
    return mix(mix(sample_point(i),sample_point(i+vec2(1.,0.)),f.x),
               mix(sample_point(i+vec2(0.,1.)),sample_point(i+1.),f.x),f.y);
}
void fragment(){
    // UV is distance to each surveyed bank in metres, not a tiled map.
    vec2 p=at.xz;
    float t=TIME*.32;
    float lateral=(UV.x-UV.y)*.5;
    float reach=swash(p*vec2(.085,.19)+vec2(t*.035,0.));
    vec2 flow=vec2(p.x,mix(p.y,lateral,.58));
    float eddy=swash(flow*vec2(.36,.91)+vec2(t*.27,reach));
    float margin=min(UV.x,UV.y)+1.42*(reach-.5)+.85*(eddy-.5);
    float open_water=smoothstep(.48,3.65,margin);
    float current=swash(flow*vec2(.93,3.6)+vec2(t,1.35*eddy));
    float detail=1.-smoothstep(.042,.19,length(fwidth(p)));
    float crest=swash(p*vec2(8.6,2.4)+vec2(t*1.9+current*1.8,eddy));
    float ripple=(crest-.5)*detail;
    float streak=smoothstep(.58,.84,current+.28*(eddy-.5));
    vec3 shallows=mix(vec3(.059,.052,.029),vec3(.159,.104,.050),eddy);
    vec3 channel=mix(vec3(.079,.094,.073),vec3(.151,.129,.079),reach);
    vec3 pigment=mix(shallows,channel,open_water);
    pigment=mix(pigment,vec3(.191,.163,.098),streak*(.55-.32*open_water));
    ALBEDO=pigment*(.87+.23*current+.13*ripple);
    ROUGHNESS=mix(.76,.39,open_water)+.09*(eddy-.5)+.07*streak;
    SPECULAR=mix(.12,.29,open_water);
    vec3 tilt=vec3(.16*ripple,0.,.11*(current-.5))*(.36+.64*open_water);
    NORMAL=normalize(NORMAL+(VIEW_MATRIX*vec4(tilt,0.)).xyz);
}
