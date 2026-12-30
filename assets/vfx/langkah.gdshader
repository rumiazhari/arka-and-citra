shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://assets/kav2-weather.gdshaderinc"
#include "res://assets/kumuh.gdshaderinc"

uniform float now;
uniform float rain;
uniform float daylight;
varying flat vec4 tint;
varying flat float mode;
varying flat float age;

void vertex(){
    // The same world-space pothole and fill height as ku_ground(). Read
    // only when a contact is alive. No CPU heightmap or framebuffer readback.
    float elapsed=now-INSTANCE_CUSTOM.x;
    vec3 pos=MODEL_MATRIX[3].xyz;
    vec2 size=vec2(0.);
    float id=INSTANCE_CUSTOM.y;
    float seed=INSTANCE_CUSTOM.z;
    float chance=INSTANCE_CUSTOM.w;
    tint=vec4(0.);
    mode=0.;
    age=0.;
    if(elapsed>=0. && elapsed<.88){
        float level=.24+.26*ku_hash(floor(pos.xz/11.))-.18*rain;
        float depth=ku_hole(pos.xz,chance);
        bool puddle=depth>level+.012;
        if(!puddle && rain>.3){
            float basin=ku_noise(pos.xz*vec2(.85,1.23))*.66+ku_noise(pos.zx*3.2)*.25+.045;
            puddle=basin>.66;
        }
        float angle=id*2.4+seed*6.28;
        vec2 direction=vec2(cos(angle),sin(angle));
        float random=fract(id*.618+seed);
        if(puddle || rain>=.65){
            if(id==0. && puddle){
                mode=2.;
                age=min(1.,elapsed/.56);
                float radius=.075+.38*age;
                pos.xz+=VERTEX.xy*radius*2.;
                tint=vec4(.63,.78,.81,(1.-age)*.84);
            }else{
                mode=1.;
                float force=puddle?1.:.46;
                float speed=force*(.95+random*1.52);
                pos.xz+=direction*elapsed*(.35+.74*random);
                pos.y+=elapsed*(speed-4.90*elapsed);
                size=vec2(.013,.023+.024*random)*force*step(4.90*elapsed,speed);
                tint=vec4(.65,.81,.95,.94);
            }
        }else if(id<6.){
            float a=min(1.,elapsed/(.56+.32*random));
            pos.xz+=direction*(.035+(.1+.22*random)*a);
            pos.y+=.055+(.08+.19*seed)*a;
            size=vec2(1.,.68)*(.095+.46*a);
            tint=vec4(mix(vec3(.40,.25,.14),vec3(.88,.73,.52),random),
                      smoothstep(0.,.065,a)*(1.-a)*(1.-a)*.52*(1.-rain));
        }
    }
    tint.rgb*=.10+.9*daylight;
    VERTEX=(VIEW_MATRIX*vec4(pos,1.)).xyz+vec3(VERTEX.xy*size,0.);
    MODELVIEW_MATRIX=mat4(1.);
}

void fragment(){
    vec2 p=UV*2.-1.;
    float r=length(p);
    float mask=1.-smoothstep(.0,1.,r);
    if(mode<.5){
        float s=ku_noise(p*3.+tint.r*8.)+.4*ku_noise(p*6.7);
        mask*=smoothstep(.07,.86,s);
    }else if(mode>1.5){
        mask=1.-smoothstep(.014,.065,abs(r-.82));
        mask+=.47*(1.-smoothstep(.0,.056,abs(r-.62)));
    }else{
        mask=1.-smoothstep(.25,1.,r);
    }
    ALBEDO=tint.rgb;
    ALPHA=tint.a*mask;
}
