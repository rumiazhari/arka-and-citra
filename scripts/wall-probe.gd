extends SceneTree

# Isolate storey sampling from navigation, sky baking, cutaway and exposure.
# Run from either revision's project root using the same external script.
func _initialize():
    var material = ShaderMaterial.new()
    material.shader = load("res://assets/settlement.gdshader")
    material.set_shader_parameter("surface_id", 1)
    material.set_shader_parameter("stock", load("res://assets/surfaces/Limewash.webp"))
    material.set_shader_parameter("pigment", Color("b1ccc1"))
    material.set_shader_parameter("wear", 0.36)
    for level in range(3):
        var wall = MeshInstance3D.new()
        var box = BoxMesh.new()
        box.size = Vector3(9, 3, 0.15)
        wall.mesh = box
        wall.material_override = material
        wall.position.y = level * 3
        root.add_child(wall)
        if "masonry_origin" in material.shader.code:
            wall.set_instance_shader_parameter("masonry_origin", wall.position)
    var sun = DirectionalLight3D.new()
    sun.rotation_degrees = Vector3(-35, -25, 0)
    root.add_child(sun)
    var camera = Camera3D.new()
    camera.projection = Camera3D.PROJECTION_ORTHOGONAL
    camera.size = 9
    camera.position = Vector3(0, 3, 14)
    root.add_child(camera)
    capture.call_deferred()

func capture():
    for i in range(5):
        await RenderingServer.frame_post_draw
    var path = OS.get_cmdline_user_args()[0]
    var result = root.get_texture().get_image().save_png(path)
    print("Wall probe ", RenderingServer.get_video_adapter_name(), " ", result)
    quit(result)
