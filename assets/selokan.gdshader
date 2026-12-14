shader_type spatial;
render_mode cull_disabled;
uniform float storm=0.0;
varying vec3 site;
void vertex(){
    site=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;
}
float hash(vec2 p){
    return fract(sin(dot(p,vec2(17.71,43.13)))*1721.83);
}
void fragment(){
    vec2 p=site.xz;
    vec2 tile=floor(p*3.2);
    float phase=fract(TIME*1.54+hash(tile));
    float radius=length(fract(p*3.2)-vec2(.5));
    float ring=storm*(1.-phase)*(1.-smoothstep(.0,.08,abs(radius-.46*phase)));
    float wave=sin(38.*p.y+sin(6.3*p.x+TIME)+.72*TIME);
    float streak=sin(p.x*25.+3.*wave+sin(7.*p.y-TIME));
    float silt=hash(floor(p*97.));
    vec3 dye=COLOR.rgb;
    // Narrow ripples break up reflected light, and wet fines gather on the edges.
    float grain=.89+.13*silt+.045*wave+.04*streak;
    vec3 reflected=vec3(.14,.18,.19)*(.52+.21*wave+.18*streak+.24*ring);
    // Polluted shallow water absorbs light; keep soft reflected ripples rather than pale opaque sheets.
    dye=mix(vec3(.075,.096,.053),dye,.29);
    ALBEDO=dye*grain*.68;
    EMISSION=reflected*.085+dye*.018+vec3(.018,.021,.016)*ring;
    ROUGHNESS=.63+.16*silt;
    SPECULAR=.12;
    NORMAL=normalize(NORMAL+vec3(.019*streak,.014*wave,.035*ring));
}
