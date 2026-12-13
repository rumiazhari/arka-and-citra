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

// Mineral grain from broad patches down to millimetre-sized pores.
float mineral(vec2 p) {
    mat2 turn=mat2(vec2(1.72,1.29),vec2(-1.29,1.72));
    float value=0.;
    float weight=.46;
    for(int i=0;i<6;i++){
        value+=weight*wash(p);
        p=turn*p+13.7;
        weight*=.56;
    }
    return value;
}

vec4 masonry(vec2 uv,float grain,float grit,float aa){
    vec2 course=uv/vec2(.242,.081);
    course+=vec2(.09,.21)*(grain-.5)+vec2(.026,.068)*(grit-.5);
    float row=floor(course.y);
    course.x+=.5*mod(row,2.)+.31*seed(vec2(row,1.)).x;
    course.x+=.17*wash(vec2(course.x*.84,row));
    vec2 id=floor(course);
    vec2 tile=fract(course)-.5;
    vec2 rnd=seed(id);
    tile.y+=tile.x*(rnd.x-.5)*.17;
    vec2 edge=abs(tile)*vec2(.242,.081)-vec2(.107,.028);
    float distance_to_edge=length(max(edge,vec2(0.)))+min(max(edge.x,edge.y),0.)-.007;
    float face=1.-smoothstep(-.003,.001+aa*.28,distance_to_edge);
    vec3 clay=mix(vec3(.165,.042,.023),vec3(.63,.205,.077),rnd.y);
    clay=mix(clay,vec3(.57,.312,.142),smoothstep(.79,.98,rnd.x));
    vec3 mortar=vec3(.30,.29,.272)*(.46+grain);
    vec3 color=mix(mortar,clay,face);
    color*=1.-.38*exp(-abs(distance_to_edge+.001)*390.);
    float detail=1.-smoothstep(.017,.064,aa);
    return vec4(mix(vec3(.34,.138,.072),color,detail),.008*face*detail);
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
    float broad = district_finish>.5 ? 0. : dab(lay*vec2(1.24,4.6));
    float fine = district_finish>.5 ? 0. : dab(vec2(sweep.x+.44*sweep.y, sweep.y-.44*sweep.x)*vec2(2.8,10.));
    float footprint = length(fwidth(p));
    float stroke = broad*(1.-smoothstep(.06,.19,footprint))
                 + .65*fine*(1.-smoothstep(.025,.083,footprint));
    float damp = flat_land ? 0. : 1.-smoothstep(.0,.72,world_pos.y+.29*stroke);
    float stain = smoothstep(.34,.79,pool+.24*stroke+.24*damp);
    vec3 base = mix(pigment.rgb,weathered.rgb,wear*stain);
    if (district_finish > .5) {
        vec2 uv=p/brush_scale;
        float aa=length(fwidth(uv));
        float grain=mineral(uv*6.7);
        float grit=mix(wash(uv*113.),.5,smoothstep(.004,.019,aa));
        float relief=.001*(grain-.5);
        base=pigment.rgb*(.93+.14*grain);
        if((substrate==1 || substrate==2) && !flat_land){
            // Lime wash over render over fired brick. Moisture rises from grade.
            float seep=mineral(uv*vec2(14.,1.4));
            float damp_zone=1.-smoothstep(.03,.87,world_pos.y+.65*(grain-.5));
            float deposit=mineral(uv*1.19)+.38*(grain-.5)+.22*(seep-.5)+.092*(grit-.5);
            float erosion=deposit+.166*damp_zone+.12*(wear-.36);
            vec4 brick=masonry(uv,grain,grit,aa);
            float loss=smoothstep(.633,.666,erosion);
            float breach=smoothstep(.782,.814,erosion);
            vec3 cement=mix(vec3(.123,.128,.131),vec3(.48,.471,.455),grain);
            vec3 coat=mix(pigment.rgb,vec3(.74,.738,.725),.19);
            coat*=.79+.38*seep+.17*(grain-.5);
            if(substrate==1){
                coat=vec3(.735,.73,.702);
                loss=smoothstep(.27,.37,deposit);
                breach=smoothstep(.36,.415,deposit);
            }
            base=mix(mix(coat,cement,loss),brick.rgb,breach);
            base*=1.-.32*damp_zone-.22*smoothstep(.62,.86,seep);
            base*=1.-.31*4.*loss*(1.-loss);
            relief+=-.002*loss+breach*(brick.a-.012);
        } else if(substrate==3 || substrate==4){
            float sheet=floor(uv.x/.78);
            float runoff=mineral(uv*vec2(18.,1.6));
            float oxide=.54*mineral(uv*2.6)+.46*runoff+.21*(grain-.5)+.12*(grit-.5);
            oxide+=.21*(seed(vec2(sheet,9.)).x-.5);
            float rust=smoothstep(.594,.632,oxide);
            vec3 patina=mix(vec3(.45,.142,.047),vec3(.09,.026,.016),smoothstep(.61,.775,oxide));
            if(substrate==4){
                float rib=sin(uv.x*67.)*(1.-smoothstep(.02,.065,aa));
                base*=.73+.155*rib+.52*runoff;
                relief+=.003*rib;
            }
            base=mix(base,patina,rust);
            METALLIC=.46*(1.-rust);
            relief+=.001*rust;
        }
        base*=1.+.42*(grain-.5)+.32*(grit-.5);
        vec3 dx=dFdx(VERTEX),dy=dFdy(VERTEX);
        vec3 r=cross(dy,NORMAL),s=cross(NORMAL,dx);
        float det=dot(dx,r);
        vec3 gradient=dFdx(relief)*r+dFdy(relief)*s;
        NORMAL=normalize(NORMAL-sign(det)*gradient/max(abs(det),.0000001));
    }
    vec3 tint = mix(vec3(.79,.94,1.09),vec3(1.14,1.02,.83),smoothstep(.22,.76,pool+.32*stroke));
    vec3 paint = base * mix(vec3(1.),tint,load_amount*1.8);
    paint *= 1.+load_amount*(stroke+.54*(pool-.5));
    if(district_finish>.5){paint=base;stain=0.;}
    paint *= mix(vec3(1.), COLOR.rgb, .75);
    float sky = pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
    ALBEDO = paint + glaze*vec3(.32,.48,.53)*(.08+sky);
    ROUGHNESS = clamp(roughness_value-.12*stain+.09*stroke,.19,1.);
    SPECULAR = .14+.31*glaze;
}
