shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, world_vertex_coords, cull_disabled;

uniform int substrate = 0;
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
        // Keep clean pigment between bristle marks. All dimensions are metres.
        base=pigment.rgb*(1.04+.21*stroke);
        vec2 uv=p/brush_scale;
        float chip=wash(uv*9.)+.19*stroke;
        float relief=0.;
        if (substrate==1 && !flat_land) {
            vec2 course=uv/vec2(.258,.087)+.045*vec2(stroke,chip);
            course.x+=.5*mod(floor(course.y),2.);
            vec2 edge=min(fract(course),1.-fract(course))*vec2(.258,.087);
            float brick=smoothstep(.003,.009,min(edge.x,edge.y));
            vec3 fired=mix(vec3(.29,.062,.029),vec3(.73,.244,.084),seed(floor(course)).x);
            base=mix(vec3(.43,.355,.25),fired*(.82+.32*chip),brick);
            relief=.004*brick;
        } else if (substrate==2) {
            // Sparse fracture edges of a warped cellular field.
            vec2 q=uv*1.38+.11*vec2(wash(uv*5.),wash(uv*7.+8.))+.017*stroke;
            float first=8.,second=8.;
            for(int i=-1;i<=1;i++) for(int j=-1;j<=1;j++){
                vec2 offset=vec2(float(i),float(j));
                float d=length(offset+.15+.7*seed(floor(q)+offset)-fract(q));
                second=min(second,max(first,d));
                first=min(first,d);
            }
            float gap=second-first;
            float crack=(1.-smoothstep(.003,.017+footprint*.35,gap))*smoothstep(.49,.74,pool+.1*chip);
            base*=1.-.72*crack+.095*step(.66,chip);
            relief=-.003*crack;
        } else if (substrate>=3) {
            float oxide=wash(uv*vec2(3.,1.8))+.31*(chip-.5)+.09*stroke;
            float rust=smoothstep(.61,.66,oxide);
            vec3 patina=mix(vec3(.55,.17,.035),vec3(.15,.033,.013),smoothstep(.66,.81,oxide));
            if(substrate==4){
                float rib=sin(uv.x*67.);
                base*=1.+.155*rib*(1.-smoothstep(.02,.065,footprint));
            }
            base=mix(base,patina,rust);
            METALLIC=.51*(1.-rust);
            relief=.002*rust;
        }
        vec3 dx=dFdx(VERTEX),dy=dFdy(VERTEX);
        vec3 r=cross(dy,NORMAL),s=cross(NORMAL,dx);
        float det=dot(dx,r);
        vec3 gradient=dFdx(relief)*r+dFdy(relief)*s;
        NORMAL=normalize(NORMAL-sign(det)*gradient/max(abs(det),.0000001));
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
