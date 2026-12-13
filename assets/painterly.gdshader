shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, world_vertex_coords, cull_disabled;

uniform float district_finish = 0.;
uniform vec4 pigment : source_color;
uniform vec4 weathered : source_color;
uniform float wear : hint_range(0.0, 1.0);
uniform float brush_scale = 1.0;
uniform float load_amount = 0.35;
uniform float roughness_value = 0.91;
uniform float glaze = 0.0;
varying vec3 world_pos;
varying vec3 world_normal;

vec2 seed(vec2 cell) {
    vec3 h = fract(cell.xyx * vec3(.1031, .11369, .13787));
    h += dot(h, h.yzx + 19.19);
    return fract((h.xx + h.yz) * h.zy);
}

float wash(vec2 p) {
    vec2 i = floor(p);
    vec2 t = smoothstep(vec2(0.), vec2(1.), fract(p));
    return mix(mix(seed(i).x, seed(i+vec2(1,0)).x, t.x),
               mix(seed(i+vec2(0,1)).x, seed(i+1.).x, t.x), t.y);
}

// One tapered, split-bristle dab per staggered cell. Signed pigment
// lets adjacent marks lift the ground or deposit a darker scumble.
float dab(vec2 p) {
    p.x += seed(vec2(floor(p.y), 7.)).y;
    vec2 s = seed(floor(p));
    vec2 q = fract(p) * 2. - 1.;
    float v = q.y + (s.x-.5) * (.68*q.x + .32);
    float tooth = seed(vec2(floor(v*6.), s.y)).x;
    float cut = abs(v) + .28*q.x*q.x + .14*q.x + .19*tooth;
    float mask = (1.-smoothstep(.45,.78,cut)) * (1.-smoothstep(.68,1.,abs(q.x)));
    return mask * (s.y*2.-1.) * (.6+.6*tooth);
}

void vertex() {
    world_pos = VERTEX;
    world_normal = NORMAL;
}

void fragment() {
    if (!FRONT_FACING) { NORMAL = -NORMAL; }
    vec3 n = abs(world_normal);
    bool flat_land = n.y > max(n.x,n.z);
    vec2 p = flat_land ? world_pos.xz : (n.x > n.z ? world_pos.zy : world_pos.xy);
    p *= brush_scale;
    float pool = wash(p*.49);
    vec2 sweep = p + vec2(.16*pool, .38*wash(p*.86+5.));
    vec2 lay = vec2(sweep.x-.13*sweep.y, sweep.y+.13*sweep.x);
    float broad = dab(lay*vec2(1.24,4.6));
    float fine = dab(vec2(sweep.x+.44*sweep.y, sweep.y-.44*sweep.x)*vec2(2.8,10.));
    float footprint = length(fwidth(p));
    float stroke = broad*(1.-smoothstep(.06,.19,footprint))
                 + .65*fine*(1.-smoothstep(.025,.083,footprint));
    float damp = flat_land ? 0. : 1.-smoothstep(.0,.72,world_pos.y+.29*stroke);
    float stain = smoothstep(.34,.79,pool+.24*stroke+.24*damp);
    vec3 base = mix(pigment.rgb,weathered.rgb,wear*stain);
    if (district_finish > .5) {
        vec2 grain_uv = p + .18*vec2(pool,stain);
        float grit=wash(grain_uv*13.);
        float fleck=smoothstep(.53,.76,grit+.21*stroke);
        float streak=wash(grain_uv*vec2(6.,.48));
        float age=flat_land ? .32+.36*wash(grain_uv*.77) : .13+.74*streak;
        base*=mix(vec3(.64,.69,.63),vec3(1.23,1.15,1.04),smoothstep(.19,.82,age));
        base=mix(base,vec3(.18,.14,.092),fleck*.21);
    }
    vec3 tint = mix(vec3(.79,.94,1.09),vec3(1.14,1.02,.83),smoothstep(.22,.76,pool+.32*stroke));
    vec3 paint = base * mix(vec3(1.),tint,load_amount*1.8);
    paint *= 1.+load_amount*(stroke+.54*(pool-.5));
    paint *= mix(vec3(1.), COLOR.rgb, .75);
    float sky = pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
    ALBEDO = paint + glaze*vec3(.32,.48,.53)*(.08+sky);
    ROUGHNESS = clamp(roughness_value-.12*stain+.09*stroke,.19,1.);
    SPECULAR = .14+.31*glaze;
}
