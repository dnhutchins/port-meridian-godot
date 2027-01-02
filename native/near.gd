# What is near (0.9 km) as the game draws it: squares of 140 m of land and of roads, and what is laid out round you as a whole. A thread of its own makes
# the corners (PmPicture); here they become meshes. A square is exchanged for a finer or coarser one when that one is there, never before.
extends Node3D

const FORMAT := (Mesh.ARRAY_CUSTOM_RGBA8_UNORM << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT) | (Mesh.ARRAY_CUSTOM_RGBA8_UNORM << Mesh.ARRAY_FORMAT_CUSTOM1_SHIFT) | (Mesh.ARRAY_CUSTOM_RGBA_FLOAT << Mesh.ARRAY_FORMAT_CUSTOM2_SHIFT) | (Mesh.ARRAY_CUSTOM_RGBA8_UNORM << Mesh.ARRAY_FORMAT_CUSTOM3_SHIFT)
const Look := preload("res://look.gd")
const Cars := preload("res://cars.gd")
const Made := preload("res://made.gd")
const Lamps := preload("res://lamps.gd")
const Rain := preload("res://rain.gd")
const Plumes := preload("res://plumes.gd")

# what has squares of its own: how big (0.1 m), how far it is seen; and what the thread says when one goes
const SMALL := { "grass": [256.0, 620.0], "litter": [512.0, 660.0], "dirt": [512.0, 930.0], "hedges": [500.0, 1000.0], "trees": [1600.0, 6800.0] }
const GOES := { "bare": ["grass"], "swept": ["litter"], "clean": ["dirt"], "cut": ["hedges"], "felled": ["trees"], "plainer": ["close"], "tidied": ["lots near", "things near"], "gone": ["land", "roads", "houses", "close", "lots far", "things far", "lots near", "things near"] }
const NO_SHADE: Array[String] = ["land", "roads", "litter", "dirt", "wires"]   # (as in 0.1. The ground of a lot has to have one, or small shadows on it grow grainy)
const SPECK: PackedFloat32Array = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 1, 1, 1, 0, 0, 0, 0, 0]
const SQUARES: Array[String] = ["land", "roads", "houses", "close", "lots far", "things far", "lots near", "things near"]

var look: Look
var seed_name := ""
var view := 2.0
var settled := false            # all that should be there is there
var made := 0
var reach := 880.0              # so far all this goes (m)
var eye := PackedFloat64Array([NAN, NAN, 0, 0, 0])   # where you are (0.1 m), how dark it is and how far one sees
var lit := false                # it is dark enough for lamps and lit signs
var ground := 0.0                # how high the land is under the eye
var things: Dictionary[String, Dictionary] = {}
var cars := Cars.new()
var lamps := Lamps.new()
var rain := Rain.new()
var plumes := Plumes.new()
var covered := false             # you are under the lid of a tunnel
var shore := false               # there is water near
var warm := Node3D.new()
var warm_for := 24              # frames
var done: Array[Dictionary] = []
var lock := Mutex.new()
var thread := Thread.new()
var stop := false
var lacks := 0.0
var waits := true
var lacking := 0.0               # how far off the nearest square is that isn't there yet (m): until then what is plain stands in for it


func start(l: Look, name_: String, how_far: float) -> void:
	look = l
	seed_name = name_
	view = how_far
	reach = 440.0 * view
	add_child(cars)
	add_child(lamps)
	add_child(rain)
	cars.start(look.colours)
	thread.start(_work)
	_warm()


