extends Node
class Obj:
	var x: float; var y: float; var r: float
	func _init(a: float, b: float, c: float) -> void: x = a; y = b; r = c
class Car:
	var s: float; var v: float; var x: float; var y: float; var a: float; var road: Road
class Road:
	var px: PackedFloat64Array; var py: PackedFloat64Array; var cum: PackedFloat64Array; var length: float
static func hash3(a: int, b: int, c: int) -> float:
	var h: int = (a * 374761393 + b * 668265263 + c * 1442695041) & 0xffffffff
	h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff
	return float(h ^ (h >> 16)) / 4294967296.0
static func vnz(x: float, y: float, s: int) -> float:
	var ix: int = floori(x); var iy: int = floori(y); var fx: float = x - ix; var fy: float = y - iy
	var sx: float = fx * fx * (3.0 - 2.0 * fx); var sy: float = fy * fy * (3.0 - 2.0 * fy)
	var a: float = hash3(ix, iy, s); var b: float = hash3(ix + 1, iy, s); var c: float = hash3(ix, iy + 1, s); var d: float = hash3(ix + 1, iy + 1, s)
	return a + (b - a) * sx + (c - a) * sy + (a - b - c + d) * sx * sy
static func smooth01(t: float) -> float:
	t = clampf(t, 0.0, 1.0); return t * t * (3.0 - 2.0 * t)
static func raw(x: float, y: float) -> float:
	var s: int = 123456
	var v: float = vnz(x / 52000.0, y / 52000.0, s ^ 0x61) * .75 + vnz(x / 19000.0, y / 19000.0, s ^ 0x62) * .25
	var b: float = clampf((v - .53) * 1.75 + .5, 0.0, 1.0); var d: float = sqrt(x * x + y * y)
	if d < 26000.0: b += (.62 - b) * (1.0 - smooth01(d / 26000.0)) * .8
	var H: float
	if b < .25: H = .2 + .5 * smooth01(b / .25)
	elif b < .5: H = .7 + .8 * smooth01((b - .25) / .25)
	elif b < .75: H = 1.5 + 1.3 * smooth01((b - .5) / .25)
	else: H = 2.8 + smooth01((b - .75) / .25)
	var hill: float = maxf(0.0, H - .6); var ridge: float = maxf(0.0, H - 1.4)
	var z: float = 72.0 + H * 55.0 + (vnz(x / 11000.0, y / 11000.0, s ^ 0x11) - .5) * 300.0 * minf(1.6, .5 + H * .5) + (vnz(x / 4200.0, y / 4200.0, s ^ 0x22) - .5) * 150.0 * H + (vnz(x / 1500.0, y / 1500.0, s ^ 0x33) - .5) * (34.0 + 75.0 * hill) + (vnz(x / 620.0, y / 620.0, s ^ 0x36) - .5) * 14.0 * hill
	if ridge > 0.0:
		var r: float = 1.0 - absf(vnz(x / 1900.0, y / 1900.0, s ^ 0x44) * 2.0 - 1.0); z += (r * r - .35) * 130.0 * ridge + (vnz(x / 700.0, y / 700.0, s ^ 0x55) - .5) * 22.0 * ridge
	return 30.0 - (30.0 - z) * .35 if z < 30.0 else z
static func terrain(n: int) -> float:
	var t: float = 0.0
	for i: int in n: t += raw(float((i * 7919) % 200000) - 1e5, float((i * 104729) % 200000) - 1e5)
	return t
static func index(n: int) -> float:
	var g: Dictionary[int, Array] = {}; var t: float = 0.0
	for i: int in n:
		var o: Obj = Obj.new(float((i * 7919) % 40000), float((i * 104729) % 40000), 20.0); var k: int = floori(o.x / 500.0) * 134217728 + floori(o.y / 500.0)
		if g.has(k): g[k].push_back(o)
		else: g[k] = [o]
	for i: int in n:
		var x: float = float((i * 6007) % 40000); var y: float = float((i * 3001) % 40000); var best: float = 1e18
		var cx: int = floori(x / 500.0); var cy: int = floori(y / 500.0)
		for a: int in range(cx - 1, cx + 2):
			for b: int in range(cy - 1, cy + 2):
				var l: Variant = g.get(a * 134217728 + b)
				if l != null:
					for o: Obj in l:
						var dx: float = o.x - x; var dy: float = o.y - y; var d: float = dx * dx + dy * dy
						if d < best: best = d
		t += best
	return t
static func traffic(steps: int) -> float:
	var roads: Array[Road] = []; var cars: Array[Car] = []
	for i: int in 60:
		var r: Road = Road.new(); var c: float = 0.0
		for k: int in 80:
			var x: float = k * 60.0; var y: float = i * 120.0 + sin(k * .2 + i) * 40.0
			if k > 0: c += sqrt((x - r.px[k - 1]) ** 2 + (y - r.py[k - 1]) ** 2)
			r.px.push_back(x); r.py.push_back(y); r.cum.push_back(c)
		r.length = c; roads.push_back(r)
	for i: int in 300:
		var q: Car = Car.new(); q.road = roads[i % 60]; q.s = float((i * 977) % 4500); q.v = 100.0 + i % 50; cars.push_back(q)
	var t: float = 0.0; var dt: float = 1.0 / 60.0
	for n: int in steps:
		for q: Car in cars:
			var r: Road = q.road; q.s += q.v * dt
			if q.s > r.length: q.s -= r.length
			var lo: int = 0; var hi: int = r.cum.size() - 1
			while hi - lo > 1:
				var m: int = (lo + hi) >> 1
				if r.cum[m] <= q.s: lo = m
				else: hi = m
			var seg: float = r.cum[hi] - r.cum[lo]; var f: float = (q.s - r.cum[lo]) / seg
			q.x = r.px[lo] + (r.px[hi] - r.px[lo]) * f; q.y = r.py[lo] + (r.py[hi] - r.py[lo]) * f; q.a = atan2(r.py[hi] - r.py[lo], r.px[hi] - r.px[lo])
		for q: Car in cars:
			var near: float = 1e9
			for o: Car in cars:
				if o == q: continue
				var dx: float = o.x - q.x
				if absf(dx) > 200.0: continue
				var dy: float = o.y - q.y; var d: float = dx * dx + dy * dy
				if d < near: near = d
			q.v = 60.0 if near < 400.0 else minf(150.0, q.v + 30.0 * dt)
			t += q.v
	return t
func best(f: Callable, n: int) -> Array:
	var b: float = 1e9; var r: float = 0.0
	for i: int in 3:
		var t: int = Time.get_ticks_usec(); r = f.call(n); b = minf(b, (Time.get_ticks_usec() - t) / 1000.0)
	return [b, r]
func _ready() -> void:
	print("debug build ", OS.is_debug_build()); print("terrain ", best(terrain, 100000)); print("index ", best(index, 20000)); print("traffic ", best(traffic, 60))
	var t: int = Time.get_ticks_usec(); var id: int = WorkerThreadPool.add_group_task(func(_i: int) -> void: terrain(25000), 4, 4, true); WorkerThreadPool.wait_for_group_task_completion(id); print("terrain on 4 threads ", (Time.get_ticks_usec() - t) / 1000.0)
	get_tree().quit()
