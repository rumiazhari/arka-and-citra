shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, depth_draw_never, depth_test_disabled;
uniform sampler2D scene_depth : hint_depth_texture, filter_nearest, repeat_disable;
#if CURRENT_RENDERER == RENDERER_FORWARD_PLUS
uniform sampler2D normals : hint_normal_roughness_texture, filter_nearest, repeat_disable;
#endif

void vertex(){POSITION=vec4(VERTEX.xy,1.,1.);}
float linear_depth(vec2 uv,mat4 inverse_projection){
    float d=textureLod(scene_depth,uv,0.).r;
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
    d=d*2.-1.;
#endif
    vec4 p=inverse_projection*vec4(uv*2.-1.,d,1.);
    return -p.z/p.w;
}
void fragment(){
    float z=linear_depth(SCREEN_UV,INV_PROJECTION_MATRIX);
    float footprint=2./(VIEWPORT_SIZE.y*PROJECTION_MATRIX[1][1]);
    if(PROJECTION_MATRIX[3][3]<.5)footprint*=z;
    float line=0.;
    for(int i=0;i<2;i++){
        vec2 step_uv=(i==0?vec2(1.,0.):vec2(0.,1.))/VIEWPORT_SIZE;
        float a=linear_depth(SCREEN_UV-step_uv,INV_PROJECTION_MATRIX)-z;
        float b=linear_depth(SCREEN_UV+step_uv,INV_PROJECTION_MATRIX)-z;
        // Perspective projects a plane linearly in reciprocal depth.
        // Express that second difference in metres at the centre sample,
        // avoiding a false horizon band on streets seen at grazing angles.
        if(PROJECTION_MATRIX[3][3]<.5){
            a*=z/max(.0001,z+a);
            b*=z/max(.0001,z+b);
        }
        // Ink the near side of a silhouette, including the one-pixel fringe.
        float fold=abs(a+b)/max(.001,footprint);
        // A frame or kettle rim is a useful silhouette; a tiny join in
        // a pale rendered wall is not a black perimeter on both sides.
        float contour=smoothstep(1.6,4.4,fold);
        float separation=max(abs(a),abs(b));
        float geometry=smoothstep(.05,.42,separation);
        line=max(line,contour*mix(.40,.92,geometry)*(a+b>0.?1.:.40));
#if CURRENT_RENDERER == RENDERER_FORWARD_PLUS
        vec3 left=textureLod(normals,SCREEN_UV-step_uv,0.).rgb*2.-1.;
        vec3 right=textureLod(normals,SCREEN_UV+step_uv,0.).rgb*2.-1.;
        // Require a geometric change as well as a normal discontinuity.
        // Flat depth over a steep mortar normal is deliberately left alone.
        float crease=smoothstep(.38,.94,1.-dot(left,right))*smoothstep(.09,.5,fold);
        line=max(line,crease*.46);
#endif
    }
    // Ink sits in the same humid air as the wall it describes.
    if(PROJECTION_MATRIX[3][3]<.5)line*=exp(-max(0.,z-9.)*.021);
    // Warm graphite, not a black marker. Compatibility writes sRGB here.
    ALBEDO=OUTPUT_IS_SRGB?vec3(.10,.09,.085):vec3(.010,.008,.007);
    ALPHA=line;
}
