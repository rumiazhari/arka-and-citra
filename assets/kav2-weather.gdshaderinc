// Kali Anyar V2. These scalar functions are shared by the live spatial shader
// and the GPU probe. No sampler or per-house material is added by this layer.
// Runoff is mesh data, not a generic noise mask: 0 = untagged crown/terrace,
// >0 = edge/drain which can collect rain, <0 = fed by a nearby actual tap.
vec2 ka_runoff_response(float signed_weight, float rain, float pores) {
    float r = clamp(rain, 0.0, 1.0);
    float source = clamp(-signed_weight, 0.0, 1.0);
    float collector = clamp(abs(signed_weight), 0.0, 1.0);
    float groove = clamp(pores, 0.0, 1.0);
    float film = max(r*(0.15+0.10*groove), max(source,r*collector)*(0.80+0.18*groove));
    // No puddle on arbitrary untagged floor faces. Pore height is taken into
    // account later, only after the actual receiving surface has been tagged.
    float still_water = smoothstep(0.27,0.86,max(source,r*collector));
    return vec2(film,still_water);
}

float ka_plinth_damp(float real_height, float disorder, float maturity) {
    float edge = mix(0.10,0.38,clamp(disorder,0.0,1.0));
    return (1.0-smoothstep(edge-0.09,edge+0.075,real_height))
           * smoothstep(0.02,0.64,maturity);
}

// Width of a sheet lap in metres, not pixels. Antialias/attenuate when the
// footprint is wider than the feature; this must not shimmer in overhead view.
float ka_lap_line(float phase, float pitch, float width, float footprint) {
    float distance_m = abs(fract(phase/pitch+0.5)-0.5)*pitch;
    float aa=clamp(footprint,0.0005,0.16);
    return (1.0-smoothstep(0.30*width,width+aa,distance_m))*(1.0-smoothstep(width*1.5,width*8.0,aa));
}

// finish id -> preserved macro pigment / normal intensity / nominal roughness.
// Only selected sheltered materials use this. Shell timber, exposed sheet and
// raw public aprons keep their own outdoor response; these are not weather presets.
vec3 ka_shop_finish(int kind, float age) {
    vec3 finish=vec3(0.,1.,.62);
    if(kind==0)finish=vec3(.78,.37,.55);       // painted panel, storage box, enamel
    if(kind==8)finish=vec3(.60,.65,.56);       // indoor joinery: cut grain still reads
    if(kind==10)finish=vec3(.57,.69,.87);      // cloth/curtain: matte, not oxidised
    if(kind==12)finish=vec3(.69,.48,.35);      // cleaned iron: small satin highlights
    if(kind==17)finish=vec3(.70,.53,.82);      // rubber soles, hoses on returned stock
    finish.x*=1.-.42*clamp(age,0.,1.);
    return finish;
}

// Diffuse sky at the floor/wall immediately *inside* an actual doorway.
// Three sampled reaches in its local frame suppress spill behind obstructions.
// Height is measured above that home's floor, not above sea level.
float ka_entrance_view(vec3 delta,vec4 frame,vec3 reaches) {
    if(frame.z<.01)return 0.;
    float depth=dot(delta.xz,frame.xy);
    float side=dot(delta.xz,vec2(frame.y,-frame.x));
    float span=max(.12,frame.z+.08*max(0.,depth));
    float at=clamp(side/span,-1.,1.);
    float reach=mix(reaches.y,at<0.?reaches.x:reaches.z,min(1.,abs(at)/.76));
    if(reach<.06 || depth<-.025 || depth>reach || delta.y<-.04 || delta.y>=frame.w)return 0.;
    float in_width=1.-smoothstep(span*.68,span+.10,abs(side));
    float in_depth=1.-smoothstep(.02,max(.08,reach),max(depth,0.));
    float in_height=1.-smoothstep(frame.w*.62,frame.w,delta.y);
    return in_width*in_depth*in_height;
}

// UV2.x is an authored maximum free-tip bend in metres. Pins have exactly
// zero, so an awning or rail never slides off its mounting. Observer is
// identical for shadow and colour; paused weather/remote LOD stays static.
vec3 ka_linen_wind(vec2 site_xz, float mobility_m, vec4 breeze_sample) {
    float radius=length(site_xz-breeze_sample.zw);
    float scale=clamp(mobility_m,0.,.10)*clamp(breeze_sample.y,0.,1.)*(1.-smoothstep(18.,38.,radius));
    float phase=dot(site_xz,vec2(.438,.157));
    float sway=.69*sin(breeze_sample.x*1.64+phase)+.26*sin(breeze_sample.x*2.87-phase*.53);
    return scale*vec3(.88*sway,.12*abs(sway),.41*sway);
}

// U/V in actual world metres are not necessarily along X and Z. Recover the
// tangent/bitangent in the same frame as colour, relief and glaze. Third column
// is just a validity flag; a mesh without charts retains ordinary projection.
mat3 ka_tile_frame(vec2 sx,vec2 sy,vec3 px,vec3 py) {
    float uv_det=sx.x*sy.y-sx.y*sy.x;
    if(abs(uv_det)<=1e-11)return mat3(vec3(0.),vec3(0.),vec3(0.));
    return mat3(normalize((px*sy.y-py*sx.y)*sign(uv_det)),
                normalize((py*sx.x-px*sy.x)*sign(uv_det)),vec3(1.));
}

