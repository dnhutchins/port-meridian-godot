# Does what is near keep up with you? It flies and drives for 15 s each, without drawing anything, and says how near a square of land or road ever came
# before it was made:   godot --headless --path . -s check/ride.gd     Ends with 1 when one was missing within 250 m.
extends SceneTree
func _init() -> void:
	var bad := 0
	for way: Array in [[Vector2(-9000, -7000), Vector2(0.9, 0.44), 2500.0, "900 km/h over the city"], [Vector2(-9000, -7000), Vector2(0.9, 0.44), 600.0, "216 km/h over the city"], [Vector2(-9000, -40000), Vector2(0.2, -1.0), 2500.0, "900 km/h over the country"]]:
		var p := PmPicture.new(); p.start("harbor-falcon-42", 2.0); var at: Vector2 = way[0]; var d: Vector2 = way[1].normalized(); while true:
			var j := p.step(at.x, at.y, 152, 0.0, 20000.0)
			if j.is_empty(): break
			if j.kind == "wait": OS.delay_msec(4)
		var t := Time.get_ticks_usec(); var near := 1e9; var busy := 0; var long := 0; var n := 0; var all := 0.0
		while Time.get_ticks_usec() - t < 15000000:
			var q: Vector2 = at + d * way[2] * (Time.get_ticks_usec() - t) / 1e6; var a := Time.get_ticks_usec(); var j := p.step(q.x, q.y, 152, 0.0, 20000.0); a = Time.get_ticks_usec() - a; near = minf(near, p.lacking()); long = maxi(long, a); busy += a; n += 1
			if j.is_empty() or j.kind == "wait": OS.delay_msec(4)
		bad = 1 if near < 2500.0 else bad
		print("%s: the nearest square that was missing: %.0f m; the thread busy %.0f%% of the time, %.1f ms at most; %d MB" % [way[3], near / 10, busy / 150000.0, long / 1000.0, OS.get_static_memory_usage() / 1048576])
	quit(bad)
