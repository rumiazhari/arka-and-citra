shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, depth_draw_never, depth_test_disabled;
// Composite before ink. Only near glossy pixels search the opaque colour
// buffer. Unresolved rays, sky and screen edges retain the underlying BRDF.
uniform sampler2D depth_buffer : hint_depth_texture, filter_nearest, repeat_disable;
uniform sampler2D scene : hint_screen_texture, filter_linear, repeat_disable;
#if CURRENT_RENDERER == RENDERER_FORWARD_PLUS
uniform sampler2D normals : hint_normal_roughness_texture, filter_nearest, repeat_disable;
#endif

void vertex(){POSITION=vec4(VERTEX.xy,1.,1.);}

float scene_z(vec2 uv,mat4 inv){
    float d=textureLod(depth_buffer,uv,0.).r;
    return -(inv[2].z*d+inv[3].z)/(inv[2].w*d+inv[3].w);
}

void fragment(){
    ALBEDO=vec3(0.); ALPHA=0.;
#if CURRENT_RENDERER == RENDERER_FORWARD_PLUS
    vec4 nr=textureLod(normals,SCREEN_UV,0.);
    float rough=nr.w;
    if(rough>.29 || PROJECTION_MATRIX[3][3]>.5)discard;
    vec4 p=INV_PROJECTION_MATRIX*vec4(SCREEN_UV*2.-1.,textureLod(depth_buffer,SCREEN_UV,0.).r,1.);
    vec3 start=p.xyz/p.w;
    if(-start.z>17. || -start.z<.12)discard;
    vec3 n=normalize(nr.xyz*2.-1.);
    vec3 eye=normalize(-start);
    vec3 ray=reflect(-eye,n);
    bool water=(mat3(INV_VIEW_MATRIX)*n).y>.96 && rough<.119;
    float gloss=1.-smoothstep(.095,.29,rough);
    if(ray.z>.78 || gloss<.03)discard;
    float grazing=1.-clamp(dot(n,eye),0.,1.);
    vec3 bias=start+n*.022;
    vec4 base=PROJECTION_MATRIX*vec4(bias,1.);
    vec4 dir=PROJECTION_MATRIX*vec4(ray,0.);
    float prev=.04;
    float step_size=.058+min(.14,-start.z*.019);
    // Advance in metres. Refine a crossing before the thickness test so a
    // distant foreground silhouette cannot streak across the water.
    for(int i=0;i<20;i++){
        float t=prev+step_size;
        vec4 clip=base+dir*t;
        if(clip.w<.06)break;
        vec2 uv=clip.xy/clip.w*.5+.5;
        if(any(lessThan(uv,vec2(.001))) || any(greaterThan(uv,vec2(.999))))break;
        float dz=-bias.z-t*ray.z-scene_z(uv,INV_PROJECTION_MATRIX);
        if(dz>=0.){
            float a=prev,b=t;
            for(int j=0;j<5;j++){
                float mid=(a+b)*.5;
                vec4 v=base+dir*mid;
                vec2 q=v.xy/v.w*.5+.5;
                if(-bias.z-mid*ray.z>scene_z(q,INV_PROJECTION_MATRIX)){b=mid;uv=q;}
                else a=mid;
            }
            float error=-bias.z-b*ray.z-scene_z(uv,INV_PROJECTION_MATRIX);
            vec2 edge=min(uv,1.-uv);
            float hit=(1.-smoothstep(.045,.24+.018*b,abs(error)))*smoothstep(.0,.055,min(edge.x,edge.y));
            hit*=smoothstep(.04,.18,b)*(1.-smoothstep(9.,17.,-start.z));
            vec3 sample_rgb=textureLod(scene,uv,0.).rgb;
            float weight=water?.56+.39*grazing:.26+.40*grazing*grazing;
            ALBEDO=sample_rgb*(water?vec3(.69,.78,.81):vec3(.85,.92,.96));
            ALPHA=hit*gloss*weight;
            break;
        }
        prev=t;
        step_size*=1.20;
    }
#endif
}
