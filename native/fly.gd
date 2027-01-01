# The proof (docs/NATIVE-DESIGN.md, step 1): the land of a city's world in standard Godot, flown over with a free camera.
# The world itself is the C++ library's (PmWorld), on a thread of its own; everything else is here.
#   -- --seed=name     another city            -- --check          its numbers against the game's, then out (no picture needed)
#                                                       (only on a graphics card; --anyway without one)
#   -- --walk          five minutes of walking about by itself, then how it went (no picture needed)
#   -- --far           200 km in eight hops: does memory stay level?
#   -- --insides=folder  a picture of an inside of each kind, then out
#   -- --shot=folder   pictures, then out      -- --measure        a flight of 30 s over the land, then the numbers
extends Node3D

const TILE := 16000.0          # a square of ground, in the game's units (1.6 km)
const REACH := 8               # so many squares to each side
const FINE := 1.6              # nearer than so many squares it is fine: 10 m to a step, else 40
const COUNTRY := 5.0          # so far its houses and trees are there
const TOWN_REACH := 110000.0   # a town is made when it is nearer than this (11 km)
const SPEEDS: Array[float] = [60.0, 250.0, 1000.0]

const WALLS := """
shader_type spatial;
render_mode cull_disabled;
// windows by measure: a storey every 2.9 m, a window every 3.2. COLOR.a: 1 a wall with windows, .5 without, 0 a roof
varying vec4 c;
void vertex() { c = COLOR; }
void fragment() {
	vec3 w = pow(c.rgb, vec3(2.2)); float glass = 0.0;
	if (c.a > 0.75 && UV.y > 0.0) { vec2 g = fract(UV / vec2(3.2, 2.9)), e = fwidth(UV / vec2(3.2, 2.9)) + 0.001; vec2 a = smoothstep(vec2(0.28, 0.3) - e, vec2(0.28, 0.3) + e, g) * (1.0 - smoothstep(vec2(0.72, 0.8) - e, vec2(0.72, 0.8) + e, g)); glass = mix(a.x * a.y, 0.22, clamp(max(e.x, e.y) * 1.5 - 0.3, 0.0, 1.0)); }
	ALBEDO = mix(w, vec3(0.03, 0.04, 0.05), glass); ROUGHNESS = mix(0.9, 0.2, glass);
}
"""

var seed_name := "harbor-falcon-42"
var camera := Camera3D.new()
var label := Label.new()
var sun := DirectionalLight3D.new()
var origin := Vector2.ZERO     # the middle everything is drawn round, in the game's units; it moves with you, so that nothing shakes far out
var at := Vector3(1500, 11500, 3600)   # where you are: x and y in the game's units, z up
var turn := Vector2(-0.1, -0.2)
var tiles: Dictionary[Vector2i, Dictionary] = {}
var ground_look := StandardMaterial3D.new()
var line_look := StandardMaterial3D.new()
var water_look := StandardMaterial3D.new()
var house_look := ShaderMaterial.new()
var leaf := SphereMesh.new()
var far_leaf := SphereMesh.new()
var block := BoxMesh.new()
var towns: Dictionary[Vector2i, Dictionary] = {}
var options: Dictionary[String, String] = {}
var speed := 1
var made := 0
var towns_made := 0
var made_ms := 0.0
var longest_ms := 0.0
var town_names: Array = []

var threads: Array[Thread] = []     # each has a world of its own; they share nothing but the lists below
var lock := Mutex.new()
var wake := Semaphore.new()
var wanted: Array[Dictionary] = []
var done: Array[Dictionary] = []
var making: Dictionary[String, bool] = {}   # what the threads are at
var stop := false
var room := Node3D.new()            # the inside you look into, if any: in a little space of its own, while the world is out of sight
var room_size := Vector2.ZERO
var room_kind := ""
var surface := PmSurface.new()       # what is under your feet, when you walk
var walking := false
var no_card := false
var falling := 0.0
var on := ""
var asked := {}                     # the door that was asked for


