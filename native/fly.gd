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
const Look := preload("res://look.gd")
const Near := preload("res://near.gd")
const Weather := preload("res://weather.gd")
const LENS := 1.08               # how long the lens is, for a picture one high; and where in it the horizon stands
const HORIZON := 0.405
const HOURS := { "noon": 780.0, "dusk": 1060.0, "night": 1380.0, "rain": 1380.0 }
const SPEEDS: Array[float] = [60.0, 250.0, 1000.0]

const WALLS := """
shader_type spatial;
render_mode cull_disabled;
// windows by measure: a storey every 2.9 m, a window every 3.2. COLOR.a: 1 a wall with windows, .5 without, 0 a roof
uniform vec3 eye; uniform float from;
varying vec4 c; varying vec3 at;
void vertex() { c = COLOR; at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	if (abs(c.a - 0.3) > 0.05 && fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))) < 1.0 - smoothstep(from - 80.0, from, distance(at.xz, eye.xz))) discard;   // (near.gd has the rest)
	vec3 w = pow(c.rgb, vec3(2.2)); float glass = 0.0;
	if (c.a > 0.75 && UV.y > 0.0) { vec2 g = fract(UV / vec2(3.2, 2.9)), e = fwidth(UV / vec2(3.2, 2.9)) + 0.001; vec2 a = smoothstep(vec2(0.28, 0.3) - e, vec2(0.28, 0.3) + e, g) * (1.0 - smoothstep(vec2(0.72, 0.8) - e, vec2(0.72, 0.8) + e, g)); glass = mix(a.x * a.y, 0.22, clamp(max(e.x, e.y) * 1.5 - 0.3, 0.0, 1.0)); }
	ALBEDO = mix(w, vec3(0.03, 0.04, 0.05), glass); ROUGHNESS = mix(0.9, 0.2, glass);
}
"""

# what stands far off, in one colour: near.gd has what is nearer than `from`
const SIMPLE := """
shader_type spatial;
uniform vec3 eye; uniform float from; uniform vec4 tint : source_color; varying vec3 at;
void vertex() { at = MODEL_MATRIX[3].xyz; }
void fragment() {
	if (fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))) < 1.0 - smoothstep(from * 0.88, from, distance(at.xz, eye.xz))) discard;
	ALBEDO = tint.rgb * pow(COLOR.rgb, vec3(2.2)); ROUGHNESS = 0.9;
}
"""

var seed_name := "harbor-falcon-42"
var camera := Camera3D.new()
var label := Label.new()
var origin := Vector2.ZERO     # the middle everything is drawn round, in the game's units; it moves with you, so that nothing shakes far out
var at := Vector3(1500, 11500, 3600)   # where you are: x and y in the game's units, z up
var turn := Vector2(-0.1, -0.2)
var tiles: Dictionary[Vector2i, Dictionary] = {}
var ground_look: ShaderMaterial
var street_look: ShaderMaterial
var line_look: ShaderMaterial
var room_look: ShaderMaterial       # an inside's walls and things
var leaf_look := ShaderMaterial.new()
var thing_look := ShaderMaterial.new()
var plains: Array[ShaderMaterial] = []
var plain_shader := Shader.new()
var look := Look.new()
var near := Near.new()             # all there is within 0.9 km, as the game draws it
var hour := 780.0                   # minutes from midnight
var weather := Weather.new()
var dry := 0.0                      # 1 under the lid of a tunnel: no rain, and the road dries as you come in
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
	near.reach = 880.0
	ground_look = _plain(1.0, true)
	street_look = _plain(0.9, true)
	line_look = _plain(0.9, true, Color(2.2, 2.2, 2.2))
	room_look = _plain(0.9, false, Color(2.2, 2.2, 2.2))
	var walls := Shader.new()
	walls.code = WALLS
	house_look.shader = walls
	plains.push_back(house_look)
	leaf.radius = 1.0
	leaf.height = 2.2
	leaf.radial_segments = 8
	leaf.rings = 4
	var simple := Shader.new()
	simple.code = SIMPLE
	leaf_look.shader = simple
	leaf_look.set_shader_parameter("tint", Color(0.17, 0.27, 0.10))
	leaf.material = leaf_look
	far_leaf.radius = 1.0
	far_leaf.height = 2.2
	far_leaf.radial_segments = 5
	far_leaf.rings = 1
	far_leaf.material = leaf_look
	thing_look.shader = simple
	thing_look.set_shader_parameter("tint", Color.WHITE)
	block.material = thing_look
	surface.start(seed_name)
	weather.start(surface.number())
	no_card = _no_card()
	add_child(look)
	add_child(near)
	near.start(look, seed_name, look.view)
	_time(options.get("hour", ""))
	if options.has("weather"):   # live, clear, cloudy, rain, fog or storm
		weather.fixed = options.weather
	camera.far = 9000.0
	camera.cull_mask &= ~(1 << 19)   # (what only the picture from above sees: rain.gd)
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
	elif options.has("compare"):
		_compare(options["compare"])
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


