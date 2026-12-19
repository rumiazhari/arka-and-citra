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
