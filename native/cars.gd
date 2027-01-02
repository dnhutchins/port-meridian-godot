# What is parked: cars, vans, trucks and aircraft, standing. The models are version 0.1's (data/vehicles.bin, made by check/models.mjs), each at four levels as in the
# game: in full with its inside behind glass one sees through; plainer, with a plain inside; that without the inside; and a simple one far off.
# The far ones belong to their square of 140 m. Those close by are chosen anew whenever you have gone two metres.
extends Node3D

const Made := preload("res://made.gd")
const EACH := 9                          # numbers to a parked vehicle (picture.h, parked)
const FAR := 520.0                       # so far they are there (m), coming in softly
const LEVELS: Array[String] = ["near", "middle", "away", "seats", "seats2"]

var index: Array = []                    # the models, in the order picture.h counts them
var bytes := PackedByteArray()
var blobs := 0                           # where in it the corners begin
var meshes: Dictionary[String, ArrayMesh] = {}
var mats: Array[ShaderMaterial] = []     # solid, glass, and the far ones'
var squares: Dictionary[Vector2i, Dictionary] = {}
var close: Dictionary[String, MultiMeshInstance3D] = {}
var chosen_at := Vector2(1e9, 1e9)
var origin := Vector2.ZERO
var todo: Array[Array] = []              # models still to be made, [which, level]
var ready_: Dictionary[String, Array] = {}   # their corners, as they get ready
var lock := Mutex.new()
var shown: Array[Node] = []
var parading := false
var eye_at := Vector3.ZERO


func start(textures: Texture2DArray) -> void:
	bytes = FileAccess.get_file_as_bytes("res://data/vehicles.bin")
	var n := bytes.decode_u32(0)
	index = JSON.parse_string(bytes.slice(4, 4 + n).get_string_from_utf8())
	blobs = 4 + n
	for k: int in 3:
		var m := ShaderMaterial.new()
		m.shader = Made.shader("shader_type spatial;\nrender_mode cull_disabled%s;\n%s#include \"res://shaders/parked.gdshaderinc\"\n" % [", depth_draw_never" if k == 1 else "", "#define TRANS\n" if k == 1 else ""])
		m.set_shader_parameter("tex", textures)
		m.set_shader_parameter("from_to", Vector2(80.0, FAR) if k == 2 else Vector2.ZERO)
		mats.push_back(m)
	for level: String in ["away", "middle", "seats2", "near", "seats"]:
		for model: int in index.size():
			todo.push_back([model, level])
	WorkerThreadPool.add_task(_unpack)


# all the models' corners are got ready beside the game, and become meshes one in a frame while the world loads
func _unpack() -> void:
	for t: Array in todo.duplicate():
		var e: Dictionary = index[t[0]][t[1]]
		var id := "%d" % e.at
		lock.lock()
		var had := ready_.has(id)
		lock.unlock()
		if not had:
			var a := _arrays(e)
			lock.lock()
			ready_[id] = a
			lock.unlock()


# one more of them, if any is left to do; it is shown for a moment, too small to be seen
func step() -> void:
	if parading:
		return
	for n: Node in shown:
		n.queue_free()
	shown.clear()
	if todo.is_empty():
		return
	var t: Array = todo[0]
	var id := "%d" % index[t[0]][t[1]].at
	if not meshes.has(id):
		lock.lock()
		var there := ready_.has(id)
		lock.unlock()
		if not there:
			return
	todo.pop_front()
	_show(t[0], t[1])


# one model of each level: of every look there is
func parade(on: bool) -> void:
	parading = on
	if on and shown.is_empty():
		for model: int in [0, index.size() - 1]:
			for level: String in ["away", "middle", "seats2", "near", "seats"]:
				_show(model, level)
	elif not on:
		step()


func _show(model: int, level: String) -> void:
	var node := _many(_mesh(model, level))
	node.multimesh.instance_count = 1
	node.multimesh.set_instance_transform(0, Transform3D(Basis.from_scale(Vector3.ONE * 0.0001), Vector3.ZERO))
	node.multimesh.set_instance_custom_data(0, Color(1, 1, 1, 16))
	node.custom_aabb = AABB(Vector3.ONE * -50, Vector3.ONE * 100)
	node.position = eye_at
	shown.push_back(node)


# A model at a level, made when it is first wanted
func _mesh(model: int, level: String) -> ArrayMesh:
	var e: Dictionary = index[model][level]
	var id := "%d" % e.at
	if meshes.has(id):
		return meshes[id]
	lock.lock()
	var a: Array = ready_.get(id, [])
	ready_[id] = []   # (it is done with)
	lock.unlock()
	if a.is_empty():
		a = _arrays(e)
	var mesh := ArrayMesh.new()
	for k: int in 2:
		if a[1 + k].is_empty():
			continue
		a[0][Mesh.ARRAY_INDEX] = a[1 + k]
		mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, a[0], [], {}, (Mesh.ARRAY_CUSTOM_RGBA8_UNORM << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT) | (Mesh.ARRAY_CUSTOM_RGBA8_UNORM << Mesh.ARRAY_FORMAT_CUSTOM1_SHIFT))
		mesh.surface_set_material(mesh.get_surface_count() - 1, mats[2 if level == "away" else k])
	meshes[id] = mesh
	return mesh