# What is further away than near.gd reaches is still plain (step 3, part 6, brings 0.1's): in colours only, and it leaves out what is near.
const PLAIN := """
shader_type spatial;
render_mode cull_disabled;
uniform vec3 eye; uniform float from; uniform float rough; uniform vec4 tint;
varying vec4 c; varying vec3 w;
void vertex() { c = COLOR; w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() { if (distance(w.xz, eye.xz) < from) discard; ALBEDO = pow(c.rgb, vec3(2.2)) * tint.rgb; ROUGHNESS = rough; }
"""


func _plain(rough: float, leaves_out: bool, tint := Color.WHITE) -> ShaderMaterial:
	var m := ShaderMaterial.new()
	if plain_shader.code.is_empty():
		plain_shader.code = PLAIN
	m.shader = plain_shader
	m.set_shader_parameter("rough", rough)
	m.set_shader_parameter("tint", tint)
	m.set_shader_parameter("from", near.reach - 12.0 if leaves_out else 0.0)
	plains.push_back(m)
	return m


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
		if not bare:
			job.ground = world.ground(x, y, TILE, cells, middle.x, middle.y)
			job.lines = world.lines(x, y, TILE, not job.fine, middle.x, middle.y)
		if job.level > 0:
			job.country = world.country(x, y, TILE, job.fine, middle.x, middle.y)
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
var bare := false                  # only what is near, and what moves, shines and smokes further off: for comparing


func _stream() -> void:
	var here := Vector2(at.x, at.y) / TILE
	var middle := Vector2i(here.floor())
	var list: Array[Dictionary] = []
	for dx: int in range(-REACH, REACH + 1):
		for dy: int in range(-REACH, REACH + 1):
			var key := middle + Vector2i(dx, dy)
			var away := (Vector2(key) + Vector2(0.5, 0.5)).distance_to(here)
			if away > (COUNTRY if bare else REACH):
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
	if job.has("ground"):
		var g: Array = job.ground
		_surface(node, { Mesh.ARRAY_VERTEX: g[0], Mesh.ARRAY_NORMAL: g[1], Mesh.ARRAY_COLOR: g[2], Mesh.ARRAY_INDEX: g[3] }, ground_look)
		_flat(node, job.lines[0], street_look, job.lines[1])
	if job.has("country"):
		if not bare:
			_built(node, job.country, job.fine)
		_moving(node, job.country, 1400.0)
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
	_surface(room, { Mesh.ARRAY_VERTEX: made_of.body[0], Mesh.ARRAY_NORMAL: made_of.body[1], Mesh.ARRAY_COLOR: made_of.body[2] }, room_look)
	room.position = Vector3(0, 3000, 0)
	_outside(false)


func _leave() -> void:
	for c: Node in room.get_children():
		c.queue_free()
	room_kind = ""
	_outside(true)


func _outside(there: bool) -> void:
	near.visible = there
	for t: Dictionary in tiles.values() + towns.values():
		t.node.visible = there


