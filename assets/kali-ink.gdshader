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
#include "res://assets/kumuh.gdshaderinc"
#include "res://assets/vfx/permukaan.gdshaderinc"
uniform bool parallax;
// Low/mobile: still retain close relief, but stop the height search earlier.
uniform bool compact_relief=false;
// Optional measured-budget comparison, disabled unless explicitly requested.
uniform bool measured_relief=false;
uniform bool soffit = false;
uniform float wear;
uniform bool indoor_finish = false;
// Bodies that travel: pigment is fixed to the object, never to the street.
uniform bool carried=false;
uniform float rainfall;
uniform float bounce_energy;
uniform vec2 ka_bridges=vec2(224.,601.);
uniform vec3 ka_canal=vec3(1.66,1.,1.); // built halfwidth, day amount, clock runs

uniform vec4 breeze;
// Shared by an opened house's dry finishes, zero by default.
uniform vec4 ka_entry=vec4(0.);
uniform vec4 ka_entry_frame=vec4(0.);
uniform vec3 ka_entry_reach=vec3(0.);
uniform vec4 ka_story=vec4(0.);
uniform vec4 ka_sash_pos[3];
uniform vec4 ka_sash_frame[3];
uniform vec4 ka_sash_limit[3];
uniform int surface_id;
// Only in the copy used while a building is being visited: old houses lean
// on each other, and what leans across its walls is not drawn indoors.
#ifdef RUMAH_BUKA
uniform int rumah_n=0;
uniform vec4 rumah_y=vec4(0.);
uniform vec2 rumah_v[12];
bool masuk_rumah(vec3 p,vec3 n){
    if(p.y<rumah_y.x+.02||p.y>rumah_y.y)return false;
    bool dalam=false;float dekat=99.;vec2 ke=vec2(0.);
    for(int i=0,j=rumah_n-1;i<rumah_n;j=i++){
        vec2 a=rumah_v[i],b=rumah_v[j];
        if((a.y>p.z)!=(b.y>p.z)&&p.x<(b.x-a.x)*(p.z-a.y)/(b.y-a.y)+a.x)dalam=!dalam;
        vec2 e=b-a,q=a+e*clamp(dot(p.xz-a,e)/max(1e-6,dot(e,e)),0.,1.);float d=distance(p.xz,q);
        if(d<dekat){dekat=d;ke=q;}
    }
    if(!dalam||dekat<.0005)return false;
    float arah=dot(n.xz,(p.xz-ke)/dekat);
    return arah>.3||dekat<.30&&arah>-.3;
}
#endif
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
    if(carried)site=(inverse(MODEL_MATRIX)*vec4(VERTEX,1.)).xyz;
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
#ifdef RUMAH_BUKA
    if(rumah_n>2&&masuk_rumah(site,normalize(cross(dFdy(site),dFdx(site)))))discard;