func _ready() -> void:
	for a: String in OS.get_cmdline_user_args():
		var p := a.trim_prefix("--").split("=", true, 1)
		options[p[0]] = p[1] if p.size() > 1 else ""
	seed_name = options.get("seed", seed_name)
	if options.has("check"):
		get_tree().quit(check())
		return
	ground_look.vertex_color_use_as_albedo = true
	ground_look.vertex_color_is_srgb = true
	ground_look.roughness = 1.0
	line_look.vertex_color_use_as_albedo = true
	line_look.vertex_color_is_srgb = true
	line_look.roughness = 0.9
	line_look.cull_mode = BaseMaterial3D.CULL_DISABLED
	water_look.albedo_color = Color(0.10, 0.19, 0.22)
	water_look.roughness = 0.3
	water_look.metallic_specular = 0.6
	water_look.cull_mode = BaseMaterial3D.CULL_DISABLED
	var walls := Shader.new()
	walls.code = WALLS
	house_look.shader = walls
	leaf.radius = 1.0
	leaf.height = 2.2
	leaf.radial_segments = 8
	leaf.rings = 4
	var green := StandardMaterial3D.new()
	green.albedo_color = Color(0.17, 0.27, 0.10)
	green.roughness = 1.0
	leaf.material = green
	far_leaf.radius = 1.0
	far_leaf.height = 2.2
	far_leaf.radial_segments = 5
	far_leaf.rings = 1
	far_leaf.material = green
	var paint := StandardMaterial3D.new()
	paint.vertex_color_use_as_albedo = true
	paint.roughness = 0.8
	block.material = paint
	surface.start(seed_name)
	no_card = _no_card()
	_sky()
	camera.fov = 62.0
	camera.near = 0.5
	camera.far = 16000.0
	add_child(camera)
	add_child(room)
	label.position = Vector2(16, 12)
	label.add_theme_color_override("font_shadow_color", Color(0, 0, 0, 0.8))
	add_child(label)
	for i: int in clampi(OS.get_processor_count() - 2, 1, 6):
		var t := Thread.new()
		t.start(_work)
		threads.push_back(t)
	if options.has("shot"):
		_shots(options["shot"])
	elif options.has("insides"):
		_insides(options["insides"])
	elif options.has("far"):
		_far()
	elif options.has("walk"):
		_stroll()
	elif options.has("measure"):
		_measure()
	else:
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


func _sky() -> void:
	var sky := Sky.new()
	var look := ProceduralSkyMaterial.new()
	look.sky_top_color = Color(0.24, 0.40, 0.62)
	look.sky_horizon_color = Color(0.68, 0.74, 0.78)
	look.ground_horizon_color = look.sky_horizon_color
	look.ground_bottom_color = Color(0.3, 0.3, 0.28)
	sky.sky_material = look
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.tonemap_mode = Environment.TONE_MAPPER_AGX
	env.fog_enabled = true
	env.fog_mode = Environment.FOG_MODE_DEPTH
	env.fog_light_color = look.sky_horizon_color
	env.fog_depth_begin = 3000.0
	env.fog_depth_end = 12500.0
	var w := WorldEnvironment.new()
	w.environment = env
	add_child(w)
	sun.rotation_degrees = Vector3(-38, -130, 0)
	sun.light_energy = 1.25
	sun.light_color = Color(1.0, 0.95, 0.87)
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 2500.0
	add_child(sun)


