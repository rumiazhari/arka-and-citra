shader_type canvas_item;
render_mode unshaded;

uniform vec2 ground_origin;
uniform vec2 ground_right;
uniform vec2 ground_down;
uniform vec2 half_extent;

void fragment() {
    vec2 p = UV * 2. - 1.;
    float edge = smoothstep(.47, 1.7, dot(p,p));
    float foot = smoothstep(.79, 1., UV.y);
    float header = (1.-smoothstep(.0,.22,UV.y)) * (1.-smoothstep(.08,.39,UV.x));
    vec2 ground = ground_origin + UV.x*ground_right + UV.y*ground_down;
    vec2 margin = half_extent - abs(ground);
    float boundary = 1.-smoothstep(.15,3.2,min(margin.x,margin.y));
    COLOR = vec4(.035,.064,.073, max(boundary, .29*edge + .55*foot + .59*header));
}
