# How the picture looks: the materials with their textures, and the sun, the sky and the haze for an hour and a weather. The shaders, the numbers and the
# textures are version 0.1's (docs/NATIVE-PICTURE-DESIGN.md), so that both can be held side by side.
extends Node3D

const Trees := preload("res://trees.gd")
const Made := preload("res://made.gd")

const FINE: Array[String] = ["asphalt", "concrete", "slabs", "tiles", "grass", "gravel"]
# the colours of the plain city's sky, 0 to 255 (look.js)
const NIGHT := Vector3(8, 14, 30)
const DAY := Vector3(98, 154, 188)
const HAZE_NIGHT := Vector3(28, 38, 60)
const HAZE_DAY := Vector3(200, 212, 200)
const DUSK := Vector3(234, 150, 98)
const TONES := [Vector3(1, .84, .59), Vector3(1, .72, .42), Vector3(1, .81, .56), Vector3(1, .89, .70), Vector3(1, .95, .84), Vector3(.89, .95, 1), Vector3(.78, .88, 1), Vector3(.86, 1, .86), Vector3(.72, .83, 1), Vector3(1, .6, .24), Vector3(.86, .92, 1), Vector3(1, .87, .66)]
const NO_GLOW: PackedVector4Array = [Vector4.ZERO, Vector4.ZERO, Vector4.ZERO, Vector4.ZERO, Vector4.ZERO, Vector4.ZERO]
const NO_HUE: PackedVector3Array = [Vector3.ZERO, Vector3.ZERO, Vector3.ZERO, Vector3.ZERO, Vector3.ZERO, Vector3.ZERO]
const GIVEN := 0.8              # the light that comes back from the ground, beside what the picture itself gives back (SSIL)

var view := 2.0                 # how many times the usual distance detail reaches
var sun := DirectionalLight3D.new()
var env := Environment.new()
var sky := ShaderMaterial.new()
var grounds: Array[ShaderMaterial] = []   # solid, see-through, and both again for close by
var houses: Array[ShaderMaterial] = []    # the same for buildings
var things: Array[ShaderMaterial] = []    # and for what stands about
var trees: Trees
var colours: Texture2DArray     # the materials' textures
var still := false              # nothing moves: a picture is being taken
var by_moon := false
var sky_at := -1.0
var last_haze := Vector3.ZERO
var last_flash := 0.0
var state := {}                 # what the hour and the weather came to


func _init(how_far: float = 2.0) -> void:
	view = how_far


func _ready() -> void:
	sun.shadow_enabled = true
	sun.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS
	sun.directional_shadow_max_distance = 500.0
	sun.directional_shadow_blend_splits = true
	sun.shadow_bias = 0.06
	sun.shadow_normal_bias = 1.2
	sun.light_angular_distance = 0.4
	add_child(sun)
	sky.shader = load("res://shaders/sky.gdshader")
	var s := Sky.new()
	s.sky_material = sky
	s.radiance_size = Sky.RADIANCE_SIZE_256
	s.process_mode = Sky.PROCESS_MODE_REALTIME
	env.background_mode = Environment.BG_SKY
	env.sky = s
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.reflected_light_source = Environment.REFLECTION_SOURCE_SKY
	env.ambient_light_energy = 1.0
	env.ambient_light_sky_contribution = 0.4   # the rest grey, as bright as the sky: a street sees walls as well
	env.tonemap_mode = Environment.TONE_MAPPER_AGX
	env.fog_enabled = true
	env.fog_mode = Environment.FOG_MODE_DEPTH
	env.fog_sky_affect = 0.0
	env.fog_aerial_perspective = 1.0
	env.fog_depth_curve = 0.85
	env.fog_density = 1.0
	env.ssao_enabled = true
	env.ssao_radius = 1.8
	env.ssao_intensity = 2.2
	env.ssao_light_affect = 0.12
	env.glow_enabled = true
	env.glow_intensity = 0.45
	env.glow_bloom = 0.0
	env.glow_hdr_threshold = 1.6
	env.ssil_enabled = true
	env.ssil_radius = 9.0
	env.ssil_intensity = 1.4
	env.ssr_max_steps = 72
	env.ssr_fade_in = 0.12
	env.ssr_fade_out = 2.0
	env.ssr_depth_tolerance = 0.6
	var w := WorldEnvironment.new()
	w.environment = env
	add_child(w)
	if RenderingServer.get_video_adapter_name().contains("llvmpipe"):   # drawn by the processor
		get_viewport().msaa_3d = Viewport.MSAA_DISABLED
		RenderingServer.directional_shadow_atlas_set_size(2048, false)
		env.ssao_enabled = false
		env.glow_enabled = false
	else:
		get_viewport().msaa_3d = Viewport.MSAA_4X
	_materials()


