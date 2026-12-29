shader_type spatial;
render_mode cull_disabled;
#include "res://assets/population/manusia.gdshaderinc"
#include "res://assets/population/manusia-kain.gdshaderinc"
varying vec2 gulung; // place round the garment (-.5 .. .5), girth here in metres
// Print: measured from the outside of each leg at its true width. The strides
// that open the garment only bring out cloth that lay in the front and back folds.
vec2 motif_kain(vec2 b){return vec2(gulung.x<0.?(gulung.x+.25)*gulung.y-.7:(gulung.x-.25)*gulung.y,b.y);}
void vertex(){
    int l=int(abs(UV2.y)+.5);float a=UV.x,s=UV.y,g=.004+.004*sin(TIME*1.3+a+benih);vec2 k,_;
    vec3 p=kn_titik(l,a,s,g,k),da=kn_titik(l,a+.022,s,g,_)-kn_titik(l,a-.022,s,g,_),ds=kn_titik(l,a,s+.012,g,_)-kn_titik(l,a,max(0.,s-.012),g,_);
    VERTEX=p;NORMAL=normalize(cross(ds,da));vec4 c=lapis[l*4+2];float q=a/(2.*KN_PI);
    // Valleys see less sky; so does the cloth just past the edge of a lap.
    ruang=1.-clamp(k.x*42.,0.,.72)*(1.-kn_lipat(c,q));ruang*=1.-.55*step(.001,c.w)*kn_s(.052,.064,q)*(1.-kn_s(.064,.10,q));
    bahan=UV2.x;gulung=vec2(q,k.y);bidang=vec2(a,(.509-s*.464)*kaki[3].w);
    site=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    if(!FRONT_FACING)NORMAL=-NORMAL;
    // Pixels across the hidden join of the print have no usable derivative: shift
    // them off it, so that the join shows no line.
    float lebar=fwidth(bidang.x)/6.2832,tepi_q=gulung.x;vec2 m0=motif_kain(bidang);
    vec4 c=lukis(m0,COLOR,vec2(9.),false,site);if(bahan>1.5&&abs(tepi_q)<lebar*1.6)c.rgb=pow(COLOR.rgb,vec3(2.2))*mix(vec3(.40,.38,.50),vec3(1.07,1.05,1.),smoothstep(0.,.62,ruang));
    tinta=(FRAGCOORD.x+FRAGCOORD.y)/max(4.,VIEWPORT_SIZE.y/150.);
    ALBEDO=c.rgb*(FRONT_FACING?1.:.5);ROUGHNESS=c.a;SPECULAR=.12;AO=sky_visibility(site);
    float tepi=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);ALBEDO*=1.-.35*tepi;
}
void light(){DIFFUSE_LIGHT+=cahaya(NORMAL,LIGHT,ATTENUATION,LIGHT_COLOR,LIGHT_IS_DIRECTIONAL?0.:1.)/PI;}
