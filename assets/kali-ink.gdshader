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
uniform bool soffit = false;
uniform float wear;
uniform bool indoor_finish = false;
uniform float rainfall;
uniform float bounce_energy;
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

// Carry the plaster blend through the height search too. A detached
// colour overlay would leave shadows and parallax at the old chip edges.
vec4 pigment_at(vec2 uv,vec2 dx,vec2 dy,float patch_mix){
    vec4 a=textureGrad(paint_map,uv,dx,dy);
    if(patch_mix>0.){
        vec4 b=textureGrad(paint_map,uv*.727+vec2(.42,.19),dx*.727,dy*.727);
        a=mix(a,b,patch_mix);
    }
    return a;
}

// March through the same height field that generated the normals. Explicit
// gradients keep the chosen mip stable when adjacent rays stop at different layers.
vec2 occlusion_uv(vec2 origin,vec3 eye,vec2 dx,vec2 dy,float fade,float patch_mix){
    float layers=mix(24.,10.,clamp(eye.z,0.,1.));
    vec2 stride=eye.xy/max(.22,eye.z)*relief_metres*fade/(tile_metres*layers);
    vec2 uv=origin;
    float depth=0.;
    float gap=1.-pigment_at(uv,dx,dy,patch_mix).a;
    for(int i=0;i<24;i++){
        float old_gap=gap;
        depth+=1./layers;
        uv-=stride;
        gap=1.-pigment_at(uv,dx,dy,patch_mix).a-depth;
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
    bool trim=surface_id==4 && abs(n.y)<.98;
    if((masonry && !up) || trim)u=normalize(vec3(n.z,0.,-n.x));
    if((surface_id==5 || surface_id==6) && up && abs(n.y)<.999)
        u=normalize(vec3(n.z,0.,-n.x));
    vec3 v=up?vec3(0.,0.,1.):vec3(0.,-1.,0.);
    if(trim || ((surface_id==5 || surface_id==6) && up && abs(n.y)<.999)){
        // Metres along the bevel or roof slope. Positive V always drains downhill.
        v=normalize(cross(n,u));
        if(v.y>0.)v=-v;
    }
    vec2 uv=vec2(dot(site,u),dot(site,v))/tile_metres;
    float patch_mix=0.;
    if(surface_id==1){
        vec2 wall=site.xz+site.y*vec2(.49,-.83);
        float mask=wash(wall*.66)*.69+wash(wall*1.91)*.23+wash(wall*5.1)*.08;
        patch_mix=smoothstep(.41,.58,mask);
        // Vary the placement of exposed masonry across long plaster walls.
        // Warp before calculating gradients so all channels stay registered.
        vec2 shift=vec2(wash(uv*.77),wash(uv*.69+vec2(31.,17.)));
        uv+=(shift-.5)*vec2(.29,.17);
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
        uv=occlusion_uv(uv,ray,dx,dy,fade,patch_mix);
    }
    vec4 paint=pigment_at(uv,dx,dy,patch_mix);
    vec4 relief=textureGrad(relief_map,uv,dx,dy);
    if(patch_mix>0.){
        vec4 alt=textureGrad(relief_map,uv*.727+vec2(.42,.19),dx*.727,dy*.727);
        alt.rg=(alt.rg-.5)*.727+.5;
        relief=mix(relief,alt,patch_mix);
    }
    vec2 slope=relief.rg*2.-1.;
    float z=sqrt(max(.045,1.-dot(slope,slope)));
    vec3 bumped=normalize(n*z+tangent*slope.x+bitangent*slope.y);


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
    float oxide=smoothstep(.14,.39,paint.r-paint.b);
    if(surface_id==1){
        // Paint maintenance differs between buildings. Interior wash is
        // smoother; outside patches concentrate low on the wall and on older lots.
        float wall_low=1.-smoothstep(.25,1.45,fract(site.y*.335)*2.98);
        float material_age=smoothstep(.09,.61,wear);
        float damage=smoothstep(.49,.72,cloud+.11*material_age);
        float age_amount=indoor_finish?.08:mix(.13,.70,material_age);
        float paint_strength=indoor_finish?.28:mix(.46,.87,material_age);
        base=tint*mix(vec3(.87),paint.rgb,paint_strength);
        base*=1.-(.07+.10*age_amount)*stain;
        float flakes=smoothstep(.12,.39,paint.r-paint.b);
        vec3 masonry_tint=mix(tint*.63,vec3(.42,.22,.13),damage);
        base=mix(base,masonry_tint,flakes*damage*age_amount*(.40+.60*wall_low));
        bumped=normalize(mix(n,bumped,indoor_finish?.38:mix(.62,.92,material_age)));
        edge*=indoor_finish?.37:mix(.55,.98,material_age);
    }
    if(soffit){
        // Thin chalk paint on the underside of the deck. Keep only
        // faint moisture blooms and the fine grain of the paint normal.
        base=tint*(.93+.07*paint.rgb)*(1.-.115*smoothstep(.46,.74,cloud));
        bumped=normalize(mix(n,bumped,.12));
        relief.ba=vec2(.98,.91);
        edge=.02;
    }
    bool paving=surface_id==7 || surface_id==14;
    bool roof=surface_id==5 || surface_id==6;
    float wet=0.,pool=0.;
    if(rainfall>0. && surface_id!=16){
        wet=rainfall*(.65+.35*stain);
        if(abs(n.y)<.42 && (masonry || surface_id==8)){
            // Narrow streams under the eaves, slowly varying with height.
            float along=dot(site,u);
            float streak=wash(vec2(along*8.,site.y*.51))*.66+
                         wash(vec2(along*29.+.12*cloud,site.y*1.33))*.34;
            wet=rainfall*(.48+.12*stain+.40*smoothstep(.49,.68,streak));
        }
        if(paving && n.y>.94){
            // A local waterline spreads from the gutters into depressions.
            // The filtered height collects runoff, the fine sample keeps
            // individual pores and the top edges of pavers above the water.
            vec2 q=site.xz;
            float basin=.56*wash(q*.94)+.28*wash(q*2.46)+.16*wash(q*6.2);
            float ground=mix(paint.a,textureLod(paint_map,uv,2.).a,.42);
            float level=(surface_id==14?.603:.598)+1.43*(basin-.5)-.52*(1.-rainfall);
            pool=rainfall*smoothstep(-.042,.052,level-ground);
            bumped=normalize(mix(bumped,n,.995*pool));
        }
    }
    NORMAL=mat3(VIEW_MATRIX)*bumped;
    float porosity=paving?.62:masonry || surface_id==8 || surface_id==15?.53:surface_id==5?.32:.16;
    ALBEDO=base*(1.-porosity*wet)*(1.-.25*pool);
    AO=mix(clamp(relief.b*(1.-.21*stain*edge),.06,1.),1.,pool);
    AO_LIGHT_AFFECT=.32;
    METALLIC=metal*(1.-oxide);
    float film=roof?.115:paving?.38:.28;
    ROUGHNESS=mix(clamp(mix(relief.a,film,wet),.09,.98),.052,pool);
    SPECULAR=mix(.42,roof?.68:.51,wet);
    // Clear water has a second, smooth air/water interface above the stone.
    CLEARCOAT=.63*pool;
    CLEARCOAT_ROUGHNESS=.052;
    // A faint cool return from the upper hemisphere. Keep the residual
    // proportional to pigment and occlusion so pen lines stay black.
    vec3 bounce=mix(vec3(.026,.023,.021),vec3(.045,.064,.092),.5+.5*bumped.y);
    EMISSION=bounce*sqrt(max(ALBEDO,vec3(0.)))*AO*bounce_energy;
    if(surface_id==11)BACKLIGHT=ALBEDO*.32;
}
