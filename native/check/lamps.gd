# Do street lamps come and go softly? It rides through the city at night, without drawing anything; each time a new list of lights comes, every lamp has to
# be as bright by it as it was by the old one, seen from the same place:   godot --headless --path . -s check/lamps.gd     Ends with 1 when one jumped.
extends SceneTree

const REACH := 760.0            # m; a lamp comes in over the last fifth of it (shaders/light.gdshaderinc)


func lit(job: Dictionary, eye: Vector2) -> Dictionary[Vector2i, float]:
	var out: Dictionary[Vector2i, float] = {}
	var rows: PackedFloat32Array = job.rows
	for i: int in job.count:
		var o := i * 16
		if rows[o + 13] > 0.5:
			continue
		var at := Vector2(rows[o] - 896.0, rows[o + 2] - 896.0) + Vector2(job.x, job.y) * 0.1
		var v := 1.0 - smoothstep(0.8 * REACH, REACH, at.distance_to(eye))
		if v > 0.0:
			out[Vector2i((at * 2.0 + Vector2(0.123, 0.123)).round())] = v
	return out


func _init() -> void:
	var bad := 0
	for way: Array in [[2500.0, "900 km/h"], [600.0, "216 km/h"]]:
		var p := PmPicture.new()
		p.start("harbor-falcon-42", 2.0)
		var from := Vector2(-9000, -7000)
		var to := Vector2(0.9, 0.44).normalized()
		while true:
			var j := p.step(from.x, from.y, 152, 1.0, 20000.0)
			if j.is_empty():
				break
			if j.kind == "wait":
				OS.delay_msec(4)
		var t := Time.get_ticks_usec()
		var old := {}
		var lists := 0
		var jumps := 0
		var most := 0.0
		var lamps := 0
		var long := 0
		var gap := 0.0
		var last := from
		while Time.get_ticks_usec() - t < 15000000:
			var at: Vector2 = from + to * way[0] * (Time.get_ticks_usec() - t) / 1e6
			var a := Time.get_ticks_usec()
			var j := p.step(at.x, at.y, 152, 1.0, 20000.0)
			a = Time.get_ticks_usec() - a
			if j.is_empty() or j.kind == "wait":
				OS.delay_msec(4)
			if j.is_empty() or j.kind != "lights":
				continue
			long = maxi(long, a)
			gap = maxf(gap, at.distance_to(last) * 0.1)
			last = at
			lists += 1
			if not old.is_empty():
				var was := lit(old, at * 0.1)
				var now := lit(j, at * 0.1)
				lamps += now.size()
				for k: Vector2i in now:
					var d := absf(now[k] - was.get(k, 0.0))
					most = maxf(most, d)
					jumps += 1 if d > 0.03 else 0
				for k: Vector2i in was:
					if not now.has(k):
						most = maxf(most, was[k])
						jumps += 1 if was[k] > 0.03 else 0
			old = j
		print("%s: %d lists, %d lamps lit in the middle, %d jumped, the greatest change %.3f; a list takes %.1f ms at most, %.0f m at most between two" % [way[1], lists, lamps / maxi(1, lists - 1), jumps, most, long / 1000.0, gap])
		bad = 1 if jumps > 0 or lamps == 0 else bad
	quit(bad)