# every material and every kind of tree there is, shown from the start, too small to be seen
func _warm() -> void:
	var specks: Array[Mesh] = [Made.speck(FORMAT, look.grounds), Made.speck(FORMAT, look.houses), Made.speck(FORMAT, look.things)]
	for m: Mesh in specks:
		var n := MeshInstance3D.new()
		n.mesh = m
		n.set_instance_shader_parameter("inst", Vector4(0, 0, 1, 0))
		warm.add_child(n)
	for m: Mesh in look.trees.near + look.trees.mid + look.trees.far:
		var n := MultiMeshInstance3D.new()
		n.multimesh = MultiMesh.new()
		n.multimesh.transform_format = MultiMesh.TRANSFORM_3D
		n.multimesh.use_colors = true
		n.multimesh.mesh = m
		n.multimesh.instance_count = 1
		n.multimesh.set_instance_transform(0, Transform3D(Basis.from_scale(Vector3.ONE * 0.0001), Vector3.ZERO))
		n.custom_aabb = AABB(Vector3.ONE * -50, Vector3.ONE * 100)
		warm.add_child(n)
	warm.add_child(lamps.shining(SPECK, false, 50.0))
	warm.add_child(lamps.shining(SPECK, true, 50.0))
	warm.add_child(plumes.stand(SPECK.slice(0, 12), false, 50.0))
	warm.add_child(plumes.stand(SPECK.slice(0, 12), true, 50.0))
	add_child(warm)


func _exit_tree() -> void:
	stop = true
	if thread.is_started():
		thread.wait_to_finish()


func _work() -> void:
	var picture := PmPicture.new()
	picture.start(seed_name, view)
	var looked := Vector2(NAN, NAN)
	var water := false
	while not stop:
		lock.lock()
		var e := eye.duplicate()
		var full := done.size() > 24
		lock.unlock()
		if is_nan(e[0]) or full:
			OS.delay_msec(4)
			continue
		var job := picture.step(e[0], e[1], e[2], e[3], e[4])
		var under := picture.height(e[0], e[1])
		var lid := picture.lid(e[0], e[1], e[2])
		if not looked.distance_to(Vector2(e[0], e[1])) < 300.0:
			looked = Vector2(e[0], e[1])
			water = picture.shore(e[0], e[1])
		lock.lock()
		ground = under
		covered = lid
		shore = water
		lacks = picture.lacking() * 0.1
		if job.is_empty() or job.kind == "wait" or job.kind == "busy":   # (busy: with something that takes more than one turn)
			waits = not job.is_empty() or e != eye
		else:
			done.push_back(job)
			waits = true
		lock.unlock()
		if job.is_empty() or job.kind == "wait":
			OS.delay_msec(4)


# Every frame: where you are, what has come since, and which shaders what is close by needs. `spend`: how long it may take (ms)
func follow(at: Vector3, dark: float, sight: float, origin: Vector2, spend: float) -> void:
	lock.lock()
	if is_nan(eye[0]) or Vector2(eye[0], eye[1]).distance_to(Vector2(at.x, at.y)) > 1.0:
		waits = true   # somewhere else: nothing is settled until the thread has looked round from here
	eye = PackedFloat64Array([at.x, at.y, at.z, dark, sight])
	lock.unlock()
	var t := Time.get_ticks_usec()
	while Time.get_ticks_usec() - t < spend * 1000.0:
		lock.lock()
		var job: Dictionary = {} if done.is_empty() else done.pop_front()
		settled = done.is_empty() and job.is_empty() and not waits and cars.todo.is_empty() and warm_for <= 0
		if done.is_empty() and job.is_empty():
			lacking = lacks
		lock.unlock()
		if job.is_empty():
			break
		_put(job, origin)
	var now := Time.get_ticks_msec() / 1000.0
	var change := lit != (dark > 0.3)
	lit = dark > 0.3
	for thing: Dictionary in things.values():
		if thing.has("woods"):
			_woods(thing, at)
			continue
		if thing.looks != look.grounds and thing.has("limit") and (change or thing.since >= 0.0):   # new ones come in within a second
			thing.limit.x = 1.0 if lit else 0.0
			if thing.since >= 0.0:
				thing.limit.z = 1.0 if look.still else clampf(now - thing.since, 0.0, 1.0)
				if thing.limit.z >= 1.0:
					thing.since = -1.0
			_say(thing)
		if thing.square and thing.node:
			var a := Vector2(maxf(maxf(thing.x - at.x, 0), at.x - thing.x - 1400.0), maxf(maxf(thing.y - at.y, 0), at.y - thing.y - 1400.0))
			_close(thing, Vector3(a.x, a.y, maxf(0.0, at.z - thing.top)).length() < 400.0)