func _arrays(e: Dictionary) -> Array:
	var b := bytes.slice(blobs + int(e.at), blobs + int(e.at) + int(e.size)).decompress_dynamic(-1, FileAccess.COMPRESSION_GZIP)
	var n := int(e.v)
	var a := []
	a.resize(Mesh.ARRAY_MAX)
	a[Mesh.ARRAY_VERTEX] = b.slice(0, n * 12).to_vector3_array()
	a[Mesh.ARRAY_NORMAL] = b.slice(n * 12, n * 24).to_vector3_array()
	a[Mesh.ARRAY_TEX_UV] = b.slice(n * 24, n * 32).to_vector2_array()
	a[Mesh.ARRAY_CUSTOM0] = b.slice(n * 32, n * 36)
	a[Mesh.ARRAY_CUSTOM1] = b.slice(n * 36, n * 40)
	var tris := b.slice(n * 40).to_int32_array()
	return [a, tris.slice(0, int(e.solid)), tris.slice(int(e.solid))]


# what stands in a square (near.gd)
func put(job: Dictionary) -> void:
	drop(job.key)
	var rows: PackedFloat32Array = job.rows
	var square := { "at": Vector2(job.x, job.y), "rows": rows, "far": [] }
	squares[job.key] = square
	chosen_at = Vector2(1e9, 1e9)
	var by: Dictionary[int, PackedFloat32Array] = {}
	for i: int in rows.size() / EACH:
		var model := int(rows[i * EACH + 7])
		if not by.has(model):
			by[model] = PackedFloat32Array()
		_row(by[model], rows, i * EACH, Vector2.ZERO, 0)
	for model: int in by:
		var node := _many(_mesh(model, "away"))
		_fill(node, by[model])
		square.far.push_back(node)
	_place(square)


func drop(key: Vector2i) -> void:
	if squares.has(key):
		for n: Node in squares[key].far:
			n.queue_free()
		squares.erase(key)
		chosen_at = Vector2(1e9, 1e9)


func _many(mesh: Mesh) -> MultiMeshInstance3D:
	var node := MultiMeshInstance3D.new()
	node.layers = 2   # (no shelter from rain)
	node.multimesh = MultiMesh.new()
	node.multimesh.transform_format = MultiMesh.TRANSFORM_3D
	node.multimesh.use_custom_data = true
	node.multimesh.mesh = mesh
	add_child(node)
	return node


func _fill(node: MultiMeshInstance3D, rows: PackedFloat32Array) -> void:
	node.multimesh.instance_count = rows.size() / 16
	if not rows.is_empty():
		node.multimesh.buffer = rows


# a vehicle as the card reads it: where it stands and which way, its paint, and what else the shader wants to know
func _row(to: PackedFloat32Array, rows: PackedFloat32Array, i: int, by: Vector2, more: int) -> void:
	var c := cos(rows[i + 3])
	var s := sin(rows[i + 3])
	var gold := 32 if index[int(rows[i + 7])].type == "jet" and rows[i + 4] < 0.2 else 0
	to.append_array([c, 0.0, -s, rows[i] + by.x, 0.0, 1.0, 0.0, rows[i + 1], s, 0.0, c, rows[i + 2] + by.y, rows[i + 4], rows[i + 5], rows[i + 6], float(int(rows[i + 8]) % 6 + more + gold)])


func _place(square: Dictionary) -> void:
	for n: Node3D in square.far:
		n.position = Vector3((square.at.x - origin.x) * 0.1, 0, (square.at.y - origin.y) * 0.1)


func moved(to: Vector2) -> void:
	origin = to
	chosen_at = Vector2(1e9, 1e9)
	for s: Dictionary in squares.values():
		_place(s)


# every frame: who is close by, at which level (the eye in the scene, m)
func follow(eye: Vector3) -> void:
	eye_at = eye
	step()
	var at := Vector2(eye.x, eye.z)
	if at.distance_to(chosen_at) < 2.0:
		return
	chosen_at = at
	for m: ShaderMaterial in mats:
		m.set_shader_parameter("eye", at)
	var want: Dictionary[String, PackedFloat32Array] = {}
	var what: Dictionary[String, Array] = {}
	for s: Dictionary in squares.values():
		var corner := Vector2(s.at.x - origin.x, s.at.y - origin.y) * 0.1
		if at.x < corner.x - 80.0 or at.x > corner.x + 220.0 or at.y < corner.y - 80.0 or at.y > corner.y + 220.0:
			continue
		var rows: PackedFloat32Array = s.rows
		for i: int in range(0, rows.size(), EACH):
			var d := at.distance_to(corner + Vector2(rows[i], rows[i + 2])) * 10.0
			if d >= 800.0:
				continue
			var model := int(rows[i + 7])
			var e: Dictionary = index[model]
			var see: bool = d < e.inside or e.type == "plane" or e.type == "heli"
			for level: String in ["near" if d < e.mid else "middle"] + (["seats" if d < e.mid else "seats2"] if d < e.inside else []):
				var id := "%d %s" % [model, level]
				if not want.has(id):
					want[id] = PackedFloat32Array()
					what[id] = [model, level]
				_row(want[id], rows, i, corner, 16 if see else 0)
	for id: String in close:
		if not want.has(id):
			close[id].visible = false
	for id: String in want:
		if not close.has(id):
			close[id] = _many(_mesh(what[id][0], what[id][1]))
		close[id].visible = true
		_fill(close[id], want[id])