#endif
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
    vec3 channel=vec3(1.);
    // The actual bank-distance chart follows each turn of the surveyed river.
    // Freeze only its clock in still-photos and when physical weather is paused.
    if(surface_id==16){
        channel=ka_channel_span(min(UV.x,UV.y),site.z,ka_bridges,ka_canal.x,0.);
        vec2 water_m=vec2(UV.x,site.z);
        mat3 current=ka_tile_frame(dFdx(water_m),dFdy(water_m),dFdx(site),dFdy(site));
        if(current[2].x>.5){u=current[0];v=current[1];}
        float tick=TIME*ka_canal.z;
        uv=(vec2(water_m.x*.76,water_m.y*.49+tick*.082)
            +vec2(.046,.019)*sin(water_m.y*.37+water_m.x*.25+tick*.31))/tile_metres;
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
        float resolved=1.;
        if(measured_relief){
            // Original depth field and material scale preserved. This is a
            // conservative upper bound: even the full traced source depth
            // could not offset a pigment by more than the projected distance.
            vec2 travel=(ray.xy/max(.22,ray.z))*relief_metres*(fade*search_scale)/tile_metres;
            resolved=ka_relief_visibility(travel,dx,dy);
        }
        if(resolved>.001)uv=occlusion_uv(uv,ray,dx,dy,fade*search_scale*resolved,patch_mix);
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
    bool glazed_splash=indoor_finish && surface_id==1 && abs(COLOR.a-223./255.)<.0025;
    bool cement_splash=indoor_finish && surface_id==1 && abs(COLOR.a-219./255.)<.0025;
    if(glazed_splash || cement_splash){
        // Reuses the interior skin draw call and its already present UV2.
        // The tile is not full-wall: only the real wet bay emits this shape.
        float grain=dot(paint.rgb,vec3(.23,.64,.13));
        float joint=glazed_splash?ka_laid_joint(UV2,fwidth(UV2),vec2(.19),.0023,0.):0.;
        base=tint*(glazed_splash?.895+.075*grain:.82+.145*grain)*(1.-.17*joint);
        bumped=normalize(mix(n,bumped,glazed_splash?.16:.22));
        relief.b=mix(1.,relief.b,.12+.14*joint);
        relief.a=glazed_splash?mix(.34,.70,joint):.74;edge*=.25;
    }
    bool bridge_board=surface_id==8 && !indoor_finish && abs(COLOR.a-227./255.)<.0025;
    if(bridge_board){
        // Boards run across the deck. Foot traffic softens only their upper
        // centre; side/end grain and replacement boards retain their own tone.
        float tread=ka_channel_span(0.,site.z,ka_bridges,1.66,UV.x).z*(up?1.:0.);
        float grain=dot(paint.rgb,vec3(.23,.64,.13));
        base=tint*mix(.87,clamp(grain,.13,1.24),mix(.39,.16,tread));
        bumped=normalize(mix(n,bumped,mix(.42,.20,tread)));
        relief.b=mix(1.,relief.b,.37-.13*tread);relief.a=mix(.77,.60,tread);
        edge*=.39-.13*tread;
    }
    if(surface_id==16){
        // Turbid, opaque channel: most colour comes from the broad water body
        // and real sky reflection, not pen-strokes pretending to be waves.
        // Jakarta river photographs are visual analogues, not water chemistry.
        vec3 edge_body=vec3(.118,.092,.054),mid_body=vec3(.081,.097,.078);
        if(OUTPUT_IS_SRGB){
            edge_body=pow(edge_body,vec3(.4545))*.82;mid_body=pow(mid_body,vec3(.4545))*.82;
        }
        base=mix(edge_body,mid_body,channel.x)*(.96+.034*cloud+.028*paint.a);
        bumped=normalize(mix(n,bumped,(.12+.17*channel.x)*(.79+.21*channel.y)));
        relief.b=.99;edge=.01;oxide=0.;
        relief.a=.20+.065*(1.-channel.x)+.04*stain;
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
    // Settlement grime. Exterior opaque construction only; people, foliage,
    // interiors, the river and soffits keep their own response.
    float genangan=0.;
    if(carried){
        // Enamel or painted ply with road film thickening toward the sills.
        float grain=dot(paint.rgb,vec3(.23,.64,.13));
        base=tint*(.72+.24*grain);
        float film=ku_fbm(site.zy*vec2(2.1,3.7)+site.x)*.8+.35*(1.-smoothstep(.15,.95,site.y));
        base=mix(base,ku_lin(vec3(.135,.098,.062)),smoothstep(.52,.95,film)*.62);
        bumped=normalize(mix(n,bumped,.10));relief.b=mix(1.,relief.b,.2);edge*=.2;oxide*=.15;
        relief.a=mix(relief.a,surface_id==0?.30:relief.a,.7);
    }else if(!indoor_finish && !soffit && surface_id!=16 && surface_id!=11){
        float grain=dot(paint.rgb,vec3(.23,.64,.13));
        float px=length(fwidth(site));
        bool dak=abs(COLOR.a-215./255.)<.0025;
        float luma=dot(base,vec3(.23,.64,.13));
        base=max(mix(vec3(luma),base,surface_id==2?.84:1.06),vec3(0.));
        base*=surface_id==10?.86:.80;
        if(n.y>.68 && !dak && (surface_id==7 || surface_id==14 || surface_id==3 || surface_id==15 || surface_id==4)){
            vec2 lane=UV.y<-.3?vec2(UV.x,-UV.y):vec2(0.);
            vec2 tilt=vec2(0.);float shade=1.;
            genangan=ku_ground(surface_id,site.xz,lane,grain,rainfall,px,base,tilt,relief.a,shade);
            bumped=normalize(mix(bumped,n,genangan)-vec3(tilt.x,0.,tilt.y));
            relief.b*=shade;
        }else if(!up && abs(plane.y)>=.42 && (surface_id==3 || surface_id==14 || surface_id==4)){
            base=mix(base*.46,ku_lin(vec3(.105,.080,.052)),smoothstep(.35,.7,ku_fbm(site.xz*2.3))*.6);
        }else if(up && surface_id==8){
            // Boards walked on in the rain go grey-brown, darkest at joints.
            base*=.40+.34*ku_fbm(site.xz*vec2(.9,2.3));
            base=mix(base,ku_lin(vec3(.075,.058,.042)),smoothstep(.45,.75,ku_fbm(site.xz*1.4+3.))*.6);
        }else if(up && (dak || surface_id==5 || surface_id==6)){
            vec2 fall=vec2(dot(site,u),dot(site,v));
            if(dak){
                base*=.45+.5*ku_fbm(site.xz*.6);
                float slick=smoothstep(.42,.66,ku_fbm(site.xz*1.1+6.));
                base=mix(base,ku_lin(vec3(.034,.037,.026)),slick*.72);
                relief.a=mix(relief.a,.9,slick);
            }else ku_roof(surface_id,fall,wear,grain,base,relief.a,oxide);
        }else if(abs(plane.y)<.42 && surface_id!=9 && surface_id!=10 && surface_id!=13){
            float height=UV.x>.99 && (masonry || surface_id==0)?UV.y:-1.;
            float shade=1.;
            // Cast concrete has no brick behind it, so it weathers without loss.
            bool cor=surface_id==3 && abs(COLOR.a-207./255.)<.0025;
            ku_wall(cor?2:surface_id,dot(site,u),site.y,height,clamp((wear-.08)*1.9,0.,1.),grain,px,
                floor(n.xz*4.),base,relief.a,relief.b,shade);
            relief.b*=shade;
            if(surface_id==8)base=mix(base,tint*(.34+.30*grain),.45);
            if(surface_id==4 || (surface_id==3 && height<0. && UV2.y>.05))base*=.66;
            if(surface_id==6)ku_roof(6,vec2(dot(site,u),-site.y),wear,grain,base,relief.a,oxide);
        }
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
    pool=max(pool,genangan);
    if(vfx && !indoor_finish && !soffit && !carried){
        // On a soaked road, lower spots collect shallow sheets too. The dry
        // road still uses only the existing potholes and tagged runoff.
        if(paving && receiving && rainfall>.3){
            float basin=ku_noise(site.xz*vec2(.85,1.23))*.66+ku_noise(site.zx*3.2)*.25+.09*paint.a;
            pool=max(pool,smoothstep(.61,.71,basin)*rainfall*.97);
        }
        if(pool>.005 && floor_kind && n.y>.90){
            bumped=vfx_water(site,bumped,pool,rainfall,vfx_motion?TIME:0.,length(fwidth(site)));
            base*=1.-.51*pool;
        }
    }
    NORMAL=mat3(VIEW_MATRIX)*bumped;
    float porosity=paving?.62:masonry || surface_id==8 || surface_id==15?.53:surface_id==5?.32:.16;
    ALBEDO=base*(1.-porosity*wet)*(1.-.25*pool);
    AO=mix(clamp(relief.b*(1.-.21*stain*edge),.06,1.),1.,pool)*(1.-.30*under_roof);
    AO_LIGHT_AFFECT=.46;
    METALLIC=metal*(1.-oxide);
    float film=roof?.115:paving?.38:.28;
    ROUGHNESS=mix(clamp(mix(relief.a,film,wet),.12,.98),.105,pool);
    SPECULAR=mix(.42,roof?.68:.51,wet);
    // Clear water has a second, smooth air/water interface above the stone.
    CLEARCOAT=.47*pool;
    CLEARCOAT_ROUGHNESS=.052;
    if(vfx){
        if(pool>.005){
            ROUGHNESS=mix(ROUGHNESS,.059,pool);
            SPECULAR=mix(SPECULAR,.49,pool);
            CLEARCOAT=.32*pool;
        }else if(surface_id==9 || surface_id==13){
            // Dark backing behind the glass. Retain deposits at the edges.
            float dirt=clamp(edge*.52+stain*.23,0.,1.);
            NORMAL=mat3(VIEW_MATRIX)*normalize(mix(n,bumped,.024+.16*dirt));
            ROUGHNESS=.062+.23*dirt;
            METALLIC=.20;
            SPECULAR=.84;
            CLEARCOAT=.85;
            ALBEDO*=vec3(.40,.52,.60);
        }else if(surface_id==12 || surface_id==6){
            float clean=(1.-oxide)*(1.-.6*stain);
            float brush=ku_noise(vec2(dot(site,u)*4.,dot(site,v)*122.));
            ROUGHNESS=mix(ROUGHNESS,.16+.17*brush,clean);
            METALLIC=mix(METALLIC,.82,clean);
            NORMAL=mat3(VIEW_MATRIX)*normalize(mix(bumped,n,.62*clean));
            SPECULAR=.58;
        }
    }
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
    if(indoor_finish && !soffit && ka_story.w>.002 && ka_story.z>.5){
        float floor_index=floor((site.y-ka_story.x+.012)/max(.1,ka_story.y));
        if(floor_index>=0. && floor_index<ka_story.z){
            int f=int(floor_index);
            vec4 opening=ka_sash_pos[f],jam=ka_sash_frame[f];
            if(opening.w>.003){
                float light=ka_window_diffuse(site-opening.xyz,jam,ka_sash_limit[f].xyz);
                // Matte paper or a vessel across the sill is the receiver; no
                // invisible emitting panel, and no false daylight in blackout.
                float faces=clamp(.48+.42*dot(n,-vec3(jam.x,0.,jam.y))+.28*max(0.,n.y),0.,1.);
                EMISSION+=ALBEDO*AO*vec3(.28,.36,.42)*light*opening.w*ka_story.w*faces;
            }
        }
    }
    if(surface_id==16){
        // Existing radiance map + Fresnel, plus a bounded low-angle sky return
        // in this renderer (no screen-copy/reflection plane). The bridge casts
        // a normal geometry shadow; this only limits indirect sky, not albedo.
        SPECULAR=.27;AO=.86+.13*channel.y;
        float grazing=pow(1.-clamp(dot(n,eye),0.,1.),2.6);
        EMISSION+=vec3(.037,.047,.055)*grazing*channel.y*ka_canal.y;
    }
    if(surface_id==11)BACKLIGHT=ALBEDO*.32;
}
