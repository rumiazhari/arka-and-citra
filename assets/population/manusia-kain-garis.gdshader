shader_type spatial;
render_mode unshaded, cull_front, shadows_disabled;
#include "res://assets/population/manusia-tinta.gdshaderinc"
#include "res://assets/population/manusia-kain.gdshaderinc"
uniform float benih;
void vertex(){
    int l=int(abs(UV2.y)+.5);float a=UV.x,s=UV.y,g=.004+.004*sin(TIME*1.3+a+benih);
    vec2 _;vec3 p=kn_titik(l,a,s,g,_),da=kn_titik(l,a+.022,s,g,_)-kn_titik(l,a-.022,s,g,_),ds=kn_titik(l,a,s+.012,g,_)-kn_titik(l,a,max(0.,s-.012),g,_);
    vec3 n=normalize(cross(ds,da));
    VERTEX=p+n*lebar_tinta((MODELVIEW_MATRIX*vec4(p,1.)).xyz,VIEWPORT_SIZE.y,PROJECTION_MATRIX)*(.75+.45*sin(p.y*23.+a*4.+benih));NORMAL=n;
}
void fragment(){ALBEDO=vec3(.012,.010,.012);}