# ---- a town: its houses, streets, lots and trees, each in one piece
func _town_in(job: Dictionary) -> void:
	var t: Dictionary = job.made
	var node := Node3D.new()
	node.position = _place(job.middle)
	if not bare:
		_built(node, t, true)
	node.visible = room_kind.is_empty()
	add_child(node)
	towns[job.key] = { "node": node, "middle": job.middle }
	if t.has("glow"):
		near.lamps.hues[job.key] = t.glow
	_moving(node, t, 1800.0)
	if not t.lamps.is_empty():
		towns[job.key].lamps = near.lamps.shining(t.lamps, true, 1800.0)
		node.add_child(towns[job.key].lamps)
	towns_made += 1


# what turns, smokes and shines
func _moving(node: Node3D, t: Dictionary, wide: float) -> void:
	if not t.points.is_empty():
		node.add_child(near.lamps.shining(t.points, false, wide))
	if not t.mills.is_empty():
		node.add_child(near.plumes.stand(t.mills, false, wide))
	if not t.smokes.is_empty():
		node.add_child(near.plumes.stand(t.smokes, true, wide))


func _built(node: Node3D, t: Dictionary, near: bool) -> void:
	if not t.houses[0].is_empty():
		_surface(node, { Mesh.ARRAY_VERTEX: t.houses[0], Mesh.ARRAY_NORMAL: t.houses[1], Mesh.ARRAY_COLOR: t.houses[2], Mesh.ARRAY_TEX_UV: t.houses[3] }, house_look)
	_flat(node, t.streets[0], street_look, t.streets[1])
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
		origin = (Vector2(at.x, at.y) / 10000.0).round() * 10000.0   # (the noise on the ground is laid out in whole kilometres)
		for t: Dictionary in tiles.values() + towns.values():
			t.node.position = _place(t.middle)
		near.moved(origin)
	camera.position = _place(Vector2(at.x, at.y)) + Vector3(0, at.z * 0.1, 0)
	camera.rotation = Vector3(turn.y, -turn.x, 0)
	if room_kind.is_empty():
		camera.keep_aspect = Camera3D.KEEP_HEIGHT
		camera.set_frustum(0.25 / LENS, Vector2(0, (HORIZON - 0.5) * 0.25 / LENS), 0.25, 9000.0)   # the horizon stands above the middle, as in 0.1
	var clock := 40.0 if look.still else Time.get_ticks_msec() / 1000.0
	var air := weather.at(clock, delta, look.still)
	var state := look.hour(hour, air, at.z - near.ground, 0.0 if look.still else weather.flash(clock))
	dry = move_toward(dry, 1.0 if near.covered else 0.0, delta * 2.5)
	near.lamps.sky(Vector2(at.x, at.y), state, delta if not look.still else 9.0)
	look.light(state, weather.gust)
	look.eye(camera.position, origin)
	near.follow(at, look.state.night, look.state.to, origin, maxf(1.5, delta * 150.0))
	near.cars.follow(camera.position)
	var focal := LENS * get_viewport().get_visible_rect().size.y
	near.lamps.show_(origin, state.night, clampf(state.fog * 0.9 + state.rain * 0.55, 0.0, 1.0), state.wet * (1.0 - dry), camera, focal, minf(62000.0, state.to), clock)
	near.rain.show_(look.env, state.wet * (1.0 - dry), state.rain * (1.0 - dry), weather.gust, camera.position, Vector3(at.x, at.z, at.y) * 0.1, focal, Vector3.ONE * (state.grey * 0.9 + 0.02) * (0.5 + 0.5 * state.day), look.still, near.shore)
	near.plumes.follow(camera.position, focal, clock, state.lit, weather.wind, state.wind, state.night > 0.3)
	for t: Dictionary in towns.values():
		if t.has("lamps"):   # its lamps as points, from 420 m on where the lamps themselves are there
			t.lamps.set_instance_shader_parameter("inst", Vector4(0, 1, smoothstep(150.0, 420.0, near.lacking), 0))
			t.lamps.visible = state.night > 0.3
	near.warmed(camera.position)
	for m: ShaderMaterial in plains:
		m.set_shader_parameter("eye", camera.position)
	for m: ShaderMaterial in [ground_look, street_look, house_look, line_look]:
		m.set_shader_parameter("from", clampf(near.lacking, 0.0, near.reach - 12.0))
	leaf_look.set_shader_parameter("eye", camera.position)
	leaf_look.set_shader_parameter("from", clampf(near.lacking, 0.0, look.trees.FAR))
	thing_look.set_shader_parameter("eye", camera.position)
	thing_look.set_shader_parameter("from", clampf(near.lacking, 0.0, 520.0))
	if not room_kind.is_empty():
		camera.projection = Camera3D.PROJECTION_ORTHOGONAL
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
	label.text = ("NO GRAPHICS CARD: the processor draws this, so it is very slow.  ./fly.sh --measure  says why.\n" if no_card else "") + "%s   %s   %d m up   %d frames a second   %d squares, %d to come\nW A S D, mouse, Space and X: fly.   Shift: faster.   G: on foot, and up again.   E: into the nearest building, and out.   T: the hour.   R: the weather (%s).   Escape: out.%s" % [seed_name, _town(), at.z * 0.1, Engine.get_frames_per_second(), tiles.size(), wanted.size(), weather.fixed if weather.fixed != "live" else "it changes by itself", "\non foot: " + on if walking else ""]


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


