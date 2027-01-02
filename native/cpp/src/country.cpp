// The country between the towns (world.js, windFarm, polesOf, genHighway, genInterstate and genChunk): 400 m of it at a time, with its fields, farms,
// hamlets, woods, roadside places, turbines and wires; and the roads from town to town, a whole road at a time.
#include "town.h"
namespace pm {
using std::string, std::vector; using js::PI, js::INF, js::sin, js::cos, js::atan2, js::hypot, js::max, js::min, js::abs, js::sign, js::ifloor; using Cols = vector<string>;
constexpr double CHUNK = 4000, BLADE = 450, I_HALF = 185, I_OFF = 120;
static const Cols PAINT = { "#e0e4e0", "#b5c2c2", "#d16b58", "#5c8490", "#d3b66e", "#738b82", "#a2a5ab", "#2f3a40", "#8a4b5c", "#3d6e5a" };
template <class T> static const T &pick(const vector<T> &a, js::Rng &r) { return a[ifloor(r() * a.size())]; }
static int front_from(double nx, double ny) { return abs(nx) > abs(ny) ? (nx > 0 ? 2 : 3) : (ny > 0 ? 0 : 1); }
static Box site(double x, double y, int front, double F, double D) { return front < 2 ? Box{ x - F / 2, y - D / 2, F, D } : Box{ x - D / 2, y - F / 2, D, F }; }
static vector<vector<Pt>> clip_runs(const vector<Pt> &p, const Box &b, double pad) { vector<vector<Pt>> runs; bool in = false; for (size_t k = 0; k < p.size(); k++) { if (in_rect(p[k].x, p[k].y, b, pad)) { if (!in) { runs.emplace_back(); if (k > 0) runs.back().push_back(p[k - 1]); in = true; } runs.back().push_back(p[k]); } else if (in) { runs.back().push_back(p[k]); in = false; } } std::erase_if(runs, [](auto &r) { return r.size() < 2; }); return runs; }
static bool on_wedge(const Ramp &r, double x, double y, double pad) { double dx = x - r.x, dy = y - r.y; return abs(dx * r.ca + dy * r.sa) <= r.len / 2 + pad && abs(-dx * r.sa + dy * r.ca) <= r.wid / 2 + pad; }
static Way way_of(const Road &H) { return H.kind == RoadKind::highway ? Way::highway : H.kind == RoadKind::ramp ? Way::ramp : H.kind == RoadKind::interstate ? Way::interstate : Way::country; }

// ---- wind farms: about one square of the lattice in six, a row or two of turbines across the wind
WindFarm *Skeleton::wind_farm(int64_t i, int64_t j) {
	int64_t key = hkey(i, j); if (auto f = winds.find(key); f != winds.end()) return f->second.get(); js::Rng r{ seed_of(unit_num(8, i, j * 2 + 1), 0x3d1d) }; r(); r(); const std::array<int64_t, 2> at[4] = { { i, j }, { i + 1, j }, { i, j + 1 }, { i + 1, j + 1 } }; std::unique_ptr<WindFarm> F; bool some = r() < .16; if (some) for (auto &c : at) if (metro_of(c[0], c[1])) some = false;
	if (some) {
		Settlement *sets[4]; double cx = 0, cy = 0; for (int k = 0; k < 4; k++) { sets[k] = settlement(at[k][0], at[k][1]); cx += sets[k]->cx; cy += sets[k]->cy; } cx /= 4; cy /= 4; Box b{ cx - 9000, cy - 9000, 18000, 18000 }; auto roads = highways_near(b, 0); auto lines = rails_near(b, 0); double wind = r() * PI, ax = cos(wind + PI / 2), ay = sin(wind + PI / 2); int rows = r() < .5 ? 2 : 1, n = 4 + (int)ifloor(r() * 5); double sp = 2600 + r() * 700, ox = (r() - .5) * 3000, oy = (r() - .5) * 3000; vector<WindFarm::Turbine> T;
		for (int row = 0; row < rows; row++) for (int q = 0; q < n; q++) { double along = (q - (n - 1) / 2.0) * sp + (row ? sp / 2 : 0), across = (row - (rows - 1) / 2.0) * 3200, x = cx + ox + ax * along + cos(wind) * across, y = cy + oy + ay * along + sin(wind) * across; bool no = false; for (auto *S : sets) no = no || rect_dist(S->box, x, y) < 400 || (in_rect(x, y, S->box, 0) && town_inset(S, x, y) > -1200); if (no || near_line(roads, x, y, 350) || rail_hit(lines, x - 1, y - 1, 2, 2, BLADE + 150) || water(x, y, 120).kind) continue; T.push_back({ x, y, r() * 6.283 }); }
		if (T.size() >= 3) { double x0 = INF, y0 = INF, x1 = -INF, y1 = -INF, R = BLADE + 50; for (auto &t : T) { x0 = min(x0, t.x); x1 = max(x1, t.x); y0 = min(y0, t.y); y1 = max(y1, t.y); } F = std::make_unique<WindFarm>(WindFarm{ T, wind, { x0 - R, y0 - R, x1 - x0 + 2 * R, y1 - y0 + 2 * R } }); }
	}
	return (winds[key] = std::move(F)).get();
}
vector<WindFarm *> Skeleton::wind_farms_near(const Box &b, double pad) { vector<WindFarm *> out; for (int64_t i = ifloor(b.x / SET_CELL) - 1; i <= ifloor((b.x + b.w) / SET_CELL) + 1; i++) for (int64_t j = ifloor(b.y / SET_CELL) - 1; j <= ifloor((b.y + b.h) / SET_CELL) + 1; j++) if (auto *F = wind_farm(i, j); F && overlap(F->box, b, pad)) out.push_back(F); return out; }
// ---- the poles beside a road, from the road's own line alone: so a wire meets the same pole on both sides of a border
const vector<Road::Pole> &Skeleton::poles_of(Road *H) {
	if (H->poles) return *H->poles; auto &out = H->poles.emplace(); if (H->kind == RoadKind::interstate || H->kind == RoadKind::ramp) return out; js::Rng hr{ seed_of(H->num, 0x9013) }; double prob = H->kind == RoadKind::lane ? 1 : H->kind == RoadKind::country ? .7 : .4; if (hr() > prob) return out; double side = hr() < .5 ? 1 : -1, span = 440 + ifloor(hr() * 60), off = H->width / 2 + 24; auto &P = H->pts();
	auto near = highways_near(H->box, 0); std::erase_if(near, [&](Road *o) { return o == H || o->key == H->key; }); auto sets = settlements_near(H->box, 0); auto lines = rails_near(H->box, 0); double s = 0, next = span * hr();
	for (size_t k = 1; k < P.size(); k++) { Pt a = P[k - 1], b = P[k]; double L = hypot(b.x - a.x, b.y - a.y); if (!L) L = 1; double tx = (b.x - a.x) / L, ty = (b.y - a.y) / L; while (next <= s + L) { double f = (next - s) / L, x = a.x + (b.x - a.x) * f - ty * side * off, y = a.y + (b.y - a.y) * f + tx * side * off; bool ok = true; for (auto *S : sets) { if (!in_rect(x, y, S->box, 150)) continue; bool margin = !S->metro && town_inset(S, x, y) < -600; for (auto &p : S->pads) margin = margin && !in_rect(x, y, p, 100); if (!margin) { ok = false; break; } } ok = ok && !water(x, y, 10).kind && !near_line(near, x, y, 40) && !rail_hit(lines, x - 1, y - 1, 2, 2, 40); out.push_back({ ok, x, y, atan2(ty, tx) }); next += span; } s += L; }
	return out;
}
// ---- a road from town to town, a lane between two roads, or a stretch of interstate with its ramps
static vector<Pt> carriage(Road *H, int side, int k0, int k1) { auto &P = H->pts(); int n = (int)P.size(); vector<Pt> out; for (int k = k0; k <= k1; k++) { Pt a = P[std::max(0, k - 1)], b = P[std::min(n - 1, k + 1)]; double L = hypot(b.x - a.x, b.y - a.y); if (!L) L = 1; out.push_back({ P[k].x - (b.y - a.y) / L * I_OFF * side, P[k].y + (b.x - a.x) / L * I_OFF * side }); } if (side < 0) std::reverse(out.begin(), out.end()); return out; }
std::unique_ptr<Town> Town::road(Skeleton &W, Road *H) { auto T = std::make_unique<Town>(W, H->num, H->box); T->along = H; T->make_road(H); return T; }
void Town::make_road(Road *H) {
	auto foreign = [&](vector<Pt> pts, double width, Way kind, const string &name) { Street2 *r = add_road(std::move(pts), width, kind); r->foreign = true; r->name = name; return r; };
	if (H->kind == RoadKind::interstate) {
		auto lay = [&](Road *G, int side, int k0, int k1) { Street2 *r = add_road(carriage(G, side, k0, k1), 130, Way::interstate); r->ist = true; r->side = side; r->dir = H->dir; r->name = H->name; return r; }; int n = (int)H->pts().size();
		for (int side : { 1, -1 }) { Street2 *r = lay(H, side, 0, n - 1); for (int k = 0; k < n; k++) { bool up = false; for (auto &q : H->spans) up |= k >= q.k0 && k <= q.k1; r->bridge.push_back(up ? H->prof[k] : -1e9); } if (side < 0) std::reverse(r->bridge.begin(), r->bridge.end()); }
		for (auto &q : H->ramps) { Street2 *r = add_road(q->pts(), q->width, Way::ramp); r->name = q->name; r->on = q->on; r->side = q->side; }
		for (int e : { 0, 1 }) { int64_t d = e ? 1 : -1; Road *G = H->dir ? W.interstate(H->i, H->j + d, 1) : W.interstate(H->i + d, H->j, 0); if (!G) continue; int g = (int)G->pts().size(), m = std::min(30, g - 1); for (int side : { 1, -1 }) (e ? lay(G, side, 0, m) : lay(G, side, g - 1 - m, g - 1))->foreign = true; }
		if (H->exit_road) for (auto &run : clip_runs(H->exit_road->pts(), { H->exit_x - 1100, H->exit_y - 1100, 2200, 2200 }, 0)) foreign(run, H->exit_road->width, way_of(*H->exit_road), H->exit_road->name);
	} else {
		add_road(H->pts(), H->width, way_of(*H))->name = H->name; Pt ends[2] = { H->pts()[0], H->pts().back() }; auto near = [&](Pt p) { return hypot(p.x - ends[0].x, p.y - ends[0].y) < 400 || hypot(p.x - ends[1].x, p.y - ends[1].y) < 400; };
		if (H->kind == RoadKind::lane) { for (int e : { 0, 1 }) for (auto &run : clip_runs(H->ends[e]->pts(), { ends[e].x - 600, ends[e].y - 600, 1200, 1200 }, 0)) foreign(run, H->ends[e]->width, way_of(*H->ends[e]), H->ends[e]->name); }
		else {
			for (auto *S : { H->A, H->B }) for (auto &g : W.grid_streets(*S)) if (near(g.pts[0]) || near(g.pts.back())) foreign(g.pts, g.width, g.avenue ? Way::avenue : Way::local, "")->grid = true;
			for (Road *L : W.lanes_near(H->box, 0)) for (int e : { 0, 1 }) if (L->ends[e]->key == H->key) { auto &P = L->pts(); size_t m = std::min<size_t>(14, P.size()); foreign(e ? vector<Pt>(P.end() - m, P.end()) : vector<Pt>(P.begin(), P.begin() + m), L->width, Way::country, L->name); }
			for (Road *I : W.interstates_near(H->box, 0)) if (I->exit_road && I->exit_road->key == H->key) for (auto &q : I->ramps) { auto &P = q->pts(); size_t m = std::min<size_t>(20, P.size()); foreign(q->on ? vector<Pt>(P.begin(), P.begin() + m) : vector<Pt>(P.end() - m, P.end()), q->width, Way::ramp, q->name); }
		}
	}
	prepare(); road_pieces(); road_joints(); shapes();
}
// ---- what stands in a piece of country
void Town::turbines() { for (auto *F : W.wind_farms_near(B, 0)) for (auto &t : F->turbines) if (in_rect(t.x, t.y, B, 0)) { Building o; o.is = NO_SHOP; o.model = "turbine"; o.H = 816; o.color = "#e9ebe8"; o.yaw = F->wind; o.ph = t.ph; fill_building({ t.x - 21, t.y - 21, 42, 42 }, o); } }
void Town::wires() {
	for (Road *H : W.highways_near(B, 600)) { auto &P = W.poles_of(H); Lot *run = nullptr; for (size_t q = 0; q < P.size(); q++) { auto &p = P[q]; if (!p.there || !in_rect(p.x, p.y, B, 0) || hits(p.x - 4, p.y - 4, 8, 8, 2)) { run = nullptr; continue; } bool wire = q + 1 < P.size() && P[q + 1].there;
		if (!run || run->items >= 6) { auto L = std::make_unique<Lot>(); L->k = "verge"; L->R = { p.x, p.y, 0, 0 }; lots.push_back(std::move(L)); run = lots.back().get(); } run->items++; extras.push_back({ "pole", p.x, p.y, p.a, "", wire, H->kind == RoadKind::highway, wire ? P[q + 1].x : 0, wire ? P[q + 1].y : 0 }); { Lot::Item i{ "pole", p.x, p.y }; i.a = p.a; i.flag = H->kind == RoadKind::highway; i.n = wire; if (wire) { i.x1 = P[q + 1].x; i.y1 = P[q + 1].y; } run->furniture.push_back(i); }
		Box &R = run->R; double x0 = min(R.x, p.x - 4), y0 = min(R.y, p.y - 4); R.w = max(R.x + R.w, p.x + 4) - x0; R.h = max(R.y + R.h, p.y + 4) - y0; R.x = x0; R.y = y0; std::erase_if(trees, [&](auto &t) { return hypot(t.x - p.x, t.y - p.y) < t.r + 6; }); } }
}
std::unique_ptr<Town> Town::country(Skeleton &W, int64_t cx, int64_t cy) { auto T = std::make_unique<Town>(W, Skeleton::unit_num(3, cx, cy), Box{ cx * CHUNK, cy * CHUNK, CHUNK, CHUNK }); T->make_country(); return T; }
void Town::make_country() {
	for (Road *H : W.highways_near(B, 300)) for (auto &run : clip_runs(H->pts(), B, 300)) { Street2 *r = add_road(run, H->width, way_of(*H)); r->foreign = r->bare = true; r->name = H->name; }
	index_roads(); auto sets = W.settlements_near(B, 400); auto town = [&](double x, double y, double pad) { for (auto *S : sets) if (in_rect(x, y, S->box, pad)) return true; return false; }; rails_here(); auto &rand = this->rand;
	for (auto *S : sets) if (in_rect(B.x, B.y, S->box) && in_rect(B.x + B.w, B.y + B.h, S->box)) { turbines(); wires(); shapes(); return; }   // wholly inside a town: the ground is the town's
	double cx = B.x + B.w / 2, cy = B.y + B.h / 2, moist = W.moisture(cx, cy), farm = W.vnz(cx / 15000, cy / 15000, W.sn ^ 0x44) * (moist < .22 ? .3 : moist < .42 ? .8 : 1); auto wet = [&](double x, double y, double pad) { return W.water(x, y, pad).kind != 0; }; auto big = [](const Box &R) { return max(R.w, R.h) / 2; };
	auto ists = W.interstates_near(B, 800); auto quiet = [&](double x, double y, double pad) { return ists.empty() || !W.near_line(ists, x, y, I_HALF + pad); };
	auto free = [&](const Box &R) { double x = R.x + R.w / 2, y = R.y + R.h / 2; return quiet(x, y, 260 + big(R)) && !rail_blocked(R.x, R.y, R.w, R.h) && !outside(R.x, R.y, R.w, R.h) && !town(x, y, big(R) + 40) && !wet(x, y, big(R) + 30) && !hits(R.x, R.y, R.w, R.h, 16) && clear_of_roads(R.x, R.y, R.w, R.h, 22) && !lots_overlap(R, 14); };
	auto crown = [&](double x, double y, double r, double roads, double walls) { return clear_of_roads(x - r, y - r, 2 * r, 2 * r, roads) && !hits(x - r, y - r, 2 * r, 2 * r, walls); };
	// (the houses get what a garden has by default: the game tells their recipes of no area)
	// hamlets, where a lane meets a highway: a few houses along both, perhaps a chapel, a gas station or a diner on the corner
	for (Road *L : W.lanes_near(B, 0)) for (int e : { 0, 1 }) {
		Road *T = L->ends[e]; Pt P = e ? L->pts().back() : L->pts()[0]; if (!in_rect(P.x, P.y, B, 0) || town(P.x, P.y, 900)) continue; Draw hr{ W.seed_of(L->num, 0x4a3e + e) }; if (hr() > .45) continue; bool corner = hr() < .7;
		for (size_t q = 0, n = roads.size(); q < n; q++) {
			Street2 &r = *roads[q]; if (r.name != L->name && r.name != T->name) continue; double best = INF, s0 = 0; for (double s = 0; s <= r.len; s += 20) { On p = on(r, s); double d = hypot(p.x - P.x, p.y - P.y); if (d < best) { best = d; s0 = s; } } if (best >= 120) continue;
			for (int dir : r.name == L->name ? vector<int>{ s0 < r.len / 2 ? 1 : -1 } : vector<int>{ 1, -1 }) for (int side : { 1, -1 }) { int built = 0; for (double d = 220 + hr() * 80; d < 1000 && built < 3; d += 200 + hr() * 90) {
				double s = s0 + dir * d; if (s < 40 || s > r.len - 40) break; On p = on(r, s); double nx = -p.ty * side, ny = p.tx * side; int front = front_from(nx, ny); string type = "home"; if (corner && d < 520 && r.name == T->name) type = pick(Cols{ "church", "gas", "diner", "church" }, hr); auto [F, D] = plot_size(type, hr); Box R = site(p.x + nx * (r.half + 26 + D / 2), p.y + ny * (r.half + 26 + D / 2), front, F, D);
				if (!free(R) || !in_rect(R.x + R.w / 2, R.y + R.h / 2, B, -max(F, D) / 2)) continue; if (hr() < (type == "home" ? .72 : 1) && build_plain(R, front, type, hr, "")) { built++; if (type != "home") corner = false; } } }
		}
	}
	turbines(); int want = farm > .42 ? 2 + (int)ifloor(rand() * 5) : farm > .3 ? (int)ifloor(rand() * 2) : 0;
	for (int t = 0, made = 0; t < want * 8 && made < want; t++) { double w = 500 + rand() * 700, h = 380 + rand() * 560, x = B.x + 40 + rand() * (B.w - 80 - w), y = B.y + 40 + rand() * (B.h - 80 - h); Box R{ x, y, w, h }; if (!free(R)) continue; auto L = std::make_unique<Lot>(); L->k = "field"; L->R = R; L->crop = pick(Cols{ "wheat", "corn", "furrow", "hay", "green", "furrow" }, rand); L->rows = rand() < .5 ? 0 : 1; L->seed = (int)js::ifloor(rand() * 1e6); lots.push_back(std::move(L)); made++; }
	// farms beside the road: the house, the barn, what stands round them, now and then a junk yard, a pickup out front
	for (size_t ri = 0, n = roads.size(); ri < n; ri++) {
		Street2 &r = *roads[ri]; if (r.kind == Way::interstate || r.kind == Way::ramp) continue; for (double d = 200 + rand() * 400; d < r.len - 150; d += 500 + rand() * 900) {
			if (rand() > (farm > .3 ? .45 : .2)) continue; On p = on(r, d); double side = rand() < .5 ? 1 : -1, nx = -p.ty * side, ny = p.tx * side, hw = 100 + rand() * 35, hd = 90 + rand() * 30, set = r.half + 90 + rand() * 80, hx = p.x + nx * (set + hd / 2), hy = p.y + ny * (set + hd / 2); Box HR{ hx - hw / 2, hy - hd / 2, hw, hd }; if (!free(HR)) continue;
			Building o; o.is = HOUSE | NO_SHOP | FARM; o.color = pick(Cols{ "#c9c0ae", "#b9a58c", "#d8d2c2", "#a8b0a4", "#c2b8a3" }, rand); o.levels = 1 + (rand() < .4 ? 1 : 0); Building *house = fill_building(HR, o), *barn = nullptr;
			double bw = 200 + rand() * 120, bd = 140 + rand() * 80, bset = set + hd + 90 + rand() * 80, along = (rand() - .5) * 160, bx = p.x + nx * (bset + bd / 2) + p.tx * along, by = p.y + ny * (bset + bd / 2) + p.ty * along; Box BR{ bx - bw / 2, by - bd / 2, bw, bd }; if (free(BR)) { Building q; q.is = NO_SHOP | FARM | BARN; q.kind = "warehouse"; q.color = pick(Cols{ "#8a3b2e", "#7a3428", "#9a4a32", "#6f6a5e" }, rand); q.H = 70 + rand() * 20; barn = fill_building(BR, q); }
			farm_extras(HR, front_from(nx, ny), *house, barn, [&](const Box &R) { double x = R.x + R.w / 2, y = R.y + R.h / 2; return !outside(R.x, R.y, R.w, R.h) && !town(x, y, big(R) + 40) && !wet(x, y, big(R) + 20) && !hits(R.x, R.y, R.w, R.h, 2) && clear_of_roads(R.x, R.y, R.w, R.h, 22) && !lots_overlap(R, 6) && in_rect(x, y, B, -big(R)); });
			if (rand() < .25) { double yw = 90 + rand() * 60, yh = 80 + rand() * 40; Box Y{ HR.x + (rand() < .5 ? -yw - 14 : hw + 14), HR.y, yw, yh }; if (free(Y)) junk(Y, "yard", rand); }
			if (rand() < .7) { double px = hx - nx * (hd / 2 + 36) + p.tx * (hw / 2 + 26), py = hy - ny * (hd / 2 + 36) + p.ty * (hw / 2 + 26); if (!near_wall(px, py, 28, 16) && clear_of_roads(px - 24, py - 24, 48, 48, 4) && in_rect(px, py, B, -30)) { const char *t = rand() < .75 ? "pickup" : "van"; double a = atan2(ny, nx) + (rand() < .5 ? 0 : PI); park(t, px, py, a, pick(PAINT, rand)); } }
			for (int k = 0, m = 2 + (int)ifloor(rand() * 3); k < m; k++) { double a = rand() * 6.28, rr = 130 + rand() * 90, tx = hx + cos(a) * rr, ty = hy + sin(a) * rr, tr = 9 + rand() * 8; if (in_rect(tx, ty, B, -tr) && quiet(tx, ty, 110 + tr) && crown(tx, ty, tr, 8, 6) && !lot_at(tx, ty, 6) && !wet(tx, ty, tr)) trees.push_back({ tx, ty, tr }); }
		}
	}
	// along the highways: a gas station, a diner or a motel now and then, and billboards
	std::map<string, int> had; for (size_t ri = 0, n = roads.size(); ri < n; ri++) {
		Street2 &r = *roads[ri]; if (r.kind != Way::highway) continue; for (double d = 300 + rand() * 1200; d < r.len - 300; d += 900 + rand() * 1600) {
			On p = on(r, d); double side = rand() < .5 ? 1 : -1, nx = -p.ty * side, ny = p.tx * side; int front = front_from(nx, ny); double roll = rand();
			if (roll < .16) { string type = roll < .08 ? "gas" : roll < .12 ? "diner" : "motel"; auto [F, D] = plot_size(type, rand); Box R = site(p.x + nx * (r.half + 50 + D / 2), p.y + ny * (r.half + 50 + D / 2), front, F, D); if (!free(R) || !in_rect(R.x + R.w / 2, R.y + R.h / 2, B, -max(F, D) / 2) || had[type] >= 1) continue; if (build_plain(R, front, type, rand, "")) had[type] = 1; }
			else if (roll < .4) { Box R = site(p.x + nx * (r.half + 46), p.y + ny * (r.half + 46), front, 70, 14); if (!free(R) || !in_rect(R.x + R.w / 2, R.y + R.h / 2, B, -40)) continue; auto L = std::make_unique<Lot>(); L->seed = (int)js::ifloor(rand() * 1e6); L->k = "verge"; L->R = R; L->items = 1; Lot *own = L.get(); lots.push_back(std::move(L)); extras.push_back({ "billboard", R.x + R.w / 2, R.y + R.h / 2, atan2(-ny, -nx), pick(Cols{ "#c0392b", "#2f6f8f", "#d9a441", "#3f7a52", "#7b4f9a", "#e8e4d8" }, rand) }); auto &q = extras.back(); Lot::Item i{ "billboard", q.x, q.y }; i.a = q.a; i.col = q.color; i.n = own->seed; own->furniture.push_back(i); }
		}
	}
	for (auto &q : lots) {   // hedges along the edges of the fields
		if (q->k != "field") continue; const Box &L = q->R; const double E[4][4] = { { L.x, L.y, L.x + L.w, L.y }, { L.x + L.w, L.y, L.x + L.w, L.y + L.h }, { L.x + L.w, L.y + L.h, L.x, L.y + L.h }, { L.x, L.y + L.h, L.x, L.y } };
		for (auto &[x0, y0, x1, y1] : E) { double len = hypot(x1 - x0, y1 - y0), nx = (y1 - y0) / len, ny = -(x1 - x0) / len; if (rand() < .35) continue; for (double d = 30 + rand() * 40; d < len - 20; d += 55 + rand() * 70) { if (rand() < .35) continue; double tx = x0 + (x1 - x0) * d / len - nx * 14, ty = y0 + (y1 - y0) * d / len - ny * 14, tr = 6 + rand() * 5; if (in_rect(tx, ty, B, -tr) && !town(tx, ty, 30) && quiet(tx, ty, 110 + tr) && crown(tx, ty, tr, 8, 6) && !wet(tx, ty, tr)) trees.push_back({ tx, ty, tr, 'h' }); } }
	}
	// woods where the noise is high, a tree here and there elsewhere, and trees along a shore where the land isn't dry
	constexpr double step = 115; double wood = .56 + (.5 - moist) * .34, lone = moist < .22 ? .004 : moist < .42 ? .012 : moist > .7 ? .05 : .025; auto shores = W.lakes_near(B, 300); std::erase_if(shores, [](Lake *q) { return q->dry; }); auto banks = W.rivers_near(B, 300);
	for (double gx = B.x + step / 2; gx < B.x + B.w; gx += step) for (double gy = B.y + step / 2; gy < B.y + B.h; gy += step) {
		double x = gx + (rand() - .5) * step * .9, y = gy + (rand() - .5) * step * .9, f = W.vnz(x / 5200, y / 5200, W.sn ^ 0x55) * .7 + W.vnz(x / 1500, y / 1500, W.sn ^ 0x66) * .3, p = f > wood ? (f - wood) * 2.6 : lone; if (moist > .32) { bool by = false; for (auto *q : shores) by = by || abs(hypot(q->x - x, q->y - y) - q->R * .85) < q->R * .25; for (auto *R : banks) by = by || W.by_river(*R, x, y, 160); if (by) p = max(p, .22); }
		if (rand() > p) continue; double r = 8 + rand() * 9; if (!in_rect(x, y, B, -r) || town(x, y, 40) || !quiet(x, y, 110 + r) || !crown(x, y, r, 10, 8) || lot_at(x, y, 4) || wet(x, y, r + 6)) continue; trees.push_back({ x, y, r, 'w' });
	}
	regrid(); mouths(); dirt_tracks();
	if (rand() < .14 && !roads.empty()) for (int t = 0; t < 40; t++) { Street2 &r = *roads[ifloor(rand() * roads.size())]; if (r.kind == Way::interstate || r.kind == Way::ramp) continue; double s0 = rand() * r.len; On p = on(r, s0); double side = rand() < .5 ? 1 : -1, len = 110 + rand() * 40, wid = 42, height = 34 + rand() * 22, off = r.half + 60 + wid / 2 + rand() * 40, x = p.x - p.ty * side * off, y = p.y + p.tx * side * off; bool no = town(x, y, 200); for (auto &l : lots) no = no || in_rect(x, y, l->R, 90); if (no || on_lane(x, y, len) || wet(x, y, len)) continue; if (add_ramp(x, y, atan2(p.ty, p.tx) + (rand() < .5 ? 0 : PI), len, wid, height)) break; }
	std::erase_if(trees, [&](auto &t) { for (auto &r : ramps) if (on_wedge(r, t.x, t.y, 22)) return true; return false; }); wires(); rail([&](double x, double y) { return !town(x, y, 0); });
	static const Cols JUMP = { "LEAP", "JUMP", "DROP", "HOP", "KICKER", "LAUNCH" }; Draw nr{ W.seed_of(num, 0x7a11ce) }; std::set<string> used; for (auto &r : ramps) r.name = name(nr, used, JUMP); regrid(); shapes();
}
}
