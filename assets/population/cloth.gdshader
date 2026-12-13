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
        // Filter periodic dye in the material, before lighting. Take
        // derivatives before fract so the cell boundary cannot spike the mip.
        vec2 footprint=fwidth(q);
        if (pattern==1) {
            // Four mirrored seed shapes around a central wax dot.
            vec2 petal = abs(cell)-.207;
            float ring = abs(length(petal*vec2(1.,1.17))-.16);
            float width=max(footprint.x,footprint.y);
            float edge=min(.12,width*.5);
            float wax=1.-smoothstep(.018-edge,.055+edge,ring);
            float motif=max(wax,1.-smoothstep(.04-edge,.085+edge,length(cell)));
            // Four wax rings plus the central dot cover about 30% of the cell.
            motif=mix(motif,.30,smoothstep(.08,.45,width));
            paint = mix(paint,vec3(.84,.56,.24),.74*motif);
        } else if (pattern==2) {
            vec2 edge=clamp(.5*footprint,vec2(.001),vec2(.13));
            vec2 band=smoothstep(vec2(.29,.36)-edge,vec2(.29,.36)+edge,abs(cell));
            band=mix(band,vec2(.42,.28),smoothstep(vec2(.18),vec2(.65),footprint));
            paint *= 1.-dot(vec2(.43,.31),band);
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
