// The ways into a building and what it is inside (world.js, "ways in" and "doors"): worked out from the building and its place, nothing is listed.
#include <set>
#include "town.h"
namespace pm {
using std::string, std::vector; using js::max, js::min, js::abs, js::round, js::hypot, js::hash3, js::iround;
static const double OUT[4][2] = { { 0, -1 }, { 0, 1 }, { -1, 0 }, { 1, 0 } };
string Town::inside_kind(const Building &b) const {
	static const std::set<string> NONE = { "tank", "silo", "gsilo", "stack", "flare", "turbine", "headhouse", "steeple", "column", "sphere", "island", "container", "frame", "pier", "stationHall" }; auto &m = b.model; if (b.deck || (b.is & WORKSHOP) || b.kind == "garage" || b.kind == "pier" || NONE.count(m) || b.w < 24 || b.h < 24) return "";
	if ((b.is & HOUSE) || m == "mobile") return "house"; for (auto *k : { "cabin", "motel", "church", "diner" }) if (m == k) return k; if (b.is & GAS) return "mart"; if (b.is & (STORE | MALL)) return "store"; if (m == "showroom") return m; if (b.is & BANK) return "bank"; if (b.is & CIVIC) return "civic"; if (b.is & BARN) return "barn"; if (m == "greenhouse" || m == "factory") return m; if (b.kind == "warehouse" || m == "storage") return "warehouse"; if (m == "garage" || m == "shed") return m; if (b.kind == "tower") return "office";
	bool pitch = pitched(b); if (shop_sides(b, pitch)) return "boutique"; if (pitch) return "house"; double cx = b.x + b.w / 2, cy = b.y + b.h / 2; auto &t = district(cx, cy).type; if (area(cx, cy) == "downtown" || t == "downtown" || t == "industrial") return "office"; if (t == "uptown") return hash3(b.id, 11, 71) < .5 ? "office" : "apartment"; return b.levels >= 3 ? "apartment" : hash3(b.id, 11, 71) < .7 ? "house" : "office";
}
// the front door: the middle of the front wall, or between two bays of windows when the wall has an odd number of them
Town::Entrance Town::entrance(const Building &b) {
	int s = max(0, b.front); double nx = OUT[s][0], ny = OUT[s][1], along = s < 2 ? b.w : b.h, wall = b.recess.on ? b.recess.width : along, n = max(1, round(wall / 43)), in = b.recess.on ? b.recess.in : 0; bool middle = (b.is & (MALL | BANK)) || std::fmod(n, 2) == 0 || (b.recess.on && n == 1); double shift = (b.recess.on ? b.recess.along : 0) + (middle ? 0 : (wall / n) * .5 * (hash3(b.id, 9, 71) < .5 ? -1 : 1)), ux = s < 2, uy = s >= 2;
	return { (s < 2 ? b.x + b.w / 2 : s == 2 ? b.x : b.x + b.w) + ux * shift - nx * in, (s < 2 ? (s == 0 ? b.y : b.y + b.h) : b.y + b.h / 2) + uy * shift - ny * in, nx, ny, s, shift, along };
}
static bool one_business(const Building &b) { return (b.is & (MALL | BANK | CIVIC | GAS)) || b.model == "diner" || ((b.is & STORE) && !b.units); }
bool Town::in_units(const Building &b) const { return !one_business(b) && (b.is & SHOP) && shop_sides(b, pitched(b)); }
vector<Door> Town::doors(const Building &b) const {
	vector<Door> out; auto S = inside_kind(b).empty() ? std::nullopt : shop_sides(b, pitched(b)); auto E = entrance(b); double o = b.porch; if (!o && b.kind == "tower" && b.front >= 0) { auto K = shop_sides(b, pitched(b)); if (!(K && (*K)[b.front] && !(b.is & (MALL | BANK | STORE)))) o = 16; }
	if (!S || one_business(b)) out.push_back({ E.x + E.nx * o, E.y + E.ny * o, E.nx, E.ny, E.side, -1, o > 0 }); if (!S) return out;
	for (int s = 0; s < 4; s++) {   // a shopfront: corner to corner less the corners that are cut off, in shops of 6.4 to 8.4 m with a door near one end of each
		if (!(*S)[s]) continue; double x = b.x, y = b.y, w = b.w, h = b.h, k = max(2, min(5.5, min(w, h) * .03)), K[4]; for (int q = 0; q < 4; q++) { K[q] = k; for (auto &g : b.wings) if (g.cut[q] && g.z0 <= b.base && abs(g.x - b.x + (q == 1 || q == 2 ? g.w - b.w : 0)) < .01 && abs(g.y - b.y + (q > 1 ? g.h - b.h : 0)) < .01) { K[q] = g.cut[q]; break; } }
		const double L[4][4] = { { x + K[0], y, x + w - K[1], y }, { x + w - K[2], y + h, x + K[3], y + h }, { x, y + h - K[3], x, y + K[0] }, { x + w, y + K[1], x + w, y + h - K[2] } }; auto &q = L[s]; double wl = hypot(q[2] - q[0], q[3] - q[1]); if (!wl) wl = 1; double ux = (q[2] - q[0]) / wl, uy = (q[3] - q[1]) / wl; int n = b.units > 1 && b.fill ? b.units : (int)max(1, min(8, round(wl / (64 + hash3(b.id, 7 + s, 173) * 20)))); double uw = wl / n;
		for (int i = 0; i < n; i++) { double a0 = i * uw, da = a0 + (hash3(b.id, i * 13 + 1 + s * 101, 177) < .5 ? uw * .22 : uw * .78); out.push_back({ q[0] + ux * da, q[1] + uy * da, OUT[s][0], OUT[s][1], s, i, false, a0, a0 + uw, da }); }
	} return out;
}
std::optional<in::Plan> Town::inside(const Building &b, const Door &d) const {
	in::Spec P; P.kind = inside_kind(b); if (P.kind.empty()) return {}; auto seed = [](double h) { return (uint32_t)(h * 4294967296.0); };
	if (d.unit >= 0 && in_units(b)) {   // a shop in a row is a shop of its own, from its door's place
		if ((b.is & STORE) || hash3(iround(d.x), iround(d.y), W.seed ^ 0x5a5a) < .2) P.kind = "store"; else P.kind = "boutique"; P.L = d.a1 - d.a0; P.D = min(d.side < 2 ? b.h : b.w, 160); P.seed = seed(hash3(iround(d.x), iround(d.y), W.seed)); P.exit = (d.da - d.a0) / (d.a1 - d.a0); P.unit = true; return in::make(P);
	}
	auto E = entrance(b); bool fx = E.side < 2; double depth = fx ? b.h : b.w; P.L = E.along; P.D = depth; P.seed = seed(hash3(iround(b.x), iround(b.y), W.seed)); P.exit = .5 + E.shift / E.along; auto all = doors(b);
	if (all.size() > 1) for (auto &q : all) { if (q.unit < 0) { P.exits.push_back({ in::FRONT, P.exit }); continue; } double t = fx ? (q.x - b.x) / b.w : (q.y - b.y) / b.h; if (q.side == E.side) P.exits.push_back({ in::FRONT, t }); else if (q.side == (E.side ^ 1)) P.exits.push_back({ in::BACK, t }); else { double away = E.side == 0 ? q.y - b.y : E.side == 1 ? b.y + b.h - q.y : E.side == 2 ? q.x - b.x : b.x + b.w - q.x; P.exits.push_back({ q.side == (fx ? 2 : 0) ? in::LEFT : in::RIGHT, 1 - away / depth }); } }
	return in::make(P);
}
}