// Source plates are painterly (with fully black cracks). A finished slab
// is not an unscaled version of that plate. Return contrast / normal strength /
// retained contact occlusion for this construction, leaving cloth and clay alone.
vec3 ka_civil_finish(int kind,float old_repair) {
    float r=clamp(old_repair,0.,1.);
    if(kind==3)return mix(vec3(.13,.20,.24),vec3(.35,.39,.42),r);
    if(kind==7)return mix(vec3(.18,.26,.37),vec3(.45,.46,.52),r);
    if(kind==14)return mix(vec3(.25,.38,.42),vec3(.43,.50,.56),r);
    if(kind==1)return mix(vec3(.09,.16,.19),vec3(.44,.48,.54),r);
    return vec3(1.);
}

// Genuine grey sand-filled running joints on interlocking block, antialiased
// in metres. This cannot add a fracture to poured concrete or hot asphalt.
float ka_laid_joint(vec2 metre,vec2 px,vec2 cell,float halfseam,float bond){
    float row=floor(metre.y/cell.y);
    vec2 p=metre+vec2(mod(row,2.)*bond*cell.x,0.);
    vec2 d=abs(fract(p/cell+.5)-.5)*cell;
    vec2 w=clamp(px,vec2(.0003),vec2(.07));
    vec2 line=(1.-smoothstep(vec2(.57*halfseam),vec2(halfseam)+w,d))*
        (vec2(halfseam)/max(w,vec2(halfseam)));
    return max(line.x,line.y);
}
float ka_paver_joint(vec2 metre,vec2 px){
    return ka_laid_joint(metre,px,vec2(.225,.1125),.0028,.5);
}
// Reveal a small contiguous repair only if the finish is actually old. Low
// contact can age locally at a damp plinth; it must not marble a whole block.
float ka_repair_mask(float coat_age,float passage,float contact){
    float o=smoothstep(.30,.66,coat_age);
    return clamp(o*smoothstep(.68,.88,passage)+.54*contact*(.35+.65*o),0.,1.);
}

// A finite overhang occludes a portion of diffuse skylight on its actual
// rear wall. x is metres across / true halfspan; y is metres above underside /
// true projection. The open street, unroofed parcels and upper storeys are not
// assigned this chart. This is not a universal dark stripe at a fixed height.
float ka_eave_sky(vec2 chart){
    float below=-chart.y;
    float lateral=1.-smoothstep(.70,1.17,abs(chart.x));
    return lateral*smoothstep(-.08,.04,below)*(1.-smoothstep(.06,2.67,below));
}

// Receiving widths and crossings come from the actual canal & built deck.
// Return open-channel fraction, local sky availability and tread polish. The
// two sides of a bank or central tap never become green water by association.
vec3 ka_channel_span(float bank,float along,vec2 crossings,float bridge_half,float across_deck){
    float open= smoothstep(.18,3.65,bank);
    float to_bridge=min(abs(along-crossings.x),abs(along-crossings.y));
    float sky= smoothstep(max(.08,bridge_half-.62),bridge_half+1.15,to_bridge);
    float tread=1.-smoothstep(.29,1.27,abs(across_deck));
    return vec3(open,sky,tread);
}

// Invert the local UV Jacobian: UV travel -> screen pixels along that same
// direction. A max-footprint approximation drops too much grazing relief on
// narrow slanted ridges. On a singular chart, retain old relief (safe default).
float ka_relief_visibility(vec2 travel,vec2 d_uvx,vec2 d_uvy) {
    if(dot(travel,travel)<1e-14)return 0.;
    float det=d_uvx.x*d_uvy.y-d_uvx.y*d_uvy.x;
    if(abs(det)<1e-12)return 1.;
    vec2 px=vec2(travel.x*d_uvy.y-travel.y*d_uvy.x,
                 d_uvx.x*travel.y-d_uvx.y*travel.x)/det;
    return smoothstep(.27,.91,length(px));
}

// Broad diffuse entry through real frosted/louvred glass, not a sun rectangle.
// Same-side and partition reaches are geometric, not a room-wide gradient.
float ka_window_diffuse(vec3 delta,vec4 frame,vec3 reach) {
    float d=dot(delta.xz,frame.xy);
    if(d<.022 || frame.z<=.05 || frame.w<=.06)return 0.;
    float side=dot(delta.xz,vec2(frame.y,-frame.x));
    float spread=frame.z+.37*d;
    float raystop=mix(reach.y,side<0.?reach.x:reach.z,clamp(abs(side)/(.72*spread),0.,1.));
    if(d>=raystop || abs(side)>=spread+.12)return 0.;
    float edge=1.-smoothstep(.63*spread,spread+.12,abs(side));
    float along=(1.-smoothstep(.14,max(.20,raystop),d));
    float fall=abs(delta.y+.23*d);
    float breadth=frame.w+.29*d;
    float high=1.-smoothstep(breadth*.83,breadth+.42,fall);
    return edge*along*high;
}
