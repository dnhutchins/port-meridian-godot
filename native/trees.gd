# The trees: five that are grown here, three broadleaved ones and two conifers, each at two levels of detail with sprays of leaves on real branches, and two
# simple solid ones for far off. All of it is version 0.1's (Trees.cs), number for number: a broadleaf is scaled by its radius, a conifer's height is in metres.
extends RefCounted

const Made := preload("res://made.gd")
const BROAD := 3
const KINDS := 5
const FAR := 680.0                       # so far trees are there (m); beyond, and softly before it, fly.gd's plain ones

var near: Array[ArrayMesh] = []
var mid: Array[ArrayMesh] = []
var far: Array[ArrayMesh] = []
var near_to := 75.0
var mid_to := 280.0
var mats: Array[ShaderMaterial] = []
var sprays: Array[ImageTexture] = []     # leaves and needles; bushes and hedges have the first too


# what grows while a tree is made
class Build:
	var wood := SurfaceTool.new()
	var leaves := SurfaceTool.new()
	var rng := RandomNumberGenerator.new()

	func _init(number: int) -> void:
		rng.seed = number * 7919 + 11
		wood.begin(Mesh.PRIMITIVE_TRIANGLES)
		leaves.begin(Mesh.PRIMITIVE_TRIANGLES)

	func r(a: float, b: float) -> float:
		return rng.randf_range(a, b)

	func limb(a: Vector3, b: Vector3, ra: float, rb: float, n: int) -> void:
		var d := (b - a).normalized()
		var s := d.cross(Vector3.UP if absf(d.y) < 0.9 else Vector3.RIGHT).normalized()
		var t := d.cross(s)
		var long := a.distance_to(b)
		for i: int in n:
			for v: Vector2i in [Vector2i(i, 0), Vector2i(i, 1), Vector2i(i + 1, 1), Vector2i(i, 0), Vector2i(i + 1, 1), Vector2i(i + 1, 0)]:
				var w := v.x * TAU / n
				var o := s * cos(w) + t * sin(w)
				wood.set_normal(o)
				wood.set_uv(Vector2(float(v.x) / n, long if v.y else 0.0))
				wood.set_uv2(Vector2(1, 0))
				wood.set_color(Color.WHITE)
				wood.add_vertex(b + o * rb if v.y else a + o * ra)

	# a spray: a card at p, facing n, `up` its stem's way; the light sees it as part of the crown (o)
	func card(p: Vector3, n: Vector3, up: Vector3, size: Vector2, o: Vector3, loose: float) -> void:
		n = n.normalized()
		var x := up.cross(n).normalized()
		var y := n.cross(x)
		var ph := rng.randf()
		var flip := rng.randf() < 0.5
		var k := rng.randf_range(0.82, 1.12)
		o = o.normalized()
		for c: Vector2 in [Vector2(0, 0), Vector2(0, 1), Vector2(1, 1), Vector2(0, 0), Vector2(1, 1), Vector2(1, 0)]:
			leaves.set_normal(o)
			leaves.set_uv(Vector2(1.0 - c.x if flip else c.x, 1.0 - c.y))
			leaves.set_uv2(Vector2(ph, loose))
			leaves.set_color(Color(k, k, k))
			leaves.add_vertex(p + x * (c.x - 0.5) * size.x + y * c.y * size.y)

	func done() -> ArrayMesh:
		return leaves.commit(wood.commit())


func _init(view: float) -> void:
	near_to = 75.0 if view > 1.0 else 45.0
	mid_to = 280.0 if view > 1.0 else 160.0
	var bytes := FileAccess.get_file_as_bytes("res://data/leaves.bin").decompress_dynamic(-1, FileAccess.COMPRESSION_GZIP)
	for k: int in 2:
		var im := Image.create_from_data(512, 512, false, Image.FORMAT_RGBA8, bytes.slice(k * 1048576, (k + 1) * 1048576))
		im.generate_mipmaps()
		sprays.push_back(ImageTexture.create_from_image(im))
	var wood: Array[ShaderMaterial] = [_material("", null, Vector2(0, near_to)), _material("", null, Vector2(near_to, mid_to))]
	var solid := _material("SOLID", null, Vector2(mid_to, FAR))
	var leaf: Array[ShaderMaterial] = []
	for t: ImageTexture in sprays:
		leaf.push_back(_material("LEAF", t, Vector2(0, near_to)))
		leaf.push_back(_material("LEAF", t, Vector2(near_to, mid_to)))
	for k: int in KINDS:
		var pine := k >= BROAD
		for l: int in 2:
			var m := _conifer(k, l == 0) if pine else _broadleaf(k, l == 0)
			m.surface_set_material(0, wood[l])
			m.surface_set_material(1, leaf[(2 if pine else 0) + l])
			(near if l == 0 else mid).push_back(m)
		var s := _solid(pine)
		s.surface_set_material(0, solid)
		far.push_back(s)