# ---- the threads that make the world: each takes the nearest thing that is wanted, makes it, puts it down for the picture's thread
func _work() -> void:
	var world := PmWorld.new()
	world.start(seed_name)
	var names := world.towns(PackedFloat64Array([-90000, -90000, 180000, 180000]))
	lock.lock()
	if town_names.is_empty():
		town_names = names
	lock.unlock()
	while true:
		wake.wait()
		if stop:
			return
		lock.lock()
		var job: Dictionary = {} if wanted.is_empty() else wanted.pop_front()
		if not job.is_empty():
			making[_id(job)] = true
		lock.unlock()
		if job.is_empty():
			continue
		var t := Time.get_ticks_usec()
		if job.has("inside"):
			job.made = world.inside(job.inside.x, job.inside.y, job.reach, job.kind)
			lock.lock()
			done.push_back(job)
			making.erase(_id(job))
			lock.unlock()
			continue
		if job.has("town"):
			job.made = world.town(job.key.x, job.key.y, job.middle.x, job.middle.y)
			job.ms = (Time.get_ticks_usec() - t) / 1000.0
			lock.lock()
			done.push_back(job)
			making.erase(_id(job))
			lock.unlock()
			continue
		var x: float = job.key.x * TILE
		var y: float = job.key.y * TILE
		var middle := Vector2(x + TILE / 2, y + TILE / 2)
		var cells := 160 if job.fine else 40
		job.ground = world.ground(x, y, TILE, cells, middle.x, middle.y)
		job.lines = world.lines(x, y, TILE, not job.fine, middle.x, middle.y)
		if job.level > 0:
			job.country = world.country(x, y, TILE, job.fine, middle.x, middle.y)
		job.water = world.water(x, y, TILE, 80 if job.fine else 40, middle.x, middle.y)
		job.middle = middle
		job.ms = (Time.get_ticks_usec() - t) / 1000.0
		lock.lock()
		done.push_back(job)
		making.erase(_id(job))
		lock.unlock()


func _exit_tree() -> void:
	stop = true
	for t: Thread in threads:
		wake.post()
	for t: Thread in threads:
		t.wait_to_finish()


func _id(job: Dictionary) -> String:
	return "inside" if job.has("inside") else "%s%d,%d" % ["t" if job.has("town") else "s", job.key.x, job.key.y]


# ---- what should stand round you, and what may go
func _stream() -> void:
	var here := Vector2(at.x, at.y) / TILE
	var middle := Vector2i(here.floor())
	var list: Array[Dictionary] = []
	for dx: int in range(-REACH, REACH + 1):
		for dy: int in range(-REACH, REACH + 1):
			var key := middle + Vector2i(dx, dy)
			var away := (Vector2(key) + Vector2(0.5, 0.5)).distance_to(here)
			if away > REACH:
				continue
			var level := 2 if away < FINE else (1 if away < COUNTRY else 0)
			var tile: Dictionary = tiles.get(key, {})
			if tile.is_empty() or level > tile.level or (tile.level == 2 and away > FINE + 1.5):
				list.push_back({ "key": key, "fine": level == 2, "level": level, "away": away })
	for t: Dictionary in town_names:
		var key := Vector2i(t.i, t.j)
		var away := Vector2(t.x, t.y).distance_to(Vector2(at.x, at.y))
		if towns.has(key) and away > TOWN_REACH * 1.2:
			towns[key].node.queue_free()
			towns.erase(key)
		elif not towns.has(key) and away < TOWN_REACH:
			list.push_back({ "key": key, "town": true, "middle": Vector2(t.x, t.y).round(), "away": maxf(0.0, away / TILE - 1.0) })
	list.sort_custom(func(a: Dictionary, b: Dictionary) -> bool: return a.away < b.away)
	if not asked.is_empty():
		list.push_front(asked)
	lock.lock()
	var at_it: Dictionary[String, bool] = making.duplicate()
	for job: Dictionary in done:
		at_it[_id(job)] = true
	wanted = list.filter(func(a: Dictionary) -> bool: return not at_it.has(_id(a)))
	for i: int in mini(wanted.size(), threads.size() - making.size()):
		wake.post()
	lock.unlock()
	for key: Vector2i in tiles.keys():
		if (Vector2(key) + Vector2(0.5, 0.5)).distance_to(here) > REACH + 1.5:
			tiles[key].node.queue_free()
			tiles.erase(key)


