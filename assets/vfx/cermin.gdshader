shader_type spatial;
render_mode unshaded, fog_disabled, cull_back;
uniform sampler2D image : source_color, filter_linear, repeat_disable;
uniform vec2 crop=vec2(1.);
uniform bool window=false;

void fragment(){
    vec2 uv=(UV-.5)*crop;
    vec3 reflection=texture(image,vec2(.5-uv.x,.5+uv.y)).rgb;
    vec2 margin=min(UV,1.-UV)*crop;
    float rim=smoothstep(.0,.016,min(margin.x,margin.y));
    float edge=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),4.);
    ALBEDO=reflection*vec3(.84,.93,.92)*mix(.56,1.,rim)+vec3(.015,.022,.025)*(.65+edge);
    if(window){
        ALBEDO=reflection*vec3(.23,.34,.39)+vec3(.021,.031,.031);
        ALPHA=rim*.76*(1.-smoothstep(1.65,2.30,length(VERTEX)));
    }else ALPHA=1.;
}
