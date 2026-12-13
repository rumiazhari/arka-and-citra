shader_type canvas_item;
#include "res://assets/population/condition.gdshaderinc"
uniform bool worn;
uniform bool bandage;
uniform vec2 tile;
uniform int kit;
void fragment(){
    vec3 c = texture(TEXTURE,(tile+mix(vec2(.012),vec2(.988),UV))/vec2(4.,7.)).rgb;
    c = condition_color(c,UV,worn,bandage);
    float collar = smoothstep(1.09,1.14,UV.y+.52*abs(UV.x-.5));
    if (kit==2) { c=mix(c,vec3(.71,.61,.28),collar*.82); }
    if (kit==1) { c=mix(c,vec3(.34,.20,.12),collar*(1.-smoothstep(.03,.06,abs(abs(UV.x-.5)-.34)))); }
    COLOR = vec4(c,1.);
}
