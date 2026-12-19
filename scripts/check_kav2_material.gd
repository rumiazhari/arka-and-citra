extends SceneTree
# Render the actual finish include on a 88-column probe. No C#, online services,
# external photo textures or reimplementation of the shading equations.
# Run with an actual graphics device, e.g. xvfb-run -a godot --path . \
#     --rendering-method gl_compatibility --script scripts/check_kav2_material.gd
func _initialize() -> void:
    call_deferred("test")

func test() -> void:
    var finish := FileAccess.get_file_as_string("res://assets/kav2-weather.gdshaderinc")
    if finish.is_empty():
        push_error("KAV2: shared material functions missing"); quit(1); return
    if DisplayServer.get_name() == "headless":
        push_error("KAV2: this pixel test needs a graphics device and display (or Xvfb), not the dummy renderer"); quit(2); return
    var viewport := SubViewport.new()
    viewport.size = Vector2i(352, 8)
    viewport.use_hdr_2d = false
    viewport.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(viewport)
    var quad := ColorRect.new()
    quad.size = Vector2(352, 8)
    viewport.add_child(quad)
    var shader := Shader.new()
    shader.code = """shader_type canvas_item;
render_mode unshaded;
""" + finish + """
void fragment(){
    int i = int(floor(UV.x * 88.0));
    float runoff = i%4==0 ? 0.0 : i%4==1 ? 0.9 : i%4==2 ? -0.9 : -0.2;
    float rainfall = i/4==0 ? 0.0 : i/4==1 ? 0.45 : 1.0;
    float height_m = i/4==0 ? 0.05 : i/4==1 ? 0.35 : i/4==2 ? 1.85 : 3.22;
    vec2 film = ka_runoff_response(runoff, rainfall, 0.51);
    float tide = ka_plinth_damp(height_m, 0.52, 0.8);
    COLOR = vec4(film, tide, 1.0);
    if(i>=16){
        int k=i==16?0:i==17?8:i==18?10:i==19?12:i==20?17:i==21?3:0;
        COLOR=vec4(ka_shop_finish(k,i==23?1.0:0.0),1.0);
    }
    if(i>=24){
        vec3 p=i==25?vec3(0.,0.,2.1):i==26?vec3(1.5,.1,.2):i==27?vec3(0.,3.,.1):
               i==28?vec3(-.38,.1,.85):i==29?vec3(.38,.1,.85):i==30?vec3(0.,0.,-.4):vec3(0.,.05,.1);
        float sky=ka_entrance_view(p,vec4(0.,1.,i==31?0.:.5,2.25),vec3(.5,1.8,2.2));
        COLOR=vec4(vec3(sky),1.);
    }
    if(i>=32){
        vec4 wind=vec4(i==36?2.48:.78,i==34?0.:.88,0.,0.);
        vec3 delta=ka_linen_wind(i==35?vec2(138.,21.):vec2(0.),i==32?0.:.034,wind);
        COLOR=vec4(clamp(length(delta)/.034,0.,1.),.5+delta.x/.068,0.,1.);
    }
    if(i>=40){
        vec3 a=vec3(.8,0.,.6),b=vec3(-.6,0.,.8);
        vec2 dx=i==42?vec2(0.):i==41?vec2(-.003,.002):vec2(.004,.001);
        vec2 dy=i==42?vec2(0.):vec2(.001,.003);
        mat3 c=ka_tile_frame(dx,dy,dx.x*a+dx.y*b,dy.x*a+dy.y*b);
        COLOR=vec4(max(0.,dot(c[0],a)),max(0.,dot(c[1],b)),c[2].x,1.);
    }
    if(i>=43 && i<48){
        vec2 wall=i==44?vec2(1.55,-.11):i==45?vec2(0.,1.8):
                  i==46?vec2(0.,-3.15):i==47?vec2(0.,-1.12):vec2(0.,-.11);
        COLOR=vec4(vec3(ka_eave_sky(wall)),1.);
    }
    if(i>=48){
        if(i<54){
            int kind=i==48?3:i==49?3:i==50?1:i==51?1:i==52?14:7;
            COLOR=vec4(ka_civil_finish(kind,i==49 || i==51?1.:0.),1.);
        }else if(i<57){
            float restore=ka_repair_mask(i==54?.15:.76,i==55?.27:.89,0.);
            COLOR=vec4(vec3(restore),1.);
        }else{
            float joint=ka_paver_joint(i==57?vec2(0.,.052):i==58?vec2(.1125,.052):vec2(0.,.052),i==59?vec2(.06):vec2(.0005));
            COLOR=vec4(vec3(joint),1.);
        }
    }
    if(i>=60){
        vec2 cell=i<62?vec2(.24,.09333):vec2(.24);
        vec2 x=i==63?vec2(0.,.29):i==62?vec2(.12,.29):i==61?vec2(.12,.05):vec2(.12,.144);
        float joint=ka_laid_joint(x,vec2(.0005),cell,i<62?.0041:.0021,i<62?.5:0.);
        COLOR=vec4(vec3(joint),1.);
    }
    if(i>=64){
        float bank=i==64?.05:i==65?2.1:12.5;
        float km=i==67?224.:i==68?601.:180.;
        vec3 sample_v=ka_channel_span(bank,km,vec2(224.,601.),1.66,i==69?.01:i==70?.83:1.61);
        COLOR=vec4(sample_v,1.);
    }
    if(i>=72){
        vec2 u=vec2(.004,0.),v=vec2(0.,.004);
        // Flat/front-lit dry render, tiny normal-visible shift, transition,
        // resolved near brick/zinc, grazing along broad vs narrow axes,
        // and singular projection guard. These are screen pixels, not FPS.
        vec2 t=i==72?vec2(0.):i==73?u*.15:i==74?u*.58:i==75?u*2.3:u*1.5;
        if(i==76 || i==77){u=vec2(.034,0.);v=vec2(0.,.002);t=i==76?vec2(.006,0.):vec2(0.,.006);}
        if(i==78){u=vec2(0.,.004);v=vec2(-.004,0.);t=vec2(-.00232,0.);}
        if(i==79){u=vec2(.004);v=vec2(.004);t=u;}
        COLOR=vec4(vec3(ka_relief_visibility(t,u,v)),1.);
    }
    if(i>=80){
        vec4 sash=vec4(0.,1.,i==87?0.:.52,.48);
        vec3 v=i==81?vec3(1.21,-.3,.4):i==82?vec3(0.,1.9,.4):i==83?vec3(0.,-.3,-.27):
               i==84?vec3(-.45,-.2,.79):i==85?vec3(.45,-.2,.79):vec3(0.,-.32,.42);
        if(i==86){sash.xy=vec2(.6,.8);v.xz=sash.xy*.42;}
        COLOR=vec4(vec3(ka_window_diffuse(v,sash,vec3(.31,1.95,1.87))),1.);
    }
}"""
    var material := ShaderMaterial.new()
    material.shader = shader
    quad.material = material
    for frame in range(3):
        await process_frame
        await RenderingServer.frame_post_draw
    var image := viewport.get_texture().get_image()
    if image.is_empty():
        push_error("KAV2: no rendered pixels; use a graphics device"); quit(1); return
    var p: Array[Color] = []
    for x in range(88): p.append(image.get_pixel(x * 4 + 2, 4))
    # Compare readback values (not thresholds in linear shader space) so this
    # is meaningful on either of Godot's linear/sRGB viewport configurations.
    var checks := {
        "dry crown and unfilled gutter": p[0].r<0.02 && p[1].r<0.02 && p[1].g<0.02,
        "tap supplies water even without rain": p[2].r>p[1].r+0.25 && p[2].g>p[3].g+0.14,
        "damp to wet gutter gains water": p[9].r>p[5].r+0.13 && p[5].r>p[1].r+0.10,
        "street crown is matte beside collector": p[9].g>p[8].g+0.32 && p[8].g<0.02,
        "weak wash does not flood slab": p[3].g<0.08,
        "plinth confined to actual ground storey": p[0].b>0.15 && p[8].b<0.02 && p[12].b<0.02,
    }
    for rule in checks:
        if not checks[rule]:
            push_error("KAV2: "+rule+" "+str(p))
            quit(1); return
    print("KAV2_MATERIAL independent GPU pixels: ", checks.size(), " finish checks passed")
    if not (p[16].r>p[23].r+0.14 && p[21].r<0.02 && p[18].b>p[19].b+0.24 &&
            p[17].g>p[16].g+0.11 && p[20].b>p[19].b+0.24):
        push_error("KAV2: sheltered material responses collapsed "+str(p)); quit(1); return
    print("KAV2_MATERIAL sheltered_pixels: paint wood cloth iron rubber remain distinct")
    if not (p[24].r>0.65 && p[29].r>p[28].r+0.10 && p[25].r<0.02 && p[26].r<0.02 &&
            p[27].r<0.02 && p[28].r<0.02 && p[30].r<0.02 && p[31].r<0.02):
        push_error("KAV2: doorway light exceeds opening, wall or floor "+str(p)); quit(1); return
    print("KAV2_MATERIAL entrance_pixels: inside only, blocked side, upstairs, closed pass")
    if not (p[32].r<0.02 && p[33].r>0.30 && p[34].r<0.02 && p[35].r<0.02 &&
            absf(p[33].g-p[36].g)>0.15):
        push_error("KAV2: linen moves at the pins, in still air or outside near LOD "+str(p)); quit(1); return
    print("KAV2_MATERIAL linen_pixels: fixed pins, mobile hem, still and far LOD pass")
    if not (p[40].r>0.97 && p[40].g>0.97 && p[41].r>0.97 && p[41].g>0.97 &&
            p[42].b<0.02 && p[42].r<0.02):
        push_error("KAV2: rotated or mirror-projected tile relief left the jamb-aligned UV frame"); quit(1); return
    print("KAV2_MATERIAL keramik_pixels: rotated and mirrored projection frames pass")
    if not (p[48].r<.20 && p[49].r>p[48].r+.15 && p[50].r<.18 && p[51].g>p[50].g+.23 &&
            p[52].g>p[53].g+.07 && p[54].r<.02 && p[55].g<.02 && p[56].r>.88 &&
            p[57].r>.90 && p[58].r<.02 && p[59].r<.12):
        push_error("KAV2: paving/lime material grading, local repair, or mortar LOD failed "+str(p)); quit(1); return
    print("KAV2_MATERIAL civil_pixels: local repair, fresh lime, asphalt and antialiased block joints pass")
    if not (p[43].r>.92 && p[44].r<.02 && p[45].r<.02 && p[46].r<.02 && p[47].r>0.20 && p[47].r<p[43].r-.10):
        push_error("KAV2: porch diffuse leaks above roof, onto side wall, or misses its receiving wall"); quit(1); return
    print("KAV2_MATERIAL porch_pixels: soft near-field shade bounded by overhang width, reach and storey")
    if not (p[60].r>.90 && p[61].r<.02 && p[62].r<.02 && p[63].r>.90):
        push_error("KAV2: brick bond or ceramic joint changed phase across storey"); quit(1); return
    print("KAV2_MATERIAL masonry_pixels: brick forms a half-lap; tile joints stack")
    if not (p[64].r<.02 && p[65].r>.20 && p[66].r>p[65].r+.20 && p[66].g>.97 &&
            p[67].g<.02 && p[68].g<.02 && p[69].b>.92 && p[70].b+.12<p[69].b && p[71].b<.02):
        push_error("KAV2: canal bank/bridges and worn deck span failed"); quit(1); return
    print("KAV2_MATERIAL canal_pixels: both bridge shadows local, graded bank, worn centre only")
    if not (p[72].r<.02 && p[73].r<.02 && p[74].r>.3 && p[74].r<.69 && p[75].r>.98 &&
            p[76].r<.02 && p[77].r>.98 && absf(p[78].r-p[74].r)<.025 && p[79].r>.98):
        push_error("KAV2: resolution budget lost real grazing or rotated relief"); quit(1); return
    print("KAV2_MATERIAL relief_pixels: unresolved only; brick, rotated, grazing and singular guard")
    if not (p[80].r>.79 && p[81].r<.02 && p[82].r<.02 && p[83].r<.02 &&
            p[84].r<.02 && p[85].r>.32 && absf(p[86].r-p[80].r)<.025 && p[87].r<.02):
        push_error("KAV2: sash leaks outside, above or through tall furniture"); quit(1); return
    print("KAV2_MATERIAL window_pixels: actual frame, open side, cabinet shadow and muted high-angle return")
    quit(0)
