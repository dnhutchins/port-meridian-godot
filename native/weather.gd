# The weather (weather.js, updateWeather, the wind of updateDebris): spells of three to six minutes that blend into each other over 40 seconds, worked out from
# the city's name and the clock alone; or one kind that stays. And the lightning of a storm.
extends RefCounted

const KINDS := {   # how much cloud, rain, fog, storm, wind
	"clear": [0.05, 0.0, 0.0, 0.0, 0.25], "cloudy": [0.7, 0.0, 0.12, 0.0, 0.45], "rain": [0.9, 0.7, 0.3, 0.0, 0.55], "fog": [0.6, 0.0, 1.0, 0.0, 0.1], "storm": [1.0, 1.0, 0.45, 1.0, 1.0],
}
const ORDER: Array[String] = ["live", "clear", "cloudy", "rain", "fog", "storm"]
const ODDS := [["clear", 0.36], ["cloudy", 0.24], ["rain", 0.2], ["fog", 0.1], ["storm", 0.1]]
const SPELL := 240.0
const BLEND := 40.0
const SLOT := 6.0
const ALL := 0xffffffff

var number := 0                 # the city's
var fixed := "clear"            # or "live"
var starts: Array[float] = []
var kinds: Array[String] = []
var end := 0.0
var dice := 0
var wind := 2.928               # which way it blows
var air := PackedFloat64Array([0.05, 0.0, 0.0, 0.0, 0.25, 0.0])   # what it is now: as KINDS, and how wet the streets are
var gust := Vector2(-16.6, 3.6)     # the wind, in the game's units a second


func start(city: int) -> void:
	number = city
	var signed := (city ^ 0x5eed1e) & ALL
	if signed >= 0x80000000:
		signed -= 0x100000000
	dice = int(fposmod(float(signed) * 2654435761.0, 4294967296.0))   # (JavaScript multiplies these as fractions, and rounds)
	starts.clear()
	kinds.clear()
	end = 0.0
	for i: int in 6:
		_roll()


func _roll() -> float:
	dice = (dice * 1664525 + 1013904223) & ALL
	return dice / 4294967296.0


func _spell(t: float) -> int:
	while end <= t:
		var kind := "clear"
		if not kinds.is_empty():
			var roll := _roll()
			for o: Array in ODDS:
				if roll < o[1]:
					kind = o[0]
					break
				roll -= o[1]
			if kind == kinds[-1] and kind != "clear":
				kind = "clear" if _roll() < 0.5 else kind
		starts.push_back(end)
		kinds.push_back(kind)
		end += SPELL * (0.75 + _roll() * 0.75)
	return starts.bsearch(t, false) - 1


func _mix(t: float) -> PackedFloat64Array:
	var i := _spell(maxf(0.0, t))
	var k := minf(1.0, (t - starts[i]) / BLEND)
	k = k * k * (3.0 - 2.0 * k)
	var a: Array = KINDS[kinds[maxi(0, i - 1)]]
	var b: Array = KINDS[kinds[i]]
	var out := PackedFloat64Array()
	for q: int in 5:
		out.push_back(a[q] + (b[q] - a[q]) * k)
	return out


# the weather at a moment (s since the city began); `still`: for a picture, in a wind that never changes
func at(t: float, passed: float, still: bool) -> PackedFloat64Array:
	if fixed != "live":
		air = PackedFloat64Array(KINDS[fixed] + [minf(1.0, KINDS[fixed][1] * 1.15)])
	else:
		air = _mix(t)
		var wet := air[1]   # the streets dry over some two minutes
		for back: int in range(30, 181, 30):
			if t - back < 0.0:
				break
			wet = maxf(wet, _mix(t - back)[1] * (1.0 - back / 210.0))
		air.push_back(minf(1.0, wet * 1.15))
	if still:
		gust = Vector2(-16.6, 3.6)
		wind = 2.928
	else:
		wind += passed * 0.025 * sin(t * 0.07)
		var g := clampf(0.25 + 0.75 * maxf(0.0, (sin(t * 0.31) + sin(t * 0.73 + 1.0) * 0.6 + sin(t * 1.9 + 2.0) * 0.3) / 1.9), 0.0, 1.0)
		gust = Vector2.from_angle(wind) * (8.0 + 26.0 * g) * (0.55 + air[4] * 1.3)
	return air


static func _hash(a: int, b: int) -> float:
	var h := (((a ^ 0x9e3779b9) & ALL) * 0x85ebca6b & ALL) ^ (((b + 0x632be5ab) & ALL) * 0xc2b2ae35 & ALL)
	h ^= h >> 15
	h = h * 0x27d4eb2f & ALL
	h ^= h >> 13
	return h / 4294967296.0


# how brightly the sky is lit by lightning: one strike at most in six seconds, two quick flashes and a fading
func flash(t: float) -> float:
	var storm := air[3]
	if storm <= 0.3:
		return 0.0
	for s: int in [floori(t / SLOT), floori(t / SLOT) - 1]:
		if _hash(number, s * 4) >= (storm - 0.3) * 1.05:
			continue
		var age := t - (s * SLOT + _hash(number, s * 4 + 1) * (SLOT - 1.0))
		if age < 0.0:
			continue
		if age >= 1.5:
			return 0.0
		var bright := 1.0 if age < 0.07 else 0.25 if age < 0.14 else 0.8 if age < 0.22 else 0.8 * exp(-(age - 0.22) * 9.0)
		return bright * (1.0 - _hash(number, s * 4 + 3) * 0.55) * clampf((storm - 0.3) * 2.0, 0.0, 1.0)
	return 0.0