func _take() -> bool:
	lock.lock()
	var job: Dictionary = {} if done.is_empty() else done.pop_front()
	lock.unlock()
	if job.is_empty():
		return false
	if job.has("inside"):
		asked = {}
		_enter(job.made)
		return true
	if job.has("town"):
		_town_in(job)
		return true
	var old: Dictionary = tiles.get(job.key, {})
	if not old.is_empty():
		old.node.queue_free()
	var node := Node3D.new()
	var g: Array = job.ground
	_surface(node, { Mesh.ARRAY_VERTEX: g[0], Mesh.ARRAY_NORMAL: g[1], Mesh.ARRAY_COLOR: g[2], Mesh.ARRAY_INDEX: g[3] }, ground_look)
	_flat(node, job.lines[0], line_look, job.lines[1])
	_flat(node, job.water, water_look)
	if job.has("country"):
		_built(node, job.country, job.fine)
	node.position = _place(job.middle)
	node.visible = room_kind.is_empty()
	add_child(node)
	tiles[job.key] = { "node": node, "level": job.level, "middle": job.middle }
	made += 1
	made_ms += job.ms
	longest_ms = maxf(longest_ms, job.ms)
	return true


# ---- an inside: seen from above its front corner, as in the game
func _enter(made_of: Dictionary) -> void:
	if made_of.is_empty():
		return
	room_kind = made_of.kind
	room_size = made_of.size
	_surface(room, { Mesh.ARRAY_VERTEX: made_of.body[0], Mesh.ARRAY_NORMAL: made_of.body[1], Mesh.ARRAY_COLOR: made_of.body[2] }, line_look)
	room.position = Vector3(0, 3000, 0)
	_outside(false)


func _leave() -> void:
	for c: Node in room.get_children():
		c.queue_free()
	room_kind = ""
	_outside(true)


func _outside(there: bool) -> void:
	for t: Dictionary in tiles.values() + towns.values():
		t.node.visible = there


# ---- a town: its houses, streets, lots and trees, each in one piece
func _town_in(job: Dictionary) -> void:
	var t: Dictionary = job.made
	var node := Node3D.new()
	node.position = _place(job.middle)
	_built(node, t, true)
	node.visible = room_kind.is_empty()
	add_child(node)
	towns[job.key] = { "node": node, "middle": job.middle }
	towns_made += 1


func _built(node: Node3D, t: Dictionary, near: bool) -> void:
	if not t.houses[0].is_empty():
		_surface(node, { Mesh.ARRAY_VERTEX: t.houses[0], Mesh.ARRAY_NORMAL: t.houses[1], Mesh.ARRAY_COLOR: t.houses[2], Mesh.ARRAY_TEX_UV: t.houses[3] }, house_look)
	_flat(node, t.streets[0], line_look, t.streets[1])
	_flat(node, t.lots[0], line_look, t.lots[1])
	_many(node, leaf if near else far_leaf, t.trees, false, 5000.0 if near else 9000.0)
	_many(node, block, t.things, true, 1100.0)


# ---- many of one shape, as the library lays them out; further away than `seen` metres from the town's middle and its half they aren't drawn
func _many(node: Node3D, shape: Mesh, rows: PackedFloat32Array, coloured: bool, seen: float) -> void:
	if rows.is_empty():
		return
	var many := MultiMesh.new()
	many.transform_format = MultiMesh.TRANSFORM_3D
	many.use_colors = coloured
	many.mesh = shape
	many.instance_count = rows.size() / (16 if coloured else 12)
	many.buffer = rows
	var m := MultiMeshInstance3D.new()
	m.multimesh = many
	m.visibility_range_end = seen + 1500.0
	node.add_child(m)


func _flat(node: Node3D, places: PackedVector3Array, look: Material, colours := PackedColorArray()) -> void:
	if places.is_empty():
		return
	var up := PackedVector3Array()
	up.resize(places.size())
	up.fill(Vector3.UP)
	var parts := { Mesh.ARRAY_VERTEX: places, Mesh.ARRAY_NORMAL: up }
	if not colours.is_empty():
		parts[Mesh.ARRAY_COLOR] = colours
	_surface(node, parts, look)


func _surface(node: Node3D, parts: Dictionary, look: Material) -> void:
	var arrays := []
	arrays.resize(Mesh.ARRAY_MAX)
	for k: int in parts:
		arrays[k] = parts[k]
	var mesh := ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	var m := MeshInstance3D.new()
	m.mesh = mesh
	m.material_override = look
	node.add_child(m)