func _material(define: String, leaf: ImageTexture, lod: Vector2) -> ShaderMaterial:
	var m := ShaderMaterial.new()
	m.shader = Made.shader("shader_type spatial;\nrender_mode cull_disabled, skip_vertex_transform%s;\n%s#include \"res://shaders/tree.gdshaderinc\"\n" % [", alpha_to_coverage" if define == "LEAF" else "", "#define %s\n" % define if define else ""])
	if leaf:
		m.set_shader_parameter("leaf_tex", leaf)
	m.set_shader_parameter("lod", lod)
	mats.push_back(m)
	return m


func look(cam: Vector3) -> void:
	for m: ShaderMaterial in mats:
		m.set_shader_parameter("cam", cam)


# a trunk, four or five limbs, and a clump of leaves round the end of each and of its branches
func _broadleaf(kind: int, fine: bool) -> ArrayMesh:
	var g := Build.new(kind + 1)
	var limbs := 4 if kind == 2 else 5
	var tall := 1.15 if kind == 1 else 1.0
	var wide := 1.05 if kind == 1 else 1.34 if kind == 2 else 1.2
	var fork := Vector3(g.r(-0.05, 0.05), 1.45 * tall, 0)
	fork.z = g.r(-0.05, 0.05)
	var sides := 10 if fine else 5
	g.limb(Vector3(0, 0.34, 0), fork, 0.165, 0.105, sides)
	g.limb(Vector3(0, 0.10, 0), Vector3(0, 0.34, 0), 0.195, 0.165, sides)
	g.limb(Vector3(0, -0.3, 0), Vector3(0, 0.10, 0), 0.29, 0.195, sides)   # it spreads at the foot
	var heart := Vector3(0, 2.85 * tall, 0)
	var x := g.r(-0.15, 0.15)
	var clumps: Array[Vector4] = [Vector4(x, 3.55 * tall, g.r(-0.15, 0.15), 0.78 * wide), Vector4(0, heart.y, 0, 0.8 * wide)]
	for i: int in limbs:
		var a := i * TAU / limbs + g.r(-0.3, 0.3)
		var lean := g.r(0.55, 0.85) * wide
		var up := g.r(0.75, 1.25) * tall
		var e := fork + Vector3(cos(a) * lean, up, sin(a) * lean)
		g.limb(fork, e, 0.085, 0.05, 6 if fine else 4)
		clumps.push_back(Vector4(e.x, e.y + 0.18, e.z, g.r(0.60, 0.76) * wide))
		if fine:
			for k: int in 3:
				var b := a + (k - 1) * 0.8 + g.r(-0.2, 0.2)
				g.limb(e, e + Vector3(cos(b) * 0.5 * wide, g.r(-0.05, 0.5), sin(b) * 0.5 * wide), 0.045, 0.015, 4)
	for q: Vector4 in clumps:
		var c := Vector3(q.x, q.y, q.z)
		var r := q.w
		var n := int((52 if fine else 21) * r)
		var s := 0.62 if fine else 1.05
		for i: int in n:   # evenly over a ball, a little inside its skin
			var y := 1 - 2 * (i + 0.5) / n
			var w := sqrt(1 - y * y)
			var a := i * 2.39996 + r * 9
			var d := Vector3(cos(a) * w, y * 0.86, sin(a) * w)
			if d.y < -0.72:
				continue
			var p := c + d * r * g.r(0.62, 1.0)
			var o := (p - heart) * Vector3(1, 1.15, 1) + d * 0.5 + Vector3(0, 0.35, 0)
			var n1 := d + _some(g, -0.7, 0.7, -0.5, 0.7)
			var stem := (d * 0.7 + _some(g, -0.8, 0.8, -0.6, 0.8)).normalized()
			if absf(stem.dot(n1.normalized())) > 0.93:
				stem = stem.cross(Vector3.RIGHT).normalized()
			var z := s * g.r(0.8, 1.2)
			g.card(p - stem * z * 0.5, n1, stem, Vector2(z, z), o, 1)
	return g.done()


func _some(g: Build, a: float, b: float, c: float, d: float) -> Vector3:
	var x := g.r(a, b)
	var y := g.r(c, d)
	return Vector3(x, y, g.r(a, b))


