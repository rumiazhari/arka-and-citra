extends SceneTree
# Render the actual finish include on a 40-column probe. No C#, online services,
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
    viewport.size = Vector2i(160, 8)
    viewport.use_hdr_2d = false
    viewport.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(viewport)
    var quad := ColorRect.new()
    quad.size = Vector2(160, 8)
    viewport.add_child(quad)
    var shader := Shader.new()
    shader.code = """shader_type canvas_item;
render_mode unshaded;
""" + finish + """
void fragment(){
    int i = int(floor(UV.x * 40.0));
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
    for x in range(40): p.append(image.get_pixel(x * 4 + 2, 4))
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
    quit(0)
