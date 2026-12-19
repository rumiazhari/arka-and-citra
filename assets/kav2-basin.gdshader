shader_type spatial;
render_mode cull_disabled;

// One wet basin surface, one shared material. UV is metres from the actual
// nozzle on the horizontal plane. On the thin stream, UV.y is height along it.
// Do not sample the screen/depth texture; this also works in Compatibility.
void fragment() {
    float running = step(0.5, COLOR.g);
    float phase = TIME * 1.24 + COLOR.b * 4.0;
    if (COLOR.r > .5) {
        float ripple = sin(UV.y * 47.0 + phase * 13.2 + 0.6 * sin(phase * 4.0));
        float glint = pow(max(0.0, ripple), 5.0);
        ALBEDO = mix(vec3(.126,.178,.170),vec3(.310,.375,.329), glint);
        ROUGHNESS = .27 + .10 * glint;
        SPECULAR = .60;
    } else {
        float d = length(UV);
        float envelope = (1.0 - smoothstep(.035, .48, d)) * running;
        float wave = sin(d * 83.0 - phase * 8.0);
        vec2 slope = UV / max(d, .004) * wave * envelope;
        float idle = .012 * sin(UV.x * 22.0 + UV.y * 17.0 + phase * .54);
        float rim = smoothstep(.83, .99, wave) * envelope;
        ALBEDO = vec3(.067,.104,.095) + vec3(.023,.030,.023) * rim + idle;
        ROUGHNESS = .31 + .12 * abs(wave) * envelope;
        SPECULAR = .61;
        vec3 world_n = normalize(vec3(.092*slope.x,1.,.092*slope.y));
        NORMAL = normalize(mat3(VIEW_MATRIX) * world_n);
    }
}
