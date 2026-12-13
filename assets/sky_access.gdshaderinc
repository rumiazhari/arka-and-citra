// Scalar indirect visibility in lot space. Sample above a slab to select
// the occupied level. Directional and lamp lighting use shadow maps.
uniform sampler2D sky_access : hint_default_white, filter_linear, repeat_disable;
float sky_visibility(vec3 p){
    vec2 uv=p.xz/64.+.5;
    vec4 levels=texture(sky_access,uv);
    int storey=int(clamp(floor((p.y+.035)/3.),0.,3.));
    return levels[storey];
}
