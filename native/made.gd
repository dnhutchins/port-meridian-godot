# Shaders by their text, each made once however many materials have it: with the driver one takes some 50 MB. And what is to be seen later shown once while
# the world loads, too small to be seen, so that the card's programs for it are made then and not in the middle of a ride.
extends RefCounted

static var shaders: Dictionary[String, Shader] = {}


static func shader(code: String) -> Shader:
	if not shaders.has(code):
		var s := Shader.new()
		s.code = code
		shaders[code] = s
	return shaders[code]


# the smallest mesh there is, in the format of all that the C++ makes, for a material to be tried on
static func speck(format: int, looks: Array) -> ArrayMesh:
	var a := []
	a.resize(Mesh.ARRAY_MAX)
	a[Mesh.ARRAY_VERTEX] = PackedVector3Array([Vector3.ZERO, Vector3(0.001, 0, 0), Vector3(0, 0.001, 0)])
	a[Mesh.ARRAY_NORMAL] = PackedVector3Array([Vector3.UP, Vector3.UP, Vector3.UP])
	a[Mesh.ARRAY_COLOR] = PackedColorArray([Color.WHITE, Color.WHITE, Color.WHITE])
	a[Mesh.ARRAY_TEX_UV] = PackedVector2Array([Vector2.ZERO, Vector2.ZERO, Vector2.ZERO])
	for k: int in 4:
		if k == 2:
			a[Mesh.ARRAY_CUSTOM0 + k] = PackedFloat32Array([0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1])
		else:
			a[Mesh.ARRAY_CUSTOM0 + k] = PackedByteArray([0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0])
	a[Mesh.ARRAY_INDEX] = PackedInt32Array([0, 1, 2])
	var m := ArrayMesh.new()
	for l: Material in looks:
		m.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a, [], {}, format)
		m.surface_set_material(m.get_surface_count() - 1, l)
	return m
