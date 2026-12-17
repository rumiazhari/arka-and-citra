shader_type spatial;
render_mode world_vertex_coords, cull_disabled, diffuse_burley, specular_schlick_ggx;

// Alpha is linear height, unaffected by the sRGB conversion of the paint.
uniform sampler2D paint_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D relief_map : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec4 pigment : source_color;
uniform float tile_metres;
uniform float relief_metres;
uniform float metal;
uniform bool parallax;
uniform float wear;
uniform float rainfall;
uniform vec4 breeze;
uniform int surface_id;
varying vec3 site;
varying vec3 plane;

void vertex(){
    if(surface_id==11){
        float gust=breeze.y*(1.-smoothstep(18.,40.,length(VERTEX.xz-breeze.zw)));
        VERTEX+=vec3(.013,.002,.009)*gust*sin(dot(VERTEX.xz,vec2(.47,.23))-breeze.x*2.);
    }
    site=VERTEX;
    plane=NORMAL;
}

float wash(vec2 p){
    vec2 cell=floor(p);
    vec2 f=smoothstep(vec2(0.),vec2(1.),fract(p));
    vec4 i=dot(cell,vec2(1.,57.))+vec4(0.,1.,57.,58.);
    vec4 a=fract(sin(i)*4375.73);
    return mix(mix(a.x,a.y,f.x),mix(a.z,a.w,f.x),f.y);
}

// March through the same height field that generated the normals. Explicit
// gradients keep the chosen mip stable when adjacent rays stop at different layers.
vec2 occlusion_uv(vec2 origin,vec3 eye,vec2 dx,vec2 dy,float fade){
    float layers=mix(24.,10.,clamp(eye.z,0.,1.));
    vec2 stride=eye.xy/max(.22,eye.z)*relief_metres*fade/(tile_metres*layers);
    vec2 uv=origin;
    float depth=0.;
    float gap=1.-textureGrad(paint_map,uv,dx,dy).a;
    for(int i=0;i<24;i++){
        float old_gap=gap;
        depth+=1./layers;
        uv-=stride;
        gap=1.-textureGrad(paint_map,uv,dx,dy).a-depth;
        if(gap<=0.){
            uv+=stride*(-gap)/max(old_gap-gap,.00001);
            break;
        }
    }
    return uv;
}

