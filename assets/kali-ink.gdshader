shader_type spatial;
render_mode world_vertex_coords, cull_disabled, diffuse_burley, specular_schlick_ggx;

// Alpha is linear height, unaffected by the sRGB conversion of the paint.
uniform sampler2D paint_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D relief_map : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec4 pigment : source_color;
uniform float tile_metres;
uniform float relief_metres;
uniform float metal;
#include "res://assets/kav2-weather.gdshaderinc"
uniform bool parallax;
// Low/mobile: still retain close relief, but stop the height search earlier.
uniform bool compact_relief=false;
uniform bool soffit = false;
uniform float wear;
uniform bool indoor_finish = false;
uniform float rainfall;
uniform float bounce_energy;
uniform vec4 breeze;
// Shared by an opened house's dry finishes, zero by default.
uniform vec4 ka_entry=vec4(0.);
uniform vec4 ka_entry_frame=vec4(0.);
uniform vec3 ka_entry_reach=vec3(0.);
uniform int surface_id;
varying vec3 site;
varying vec3 plane;

void vertex(){
    if(surface_id==11){
        float gust=breeze.y*(1.-smoothstep(18.,40.,length(VERTEX.xz-breeze.zw)));
        VERTEX+=vec3(.013,.002,.009)*gust*sin(dot(VERTEX.xz,vec2(.47,.23))-breeze.x*2.);
    }
    site=VERTEX;
    // Furniture assembled into one local bay still needs grain/weave aligned
    // to that bay's actual rotation. Reuse UV0 where these two finishes did
    // not consume it; distinct water, grade, wind and runoff are untouched.
    if(indoor_finish && (surface_id==8 || surface_id==10)){
        vec2 axis=MODEL_MATRIX[0].xz;
        UV=dot(axis,axis)>.01?normalize(axis):vec2(1.,0.);
    }
    // Keep printed pattern attached to its fabric, even as the free hem moves.
    if(surface_id==10 && UV2.x>.0001)
        VERTEX+=ka_linen_wind(VERTEX.xz,UV2.x,breeze);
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
    float layers=mix(compact_relief?12.:24.,compact_relief?6.:10.,clamp(eye.z,0.,1.));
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
    // Opaque front piers underneath built projecting bays share the UV2
    // storage of rigid triangles; their chart must NEVER become a water tag.
    bool shade_tag=abs(COLOR.a-235./255.)<.0025 || abs(COLOR.a-231./255.)<.0025;
    bool has_lip=masonry && !indoor_finish && UV.x>.99 && abs(plane.y)<.42 && shade_tag;
    float runoff_tag=has_lip?0.:UV2.y;
    float under_roof=has_lip?ka_eave_sky(UV2):0.;
    vec3 u=abs(n.x)>abs(n.z) && !up?vec3(0.,0.,1.):vec3(1.,0.,0.);
    bool trim=surface_id==4 && abs(n.y)<.98;
    if(((masonry || surface_id==6) && !up) || trim)u=normalize(vec3(n.z,0.,-n.x));
    if((surface_id==5 || surface_id==6) && up && abs(n.y)<.999)
        u=normalize(vec3(n.z,0.,-n.x));
    vec3 v=up?vec3(0.,0.,1.):vec3(0.,-1.,0.);
    if(trim || ((surface_id==5 || surface_id==6) && up && abs(n.y)<.999)){
        // Metres along the bevel or roof slope. Positive V always drains downhill.
        v=normalize(cross(n,u));
        if(v.y>0.)v=-v;
    }
    if(indoor_finish && (surface_id==8 || surface_id==10)){
        if(up){
            // Long shelf board, folded cloth and floor mat read along the
            // furniture's own axis, not diagonally across a neighbouring home.
            v=vec3(UV.x,0.,UV.y);
            u=vec3(-UV.y,0.,UV.x);
        }else if(abs(n.y)<.65){
            u=normalize(vec3(n.z,0.,-n.x));
        }
    }
    vec2 uv=vec2(dot(site,u),dot(site,v))/tile_metres;
    bool real_tile=false;
    if(surface_id==4 && indoor_finish && up){
        // Slabs carry actual unscaled metres from the front door; the first
        // course runs parallel to the jamb and its normal follows that same
        // frame. Other ceramic parts without a UV chart keep the fallback.
        mat3 courses=ka_tile_frame(dFdx(UV),dFdy(UV),dFdx(site),dFdy(site));
        if(courses[2].x>.5){u=courses[0];v=courses[1];uv=UV/tile_metres;real_tile=true;}
    }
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
    float fade=compact_relief?1.-smoothstep(6.,12.,distance_m):1.-smoothstep(11.,23.,distance_m);
    // The source plate depth (23–32 mm) describes a severely damaged
    // sample, not every intact patch of lime or poured footpath.
    float search_scale=(surface_id==1?.20:surface_id==2?.58:surface_id==3?.21:surface_id==7?.39:surface_id==14?.50:1.);
    if(parallax && fade>.001){
        vec3 ray=vec3(dot(eye,tangent),dot(eye,bitangent),dot(eye,n));
        uv=occlusion_uv(uv,ray,dx,dy,fade*search_scale,patch_mix);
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
    // Domestic stocks carry their original catalogue/paint pigments. Do not
    // tint a white rice tin the same ochre as its supporting street structure.
    vec3 tint=mix(COLOR.rgb,pigment.rgb,indoor_finish?.075:.18);
    // Neutral white vertices are used by several single-pigment meshes.
    if(min(COLOR.r,min(COLOR.g,COLOR.b))>.98)tint=pigment.rgb;
    if(surface_id==5)tint=mix(tint,vec3(.52,.115,.044),.64);
    // Do not neutralise all the painted upper-storey panels into the same blue.
    if(surface_id==6)tint=mix(tint,vec3(.33,.405,.42),up?.37:.19);
    if(surface_id==16){
        float margin=smoothstep(.40,4.7,min(UV.x,UV.y)+.7*(cloud-.5));
        tint=mix(vec3(.123,.081,.037),vec3(.052,.126,.124),margin);
    }
    if(surface_id==7)tint=mix(tint,vec3(.095,.129,.16),.32);
    vec3 base=tint*paint.rgb*mix(vec3(1.25,1.15,1.02),vec3(.70,.81,.91),stain);
    // Coarse chipped colour breaks live in world space independently of the repeat.
    base*=1.-.17*smoothstep(.62,.66,cloud+.07*paint.a);
    float oxide=smoothstep(.14,.39,paint.r-paint.b);
    if(surface_id==2){
        bool real_body=UV.x<.99 || has_lip || abs(COLOR.a-239./255.)<.0025;
        float grain=dot(paint.rgb,vec3(.23,.64,.13));
        if(real_body){
            // Real red brick and sand-cement bedding are different materials.
            // Wall units are 240 x 93 mm; grain or a scratch is not a black
            // mortar line. Keep slight firing variation within the kiln batch.
            float fired=fract(wear*7.49+.21);
            vec3 kiln=mix(vec3(.34,.137,.075),vec3(.48,.225,.125),fired);
            vec3 bedding=mix(vec3(.30,.269,.222),vec3(.39,.358,.296),.35+.45*cloud);
            if(OUTPUT_IS_SRGB){kiln=pow(kiln,vec3(.4545))*.82;bedding=pow(bedding,vec3(.4545))*.82;}
            vec2 course=vec2(dot(site,u),UV.x>.99?UV.y:dot(site,v));
            float joint=ka_laid_joint(course,fwidth(course),vec2(.24,.09333),.0041,.5);
            float relief_face=smoothstep(.21,.64,paint.a);
            vec3 terracotta=kiln*(.78+.16*grain+.095*relief_face+.07*(cloud-.5));
            base=mix(terracotta,bedding*(.87+.13*grain),joint*.85);
            bumped=normalize(mix(n,bumped,.44+.18*joint));
            relief.b=mix(1.,relief.b,.40+.12*joint);
            relief.a=mix(.79,.88,joint);edge*=.46;
        }else{
            // The shared shell batch also contains pigment-authored top rails,
            // transom returns and patched gables. They are not raw brick.
            base=tint*(.89+.10*grain);
            bumped=normalize(mix(n,bumped,.19));
            relief.b=mix(1.,relief.b,.23);relief.a=.76;edge*=.22;
        }
    }
    if(surface_id==6){
        // Read the existing corrugation and oxide channels. A newer sheet
        // diminishes oxide on just its panel, not on adjoining joists or doors.
        float along=dot(site,u),down=dot(site,v);
        float panel=clamp(wash(vec2(floor(along/.81)+.5,floor(down/2.85)+.5)),0.,1.);
        float replace=smoothstep(.67,.83,panel)*(1.-.40*wear);
        float lap=ka_lap_line(along-.10,.81,.009,fwidth(along));
        float hem=ka_lap_line(down+.22,2.85,.015,fwidth(down));
        float ridge=clamp(relief.b,0.,1.);
        vec3 zinc=tint*(.62+.43*ridge+.12*paint.a);
        base=mix(base,zinc,replace*.76);
        base*=1.-.22*lap-.18*hem;
        oxide*=1.-.86*replace;
        relief.a=mix(relief.a,.39,replace*(1.-.32*hem));
    }
    if(surface_id==4){
        // Preserve coloured glaze; the joints (low heights, occluded relief)
        // stay mineral/matte. A glazed tile should not look like varnished wood.
        float face=smoothstep(.24,.53,paint.a)*smoothstep(.32,.86,relief.b);
        vec3 glaze=tint*(.72+.35*paint.rgb);
        base=mix(base,glaze,.48*face);
        relief.a=mix(.70,clamp(relief.a,.26,.42),face);
        if(real_tile){
            // Household tiling is laid square and cleaned. Read the joint as
            // unglazed mortar; don't repeat the source sample's cracked tile
            // every 1.2 m across every kitchen, bed and classroom.
            float grout=ka_laid_joint(UV,fwidth(UV),vec2(.24),.0021,0.);
            float glaze_grain=dot(paint.rgb,vec3(.23,.64,.13));
            vec3 smooth_glaze=tint*(.87+.10*glaze_grain+.035*face);
            vec3 mortar=mix(tint,vec3(.38,.355,.30),.23)*.78;
            base=mix(smooth_glaze,mortar,grout*.86);
            bumped=normalize(mix(n,bumped,.17+.27*grout));
            relief.b=mix(1.,relief.b,.19+.29*grout);
            relief.a=mix(.385,.705,grout);
            edge*=.29;
        }
    }
    if(surface_id==1){
        // Paint maintenance differs between buildings. Interior wash is
        // smoother; outside patches concentrate low on the wall and on older lots.
        // Only explicitly surveyed ground-touching faces have UV.x == 1.
        // Elevated floors have no repeated "rising damp" horizon.
        bool grounded=UV.x>.99 && !indoor_finish && abs(plane.y)<.42;
        float wall_low=grounded?ka_plinth_damp(UV.y,cloud,wear):0.;
        float aged=ka_repair_mask(wear,cloud,wall_low);
        if(indoor_finish)aged*=.17;
        vec3 coat=ka_civil_finish(1,aged);
        float grain=dot(paint.rgb,vec3(.23,.64,.13));
        base=tint*mix(.95,clamp(grain,.14,1.25),coat.x);
        // One faint hand-mixed colour shift at lot scale, no blanket dark mould.
        base*=mix(vec3(.975,.981,.985),vec3(1.022,1.015,1.004),cloud);
        if(grounded){
            float mineral_height=mix(.10,.38,cloud);
            float salt=1.-smoothstep(.014,.065,abs(UV.y-mineral_height));
            base*=1.-.17*wall_low;
            base=mix(base,vec3(.45,.42,.34),salt*.085*aged);
        }
        float flakes=smoothstep(.14,.37,paint.r-paint.b);
        base=mix(base,mix(tint*.76,vec3(.40,.24,.15),.42),flakes*aged*.27);
        bumped=normalize(mix(n,bumped,coat.y));
        relief.b=mix(1.,relief.b,coat.z);edge*=coat.z;
        relief.a=mix(.86,relief.a,.22+.28*aged);
    }
    if(!soffit && (surface_id==3 || surface_id==7 || surface_id==14)){
        // The first game captures read as a dry river bed: a black fissure in
        // both colour and normals repeated every 2.3 m. Keep local repair and
        // true geometry boundaries, but separate material grain from joints.
        float collector=abs(runoff_tag);
        float repair=ka_repair_mask(wear,cloud,collector*.47);
        vec3 civil=ka_civil_finish(surface_id,repair);
        float lightness=dot(paint.rgb,vec3(.23,.64,.13));
        float mineral=mix(.90,clamp(lightness,.09,1.35),civil.x);
        base=tint*mineral*mix(vec3(.955,.962,.965),vec3(1.022,1.018,1.006),cloud);
        if(surface_id==14 && up){
            // In this source map the eight blocks by sixteen courses occupy
            // 1.8 m; its joint is sand, not a black pen line.
            vec2 course=vec2(dot(site,u),dot(site,v));
            base*=1.-.14*ka_paver_joint(course,fwidth(course));
        }
        bumped=normalize(mix(n,bumped,civil.y));
        relief.b=mix(1.,relief.b,civil.z);edge*=civil.z;
        relief.a=mix(surface_id==7?.86:.80,relief.a,.28+.20*repair);
    }
    // Sheltered tables, cloth, enamel and tools retain their local pigment.
    // Blend out *coarse weathering* but keep the existing authored map
    // values, joints and occlusion at contact edges. Exterior iron/timber is
    // unchanged, as are the ceramic, concrete and real-source wash response.
    if(indoor_finish && !soffit){
        vec3 finish=ka_shop_finish(surface_id,wear);
        if(finish.x>0.){
            float grain=dot(paint.rgb,vec3(.23,.64,.13));
            float contact=clamp(relief.b,0.,1.);
            vec3 maintained=tint*(.70+.25*grain+.065*contact);
            base=mix(base,maintained,finish.x);
            bumped=normalize(mix(n,bumped,finish.y));
            relief.a=mix(relief.a,finish.z,finish.x);
            edge*=mix(1.,.62,finish.x);
            if(surface_id==12)oxide*=1.-.70*finish.x;
        }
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
    bool floor_kind=paving || surface_id==3 || surface_id==4 || surface_id==15;
    float wet=0.,pool=0.;
    // Decide upper/lower face on ORIGINAL mesh normal, not its view-facing
    // normal; on two-sided wall meshes the underside must not collect water.
    // Some legacy upward sheets are wound with inverted normals. Tagged wash
    // pads/gutters are intentional receiving surfaces regardless of winding.
    bool receiving=floor_kind && (plane.y>.90 || (abs(runoff_tag)>.001 && abs(plane.y)>.90)) && !soffit;
    // A tagged running tap may wet its own surface under cover. Sky rain never
    // makes an untagged indoor floor or a roof soffit wet.
    if(!soffit && surface_id!=16 && ((!indoor_finish && rainfall>0.) || (receiving && runoff_tag<-.001))){
        if(receiving){
            vec2 film=ka_runoff_response(runoff_tag,indoor_finish?0.:rainfall,stain);
            wet=film.x;
            // Only collectors need a waterline. No new sampler, no height
            // fetch or fine noise at all for the untagged/dry middle of a gang.
            if(film.y>.001){
                float ground=paint.a;
                float waterline=.45+.39*film.y+.14*(cloud-.5);
                pool=film.y*smoothstep(-.08,.09,waterline-ground);
                bumped=normalize(mix(bumped,n,.88*pool));
            }
        }else{
            // Rain can damp an exposed wall even if the horizontal path is
            // almost dry; fabric, rubber, and painted goods are not puddles.
            wet=rainfall*(roof?.54+.30*stain:.13+.18*stain);
            if(abs(plane.y)<.42 && (masonry || surface_id==8)){
                float along=dot(site,u);
                float streak=wash(vec2(along*8.,site.y*.51));
                wet=rainfall*(.12+.12*stain+.34*smoothstep(.55,.77,streak));
            }
        }
    }
    // Less sky and little rain under a real protruding slab. Keep emissive
    // household goods, night lighting, side and upper walls independent.
    wet*=1.-.88*under_roof;
    base*=1.-.115*under_roof;
    NORMAL=mat3(VIEW_MATRIX)*bumped;
    float porosity=paving?.62:masonry || surface_id==8 || surface_id==15?.53:surface_id==5?.32:.16;
    ALBEDO=base*(1.-porosity*wet)*(1.-.25*pool);
    AO=mix(clamp(relief.b*(1.-.21*stain*edge),.06,1.),1.,pool)*(1.-.30*under_roof);
    AO_LIGHT_AFFECT=.32;
    METALLIC=metal*(1.-oxide);
    float film=roof?.115:paving?.38:.28;
    ROUGHNESS=mix(clamp(mix(relief.a,film,wet),.12,.98),.105,pool);
    SPECULAR=mix(.42,roof?.68:.51,wet);
    // Clear water has a second, smooth air/water interface above the stone.
    CLEARCOAT=.47*pool;
    CLEARCOAT_ROUGHNESS=.052;
    // A faint cool return from the upper hemisphere. Keep the residual
    // proportional to pigment and occlusion so pen lines stay black.
    vec3 bounce=mix(vec3(.026,.023,.021),vec3(.045,.064,.092),.5+.5*bumped.y);
    EMISSION=bounce*sqrt(max(ALBEDO,vec3(0.)))*AO*bounce_energy;
    if(indoor_finish && !soffit && ka_entry.w>.005){
        float aperture=ka_entrance_view(site-ka_entry.xyz,ka_entry_frame,ka_entry_reach);
        // Very short, pigmented sky contact, not an emissive luminous panel.
        // Damp soil or dark wood should not turn white when the door opens.
        float facing=clamp(.54+.48*dot(n,-vec3(ka_entry_frame.x,0.,ka_entry_frame.y))+.22*n.y,0.,1.);
        EMISSION+=ALBEDO*AO*vec3(.31,.38,.46)*aperture*ka_entry.w*facing;
    }
    if(surface_id==11)BACKLIGHT=ALBEDO*.32;
}
