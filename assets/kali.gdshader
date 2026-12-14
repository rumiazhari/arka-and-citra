shader_type spatial;
render_mode cull_disabled;
varying vec3 at;
void vertex(){at=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;}
void fragment(){
    vec2 p=at.xz;
    float t=TIME*.43;
    float riffle=sin(p.y*23.+sin(p.x*7.+t)+1.5*sin(4.*p.y+p.x*1.9+t));
    float current=sin(p.x*.71+t+p.y*2.2+sin(p.y*6.+p.x+t));
    float s=pow(max(0.,riffle*current),4.);
    ALBEDO=mix(vec3(.067,.081,.046),vec3(.164,.161,.094),.53+.23*current+.21*riffle);
    ROUGHNESS=.31+.12*current;
    NORMAL=normalize(NORMAL+vec3(.04*current,.0,.095*riffle));
    EMISSION=vec3(.095,.099,.083)*s+vec3(.011,.017,.013);
}
