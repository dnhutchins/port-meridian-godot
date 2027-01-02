# The lights of the night (0.1's Lamps.cs): a table and a grid that every surface looks into (shaders/light.gdshaderinc), made by lights.cpp out to 760 m;
# the glow at the lamps' heads and the cones that mist shows; and Godot's own lights, with shadows, for the few nearest street lamps. Also what only
# shines: the points of towns, airports and signals, and the street lamps of towns far off.
extends Node3D

const Made := preload("res://made.gd")
const OWN := 6                  # street lamps that are Godot's
const MODE := "shader_type spatial;\nrender_mode unshaded, blend_add, depth_draw_never, cull_disabled, skip_vertex_transform, fog_disabled, shadows_disabled;\n"
const BOX := AABB(Vector3(-1200, -1000, -1200), Vector3(2400, 4000, 2400))

var own := OWN                  # how many of them cast shadows
var real: Array[SpotLight3D] = []
var halo := _look("", "halo")
var beam := _look("#define BEAM\n", "halo")
var points := ShaderMaterial.new()
var far_lamps := ShaderMaterial.new()
var streak := ShaderMaterial.new()
var halos := MultiMeshInstance3D.new()
var streaks := MultiMeshInstance3D.new()   # the lamps mirrored in a wet street
var beams := MultiMeshInstance3D.new()
var quad := QuadMesh.new()
var twice := QuadMesh.new()     # (the far lamps' shader counts from -1 to 1)
var table_image := Image.create_empty(1024, 16, false, Image.FORMAT_RGBAF)
var grid_image := Image.create_empty(112, 224, false, Image.FORMAT_RGBAF)
var wall_image := Image.create_empty(64, 4096, false, Image.FORMAT_R8)
var table := ImageTexture.create_from_image(table_image)
var grid := ImageTexture.create_from_image(grid_image)
var walls := ImageTexture.create_from_image(wall_image)
var rows := PackedFloat32Array()
var count := 0
var middle := Vector2.ZERO      # of the list (0.1 m)
var towns: Dictionary[Vector2i, Array] = {}     # those that light the sky: place, radius, how strong, and the colour it has now
var hues: Dictionary[Vector2i, Vector3] = {}    # as far as it is known


func _init() -> void:
	for p: Array in [["pm_lamps", table], ["pm_lamp_grid", grid], ["pm_lamp_walls", walls]]:
		RenderingServer.global_shader_parameter_set(p[0], p[1])
	for i: int in OWN:
		var l := SpotLight3D.new()
		l.visible = false
		l.shadow_enabled = true
		l.shadow_bias = 0.04
		l.shadow_normal_bias = 1.5
		l.spot_attenuation = 1.1
		l.spot_angle_attenuation = 0.8
		l.light_specular = 0.5
		l.light_size = 0.15
		add_child(l)
		real.push_back(l)
	quad.size = Vector2.ONE
	twice.size = Vector2.ONE * 2.0
	var cone := CylinderMesh.new()
	cone.top_radius = 0.03
	cone.bottom_radius = 1.0
	cone.height = 1.0
	cone.radial_segments = 20
	cone.rings = 4
	cone.cap_top = false
	cone.cap_bottom = false
	var a := cone.get_mesh_arrays()   # its tip at the lamp, one metre down
	var v: PackedVector3Array = a[Mesh.ARRAY_VERTEX]
	for i: int in v.size():
		v[i].y -= 0.5
	a[Mesh.ARRAY_VERTEX] = v
	var turned := ArrayMesh.new()
	turned.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a)
	streak.shader = Made.shader(MODE.replace("shadows_disabled", "shadows_disabled, depth_test_disabled") + "#include \"res://shaders/streak.gdshaderinc\"\n")
	for p: Array in [[halos, quad, halo], [beams, turned, beam], [streaks, quad, streak]]:
		_many(p[0], p[1], p[2], PackedFloat32Array())
		p[0].custom_aabb = BOX
		add_child(p[0])
	points.shader = Made.shader("shader_type spatial;\nrender_mode cull_disabled, unshaded, skip_vertex_transform, shadows_disabled;\n#include \"res://shaders/points.gdshaderinc\"\n")
	far_lamps.shader = Made.shader("shader_type spatial;\nrender_mode cull_disabled, unshaded, skip_vertex_transform, shadows_disabled;\n#include \"res://shaders/lamp.gdshaderinc\"\n")


