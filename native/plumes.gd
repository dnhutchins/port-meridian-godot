# What turns and what smokes: wind turbines, stacks and flares, as far as the world is made. Both move on the card, by the clock (shaders/turbine, shaders/smoke).
extends RefCounted

const Made := preload("res://made.gd")

var mill := ArrayMesh.new()
var mills := ShaderMaterial.new()
var smoke := ShaderMaterial.new()
var quad := QuadMesh.new()


func _init() -> void:
	quad.size = Vector2.ONE
	mills.shader = Made.shader("shader_type spatial;\nrender_mode cull_disabled, skip_vertex_transform;\n#include \"res://shaders/turbine.gdshaderinc\"\n")
	smoke.shader = Made.shader("shader_type spatial;\nrender_mode cull_disabled, unshaded, skip_vertex_transform, shadows_disabled, depth_draw_never;\n#include \"res://shaders/smoke.gdshaderinc\"\n")
	var t := SurfaceTool.new()
	t.begin(Mesh.PRIMITIVE_TRIANGLES)
	var put := func(part: float, which: float, n: Vector3, v: Vector3) -> void:
		t.set_uv(Vector2(part, which))
		t.set_normal(n)
		t.add_vertex(v)
	var round_ := func(k: int, n: int) -> Vector2: return Vector2.from_angle(TAU * k / n)
	for k: int in 12:   # the tower
		var a: Vector2 = round_.call(k, 12)
		var b: Vector2 = round_.call(k + 1, 12)
		for c: Array in [[a, 0], [b, 0], [b, 1], [a, 0], [b, 1], [a, 1]]:
			put.call(0.0, 0.0, Vector3(c[0].x, 0.0112, c[0].y), Vector3(c[0].x, c[1], c[0].y))
	var size := Vector3(5.0, 1.7, 1.8)   # its head
	for axis: int in 3:
		for side: float in [-1.0, 1.0]:
			var n := Vector3.ZERO
			n[axis] = side
			for c: Vector2 in [Vector2(-1, -1), Vector2(1, -1), Vector2(1, 1), Vector2(-1, -1), Vector2(1, 1), Vector2(-1, 1)]:
				var v := n
				v[(axis + 1) % 3] = c.x
				v[(axis + 2) % 3] = c.y
				put.call(1.0, 0.0, n, v * size + Vector3(0, 0.1, 0))
	var edge: Array[Vector2] = [Vector2(1.4, -0.9), Vector2(9.9, -1.5), Vector2(45, -0.35), Vector2(45, 0.15), Vector2(9.9, 0.8), Vector2(1.4, 0.7)]
	for k: int in 3:
		for i: int in range(1, 5):
			for c: Vector2 in [edge[0], edge[i], edge[i + 1]]:
				put.call(2.0, k, Vector3.RIGHT, Vector3(c.x, c.y, 0))
	for k: int in 10:   # the spinner
		var a: Vector2 = round_.call(k, 10)
		var b: Vector2 = round_.call(k + 1, 10)
		for c: Array in [[a, 0], [b, 0], [b, 1], [a, 0], [b, 1], [a, 1]]:
			put.call(3.0, 0.0, Vector3(0.41, c[0].x * 0.91, c[0].y * 0.91), Vector3(-0.6 if c[1] == 0 else 1.4, c[0].x * (1.3 if c[1] == 0 else 0.4), c[0].y * (1.3 if c[1] == 0 else 0.4)))
	t.commit(mill)


func stand(rows: PackedFloat32Array, smokes: bool, wide: float) -> MultiMeshInstance3D:
	var m := MultiMesh.new()
	m.transform_format = MultiMesh.TRANSFORM_3D
	m.mesh = quad if smokes else mill
	m.instance_count = rows.size() / 12
	m.buffer = rows
	var n := MultiMeshInstance3D.new()
	n.multimesh = m
	n.material_override = smoke if smokes else mills
	n.layers = 2
	n.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF if smokes else GeometryInstance3D.SHADOW_CASTING_SETTING_ON
	n.custom_aabb = AABB(Vector3(-wide, -400, -wide), Vector3(2 * wide, 3000, 2 * wide))
	return n


func follow(eye: Vector3, focal: float, clock: float, light: Vector3, wind: float, hard: float, dark: bool) -> void:
	for m: ShaderMaterial in [mills, smoke]:
		m.set_shader_parameter("cam", eye)
		m.set_shader_parameter("clock", clock)
	mills.set_shader_parameter("focal_px", focal)
	smoke.set_shader_parameter("light", light)
	smoke.set_shader_parameter("blow", Vector3(cos(wind), sin(wind), 0.6 + hard * 2.2))
	smoke.set_shader_parameter("dark", 1.0 if dark else 0.0)
