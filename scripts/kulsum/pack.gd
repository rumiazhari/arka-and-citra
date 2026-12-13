extends SceneTree

func _initialize():
    var file = FileAccess.open(OS.get_environment("KULSUM_RAW"), FileAccess.READ)
    var data = []
    for i in range(7):
        data.append(file.get_buffer(file.get_32()))
    var buffers = []
    buffers.resize(Mesh.ARRAY_MAX)
    var xyz = data[0].to_float32_array()
    var normals = data[1].to_float32_array()
    var rgb = data[2].to_float32_array()
    var positions = PackedVector3Array()
    var directions = PackedVector3Array()
    var colors = PackedColorArray()
    var uv = PackedVector2Array()
    var coords = data[6].to_float32_array()
    for i in range(xyz.size()/3):
        var j = i*3
        positions.append(Vector3(xyz[j],xyz[j+1],xyz[j+2]))
        directions.append(Vector3(normals[j],normals[j+1],normals[j+2]))
        colors.append(Color(rgb[i*4],rgb[i*4+1],rgb[i*4+2],rgb[i*4+3]))
        uv.append(Vector2(coords[i*2],coords[i*2+1]))
    buffers[Mesh.ARRAY_TEX_UV]=uv
    buffers[Mesh.ARRAY_VERTEX]=positions
    buffers[Mesh.ARRAY_NORMAL]=directions
    buffers[Mesh.ARRAY_COLOR]=colors
    buffers[Mesh.ARRAY_BONES]=data[3].to_int32_array()
    buffers[Mesh.ARRAY_WEIGHTS]=data[4].to_float32_array()
    buffers[Mesh.ARRAY_INDEX]=data[5].to_int32_array()
    var mesh = ArrayMesh.new()
    mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,buffers)
    quit(ResourceSaver.save(mesh,"res://assets/population/kulsum.res",ResourceSaver.FLAG_COMPRESS))