static func _look(define: String, file: String) -> ShaderMaterial:
	var m := ShaderMaterial.new()
	m.shader = Made.shader(MODE + define + "#include \"res://shaders/%s.gdshaderinc\"\n" % file)
	return m


static func _many(n: MultiMeshInstance3D, mesh: Mesh, look: Material, rows_: PackedFloat32Array) -> void:
	var m := MultiMesh.new()
	m.transform_format = MultiMesh.TRANSFORM_3D
	m.use_colors = true
	m.use_custom_data = true
	m.mesh = mesh
	m.instance_count = rows_.size() / 20
	if not rows_.is_empty():
		m.buffer = rows_
	n.multimesh = m
	n.material_override = look
	n.layers = 2
	n.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF


# while the world loads: one of everything that comes with the night, by day as well, so that the card's programs for it are made then (near.gd)
func warming(on: bool, at: Vector3) -> void:
	for n: MultiMeshInstance3D in [halos, beams, streaks]:
		if count == 0:
			n.multimesh.instance_count = 1 if on else 0
		n.visible = n.visible or on
		if on:
			n.position = at
	if on:
		real[0].position = at + Vector3.UP * 6.0
		real[0].basis = Basis.looking_at(Vector3.DOWN, Vector3.RIGHT)
		real[0].spot_range = 20.0
		real[0].spot_angle = 60.0
		real[0].light_energy = 0.01
		real[0].visible = true


# points, or a town's lamps, as something to hang up at their middle; `wide`: how far they lie round it (m)
func shining(rows_: PackedFloat32Array, lamps: bool, wide: float) -> MultiMeshInstance3D:
	var n := MultiMeshInstance3D.new()
	_many(n, twice if lamps else quad, far_lamps if lamps else points, rows_)
	n.custom_aabb = AABB(Vector3(-wide, -400, -wide), Vector3(2 * wide, 2400, 2 * wide))   # (the rows aren't places alone: Godot can't tell where they are)
	return n


# a new list from the picture's thread
func take(job: Dictionary) -> void:
	table_image.set_data(1024, 16, false, Image.FORMAT_RGBAF, job.table)
	table.update(table_image)
	grid_image.set_data(112, 224, false, Image.FORMAT_RGBAF, job.cells)
	grid.update(grid_image)
	wall_image.set_data(64, 4096, false, Image.FORMAT_R8, job.walls)
	walls.update(wall_image)
	rows = job.rows
	count = job.count
	middle = Vector2(job.x, job.y)
	for n: MultiMeshInstance3D in [halos, beams, streaks]:
		if n.multimesh.instance_count != job.glow.size() / 20:
			n.multimesh.instance_count = job.glow.size() / 20
		n.multimesh.buffer = job.glow
		n.multimesh.visible_instance_count = job.glows


