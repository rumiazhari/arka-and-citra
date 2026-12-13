shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, world_vertex_coords, cull_disabled;

uniform int surface_id;
uniform vec4 pigment : source_color;
uniform float wear;
varying vec3 local_pos;
varying vec3 axis;
varying float elevation;
void vertex(){
    local_pos=(inverse(MODEL_MATRIX)*vec4(VERTEX,1.)).xyz;
    axis=abs(transpose(mat3(MODEL_MATRIX))*NORMAL);
    elevation=VERTEX.y;
}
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

void fragment(){
    if(!FRONT_FACING) NORMAL=-NORMAL;
    vec3 n=normalize(abs(axis));
    bool flat_land=n.y>max(n.x,n.z);
    vec2 p=flat_land?local_pos.xz:(n.x>n.z?local_pos.zy:local_pos.xy);
    vec3 base=pigment.rgb;
    float metal_fraction=0.;
    int substrate=surface_id==2?1:(surface_id==1?2:(surface_id==12?3:(surface_id==6?4:0)));
    vec2 uv=p;
        float aa=length(fwidth(uv));
        float grain=mineral(uv*6.7);
        float grit=mix(wash(uv*113.),.5,smoothstep(.004,.019,aa));
        float relief=.001*(grain-.5);
        base=pigment.rgb*(.93+.14*grain);
        if((substrate==1 || substrate==2) && !flat_land){
            // Lime wash over render over fired brick. Moisture rises from grade.
            float seep=mineral(uv*vec2(14.,1.4));
            float damp_zone=1.-smoothstep(.03,.87,elevation+.65*(grain-.5));
            float deposit=mineral(uv*1.19)+.38*(grain-.5)+.22*(seep-.5)+.092*(grit-.5);
            float erosion=deposit+.103*damp_zone+.12*(wear-.36);
            vec4 brick=masonry(uv,grain,grit,aa);
            float loss=smoothstep(.68,.74,erosion);
            float breach=smoothstep(.83,.89,erosion);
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
            metal_fraction=.76*(1.-rust);
            relief+=.001*rust;
        }
        base*=1.+.42*(grain-.5)+.32*(grit-.5);
        vec3 dx=dFdx(VERTEX),dy=dFdy(VERTEX);
        vec3 r=cross(dy,NORMAL),s=cross(NORMAL,dx);
        float det=dot(dx,r);
        vec3 gradient=dFdx(relief)*r+dFdy(relief)*s;
        NORMAL=normalize(NORMAL-sign(det)*gradient/max(abs(det),.0000001));
    ALBEDO=base*mix(vec3(1.),COLOR.rgb,.8);
    METALLIC=metal_fraction;
    ROUGHNESS=surface_id==9?.23:(surface_id==4?.39:(metal_fraction>.2?.52:.84));
    SPECULAR=surface_id==9?.42:.24;
}
