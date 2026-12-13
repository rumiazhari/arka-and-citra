extends SceneTree
func _initialize():
    var env=Environment.new()
    env.background_mode=Environment.BG_SKY
    env.sky=Sky.new()
    var paint=ShaderMaterial.new()
    paint.shader=load("res://assets/monsoon.gdshader")
    env.sky.sky_material=paint
    var cam=Camera3D.new()
    cam.environment=env
    cam.rotation_degrees=Vector3(22,214,0)
    root.add_child(cam)
    var sun=DirectionalLight3D.new()
    sun.rotation_degrees=Vector3(-20,34,0)
    root.add_child(sun)
    save.call_deferred()
func save():
    for i in range(6):await RenderingServer.frame_post_draw
    quit(root.get_texture().get_image().save_png(OS.get_cmdline_user_args()[0]))