func _place(p: Vector2) -> Vector3:
	return Vector3((p.x - origin.x) * 0.1, 0, (p.y - origin.y) * 0.1)


func _process(delta: float) -> void:
	if options.has("check"):
		return
	_move(delta)
	if Vector2(at.x, at.y).distance_to(origin) > 20000.0:
		origin = Vector2(at.x, at.y).round()
		for t: Dictionary in tiles.values() + towns.values():
			t.node.position = _place(t.middle)
	camera.position = _place(Vector2(at.x, at.y)) + Vector3(0, at.z * 0.1, 0)
	camera.rotation = Vector3(turn.y, -turn.x, 0)
	camera.projection = Camera3D.PROJECTION_PERSPECTIVE if room_kind.is_empty() else Camera3D.PROJECTION_ORTHOGONAL
	if not room_kind.is_empty():
		var middle := room.position + Vector3(room_size.x / 2, 1.0, room_size.y / 2)
		camera.size = maxf((room_size.x + room_size.y) * 0.56 + 2.5, 6.0)
		camera.position = middle + Vector3(40, 40, 40)
		camera.look_at(middle)
	_stream()
	var t := Time.get_ticks_usec()   # what is finished comes in for a fifth of the frame, so that slow frames don't hold it up
	while _take() and Time.get_ticks_usec() - t < maxf(2000.0, delta * 200000.0):
		pass
	if not room_kind.is_empty():
		label.text = "%s, %.0f by %.0f m.   E: out" % [room_kind, room_size.x, room_size.y]
		return
	label.text = ("NO GRAPHICS CARD: the processor draws this, so it is very slow.  ./fly.sh --measure  says why.\n" if no_card else "") + "%s   %s   %d m up   %d frames a second   %d squares, %d to come\nW A S D, mouse, Space and X: fly.   Shift: faster.   G: on foot, and up again.   E: into the nearest building, and out.   Escape: out.%s" % [seed_name, _town(), at.z * 0.1, Engine.get_frames_per_second(), tiles.size(), wanted.size(), "\non foot: " + on if walking else ""]


func _town() -> String:
	var best := ""
	var near := 1e18
	for t: Dictionary in town_names:
		var d := Vector2(t.x, t.y).distance_to(Vector2(at.x, at.y))
		if d < near:
			near = d
			best = t.name
	return best


# ---- on foot: 1.75 m tall, half a metre wide; steps of up to 1.2 m are climbed, as in the game. (How the game walks, runs and jumps is step 4's.)
func _walk(delta: float, way: Vector2) -> void:
	surface.follow(at.x, at.y, 2500.0, 6000.0)
	if not surface.there(at.x, at.y, 100.0):
		on = "(still being made)"
		return
	var feet := at.z - 16.0
	var go := way * (160.0 if Input.is_physical_key_pressed(KEY_SHIFT) else 55.0) * minf(delta, 0.1)
	for step: Vector2 in [go, Vector2(go.x, 0), Vector2(0, go.y)]:
		var x := at.x + step.x
		var y := at.y + step.y
		if step != Vector2.ZERO and not surface.blocked(x, y, feet, 5.0) and surface.stand(x, y, feet).z < feet + 12.0:
			at.x = x
			at.y = y
			break
	var floor_here: Dictionary = surface.stand(at.x, at.y, feet)
	on = floor_here.on
	at.x += floor_here.carried * delta
	if feet > floor_here.z + 0.5:
		falling += 185.0 * delta
		feet = maxf(floor_here.z, feet - falling * delta)
	else:
		falling = 0.0
		feet = lerpf(feet, floor_here.z, minf(1.0, delta * 14.0))
	at.z = feet + 16.0


