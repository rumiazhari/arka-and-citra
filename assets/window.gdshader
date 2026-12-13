shader_type spatial;
render_mode cull_disabled, blend_mix, depth_draw_never, specular_schlick_ggx;
uniform sampler2D stock : filter_linear_mipmap, repeat_enable;
uniform vec4 pigment : source_color;
varying vec2 pane;
void vertex(){ pane=VERTEX.xy; }
void fragment(){
    if(!FRONT_FACING) NORMAL=-NORMAL;
    float soil=texture(stock,pane*.8).b;
    // Thin clear sheet, n = 1.52. Combine the two air interfaces.
    float fresnel=.0426+.9574*pow(1.-clamp(dot(VIEW,NORMAL),0.,1.),5.);
    float reflected=2.*fresnel/(1.+fresnel);
    ALBEDO=pigment.rgb*.28;
    ROUGHNESS=.06+.17*soil;
    SPECULAR=.51;
    ALPHA=clamp(reflected+.12*soil,0.,1.);
}