void fragment(){
    vec3 n=normalize(plane);
    // Orthogonal metre axes on roof planes and vertical façades. Use a
    // fixed projection for curved tubes to avoid swimming around their seams.
    bool up=abs(n.y)>.68;
    bool masonry=surface_id==1 || surface_id==2 || surface_id==3;
    vec3 u=abs(n.x)>abs(n.z) && !up?vec3(0.,0.,1.):vec3(1.,0.,0.);
    if(masonry && !up)u=normalize(vec3(n.z,0.,-n.x));
    if((surface_id==5 || surface_id==6) && up && abs(n.y)<.999)
        u=normalize(vec3(n.z,0.,-n.x));
    vec3 v=up?vec3(0.,0.,1.):vec3(0.,-1.,0.);
    if(up && abs(u.z)>.001)v=normalize(cross(n,u));
    vec2 uv=vec2(dot(site,u),dot(site,v))/tile_metres;
    if(surface_id==1){
        // Vary the placement of exposed masonry across long plaster walls.
        // Warp before calculating gradients so all channels stay registered.
        vec2 shift=vec2(wash(uv*.77),wash(uv*.69+vec2(31.,17.)));
        uv+=(shift-.5)*vec2(.54,.32);
    }
    // Keep the bank-distance UVs for the original river current.
    if(surface_id==16){
        float bend=(UV.x-UV.y)*.5;
        uv.y+=.04*TIME+.032*sin(bend*.9+TIME*.21);
        uv.x+=.045*sin(uv.y*2.7+TIME*.45);
    }
    vec2 dx=dFdx(uv),dy=dFdy(uv);
    vec3 eye=mat3(INV_VIEW_MATRIX)*VIEW;
    if(dot(n,eye)<0.)n=-n;
    vec3 tangent=normalize(u-n*dot(u,n));
    vec3 bitangent=cross(n,tangent);
    bitangent*=dot(bitangent,v)<0.?-1.:1.;
    // Orthographic camera stands ~45 m above the actor at every zoom.
    // Its visible width gives a useful equivalent viewing distance.
    float distance_m=PROJECTION_MATRIX[3][3]>.5?1.65/PROJECTION_MATRIX[1][1]:length(VERTEX);
    float fade=1.-smoothstep(11.,23.,distance_m);
    if(parallax && fade>.001){
        vec3 ray=vec3(dot(eye,tangent),dot(eye,bitangent),dot(eye,n));
        uv=occlusion_uv(uv,ray,dx,dy,fade);
    }
    vec4 paint=textureGrad(paint_map,uv,dx,dy);
    vec4 relief=textureGrad(relief_map,uv,dx,dy);
    vec2 slope=relief.rg*2.-1.;
    float z=sqrt(max(.045,1.-dot(slope,slope)));
    vec3 bumped=normalize(n*z+tangent*slope.x+bitangent*slope.y);
    NORMAL=mat3(VIEW_MATRIX)*bumped;

    vec2 p=site.xz+site.y*vec2(.47,.92);
    float cloud=wash(p*.32)*.64+wash(p*1.27)*.36;
    float stain=smoothstep(.50,.78,cloud+.1*wear);
    float edge=1.-relief.b;
    vec3 tint=mix(COLOR.rgb,pigment.rgb,.18);
    // Neutral white vertices are used by several single-pigment meshes.
    if(min(COLOR.r,min(COLOR.g,COLOR.b))>.98)tint=pigment.rgb;
    if(surface_id==2){
        tint=mix(vec3(.43,.105,.044),vec3(.78,.305,.113),cloud);
        if(OUTPUT_IS_SRGB)tint=pow(tint,vec3(.4545))*.69;
    }
    if(surface_id==5)tint=mix(tint,vec3(.52,.115,.044),.64);
    if(surface_id==6)tint=mix(tint,vec3(.26,.342,.375),.60);
    if(surface_id==16){
        float margin=smoothstep(.40,4.7,min(UV.x,UV.y)+.7*(cloud-.5));
        tint=mix(vec3(.123,.081,.037),vec3(.052,.126,.124),margin);
    }
    if(surface_id==7)tint=mix(tint,vec3(.095,.129,.16),.32);
    vec3 base=tint*paint.rgb*mix(vec3(1.25,1.15,1.02),vec3(.70,.81,.91),stain);
    // Coarse chipped colour breaks live in world space independently of the repeat.
    base*=1.-.17*smoothstep(.62,.66,cloud+.07*paint.a);
    float wet=rainfall*(.26+.74*stain);
    if(surface_id==16)wet=0.;
    if(surface_id==7)wet=max(wet,smoothstep(.73,.78,cloud+.08*(1.-paint.a)));
    float oxide=smoothstep(.14,.39,paint.r-paint.b);
    if(surface_id==1){
        // Break up repeated flaked patches on long shared façades.
        float flakes=smoothstep(.08,.32,paint.r-paint.b);
        float damage=smoothstep(.39,.60,cloud+.06*wear);
        vec3 masonry_tint=mix(tint*.66,vec3(.36,.092,.036),damage);
        base=mix(base,masonry_tint,flakes*(.74-.19*damage));
    }
    ALBEDO=base*(1.-.31*wet);
    AO=clamp(relief.b*(1.-.21*stain*edge),.06,1.);
    AO_LIGHT_AFFECT=.32;
    METALLIC=metal*(1.-oxide);
    ROUGHNESS=clamp(mix(relief.a,.112,wet),.09,.98);
    SPECULAR=.42;
    if(surface_id==11)BACKLIGHT=ALBEDO*.32;
}