func _move(delta: float) -> void:
	if Input.mouse_mode != Input.MOUSE_MODE_CAPTURED or not room_kind.is_empty():
		return
	var ahead := Vector3(sin(turn.x) * cos(turn.y), -cos(turn.x) * cos(turn.y), sin(turn.y))
	var side := Vector3(cos(turn.x), sin(turn.x), 0)
	var way := ahead * (float(Input.is_physical_key_pressed(KEY_W)) - float(Input.is_physical_key_pressed(KEY_S)))
	way += side * (float(Input.is_physical_key_pressed(KEY_D)) - float(Input.is_physical_key_pressed(KEY_A)))
	if walking:
		_walk(delta, Vector2(way.x, way.y).limit_length(1.0) if Vector2(way.x, way.y) != Vector2.ZERO else Vector2.ZERO)
		return
	way.z += float(Input.is_physical_key_pressed(KEY_SPACE)) - float(Input.is_physical_key_pressed(KEY_X))
	at += way * SPEEDS[speed] * 10.0 * delta


func _input(event: InputEvent) -> void:
	if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		turn += Vector2(event.relative.x, -event.relative.y) * 0.0022
		turn.y = clampf(turn.y, -1.5, 1.5)
	elif event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_ESCAPE:
				get_tree().quit()
			KEY_E:
				if room_kind.is_empty():
					asked = { "key": Vector2i.ZERO, "inside": Vector2(at.x, at.y), "reach": 600.0, "kind": "", "away": -1.0 }
				else:
					_leave()
			KEY_G:
				walking = not walking
				falling = 0.0
			KEY_SHIFT when not walking:
				speed = (speed + 1) % SPEEDS.size()


# ---- checks, pictures, numbers
func check() -> int:
	# land.bin: for each city its name in 32 bytes, then 1500 times x, y and the height the browser game's own generator gives (as raw numbers: read
	# from text, Godot's are off in the last digit)
	var data := FileAccess.get_file_as_bytes("res://check/land.bin")
	var block := 32 + 1500 * 24
	var wrong := 0
	var count := 0
	for k: int in data.size() / block:
		var world := PmWorld.new()
		world.start(data.slice(k * block, k * block + 32).get_string_from_ascii())
		var want := data.slice(k * block + 32, (k + 1) * block).to_float64_array()
		for i: int in range(0, want.size(), 3):
			count += 1
			if world.height(want[i], want[i + 1]) != want[i + 2]:
				wrong += 1
	print("the land: %d heights, %d unlike the game's" % [count, wrong])
	return 1 if wrong > 0 or count == 0 else 0


func _settled() -> void:
	while true:
		await get_tree().process_frame
		lock.lock()
		var over := wanted.is_empty() and done.is_empty() and making.is_empty() and not tiles.is_empty()
		lock.unlock()
		if over:
			break
	for i: int in 6:
		await get_tree().process_frame


# --walk: someone walks through Port Meridian without looking, turns where there is a wall, and must never fall out of the world
func _stroll() -> void:
	options["check"] = ""   # nothing else goes on
	at = Vector3(2400, 2100, 400)
	walking = true
	var t0 := Time.get_ticks_msec()
	while not surface.there(at.x, at.y, 2400.0):
		surface.follow(at.x, at.y, 2500.0, 6000.0)
		await get_tree().process_frame
	print("the ground within 250 m is there after %.1f s" % ((Time.get_ticks_msec() - t0) / 1000.0))
	var heading := 0.3
	var length := 0.0
	var turns := 0
	var seen: Dictionary[String, int] = {}
	var longest := 0
	var all := 0
	var low := 1e9
	for i: int in 18000:
		if i % 40 == 0:
			await get_tree().process_frame
		var was := Vector2(at.x, at.y)
		var t := Time.get_ticks_usec()
		_walk(1.0 / 60.0, Vector2.from_angle(heading))
		t = Time.get_ticks_usec() - t
		longest = maxi(longest, t)
		all += t
		var gone := was.distance_to(Vector2(at.x, at.y))
		length += gone
		seen[on] = seen.get(on, 0) + 1
		low = minf(low, at.z - surface.stand(at.x, at.y, at.z - 16.0).z)
		if gone < 0.3:
			heading += 1.1
			turns += 1
	print("five minutes on foot: %.0f m, %d turns at walls, on %s" % [length * 0.1, turns, seen])
	print("a step takes %.3f ms, the longest %.1f; never nearer to the ground than %.2f m with the eyes; %d pieces of world" % [all / 18000.0 / 1000.0, longest / 1000.0, low * 0.1, surface.pieces()])
	get_tree().quit(0 if length > 1000.0 and low > 5.0 else 1)