# a straight trunk and whorls of drooping branches, shorter towards the top
func _conifer(kind: int, fine: bool) -> ArrayMesh:
	const H := 9.9
	var g := Build.new(kind + 20)
	g.limb(Vector3(0, -0.4, 0), Vector3(0, H * 0.55, 0), 0.15, 0.075, 8 if fine else 5)
	g.limb(Vector3(0, H * 0.55, 0), Vector3(0, H * 0.985, 0), 0.075, 0.012, 6 if fine else 4)
	var whorls := 21 if fine else 14
	var arms := 8 if fine else 7
	var slim := 1.0 if kind == BROAD else 0.8
	for i: int in whorls:
		var f := i / (whorls - 1.0)
		var y := 1.05 + (H - 1.35) * pow(f, 0.93)
		var w := (1.62 * pow(1 - f, 0.82) + 0.10) * slim
		var turn := g.r(0, 6.28)
		for k: int in arms:
			var a := turn + k * TAU / arms + g.r(-0.18, 0.18)
			var l := w * g.r(0.82, 1.12)
			var droop := 0.34 * (1 - f) + g.r(-0.06, 0.08)
			var d := Vector3(cos(a), 0, sin(a))
			var stem := d - Vector3(0, droop, 0)
			var o := d + Vector3(0, 0.55, 0)
			# the card lies along the branch; two to a branch, like a roof: a flat one is a line when you look at it from the side
			var side := Vector3(-d.z, 0, d.x)
			var n := side.cross(stem).normalized()
			if n.y < 0:
				n = -n
			var long := l * 1.08
			var wd := l * (0.74 if fine else 0.92) + 0.20
			for q: int in [-1, 1]:
				var at := Vector3(0, y + g.r(-0.12, 0.12), 0) + d * 0.03
				var face := n + side * q * g.r(0.55, 0.95)
				var up := stem + Vector3(0, g.r(-0.10, 0.10), 0)
				g.card(at, face, up, Vector2(wd, long * g.r(0.9, 1.05)), o + side * q * 0.35, 0.6)
	g.card(Vector3(0, H - 1.0, 0), Vector3.FORWARD, Vector3.UP, Vector2(0.32, 1.25), Vector3.UP, 0.3)
	g.card(Vector3(0, H - 1.0, 0), Vector3.RIGHT, Vector3.UP, Vector2(0.32, 1.25), Vector3.UP, 0.3)
	return g.done()


func _solid(pine: bool) -> ArrayMesh:
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	if pine:
		_cone(st, 0.16, 0, 0.1, 2, 5, 1, true)
		for k: int in 4:
			var y := 1.0 + k * 2.05
			_cone(st, 1.5 - k * 0.34, y, 0.10, y + 3.0, 8, 0.82, false)
	else:
		_cone(st, 0.18, 0, 0.1, 2.2, 5, 1, true)
		_ball(st, Vector3(0, 2.95, 0), 1.28, 1.05, 0.82, 1)
		_ball(st, Vector3(-0.5, 3.35, 0.35), 0.85, 0.72, 0.92, 2)
		_ball(st, Vector3(0.6, 3.0, -0.4), 0.82, 0.7, 0.86, 3)
	return st.commit()


func _point(st: SurfaceTool, p: Vector3, n: Vector3, k: float, wood: bool) -> void:
	st.set_normal(n.normalized())
	st.set_uv(Vector2(p.x, p.y))
	st.set_uv2(Vector2(1 if wood else 0, 0))
	st.set_color(Color(k, k, k))
	st.add_vertex(p)


func _cone(st: SurfaceTool, r0: float, y0: float, r1: float, y1: float, k: int, shade: float, wood: bool) -> void:
	var u := Vector3(0, 0.5, 0)
	for i: int in k:
		var a := Vector3(cos(i * TAU / k), 0, sin(i * TAU / k))
		var b := Vector3(cos((i + 1) * TAU / k), 0, sin((i + 1) * TAU / k))
		for v: Array in [[a, r0, y0, 0.8], [a, r1, y1, 1.0], [b, r1, y1, 1.0], [a, r0, y0, 0.8], [b, r1, y1, 1.0], [b, r0, y0, 0.8]]:
			_point(st, v[0] * v[1] + Vector3.UP * v[2], v[0] + u, shade * v[3], wood)


func _ball(st: SurfaceTool, c: Vector3, r: float, h: float, shade: float, number: int) -> void:
	for j: int in 5:
		for i: int in 9:
			for v: Vector2i in [Vector2i(i, j), Vector2i(i, j + 1), Vector2i(i + 1, j + 1), Vector2i(i, j), Vector2i(i + 1, j + 1), Vector2i(i + 1, j)]:
				var a := v.y * PI / 5
				var b := (v.x % 9 + (v.y & 1) * 0.5) * TAU / 9
				var k := 1 + 0.15 * sin(v.x % 9 * 2.7 + v.y * 4.1 + number)
				var d := Vector3(sin(a) * cos(b) * k, cos(a), sin(a) * sin(b) * k)
				_point(st, c + Vector3(d.x * r, d.y * h, d.z * r), d + Vector3(0, 0.35, 0), shade * (0.82 + 0.18 * d.y), false)
