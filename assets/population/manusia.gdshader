shader_type spatial;
render_mode cull_disabled;
#include "res://assets/population/manusia.gdshaderinc"
#include "res://assets/population/manusia-lengan.gdshaderinc"
uniform vec3 ayun;
void vertex(){
    if(fract(UV2.x)>.2)VERTEX=sampir(VERTEX,NORMAL);
    bahan=floor(UV2.x+.1);bidang=UV;ruang=COLOR.a;
    // Loose hems trail outward only, so they never move into the body.
    if(bahan<11.)VERTEX+=NORMAL*max(0.,dot(ayun,NORMAL)+.004*sin(TIME*1.7+benih+VERTEX.y*5.))*abs(UV2.y);
    site=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    if(!FRONT_FACING)NORMAL=-NORMAL;
    vec4 c=lukis(bidang,COLOR,UV,abs(UV2.y)>.5,site);
    tinta=(FRAGCOORD.x+FRAGCOORD.y)/max(4.,VIEWPORT_SIZE.y/150.);
    ALBEDO=c.rgb*(FRONT_FACING?1.:.45);ROUGHNESS=c.a;SPECULAR=.12;AO=sky_visibility(site);
    float tepi=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);ALBEDO*=1.-.35*tepi;
}
void light(){DIFFUSE_LIGHT+=cahaya(NORMAL,LIGHT,ATTENUATION,LIGHT_COLOR,LIGHT_IS_DIRECTIONAL?0.:1.)/PI;
    vec3 h=normalize(LIGHT+VIEW);SPECULAR_LIGHT+=LIGHT_COLOR*ATTENUATION*smoothstep(.965,.975,dot(NORMAL,h))*(ROUGHNESS<.8?.05:0.);}
