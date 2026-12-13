shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, depth_draw_never, depth_test_disabled;
uniform sampler2D scene_depth : hint_depth_texture, filter_nearest, repeat_disable;
uniform sampler2D surfaces : hint_normal_roughness_texture, filter_nearest, repeat_disable;
void vertex(){POSITION=vec4(VERTEX.xy,1.,1.);}
float distance_at(vec2 uv,mat4 inv){
    vec4 p=inv*vec4(uv*2.-1.,textureLod(scene_depth,uv,0.).r,1.);
    return -p.z/p.w;
}
void fragment(){
    vec2 px=1./VIEWPORT_SIZE;
    float z=distance_at(SCREEN_UV,INV_PROJECTION_MATRIX);
    vec3 n=textureLod(surfaces,SCREEN_UV,0.).rgb*2.-1.;
    float edge=0.;
    for(int i=0;i<2;i++){
        vec2 offset=i==0?vec2(px.x,0.):vec2(0.,px.y);
        float a=distance_at(SCREEN_UV+offset,INV_PROJECTION_MATRIX)-z;
        float b=distance_at(SCREEN_UV-offset,INV_PROJECTION_MATRIX)-z;
        float crease=length(n-(textureLod(surfaces,SCREEN_UV+offset,0.).rgb*2.-1.));
        edge=max(edge,max(smoothstep(.10,.48,a+b),.46*smoothstep(.9,1.5,crease)));
    }
    ALBEDO=vec3(.014,.019,.018);
    ALPHA=.66*edge;
}
