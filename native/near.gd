# What is near (0.9 km) as the game draws it: squares of 140 m of land and of roads, and what is laid out round you as a whole. A thread of its own makes
# the corners (PmPicture); here they become meshes. A square is exchanged for a finer or coarser one when that one is there, never before.
extends Node3D

const FORMAT := (Mesh.ARRAY_CUSTOM_RGBA8_UNORM << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT) | (Mesh.ARRAY_CUSTOM_RGBA8_UNORM << Mesh.ARRAY_FORMAT_CUSTOM1_SHIFT) | (Mesh.ARRAY_CUSTOM_RGBA_FLOAT << Mesh.ARRAY_FORMAT_CUSTOM2_SHIFT) | (Mesh.ARRAY_CUSTOM_RGBA8_UNORM << Mesh.ARRAY_FORMAT_CUSTOM3_SHIFT)
const Look := preload("res://look.gd")

const GRASS := 620.0            # so far what grows is seen (0.1 m)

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
	thread.start(_work)


func _exit_tree() -> void:
	stop = true
	if thread.is_started():
		thread.wait_to_finish()


func _work() -> void:
	var picture := PmPicture.new()
	picture.start(seed_name, view)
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
		lock.lock()
		ground = under
		lacks = picture.lacking() * 0.1
		if job.is_empty() or job.kind == "wait":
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
		settled = done.is_empty() and job.is_empty() and not waits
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
		if thing.looks == look.houses and thing.has("limit") and (change or thing.since >= 0.0):   # new ones come in within a second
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
	if job.kind == "bare":
		_drop("grass%d,%d" % [job.key.x, job.key.y])
		return
	if job.kind == "plainer":
		_drop("close%d,%d" % [job.key.x, job.key.y])
		_detail(job.key)
		return
	if job.kind == "gone":
		for k: String in ["land", "roads", "houses", "close"]:
			_drop("%s%d,%d" % [k, job.key.x, job.key.y])
		return
	var house: bool = job.kind == "houses" or job.kind == "close"
	var square: bool = job.kind == "land" or job.kind == "roads" or house
	var looks := look.houses if house else look.grounds
	var id := "%s%d,%d" % [job.kind, job.key.x, job.key.y] if square or job.kind == "grass" else String(job.kind)
	_drop(id)
	made += 1
	var node: MeshInstance3D = null
	var thing := { "x": job.x, "y": job.y, "square": square, "node": null, "clear": null, "lift": -1, "near": false, "top": 0.0, "looks": looks, "since": -1.0 }
	if job.has("flat"):
		var limit := Vector4(reach * 10.0 + (200.0 if job.kind == "land" else 0.0) if square else 0.0, 0, 1, 0)
		if job.kind == "grass":
			limit = Vector4(GRASS, -1, 1, 0)   # (it comes in softly)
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
			node = _node(mesh, limit, house or not square)
			thing.top = mesh.get_aabb().end.y * 10.0
		thing.node = node
		if not job.clear.is_empty():
			var glass := ArrayMesh.new()
			glass.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, job.clear, [], {}, FORMAT)
			glass.surface_set_material(0, looks[1])
			thing.clear = _node(glass, limit, false)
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


# the scene is drawn round another place now
func moved(origin: Vector2) -> void:
	for thing: Dictionary in things.values():
		_place(thing, origin)
