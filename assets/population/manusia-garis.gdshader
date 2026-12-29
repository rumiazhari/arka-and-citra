shader_type spatial;
render_mode unshaded, cull_front, shadows_disabled;
#include "res://assets/population/manusia-tinta.gdshaderinc"
#include "res://assets/population/manusia-lengan.gdshaderinc"
uniform vec3 ayun;
uniform float benih;
void vertex(){
    if(fract(UV2.x)>.2)VERTEX=sampir(VERTEX,NORMAL);
    if(UV2.x<11.)VERTEX+=NORMAL*max(0.,dot(ayun,NORMAL)+.004*sin(TIME*1.7+benih+VERTEX.y*5.))*abs(UV2.y);
    float w=lebar_tinta((MODELVIEW_MATRIX*vec4(VERTEX,1.)).xyz,VIEWPORT_SIZE.y,PROJECTION_MATRIX)*step(0.,UV2.y);
    float k=UV2.x>21.5&&UV2.x<22.5?0.:UV2.x>24.5?.35:UV2.x>20.5&&UV2.x<21.5?.75:1.;
    VERTEX+=NORMAL*w*k*(.75+.45*sin(VERTEX.y*23.+VERTEX.x*31.+benih));
}
void fragment(){ALBEDO=vec3(.012,.010,.012);}
