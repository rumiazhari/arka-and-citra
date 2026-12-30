shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
// One instanced mesh for each floating field. Each hot pot reuses the same
// mesh & shader. Ages and motion are analytical, no simulation or prewarm.
uniform int kind=0; // 0 motes, 1 low mist, 2 steam
uniform float daylight=1.;
uniform float rain=0.;
uniform float speed=1.;
uniform sampler2D depth_buffer : hint_depth_texture,repeat_disable,filter_nearest;
varying flat vec4 tint;
varying flat vec3 spin;
varying flat float age;

float hash21(vec2 p){
    vec3 q=fract(p.xyx*vec3(.1031,.0973,.11369));
    q+=dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}
float billow(vec2 p){
    vec2 i=floor(p), f=fract(p);f=f*f*(3.-2.*f);
    return mix(mix(hash21(i),hash21(i+vec2(1,0)),f.x),mix(hash21(i+vec2(0,1)),hash21(i+1.),f.x),f.y);
}

void vertex(){
    vec4 r=INSTANCE_CUSTOM;
    float t=TIME*speed;
    vec3 anchor=MODEL_MATRIX[3].xyz;
    vec3 pos=anchor;
    vec2 size=vec2(0.);
    float angle=r.z*TAU;
    age=0.;
    if(kind==2){
        float salt=fract(dot(anchor.xz,vec2(.017,.036)));
        age=fract(t*.49+r.w+salt);
        float a=age;
        float lift=a*(1.35+.35*r.y);
        float curl=.054+.17*a;
        pos+=vec3(.23*a*a+curl*sin(5.*a+angle+t*.95),lift,curl*cos(4.*a+angle+t*.78));
        size=vec2(.72,1.)*(.16+a*(.85+.56*r.x));
        angle+=a*(r.y-.5)*4.;
        float fade=smoothstep(.0,.09,a)*(1.-smoothstep(.16,1.,a));
        tint=vec4(mix(vec3(.40,.37,.34),vec3(.97,.93,.83),r.x),fade*.40);
    }else{
        // Wrap in world space so the dust does not move with the camera.
        float span=kind==0?14.:38.;
        vec2 offset=r.xy*span + vec2(t*.14+sin(t*.62+angle)*.25,t*.043+cos(angle+t*.51)*.2);
        pos.xz=anchor.xz+mod(offset-anchor.xz+span*.5,span)-span*.5;
        float distance_fade=1.-smoothstep(span*.37,span*.5,length(pos.xz-anchor.xz));
        if(kind==0){
            pos.y+=.28+r.z*3.96+.14*sin(3.*angle+t*.83);
            size=vec2(.008+.021*r.w*r.w);
            tint=vec4(mix(vec3(.57,.42,.26),vec3(1.45,1.19,.80),r.w),(.32+.34*r.y)*distance_fade*(1.-.84*rain));
        }else{
            pos.y+=.18+r.w*1.51;
            size=vec2(5.+6.*r.w,1.3+2.6*r.y);
            angle=.14*(r.z-.5);
            tint=vec4(mix(vec3(.52,.40,.28),vec3(.34,.39,.43),rain),(.086+.08*rain)*distance_fade);
        }
    }
    vec3 centre=(VIEW_MATRIX*vec4(pos,1.)).xyz;
    float d=length(centre);
    tint.a*=smoothstep(kind==1?2.5:.23,kind==1?6.:.9,d);
    tint.rgb*=.09+.91*daylight;
    spin=vec3(cos(angle),sin(angle),r.x);
    VERTEX=centre+vec3(VERTEX.xy*size,0.);
    MODELVIEW_MATRIX=mat4(1.);
}
void fragment(){
    vec2 p=(UV-.5)*2.;
    float rr=dot(p,p);
    float alpha=tint.a;
    if(kind==0){
        alpha*=1.-smoothstep(.015,1.,rr);
    }else{
        vec2 q=mat2(vec2(spin.x,spin.y),vec2(-spin.y,spin.x))*p;
        if(kind==1)q.x*=2.4;
        q+=vec2(spin.z*31.7,age*1.85+TIME*speed*.11);
        float n=.60*billow(q*1.8)+.28*billow(q*4.3)+.12*billow(q*10.5);
        alpha*=smoothstep(.07,.73,n-rr*.51)*(1.-smoothstep(.22,1.,rr));
        float depth=textureLod(depth_buffer,SCREEN_UV,0.).r;
        vec4 at=INV_PROJECTION_MATRIX*vec4(SCREEN_UV*2.-1.,depth,1.);
        float gap=VERTEX.z-at.z/max(.00001,at.w);
        alpha*=smoothstep(0.,kind==1?.75:.11,gap);
    }
    ALBEDO=tint.rgb;
    ALPHA=alpha;
}
