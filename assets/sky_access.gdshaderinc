// Scalar indirect visibility in lot space. Sample above a slab to select
// the occupied level. Directional and lamp lighting use shadow maps.
uniform sampler2D sky_access : hint_default_white, filter_linear, repeat_disable;
float sky_visibility(vec3 p){
    vec2 uv=(p.xz-vec2(0.,40.))/160.+.5;
    vec4 levels=texture(sky_access,uv);
    float grade=(texture(sky_access,(floor(uv*2048.)+.5)/2048.).a*255.-128.)*.08;
    int storey=int(clamp(floor((p.y-grade+.1)/3.),0.,2.));
    return levels[storey];
}
