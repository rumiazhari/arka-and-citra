shader_type spatial;
render_mode cull_disabled, diffuse_burley, sss_mode_skin;
#include "res://assets/population/condition.gdshaderinc"
#include "res://assets/sky_access.gdshaderinc"
varying vec3 site;
void vertex(){ site=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; }
uniform sampler2D sheet : source_color, filter_linear_mipmap, repeat_disable;
uniform float column;
uniform float row;
uniform int pattern;

void fragment() {
    if (!FRONT_FACING) { NORMAL = -NORMAL; }
    vec3 paint = pow(COLOR.rgb,vec3(2.15));
    if (pattern==3) {
        vec2 uv = clamp(UV,.02,.98);
        vec3 face = texture(sheet,(uv+vec2(column,row))/vec2(4.,7.)).rgb;
        float front = smoothstep(.02,.055,UV2.x);
        paint = mix(paint,condition_color(face,uv),front);
    } else {
        vec2 q = UV * vec2(15.,7.);
        vec2 cell = fract(q)-.5;
        if (pattern==1) {
            // Four mirrored seed shapes around a central wax dot.
            vec2 petal = abs(cell)-.207;
            float ring = abs(length(petal*vec2(1.,1.17))-.16);
            float wax = 1.-smoothstep(.018,.055,ring);
            paint = mix(paint,vec3(.84,.56,.24),.74*max(wax,1.-smoothstep(.04,.085,length(cell))));
        } else if (pattern==2) {
            paint *= 1.-.43*step(.29,abs(cell.x))-.31*step(.36,abs(cell.y));
        }
        float seam = smoothstep(.94,.98,UV.y)+1.-smoothstep(.02,.05,UV.y);
        // Filter out the weave once threads are smaller than a pixel.
        vec2 weave=UV*vec2(104.,84.);
        float thread=sin(weave.x*6.283)*sin(weave.y*6.283);
        paint *= 1.+.045*thread*(1.-smoothstep(.2,.6,length(fwidth(weave))))+.08*seam;
        if(worn) { paint *= .77+.18*sin(11.*UV.x+UV.y*7.); }
    }
    AO=sky_visibility(site);
    ALBEDO = paint;
    SPECULAR = pattern==3?.31:.16;
    SSS_STRENGTH=pattern==3?.16:0.;
    ROUGHNESS=pattern==3?.59:.86;
    RIM=pattern==3?0.:.075;
    RIM_TINT=.85;
}