func _put(job: Dictionary, origin: Vector2) -> void:
	if GOES.has(job.kind):
		for k: String in GOES[job.kind]:
			_drop("%s%d,%d" % [k, job.key.x, job.key.y])
		if job.kind == "plainer":
			_detail(job.key)
		if job.kind == "gone":
			cars.drop(job.key)
		return
	if job.kind == "lights":
		lamps.take(job)
		return
	if job.kind == "glowing":
		lamps.glowing(job.towns)
		return
	if job.kind == "parked":
		cars.put(job)
		return
	if job.kind == "trees":
		_trees(job, origin)
		return
	var house: bool = job.kind == "houses" or job.kind == "close"
	var stuff: bool = job.kind.begins_with("lots") or job.kind.begins_with("things")
	var square: bool = SQUARES.has(job.kind)
	var small: bool = SMALL.has(job.kind)
	var looks := look.houses if house else look.things if stuff else look.grounds
	var id := "%s%d,%d" % [job.kind, job.key.x, job.key.y] if square or small else String(job.kind)
	_drop(id)
	made += 1
	var node: MeshInstance3D = null
	var thing := { "x": job.x, "y": job.y, "square": square, "node": null, "clear": null, "lift": -1, "near": false, "top": 0.0, "looks": looks, "since": -1.0 }
	if job.has("flat"):
		var limit := Vector4(reach * 10.0 + (200.0 if job.kind == "land" else 0.0) if square else 0.0, 0, 1, 0)
		if small:
			limit = Vector4(SMALL[job.kind][1], -1, 1, 0)   # (it comes in softly)
		if stuff:
			limit = Vector4(1 if lit else 0, 0, 1, 0)
		if house:   # lit or not, whether the detail of close by is there, and how far it has come in
			limit = Vector4(1 if lit else 0, 1, 0 if job.kind == "houses" else 1, 0)
			thing.since = Time.get_ticks_msec() / 1000.0 if job.kind == "houses" else -1.0
		thing.limit = limit
		var mesh := ArrayMesh.new()
		for k: String in ["flat", "lifted"]:
			if not job[k].is_empty():
				if k == "lifted":
					thing.lift = mesh.get_surface_count()
				mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, job[k], [], {}, FORMAT)
				mesh.surface_set_material(mesh.get_surface_count() - 1, looks[0])
		if mesh.get_surface_count():
			node = _node(mesh, limit, not NO_SHADE.has(job.kind))
			thing.top = mesh.get_aabb().end.y * 10.0
		thing.node = node
		if not job.clear.is_empty():
			var glass := ArrayMesh.new()
			glass.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, job.clear, [], {}, FORMAT)
			glass.surface_set_material(0, looks[1])
			thing.clear = _node(glass, limit, false)
	if not job.get("points", PackedFloat32Array()).is_empty():   # signals
		thing.points = lamps.shining(job.points, false, 200.0)
		add_child(thing.points)
	things[id] = thing
	if house:
		_detail(job.key)
	_place(thing, origin)
	if not square:
		_close(thing, true)


func _node(mesh: Mesh, limit: Vector4, shadow: bool) -> MeshInstance3D:
	var n := MeshInstance3D.new()
	n.mesh = mesh
	n.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON if shadow else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	n.set_instance_shader_parameter("inst", limit)
	add_child(n)
	return n


# close by, how much nearer something is drawn than it is has to be worked out for every point of it
func _close(thing: Dictionary, near: bool) -> void:
	if near == thing.near:
		return
	thing.near = near
	if thing.node and thing.lift >= 0:
		thing.node.set_surface_override_material(thing.lift, thing.looks[2 if near else 0])
	if thing.clear:
		thing.clear.set_surface_override_material(0, thing.looks[3 if near else 1])