var time := "noon"


func _time(name_: String) -> void:
	time = name_ if HOURS.has(name_) else "noon"
	hour = HOURS[time]
	weather.fixed = "rain" if time == "rain" else "clear"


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
			KEY_T:   # the next hour: noon, dusk, night
				time = { "noon": "dusk", "dusk": "night" }.get(time, "noon")
				hour = HOURS[time]
			KEY_R:   # the next weather; the first of them changes by itself
				weather.fixed = Weather.ORDER[(Weather.ORDER.find(weather.fixed) + 1) % Weather.ORDER.size()]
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
		var over: bool = wanted.is_empty() and done.is_empty() and making.is_empty() and not tiles.is_empty() and near.settled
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


# The places of 0.1's own comparison (data/places.json), to be held against its pictures: --compare=folder --against=folder [--places=0,1 --hours=noon,dusk]
# [--bare: only what is near] [--most=2: more points in 100 than that are an error]. A point counts as different when a colour is off by more than 24 of 255.
func _compare(folder: String) -> void:
	DirAccess.make_dir_recursive_absolute(folder)
	var all: Array = JSON.parse_string(FileAccess.get_file_as_string("res://data/places.json"))
	look.still = true
	var bad := false
	bare = options.has("bare")
	label.visible = false
	for i: String in options.get("places", "0,5,6").split(","):
		var p: Array = all[int(i)]
		for h: String in options.get("hours", "noon,dusk,night").split(","):
			_time(h)
			at = Vector3(p[1], p[2], surface.height(p[1], p[2]) + p[3])
			turn = Vector2(p[4] + PI / 2, p[5])
			await get_tree().process_frame
			near.fresh()
			_picture(false)
			await _settled()
			_picture(true)
			for k: int in 8:
				await get_tree().process_frame
			await RenderingServer.frame_post_draw
			var m := get_viewport().get_texture().get_image()
			var name_ := "%s-%s" % [p[0], h]
			m.save_png(folder.path_join(name_ + ".png"))
			var other: String = options.get("against", "").path_join(name_ + ".jpg")
			if FileAccess.file_exists(other):
				var off := _unlike(m, Image.load_from_file(other))
				print("%s: %.2f points in 100 are different, %.1f of 255 in the middle" % [name_, off.x, off.y])
				bad = bad or off.x > float(options.get("most", "100"))
	get_tree().quit(1 if bad else 0)