func _materials() -> void:
	var bytes := FileAccess.get_file_as_bytes("res://data/textures.bin").decompress_dynamic(-1, FileAccess.COMPRESSION_GZIP)
	var half := bytes.size() / 2
	colours = _layers(bytes.slice(0, half), 256)
	var bumps := _layers(bytes.slice(half), 256)
	var list: Array[Image] = []
	for n: String in FINE:
		for p: String in ["color", "bump", "gloss"]:
			var im := Image.new()
			im.load_webp_from_buffer(FileAccess.get_file_as_bytes("res://data/ground/%s-%s.bin" % [n, p]))
			im.convert(Image.FORMAT_RGB8)
			im.generate_mipmaps()
			list.push_back(im)
	var fine := Texture2DArray.new()
	fine.create_from_images(list)
	trees = Trees.new(view)
	for i: int in 12:
		var m := ShaderMaterial.new()
		var code := "shader_type spatial;\nrender_mode cull_disabled%s;\n" % (", depth_draw_never" if i & 1 else "")
		code += "%s%s#include \"res://shaders/world.gdshaderinc\"\n" % ["#define NEARD\n" if i & 2 else "", "#define TRANS\n" if i & 1 else ""]
		m.shader = Made.shader(code)
		for p: Array in [["tex", colours], ["mat_tex", bumps], ["fine_tex", fine], ["kind", i / 4], ["reach_r", Vector3(view, 1400.0, 3000.0)], ["grass", 0.0], ["leaf_tex", trees.sprays[0]], ["TONES", PackedVector3Array(TONES)], ["MIXED", 0.4],
				["fac_l", Vector4i(18, 22, 23, 20)], ["fac_p", Vector4i(19, 24, 21, 34)], ["fac_n", 25], ["grain_l", Vector4i(3, 5, 6, 0)], ["gnd_l", PackedInt32Array([1, 8, 7, 9, 11, 0, 10])], ["gnd_d", PackedInt32Array([2, 3, 3, 3, 3, 4, 3])]]:
			m.set_shader_parameter(p[0], p[1])
		[grounds, houses, things][i / 4].push_back(m)


func _layers(bytes: PackedByteArray, size: int) -> Texture2DArray:
	var n := size * size * 4
	var list: Array[Image] = []
	for i: int in bytes.size() / n:
		var im := Image.create_from_data(size, size, false, Image.FORMAT_RGBA8, bytes.slice(i * n, (i + 1) * n))
		im.generate_mipmaps()
		list.push_back(im)
	var t := Texture2DArray.new()
	t.create_from_images(list)
	return t


static func _smooth(v: float) -> float:
	v = clampf(v, 0.0, 1.0)
	return v * v * (3.0 - 2.0 * v)