# --far: 200 km across the country in eight hops, everything made at each: what is behind must go again, from memory too
func _far() -> void:
	var said := PackedStringArray()
	var longest := 0
	var first := 0
	for hop: int in 9:
		at = Vector3(1500 + hop * 250000.0, 2500 + hop * 30000.0, 3000)
		await get_tree().process_frame
		await _settled()
		while not surface.there(at.x, at.y, 2400.0):
			var t := Time.get_ticks_usec()
			surface.follow(at.x, at.y, 2500.0, 6000.0)
			longest = maxi(longest, Time.get_ticks_usec() - t)
			await get_tree().process_frame
		if hop == 1:
			first = _memory()
		said.push_back("%d" % _memory())
	print("200 km in eight hops: MB in all at each %s; %d pieces of world underfoot, the longest wait for them %.1f ms" % [" ".join(said), surface.pieces(), longest / 1000.0])
	get_tree().quit(0 if _memory() < first * 1.5 else 1)


# --insides=folder: a picture of an inside of each kind, from Port Meridian and the country
func _insides(folder: String) -> void:
	DirAccess.make_dir_recursive_absolute(folder)
	_picture(false)
	for kind: String in ["house", "apartment", "office", "boutique", "store", "mart", "diner", "bank", "motel", "showroom", "church", "civic", "warehouse", "factory", "garage", "shed", "cabin", "greenhouse", "barn"]:
		var where := Vector2(38000, 30000) if kind in ["greenhouse", "barn"] else Vector2(0, 2000)
		for k: int in 40:
			asked = { "key": Vector2i.ZERO, "inside": where, "reach": 20000.0, "kind": kind, "away": -1.0 }
			while not asked.is_empty():
				await get_tree().process_frame
			if not room_kind.is_empty() or not kind in ["greenhouse", "barn"]:
				break
			where += Vector2(4000, 0)
		if room_kind.is_empty():
			print("no inside of this kind found: ", kind)
			continue
		_picture(true)
		for i: int in 3:
			await get_tree().process_frame
		get_viewport().get_texture().get_image().save_png(folder.path_join(kind + ".png"))
		_picture(false)
		_leave()
	get_tree().quit()


func _shots(folder: String) -> void:
	if RenderingServer.get_video_adapter_name().contains("llvmpipe"):
		get_viewport().msaa_3d = Viewport.MSAA_DISABLED
	DirAccess.make_dir_recursive_absolute(folder)
	var views: Array[Array] = [["interchange", Vector3(-15900, 3100, 1150), Vector2(0.15, -0.3)], ["country", Vector3(-19592, -60600, 700), Vector2(0.25, -0.2)], ["wind", Vector3(-11900, -40500, 1100), Vector2(0.2, -0.06)]]
	if options.has("view"):
		var v := options["view"].split_floats(",")
		views = [["view", Vector3(v[0], v[1], v[2]), Vector2(v[3], v[4])]]
	for v: Array in views:
		at = v[1]
		turn = v[2]
		await get_tree().process_frame
		_picture(false)   # nothing is drawn while the land is being made: without a graphics card that takes longer than making it
		await _settled()
		_picture(true)
		for i: int in 4:
			await get_tree().process_frame
		get_viewport().get_texture().get_image().save_png(folder.path_join(v[0] + ".png"))
		print("%s: %d squares, the longest took %.0f ms, %.0f in all" % [v[0], tiles.size(), longest_ms, made_ms])
	get_tree().quit()


func _picture(on: bool) -> void:
	RenderingServer.render_loop_enabled = on
	RenderingServer.viewport_set_update_mode(get_viewport().get_viewport_rid(), RenderingServer.VIEWPORT_UPDATE_ALWAYS if on else RenderingServer.VIEWPORT_UPDATE_DISABLED)