func _unlike(a: Image, b: Image) -> Vector2:
	a.convert(Image.FORMAT_RGB8)
	b.convert(Image.FORMAT_RGB8)
	if a.get_size() != b.get_size():
		return Vector2(100, 255)
	var p := a.get_data()
	var q := b.get_data()
	var off := 0
	var sum := 0
	for i: int in range(0, p.size(), 3):
		var d := maxi(absi(p[i] - q[i]), maxi(absi(p[i + 1] - q[i + 1]), absi(p[i + 2] - q[i + 2])))
		sum += d
		off += 1 if d > 24 else 0
	return Vector2(off * 300.0 / p.size(), sum * 3.0 / p.size())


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
	var before := made
	var towns_before := towns_made
	# 30 s along the streets of the city the world starts with, at 90 km/h and as high as a driver's eyes: by day, then the same at night, and in the rain
	while not surface.there(0, 0, 9000.0):
		surface.follow(0, 0, 9000.0, 14000.0)
		await get_tree().process_frame
	var way := surface.way(-7000, 2600, 7000, 1200)
	for h: String in ["noon", "night", "rain"]:
		_time(h)
		at = Vector3(way[0].x, way[0].y, surface.height(way[0].x, way[0].y) + 17.0)
		await get_tree().process_frame
		near.fresh()
		await _settled()
		said.push_back("%s in the streets, %s" % [{ "rain": "night and rain" }.get(h, h), await _timed(view, 30.0, func(t: float) -> void: _along(way, t * 250.0))])
	_time("noon")
	at = Vector3(1500, 11500, 4000)
	turn = Vector2(0.8, -0.1)
	await _settled()
	var step := [0.0, near.reach]
	said.push_back("900 km/h over the land, %s" % await _timed(view, 30.0, func(t: float) -> void:
		at += Vector3(sin(turn.x), -cos(turn.x), 0) * 2500.0 * (t - step[0])
		step[0] = t
		step[1] = minf(step[1], near.lacking)))
	said.push_back("the streets and houses near you were always there as far as %.0f m" % step[1])
	said.push_back("made on the way: %d squares, %d towns; %d still to come; %d MB in all" % [made - before, towns_made - towns_before, wanted.size(), _memory()])
	_write("\n".join(said))
	get_tree().quit()


# so many seconds, moved on every frame: how long the frames and the card's work took
func _timed(view: RID, seconds: float, move: Callable) -> String:
	var frames := PackedFloat64Array()
	var card := PackedFloat64Array()
	var from := Time.get_ticks_usec()
	var last := from
	var had := _programs()
	var worst := Vector2.ZERO
	while last - from < seconds * 1e6:
		await get_tree().process_frame
		var now := Time.get_ticks_usec()
		frames.push_back((now - last) / 1000.0)
		if frames[-1] > worst.x:
			worst = Vector2(frames[-1], (now - from) / 1e6)
		card.push_back(RenderingServer.viewport_get_measured_render_time_gpu(view))
		last = now
		move.call((now - from) / 1e6)
	frames.sort()
	card.sort()
	var programs := _programs() - had
	return "%.0f s: a frame %.1f ms in the middle, 99 in 100 %.1f, longest %.1f (after %.1f s; %d programs for the card made on the way); the card %.1f in the middle, 99 in 100 %.1f" % [seconds, frames[frames.size() / 2], frames[int(frames.size() * 0.99)], frames[-1], worst.y, programs, card[card.size() / 2], card[int(card.size() * 0.99)]]


func _programs() -> int:   # (without those that are only refined in the background: nothing waits for them)
	var n := 0
	for k: int in [RenderingServer.RENDERING_INFO_PIPELINE_COMPILATIONS_MESH, RenderingServer.RENDERING_INFO_PIPELINE_COMPILATIONS_SURFACE, RenderingServer.RENDERING_INFO_PIPELINE_COMPILATIONS_DRAW]:
		n += RenderingServer.get_rendering_info(k)
	return n


# the place so far along a way (0.1 m), looking ahead
func _along(way: PackedVector2Array, far: float) -> void:
	for i: int in way.size() - 1:
		var l := way[i].distance_to(way[i + 1])
		if far <= l or i == way.size() - 2:
			var p := way[i].lerp(way[i + 1], clampf(far / maxf(l, 0.01), 0.0, 1.0))
			var d := (way[mini(i + 4, way.size() - 1)] - way[i]).normalized()
			at = Vector3(p.x, p.y, surface.stand(p.x, p.y, at.z - 12.0).z + 15.0)
			turn = Vector2(lerp_angle(turn.x, d.angle() + PI / 2, 0.1), 0.0)
			return
		far -= l


func _memory() -> int:
	var f := FileAccess.open("/proc/self/status", FileAccess.READ)
	while f and not f.eof_reached():
		var l := f.get_line()
		if l.begins_with("VmRSS"):
			return int(l.split("VmRSS:")[1]) / 1024
	return 0