# The sky of an hour (minutes from midnight) in a weather (weather.gd), lit by lightning or not, seen from so high above the land (0.1 m): game.js, environment, applyWeather and setFarReach
func hour(minutes: float, w: PackedFloat64Array, above: float, flash := 0.0) -> Dictionary:
	var cloud: float = w[0]
	var rain: float = w[1]
	var fog: float = w[2]
	var storm: float = w[3]
	var up := -cos(minutes / 1440.0 * TAU)
	var day := _smooth((up + 0.1) / 0.45)
	var dusk := clampf(1.0 - absf(up + 0.03) / 0.28, 0.0, 1.0)
	var top := NIGHT.lerp(DAY, day)
	var haze := HAZE_NIGHT.lerp(HAZE_DAY, day).lerp(DUSK, dusk * 0.55)
	var high := asin(clampf(up, -1.0, 1.0)) * 0.72
	var round_ := (minutes - 360.0) / 720.0 * PI
	var grey := Vector3(15, 18, 25).lerp(Vector3(146, 152, 158), day).lerp(Vector3(9, 11, 15).lerp(Vector3(70, 77, 88), day), clampf(storm * 0.85 + rain * 0.25, 0.0, 1.0))
	var mist := Vector3(28, 32, 38).lerp(Vector3(178, 184, 188), day)
	top = top.lerp(grey, cloud * 0.9).lerp(mist, fog * 0.55)
	haze = haze.lerp(grey.lerp(Vector3(196, 202, 206), 0.3 * day), cloud * 0.8).lerp(mist, fog * 0.75)
	var from := 760.0 * (1.0 - 0.88 * fog)
	var to := (8200.0 + 2200.0 * day) * (1.0 - 0.83 * fog) * (1.0 - 0.22 * rain) * (1.0 + (view - 1.0) * (1.0 - fog))
	var far := _smooth((above - 90.0) / 1400.0)   # the haze lifts as you climb
	var clear := (1.0 - 0.83 * fog) * (1.0 - 0.22 * rain) * (1.0 - 0.25 * storm)
	var lit := Vector3.ONE * (0.24 + 0.76 * day) + Vector3(0.1, 0.02, -0.05) * dusk   # the light on what has no light of its own worked out: smoke
	lit = lit.clamp(Vector3.ZERO, Vector3.ONE) * (1.0 - (cloud * 0.24 + storm * 0.14 + fog * 0.06) * day)
	if flash > 0.0:
		lit = (lit + Vector3.ONE * flash * 0.55).min(Vector3.ONE)
		top = top.lerp(Vector3(205, 212, 238), flash * 0.65)
		haze = haze.lerp(Vector3(220, 224, 240), flash * 0.55)
	return {
		"flash": flash, "lit": lit, "wind": w[4], "wet": w[5], "sun": Vector3(cos(round_) * cos(high), sin(high), sin(round_) * cos(high)), "day": day, "night": maxf(1.0 - day, clampf(cloud * 0.2 + storm * 0.32 + fog * 0.3 + rain * 0.12, 0.0, 0.55)), "dusk": dusk, "haze": haze, "top": top,
		"fog": fog, "from": lerpf(from, maxf(from, 3000.0 * clear), far), "to": lerpf(to, maxf(to, 62000.0 * 1.3 * clear), far), "cloud": cloud, "storm": storm, "rain": rain, "clear": 1.0 - clampf(cloud * 1.05, 0.0, 0.97), "hills": 1.0 - far,
	}


static func _linear(c: Vector3) -> Color:
	return Color(c.x, c.y, c.z).srgb_to_linear()