# every frame: where the list lies in the scene, how bright the lamps burn, and which of them are Godot's own. `air`: how much there is in it to light up
func show_(origin: Vector2, dark: float, air: float, wet: float, camera: Camera3D, focal: float, sight: float, clock: float) -> void:
	var burn := dark * smoothstep(0.12, 0.4, dark) if count > 0 else 0.0
	var off := (middle - origin) * 0.1
	var corner := off - Vector2(896, 896)
	RenderingServer.global_shader_parameter_set("pm_lamp_at", Vector4(corner.x, corner.y, burn, 16))
	halos.position = Vector3(off.x, 0, off.y)
	beams.position = halos.position
	halos.visible = burn > 0.001
	beams.visible = burn > 0.001 and air > 0.01
	streaks.position = halos.position
	streaks.visible = burn > 0.001 and wet > 0.03
	var eye := camera.position
	for m: ShaderMaterial in [halo, beam, streak, points, far_lamps]:
		m.set_shader_parameter("cam", eye)
		m.set_shader_parameter("focal_px", focal)
	for m: ShaderMaterial in [halo, beam]:
		m.set_shader_parameter("air", air)
	points.set_shader_parameter("on", Vector2(1 if dark > 0.3 else 0, 1 if dark > 0.25 else 0))
	points.set_shader_parameter("clock", clock)
	points.set_shader_parameter("far_reach", sight * 0.1)
	far_lamps.set_shader_parameter("far_reach", sight)
	# the nearest street lamps. Each passes from the table to Godot and back over the last quarter of the way
	var mid := eye - camera.basis.z * 8.0
	var at := Vector3(corner.x, 0, corner.y)
	var list := PmSurface.lamps_near(rows, count, mid - at, 90.0) if burn > 0.001 else PackedInt32Array()
	var far := 0.0
	if own > 0:
		far = _place(list[own], at).distance_to(mid) if list.size() > own else 90.0
	RenderingServer.global_shader_parameter_set("pm_near", Vector4(mid.x, mid.y, mid.z, far))
	for k: int in OWN:
		var l := real[k]
		var w := 1.0 - smoothstep(0.75 * far, far, _place(list[k], at).distance_to(mid)) if k < mini(list.size(), own) else 0.0
		l.visible = w >= 0.002
		if not l.visible:
			continue
		var o := list[k] * 16
		var light := Vector3(rows[o + 4], rows[o + 5], rows[o + 6])
		var most := maxf(light.x, maxf(light.y, light.z))
		var way := Vector3(rows[o + 8], rows[o + 9], rows[o + 10])
		l.position = _place(list[k], at)
		l.basis = Basis.looking_at(way, Vector3.RIGHT if absf(way.y) > 0.98 else Vector3.UP)
		l.spot_range = rows[o + 3]
		l.spot_angle = rad_to_deg(acos(rows[o + 11]))
		l.light_color = Color(light.x / most, light.y / most, light.z / most).linear_to_srgb()
		l.light_energy = most * burn * w


func _place(i: int, at: Vector3) -> Vector3:
	return Vector3(rows[i * 16], rows[i * 16 + 1], rows[i * 16 + 2]) + at


# ---- the light of towns in the sky (cityGlows, __glows): how much of it you stand in, and the six strongest further off
func glowing(list: Array) -> void:
	var was := towns
	towns = {}
	for t: Array in list:
		towns[t[0]] = [Vector2(t[1], t[2]), t[3], t[4], was[t[0]][3] if was.has(t[0]) else hues.get(t[0], HUE)]


const HUE := Vector3(58, 176, 170) / 255.0   # until its own colour is known


func sky(at: Vector2, state: Dictionary, passed: float) -> void:
	var dark := smoothstep(0.0, 1.0, ((1.0 - state.day) - 0.45) / 0.4)
	state.glow = 0.0
	state.glow_at = PackedVector4Array()
	state.glow_c = PackedVector3Array()
	if dark <= 0.0 or state.night <= 0.05:
		return
	var vis := maxf(9000.0, state.to * 2.2)
	var seen: Array[Array] = []
	for key: Vector2i in towns:
		var t := towns[key]
		t[3] = t[3].lerp(hues.get(key, HUE), 1.0 - exp(-passed * 0.8))
		var d := at.distance_to(t[0])
		if d > 140000.0:
			continue
		var a: float = dark * t[2] * (0.85 + 0.5 * state.cloud) * (1.0 - smoothstep(98000.0, 140000.0, d)) * exp(-maxf(0.0, d - t[1]) / vis)
		if a <= 0.01:
			continue
		state.glow = maxf(state.glow, a * (1.0 - smoothstep(0.0, 1.0, (d - t[1] * 0.35) / (t[1] * 0.6))))
		var k := a * smoothstep(0.0, 1.0, (d - 1200.0) / (t[1] * 0.4))
		if k >= 0.01:
			seen.push_back([a, Vector4(atan2(t[0].y - at.y, t[0].x - at.x), (t[1] * 1.25 + 2500.0) / d, (t[1] * 0.45 + 1500.0) / d, k), t[3]])
	seen.sort_custom(func(p: Array, q: Array) -> bool: return p[0] > q[0])
	for p: Array in seen.slice(0, 6):
		state.glow_at.push_back(p[1])
		state.glow_c.push_back(p[2])
	state.glow_at.resize(6)
	state.glow_c.resize(6)
