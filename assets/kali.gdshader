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
    vec2 p=at.xz;
    float t=TIME*.32;
    float eddy=swash(p*vec2(.41,.8)+vec2(t*.27,0.));
    float current=swash(p*vec2(1.4,4.1)+vec2(t,eddy));
    float ripples=swash(p*vec2(3.,14.)+vec2(t*1.46,current));
    float s=smoothstep(.73,.94,ripples)*smoothstep(.45,.82,current);
    ALBEDO=mix(vec3(.072,.063,.035),vec3(.19,.132,.068),eddy)*(.82+.34*current);
    ROUGHNESS=.68+.18*current; SPECULAR=.20;
    NORMAL=normalize(NORMAL+vec3(.11*(current-.5),0.,.21*(ripples-.5)));
    EMISSION=vec3(.035,.032,.024)*s+vec3(.008,.007,.004)*ripples;
}
