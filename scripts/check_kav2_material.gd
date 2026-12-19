extends SceneTree
# Render the actual finish include on a 16-column probe. No C#, online services,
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
    viewport.size = Vector2i(64, 8)
    viewport.use_hdr_2d = false
    viewport.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    root.add_child(viewport)
    var quad := ColorRect.new()
    quad.size = Vector2(64, 8)
    viewport.add_child(quad)
    var shader := Shader.new()
    shader.code = """shader_type canvas_item;
render_mode unshaded;
""" + finish + """
void fragment(){
    int i = int(floor(UV.x * 16.0));
    float runoff = i%4==0 ? 0.0 : i%4==1 ? 0.9 : i%4==2 ? -0.9 : -0.2;
    float rainfall = i/4==0 ? 0.0 : i/4==1 ? 0.45 : 1.0;
    float height_m = i/4==0 ? 0.05 : i/4==1 ? 0.35 : i/4==2 ? 1.85 : 3.22;
    vec2 film = ka_runoff_response(runoff, rainfall, 0.51);
    float tide = ka_plinth_damp(height_m, 0.52, 0.8);
    COLOR = vec4(film, tide, 1.0);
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
    for x in range(16): p.append(image.get_pixel(x * 4 + 2, 4))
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
    quit(0)