# a square of trees: each of the five kinds three times, once for each level of detail; the shaders let a tree be drawn by one of them, and go over softly
func _trees(job: Dictionary, origin: Vector2) -> void:
	var id := "trees%d,%d" % [job.key.x, job.key.y]
	_drop(id)
	var thing := { "x": job.x, "y": job.y, "square": false, "node": null, "clear": null, "woods": [], "shows": 0 }
	var T := look.trees
	for k: int in T.KINDS:
		var from: int = job.from[k]
		var n: int = job.from[k + 1] - from
		if n == 0:
			continue
		var rows: PackedFloat32Array = job.rows.slice(from * 16, (from + n) * 16)
		for l: int in 3:
			var m := MultiMesh.new()
			m.transform_format = MultiMesh.TRANSFORM_3D
			m.use_colors = true
			m.mesh = [T.near, T.mid, T.far][l][k]
			m.instance_count = n
			m.buffer = rows
			var i := MultiMeshInstance3D.new()
			i.multimesh = m
			i.layers = 2   # (no shelter from rain)
			i.visible = false
			add_child(i)
			thing.woods.push_back(i)
	things[id] = thing
	_place(thing, origin)


func _woods(thing: Dictionary, at: Vector3) -> void:
	var dx := maxf(maxf(thing.x - at.x, 0), at.x - thing.x - 1600.0) * 0.1
	var dy := maxf(maxf(thing.y - at.y, 0), at.y - thing.y - 1600.0) * 0.1
	var close := Vector2(dx, dy).length()
	var off := Vector2(maxf(absf(thing.x - at.x), absf(thing.x + 1600.0 - at.x)), maxf(absf(thing.y - at.y), absf(thing.y + 1600.0 - at.y))).length() * 0.1
	var T := look.trees
	var shows := (1 if close < T.near_to else 0) | (2 if close < T.mid_to and off > 0.8 * T.near_to else 0) | (4 if close < T.FAR and off > 0.8 * T.mid_to else 0)
	if shows == thing.shows:
		return
	thing.shows = shows
	for k: int in thing.woods.size():
		thing.woods[k].visible = shows >> (k % 3) & 1 == 1


# a square's houses as from afar give way to their detail where that is there
func _detail(key: Vector2i) -> void:
	var far: Dictionary = things.get("houses%d,%d" % [key.x, key.y], {})
	if not far.is_empty() and far.has("limit"):
		far.limit.y = 1.0 if things.has("close%d,%d" % [key.x, key.y]) else 0.0
		_say(far)


func _say(thing: Dictionary) -> void:
	for k: String in ["node", "clear"]:
		if thing[k]:
			thing[k].set_instance_shader_parameter("inst", thing.limit)


func _drop(id: String) -> void:
	if things.has(id):
		for k: String in ["node", "clear"]:
			if things[id][k]:
				things[id][k].queue_free()
		if things[id].has("points"):
			things[id].points.queue_free()
		for i: Node in things[id].get("woods", []):
			i.queue_free()
		things.erase(id)


# nothing is settled until the thread has looked again
func fresh() -> void:
	lock.lock()
	waits = true
	settled = false
	lock.unlock()


func _place(thing: Dictionary, origin: Vector2) -> void:
	for k: String in ["node", "clear"]:
		if thing[k]:
			thing[k].position = Vector3((thing.x - origin.x) * 0.1, 0, (thing.y - origin.y) * 0.1)
	if thing.has("points"):
		thing.points.position = Vector3((thing.x - origin.x) * 0.1, 0, (thing.y - origin.y) * 0.1)
	for i: Node3D in thing.get("woods", []):
		i.position = Vector3((thing.x - origin.x) * 0.1, 0, (thing.y - origin.y) * 0.1)


# the scene is drawn round another place now
func moved(origin: Vector2) -> void:
	cars.moved(origin)
	for thing: Dictionary in things.values():
		_place(thing, origin)


func warmed(eye_at: Vector3) -> void:
	if warm_for <= 0:
		return
	warm.position = eye_at
	if not cars.todo.is_empty():   # first all by daylight, then again under a lamp: with soft shadows from one every surface has a program of its own
		return
	warm_for -= 1
	lamps.warming(warm_for > 0, eye_at)
	rain.warming(warm_for > 8, look.env, eye_at, eye_at)   # (and a few frames without its mirrors, as it will be)
	cars.parade(warm_for > 0)
	if warm_for == 0:
		warm.queue_free()