# Sets the sun, the sky and the haze to what hour() says (Main.cs, Light)
func light(h: Dictionary, wind := Vector2(-16.6, 3.6)) -> void:
	state = h
	var s: Vector3 = h.sun
	s = s.normalized()
	var day: float = h.day
	var night: float = h.night
	var haze: Vector3 = h.haze / 255.0
	var top: Vector3 = h.top / 255.0
	# the sun's own colour: what is left of it after the air it comes through, more of it the lower it stands
	var air := 1.0 / (maxf(s.y, 0.0) + 0.06)
	var white := Vector3(exp(-0.028 * air), exp(-0.062 * air), exp(-0.135 * air)) * 3.6 * smoothstep(-0.02, 0.05, s.y) * (0.6 + 0.4 * smoothstep(0.0, 0.3, s.y))
	var shine := white * lerpf(h.clear, 1.0, 0.02)
	var bright := lerpf(0.75, 1.55, day)
	var moon := s.y < -0.03
	var d := -s if moon else s
	if absf(d.y) < 0.03:
		d.y = 0.03
	sun.look_at_from_position(Vector3.ZERO, -d.normalized(), Vector3.RIGHT if absf(d.y) > 0.99 else Vector3.UP)
	var c: Vector3 = Vector3(0.02, 0.026, 0.042) * h.clear * smoothstep(-0.03, -0.12, s.y) if moon else shine
	var peak := maxf(1e-4, maxf(c.x, maxf(c.y, c.z)))
	sun.light_energy = peak
	sun.light_color = Color(c.x / peak, c.y / peak, c.z / peak).linear_to_srgb()
	sun.visible = peak > 0.002
	if moon != by_moon:   # (it has no light at all at that moment.) The moon's shadows close by are enough
		by_moon = moon
		sun.directional_shadow_max_distance = 120.0 if moon else 500.0
		sun.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS if moon else DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS
	env.tonemap_exposure = lerpf(1.3, 0.56, day) * (1.0 - 0.12 * h.dusk * day)
	var mid := _linear((haze + top) / 2.0)
	var grey: float = (mid.r * 0.3 + mid.g * 0.5 + mid.b * 0.2) * bright + 0.016 * night * (1.0 + 0.6 * h.cloud) + 0.5 * h.flash
	h.grey = grey
	var far := _linear(haze)
	var level := maxf(1e-4, far.r * 0.3 + far.g * 0.5 + far.b * 0.2)
	var hue := Vector3(far.r, far.g, far.b) / level   # at night the shade has the sky's colour, a city's own light in the air
	var tint := Vector3(1.05, 1.0, 0.97).lerp(Vector3(minf(hue.x, 2.6), hue.y, minf(hue.z, 2.6)), night * 0.6) * grey
	env.ambient_light_color = Color(tint.x, tint.y, tint.z).linear_to_srgb()
	var clock := 40.0 if still else fmod(Time.get_ticks_msec() / 1000.0, 3600.0)
	var room := Vector3(grey, grey, grey) + shine * 0.10
	for p: Array in [["pm_bounce", shine * Vector3(0.17, 0.165, 0.14) * (0.25 + maxf(s.y, 0.0)) * GIVEN], ["pm_to_sun", Vector3(s.x, 0, s.z).normalized()], ["pm_room", Vector4(room.x, room.y, room.z, 0.0 if still else clock)],
			["pm_city", (Vector3(grey, grey, grey) * 0.30 + shine * (0.10 + 0.10 * maxf(s.y, 0.0))) * day + Vector3(0.030, 0.024, 0.018) * night], ["pm_wind", Vector4(wind.x * 0.1, wind.y * 0.1, clock, 0)], ["pm_low", 0.0 if moon else 1.0 - smoothstep(0.05, 0.4, s.y)], ["pm_rooms", 1.0]]:
		RenderingServer.global_shader_parameter_set(p[0], p[1])
	env.fog_light_color = Color(haze.x, haze.y, haze.z)
	env.fog_depth_begin = h.from * 0.04
	env.fog_depth_end = h.to * 0.1
	env.fog_light_energy = bright
	var now := Time.get_ticks_msec() / 1000.0   # the sky is worked out anew ten times a second, for its clouds
	if now - sky_at < 0.1 and last_haze.distance_to(haze) < 0.01 and absf(h.flash - last_flash) < 0.02:
		return
	sky_at = now
	last_haze = haze
	last_flash = h.flash
	for p: Array in [["hor", haze], ["top", top], ["sun_dir", s], ["sun_col", shine], ["town", Vector3(0.034, 0.027, 0.021) * night * (1.0 + 0.8 * h.cloud) * h.get("glow", 0.0)], ["stars", night], ["day", day], ["dusk", h.dusk * h.clear], ["cloud", h.cloud],
			["dark", h.storm], ["bright", bright], ["flash", h.flash], ["hills", h.hills], ["t", 40.0 if still else fmod(now, 36000.0)], ["glow_at", h.get("glow_at", NO_GLOW)], ["glow_c", h.get("glow_c", NO_HUE)]]:
		sky.set_shader_parameter(p[0], p[1])


# where the eye is in the scene, and which ten kilometres the scene is drawn round
func eye(at: Vector3, origin: Vector2) -> void:
	trees.look(at)
	for m: ShaderMaterial in grounds + houses + things:
		m.set_shader_parameter("cam", at)
		m.set_shader_parameter("night_e", smoothstep(0.3, 0.7, state.get("night", 0.0)))
		m.set_shader_parameter("origin", Vector2i((origin / 10000.0).round()))
