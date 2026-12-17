shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D packed_stock : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normal_map : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D roughness_map : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec4 site_tint : source_color = vec4(0.5, 0.4, 0.3, 1.0);
uniform int ground_kind = 0;
uniform bool scanned_relief = false;
uniform bool detail_budget = true;
uniform bool soft_edge = false;
uniform float damp_bias = 0.0;
uniform float rain = 0.0;
varying vec3 sample_world;

float value_noise(vec2 p) {
    vec2 cell=floor(p);
    vec2 f=fract(p);
    f=f*f*(3.0-2.0*f);
    vec4 s=fract(sin(vec4(dot(cell,vec2(127.1,311.7)))+vec4(0.0,127.1,311.7,438.8))*43758.5453);
    return mix(mix(s.x,s.y,f.x),mix(s.z,s.w,f.x),f.y);
}
void vertex() {
    sample_world=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;
}
void fragment() {
    vec2 p=sample_world.xz;
    if(soft_edge) {
        vec2 margin=UV*2.0-1.0;
        float silhouette=0.90;
        if(length(margin)>silhouette+0.12*(value_noise(p*13.0)-0.5)) discard;
    }
    float meters=ground_kind==1 ? 2.1 : (ground_kind==2 ? 2.4 : (ground_kind==4 ? 1.55 : 2.3));
    vec2 uv=p/meters;
    // Second true scan, rotated and offset; wetness and the long-wave grade remain world anchored.
    vec2 alt=vec2(-uv.y,uv.x)*0.87+vec2(5.74,2.19);
    float breaks=detail_budget ? smoothstep(0.20,0.81,value_noise(p*.61)) : 0.0;
    vec3 scan;
    if(scanned_relief) {
        scan=texture(albedo_map,uv).rgb;
        if(detail_budget)scan=mix(scan,texture(albedo_map,alt).rgb,breaks*0.72);
        // Preserve the scanned contrast without letting already-dark mud crush to black in shade.
        if(ground_kind==5)scan=scan*1.12+vec3(.035,.020,.011);
    } else {
        // Original stock uses R=grain, G=height, B=seepage; it is not an RGB photograph.
        vec3 channels=texture(packed_stock,uv).rgb;
        if(detail_budget)channels=mix(channels,texture(packed_stock,alt).rgb,breaks*.72);
        float grit=clamp(channels.r*.79+channels.b*.21,0.,1.);
        vec3 base=ground_kind==1?vec3(.048,.048,.044):vec3(.190,.174,.151);
        vec3 top=ground_kind==1?vec3(.157,.153,.140):vec3(.489,.456,.409);
        scan=mix(base,top,grit);
    }
    float base_wet=ground_kind==5 ? .19 : (ground_kind==4 ? .07 : (ground_kind==3 ? .03 : 0.0));
    float wet=clamp(base_wet + damp_bias*.56 + rain*.71,0.0,1.0);
    float patch=value_noise(p*2.7);
    float micro=value_noise(p*24.0);
    float retained=clamp(wet*(.55+.63*patch),0.0,1.0);
    vec3 tint=clamp(site_tint.rgb+.40,vec3(.46),vec3(1.01));
    vec3 grain_tint=clamp(COLOR.rgb+.42,vec3(.68),vec3(1.18));
    vec3 tone=scan*tint*mix(vec3(1.0),grain_tint,.28)*(.91+.18*value_noise(p*.73));
    tone*=mix(1.0,ground_kind==5 ? .58 : .70,retained);
    ALBEDO=clamp(tone,vec3(0.0),vec3(.95));
    float rough=ground_kind==1 ? .89 : .82;
    vec2 bump=vec2(0.0);
    if(scanned_relief) {
        bump=texture(normal_map,uv).xy*2.0-1.0;
        rough=texture(roughness_map,uv).r;
        if(detail_budget) {
            vec2 n2=texture(normal_map,alt).xy*2.0-1.0;
            bump=mix(bump,vec2(n2.y,-n2.x),breaks*.72);
        }
    } else if(detail_budget) {
        float grey=texture(packed_stock,uv).g;
        float x_grey=texture(packed_stock,uv+vec2(.007,0.0)).g;
        float z_grey=texture(packed_stock,uv+vec2(0.0,.007)).g;
        bump=clamp(vec2(grey-x_grey,z_grey-grey)*1.5,vec2(-.22),vec2(.22));
    }
    vec3 nx=(VIEW_MATRIX*vec4(1.0,0.0,0.0,0.0)).xyz;
    vec3 nz=(VIEW_MATRIX*vec4(0.0,0.0,-1.0,0.0)).xyz;
    vec3 t=nx-NORMAL*dot(NORMAL,nx);
    vec3 b=nz-NORMAL*dot(NORMAL,nz);
    NORMAL=normalize(NORMAL + (t*bump.x+b*bump.y)*mix(.77,.43,retained));
    float gloss=ground_kind==5 ? .29 : (ground_kind==1 || ground_kind==2 ? .47 : .59);
    ROUGHNESS=clamp(mix(rough*.87+.10,gloss,retained)+.10*(micro-.5),.18,1.0);
    SPECULAR=mix(.27,.58,retained);
}
