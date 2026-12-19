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