# ---- the picture drawn by the processor, because no graphics card was offered: that is worth knowing, and why
func _no_card() -> bool:
	return RenderingServer.get_video_adapter_type() == RenderingDevice.DEVICE_TYPE_CPU


func _why_no_card() -> String:
	var said := PackedStringArray(["NO GRAPHICS CARD: the system offered only %s, which draws with the processor. Nothing was measured." % RenderingServer.get_video_adapter_name()])
	var out := []
	var code := OS.execute("nvidia-smi", ["--query-gpu=name,driver_version", "--format=csv,noheader"], out, true)
	said.push_back("nvidia-smi: " + ("not found" if code == -1 or code == 127 else "%s (%d)" % ["".join(out).strip_edges(), code]))
	var module := FileAccess.open("/proc/driver/nvidia/version", FileAccess.READ)
	said.push_back("the driver in the kernel: " + (module.get_line() if module else "not loaded"))
	for folder: String in ["/usr/share/vulkan/icd.d", "/etc/vulkan/icd.d"]:
		said.push_back("%s: %s" % [folder, ", ".join(DirAccess.get_files_at(folder)) if DirAccess.dir_exists_absolute(folder) else "-"])
	for v: String in ["VK_ICD_FILENAMES", "VK_DRIVER_FILES", "VK_LOADER_DRIVERS_SELECT", "VK_LOADER_DRIVERS_DISABLE"]:
		if OS.has_environment(v):
			said.push_back("%s is set" % v)
	return "\n".join(said)


func _write(text: String) -> void:
	print(text)
	var file := FileAccess.open("user://native-proof.txt", FileAccess.WRITE)
	file.store_string(text + "\n")
	print("written to " + ProjectSettings.globalize_path("user://native-proof.txt"))


func _measure() -> void:
	if _no_card() and not options.has("anyway"):
		_write(_why_no_card())
		get_tree().quit(1)
		return
	var view := get_viewport().get_viewport_rid()
	RenderingServer.viewport_set_measure_render_time(view, true)
	var said := PackedStringArray(["the native proof, %s: %s, %s, %d x %d" % [seed_name, RenderingServer.get_video_adapter_name(), OS.get_processor_name(), get_window().size.x, get_window().size.y]])
	var t0 := Time.get_ticks_msec()
	await _settled()
	said.push_back("all that stands within %.0f km is there after %.1f s: %d squares of land, %d towns" % [REACH * TILE / 10000.0, (Time.get_ticks_msec() - t0) / 1000.0, tiles.size(), towns.size()])
	var frames := PackedFloat64Array()
	var card := PackedFloat64Array()
	var last := Time.get_ticks_usec()
	var from := last
	var before := made
	var towns_before := towns_made
	turn = Vector2(0.8, -0.1)
	at.z = 4000
	while last - from < 30_000_000:
		await get_tree().process_frame
		var now := Time.get_ticks_usec()
		frames.push_back((now - last) / 1000.0)
		card.push_back(RenderingServer.viewport_get_measured_render_time_gpu(view))
		at += Vector3(sin(turn.x), -cos(turn.x), 0) * 2500.0 * (now - last) / 1e6
		last = now
	frames.sort()
	card.sort()
	said.push_back("30 s at 900 km/h: a frame %.1f ms in the middle, 99 in 100 %.1f, longest %.1f; the card %.1f in the middle, 99 in 100 %.1f" % [frames[frames.size() / 2], frames[int(frames.size() * 0.99)], frames[-1], card[card.size() / 2], card[int(card.size() * 0.99)]])
	said.push_back("made on the way: %d squares, %d towns; %d still to come; %d MB in all" % [made - before, towns_made - towns_before, wanted.size(), _memory()])
	_write("\n".join(said))
	get_tree().quit()


func _memory() -> int:
	var f := FileAccess.open("/proc/self/status", FileAccess.READ)
	while f and not f.eof_reached():
		var l := f.get_line()
		if l.begins_with("VmRSS"):
			return int(l.split("VmRSS:")[1]) / 1024
	return 0
