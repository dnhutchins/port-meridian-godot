# Rain and wet (0.1's Rain.cs): what falls, when the street mirrors what is on the screen, and where there is a roof: a small picture taken from straight
# above, of how high the topmost thing is. It is taken again when you have gone 7 m, or twice a second, and only while it rains.
extends Node3D

const Made := preload("res://made.gd")
const DROPS := 9000
const COVER := 60.0             # m
const ABOVE := 400.0
const ONLY := 1 << 19           # the layer of what only that picture sees; what gives no shelter (trees, vehicles, lights, rain) is on the second

var mirrors := true
var streaks := MultiMeshInstance3D.new()
var fall := ShaderMaterial.new()
var over := SubViewport.new()
var eye := Camera3D.new()
var tell := ShaderMaterial.new()
var covered := false
var cover_at := Vector3.ZERO    # in the world
var cover_when := -9.0
var was := Vector3.ZERO
var was_when := 0.0
var going := Vector3.ZERO


func _init() -> void:
	var quad := QuadMesh.new()
	quad.size = Vector2.ONE
	fall.shader = Made.shader("shader_type spatial;\nrender_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled, skip_vertex_transform, fog_disabled;\n#include \"res://shaders/rain.gdshaderinc\"\n")
	var m := MultiMesh.new()
	m.transform_format = MultiMesh.TRANSFORM_3D
	m.mesh = quad
	m.instance_count = DROPS
	var rows := PackedFloat32Array()
	rows.resize(DROPS * 12)
	for i: int in DROPS:
		rows[i * 12] = 1.0
		rows[i * 12 + 5] = 1.0
		rows[i * 12 + 10] = 1.0
	m.buffer = rows
	streaks.multimesh = m
	streaks.material_override = fall
	streaks.layers = 2
	streaks.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	streaks.custom_aabb = AABB(Vector3(-20000, -5000, -20000), Vector3(40000, 20000, 40000))
	streaks.visible = false
	add_child(streaks)
	over.size = Vector2i(256, 256)
	over.use_hdr_2d = true
	over.render_target_update_mode = SubViewport.UPDATE_DISABLED
	over.positional_shadow_atlas_size = 0
	over.handle_input_locally = false
	add_child(over)
	var e := Environment.new()
	e.background_mode = Environment.BG_COLOR
	e.background_color = Color.BLACK
	e.tonemap_mode = Environment.TONE_MAPPER_LINEAR
	eye.projection = Camera3D.PROJECTION_ORTHOGONAL
	eye.size = COVER
	eye.near = 1.0
	eye.far = 1000.0
	eye.cull_mask = 1 | ONLY
	eye.environment = e
	over.add_child(eye)
	eye.current = true
	tell.shader = Made.shader("shader_type spatial;\nrender_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled;\nuniform sampler2D depth : hint_depth_texture, filter_nearest;\nuniform float base;\nvoid vertex() { POSITION = vec4(VERTEX.xy * 2.0, 1.0, 1.0); }\nvoid fragment() { float h = -1.0 - (1.0 - texture(depth, SCREEN_UV).r) * 999.0 + base; ALBEDO = vec3(clamp(h / 64.0, 0.0, 1.0)); ALPHA = 1.0; }\n")
	tell.set_shader_parameter("base", ABOVE + 32.0)
	var sheet := MeshInstance3D.new()
	sheet.mesh = quad
	sheet.material_override = tell
	sheet.layers = ONLY
	sheet.extra_cull_margin = 16000.0
	sheet.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	sheet.position = Vector3(0, 0, -5)
	eye.add_child(sheet)


func _ready() -> void:
	RenderingServer.global_shader_parameter_set("pm_cover", over.get_texture())


# wet, hard: how wet the street is and how hard it rains; at: the camera in the world (m), so that a scene drawn round a new middle isn't taken for speed
func show_(env: Environment, wet: float, hard: float, wind: Vector2, camera: Vector3, at: Vector3, focal: float, light: Vector3, still: bool, shore: bool) -> void:
	var now := Time.get_ticks_msec() / 1000.0
	var passed := now - was_when
	if passed > 0.002:
		var v := (at - was) / passed
		going = Vector3.ZERO if passed > 0.5 or v.length() > 400.0 or still else going.lerp(v, 0.2)
		was = at
		was_when = now
	RenderingServer.global_shader_parameter_set("pm_wet", Vector4(wet, hard, 40.0 if still else fmod(now, 3600.0), 0))
	streaks.visible = hard > 0.02
	if streaks.visible:
		for p: Array in [["cam", camera], ["wind", Vector3(wind.x, 0, wind.y) * 0.1], ["going", going], ["air", light], ["focal_px", focal], ["cab", 0.0]]:
			fall.set_shader_parameter(p[0], p[1])
	_cover(streaks.visible, camera, at, now)
	env.ssr_enabled = mirrors and (wet > 0.04 or shore)


func _cover(on: bool, camera: Vector3, at: Vector3, now: float) -> void:
	if not on:
		if covered:
			covered = false
			RenderingServer.global_shader_parameter_set("pm_cover_at", Vector4.ZERO)
		return
	var moved := (camera - at).distance_squared_to(shift) > 0.01
	if covered and now - cover_when < 0.5 and at.distance_squared_to(cover_at) < 49.0 and not moved:
		return
	covered = true
	cover_when = now
	cover_at = at
	shift = camera - at
	eye.global_transform = Transform3D(Basis(Vector3.RIGHT, Vector3.FORWARD, Vector3.UP), camera + Vector3.UP * ABOVE)
	over.render_target_update_mode = SubViewport.UPDATE_ONCE
	RenderingServer.global_shader_parameter_set("pm_cover_at", Vector4(camera.x - COVER / 2.0, camera.z - COVER / 2.0, COVER, camera.y - 32.0))


var shift := Vector3.ZERO


# while the world loads: one of everything that comes with rain
func warming(on: bool, env: Environment, camera: Vector3, at: Vector3) -> void:
	if not on:
		return
	streaks.visible = true
	env.ssr_enabled = mirrors
	_cover(true, camera, at, Time.get_ticks_msec() / 1000.0)
	over.render_target_update_mode = SubViewport.UPDATE_ONCE
