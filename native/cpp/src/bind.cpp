// What GDScript sees of the C++: one class, PmWorld. Places are the game's own units (10 cm), x east and y south; what is to be drawn comes in
// metres round a middle that the caller names, with y up, as Godot has it. One PmWorld belongs to one thread.
#include <functional>
#include <godot_cpp/classes/ref_counted.hpp>
#include <godot_cpp/core/class_db.hpp>
#include <godot_cpp/godot.hpp>
#include <godot_cpp/variant/utility_functions.hpp>
#include "town.h"
using namespace godot;
class PmWorld : public RefCounted {
	GDCLASS(PmWorld, RefCounted)
	std::unique_ptr<pm::Skeleton> W;
	static String text(const std::string &s) { return String::utf8(s.c_str()); }
	static Vector3 place(double x, double y, double z, double ox, double oy) { return Vector3((float)((x - ox) * .1), (float)(z * .1), (float)((y - oy) * .1)); }
	void ribbon(const std::vector<pm::Pt> &P, const std::function<double(int)> &z, double half, Color c, const pm::Box &B, double ox, double oy, PackedVector3Array &v, PackedColorArray &col) {
		int n = (int)P.size(); auto edge = [&](int k, double s) { pm::Pt a = P[std::max(0, k - 1)], b = P[std::min(n - 1, k + 1)]; double l = js::hypot(b.x - a.x, b.y - a.y); if (!l) l = 1; return place(P[k].x - (b.y - a.y) / l * s, P[k].y + (b.x - a.x) / l * s, z(k), ox, oy); };
		for (int k = 0; k + 1 < n; k++) { if (!pm::in_rect(P[k].x, P[k].y, B)) continue; Vector3 a = edge(k, -half), b = edge(k, half), d = edge(k + 1, -half), e = edge(k + 1, half); for (Vector3 q : { a, d, b, b, d, e }) { v.push_back(q); col.push_back(c); } }
	}
protected:
	static void _bind_methods() {
		ClassDB::bind_method(D_METHOD("start", "name"), &PmWorld::start); ClassDB::bind_method(D_METHOD("height", "x", "y"), &PmWorld::height); ClassDB::bind_method(D_METHOD("heights", "places"), &PmWorld::heights); ClassDB::bind_method(D_METHOD("towns", "box"), &PmWorld::towns);
		ClassDB::bind_method(D_METHOD("town", "i", "j", "ox", "oy"), &PmWorld::town); ClassDB::bind_method(D_METHOD("ground", "x", "y", "size", "cells", "ox", "oy"), &PmWorld::ground); ClassDB::bind_method(D_METHOD("lines", "x", "y", "size", "ox", "oy"), &PmWorld::lines); ClassDB::bind_method(D_METHOD("water", "x", "y", "size", "cells", "ox", "oy"), &PmWorld::water);
	}
public:
	void start(const String &name) { W = std::make_unique<pm::Skeleton>(name.utf8().get_data()); }
	double height(double x, double y) { return W->height(x, y); }
	PackedFloat64Array heights(const PackedFloat64Array &p) { PackedFloat64Array o; o.resize(p.size() / 2); for (int64_t i = 0; i < o.size(); i++) o.set(i, W->height(p[i * 2], p[i * 2 + 1])); return o; }
	Array towns(const PackedFloat64Array &b) { Array out; static const char *K[] = { "city", "town", "airfield", "village" }; for (auto *S : W->settlements_near({ b[0], b[1], b[2], b[3] })) { Dictionary d; d["name"] = text(S->name); d["kind"] = K[(int)S->kind]; d["x"] = S->cx; d["y"] = S->cy; d["base"] = S->base; d["i"] = S->i; d["j"] = S->j; d["metro"] = S->metro != nullptr; out.push_back(d); } return out; }
	// a square of ground: [places, directions, colours, numbers], with a skirt round it that hides the joint to a coarser neighbour
	Array ground(double x, double y, double size, int n, double ox, double oy) {
		int N = n + 3; double st = size / n; std::vector<double> h((size_t)N * N); for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) h[j * N + i] = W->height(x + (i - 1) * st, y + (j - 1) * st);
		PackedVector3Array v, d; PackedColorArray c; PackedInt32Array ix; int M = n + 1; auto H = [&](int i, int j) { return h[(j + 1) * N + i + 1]; };
		auto towns = W->settlements_near({ x, y, size, size }, 0); auto add = [&](int i, int j, double down) {
			double px = x + i * st, py = y + j * st, z = H(i, j); Vector3 up = Vector3((float)(H(i - 1, j) - H(i + 1, j)), (float)(2 * st), (float)(H(i, j - 1) - H(i, j + 1))).normalized(); v.push_back(place(px, py, z - down, ox, oy)); d.push_back(up); double m = W->moisture(px, py), b = js::hash3((int64_t)px, (int64_t)py, 5);
			Color k = Color(.46f, .41f, .27f).lerp(Color(.20f, .29f, .13f), (float)js::smooth01((m - .15) / .5)); k = k.lerp(Color(.36f, .34f, .31f), (float)js::smooth01((.93 - up.y) / .15)); for (auto *S : towns) { double t = W->town_inset(S, px, py); if (t > 0) k = k.lerp(Color(.33f, .34f, .30f), (float)(.7 * js::smooth01(t / 800))); } c.push_back(k * (float)(.94 + .12 * b)); };
		for (int j = 0; j < M; j++) for (int i = 0; i < M; i++) add(i, j, 0); auto q = [&](int a, int b, int e, int f) { for (int k : { a, b, e, b, f, e }) ix.push_back(k); }; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) q(j * M + i, j * M + i + 1, j * M + M + i, j * M + M + i + 1);
		double skirt = st * .6; auto side = [&](int i0, int j0, int di, int dj, bool turn) { int s = (int)v.size(); for (int k = 0; k < M; k++) add(i0 + di * k, j0 + dj * k, skirt); for (int k = 0; k < n; k++) { int a = (j0 + dj * k) * M + i0 + di * k, b = (j0 + dj * (k + 1)) * M + i0 + di * (k + 1); if (turn) q(s + k, s + k + 1, a, b); else q(a, b, s + k, s + k + 1); } }; side(0, 0, 1, 0, true); side(0, n, 1, 0, false); side(0, 0, 0, 1, false); side(n, 0, 0, 1, true);
		Array out; out.push_back(v); out.push_back(d); out.push_back(c); out.push_back(ix); return out;
	}
	// roads and railways of a square, as ribbons: [places, colours]. A town's own streets belong to the next part of the proof
	Array lines(double x, double y, double size, double ox, double oy) {
		PackedVector3Array v; PackedColorArray c; pm::Box B{ x, y, size, size }; for (auto *H : W->highways_near(B)) { W->grade(H); auto &pr = H->prof; auto z = [&](int k) { return pr[k] + 2.5; }; if (H->kind == pm::RoadKind::interstate) { for (double s : { -1., 1. }) { std::vector<pm::Pt> P; auto &q = H->pts(); int n = (int)q.size(); for (int k = 0; k < n; k++) { pm::Pt a = q[std::max(0, k - 1)], b = q[std::min(n - 1, k + 1)]; double l = js::hypot(b.x - a.x, b.y - a.y); P.push_back({ q[k].x - (b.y - a.y) / l * 120 * s, q[k].y + (b.x - a.x) / l * 120 * s }); } ribbon(P, z, 65, Color(.17f, .17f, .18f), B, ox, oy, v, c); } } else ribbon(H->pts(), z, H->width / 2, H->kind == pm::RoadKind::lane ? Color(.27f, .25f, .22f) : Color(.19f, .19f, .2f), B, ox, oy, v, c); }
		for (auto *L : W->rails_near(B)) ribbon(L->path->pts, [&](int k) { return L->mode[k] == 2 ? L->z[k] - 400 : L->z[k]; }, 62, Color(.5f, .49f, .46f), B, ox, oy, v, c); Array out; out.push_back(v); out.push_back(c); return out;
	}
	// a whole town: { name, streets: [places, colours], lots: the same, houses: [places, directions, colours, wall measures], trees: x y z size, ms }
	Dictionary town(int64_t i, int64_t j, double ox, double oy) {
		Dictionary out; pm::Settlement *S = W->settlement(i, j); if (S->metro) return out; pm::Town T(*W, S); T.make(); double ms = 0; for (auto &t : T.times) ms += t.second; out["name"] = text(S->name); out["ms"] = ms; out["count"] = (int64_t)T.buildings.size(); auto G = [&](double x, double y) { return W->height(x, y); };
		auto hex = [](const std::string &c) { if (c.size() == 7) return Color::html(String(c.c_str())); int r = 150, g = 150, b = 150; sscanf(c.c_str(), "rgba(%d,%d,%d", &r, &g, &b); return Color(r / 255.f, g / 255.f, b / 255.f); };
		PackedVector3Array v, lv; PackedColorArray c, lc; auto quad = [](PackedVector3Array &v, PackedColorArray &c, Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color k) { for (Vector3 q : { a, d, b, b, d, e }) { v.push_back(q); c.push_back(k); } };
		for (auto &r : T.roads) {
			if (r->foreign) continue; int n = std::max(1, (int)(r->len / 30)); Vector3 A[4], P[4]; Color tar = r->kind == pm::Way::local ? Color(.215f, .215f, .22f) : Color(.185f, .185f, .195f), walk(.46f, .455f, .44f);
			for (int k = 0; k <= n; k++) { double s = r->len * k / n; auto &cu = r->cum; int lo = 0, hi = (int)cu.size() - 1; while (hi - lo > 1) { int m = (lo + hi) / 2; if (cu[m] <= s) lo = m; else hi = m; } pm::Pt a = r->pts[lo], b = r->pts[hi]; double l = cu[hi] - cu[lo]; if (!l) l = 1; double t = (s - cu[lo]) / l, x = a.x + (b.x - a.x) * t, y = a.y + (b.y - a.y) * t, nx = -(b.y - a.y) / l, ny = (b.x - a.x) / l, up = -1e9; for (auto &F : r->overs) if (s > F.s0 && s < F.s1) { double u = (s - F.s0) / (F.s1 - F.s0) * (F.pts.size() - 1); int q = std::min((int)u, (int)F.pts.size() - 2); up = F.pts[q][5] + (F.pts[q + 1][5] - F.pts[q][5]) * (u - q); }
				double w[4] = { -r->half - 22, -r->half, r->half, r->half + 22 }; for (int q = 0; q < 4; q++) { double px = x + nx * w[q], py = y + ny * w[q], z = G(px, py); A[q] = place(px, py, (q == 1 || q == 2) && up > -1e8 ? up : z + (q == 1 || q == 2 ? 3 : 3.4), ox, oy); } if (k) { quad(lv, lc, P[0], P[1], A[0], A[1], walk); quad(v, c, P[1], P[2], A[1], A[2], tar); quad(lv, lc, P[2], P[3], A[2], A[3], walk); } for (int q = 0; q < 4; q++) P[q] = A[q]; }
		}
		for (auto &l : T.lots) { auto &k = l->k; Color q = k == "parking" || k == "forecourt" || k == "drive" ? Color(.27f, .27f, .275f) : k == "garden" || k == "green" || k == "pitch" || k == "cemetery" || k == "allotment" ? Color(.24f, .33f, .16f) : k == "court" || k == "playground" ? Color(.42f, .3f, .24f) : Color(.37f, .35f, .31f); auto &R = l->R; int nx = std::max(1, (int)(R.w / 80)), ny = std::max(1, (int)(R.h / 80)); for (int a = 0; a < nx; a++) for (int b = 0; b < ny; b++) { auto at = [&](int i, int j) { double x = R.x + R.w * i / nx, y = R.y + R.h * j / ny; return place(x, y, G(x, y) + 2, ox, oy); }; quad(lv, lc, at(a, b), at(a + 1, b), at(a, b + 1), at(a + 1, b + 1), q); } }
		PackedVector3Array hv, hn; PackedColorArray hc; PackedVector2Array hu; for (auto &b : T.buildings) {
			double foot = std::min(std::min(G(b->x, b->y), G(b->x + b->w, b->y)), std::min(G(b->x + b->w, b->y + b->h), G(b->x, b->y + b->h))) - 4, x0 = b->x, y0 = b->y, x1 = b->x + b->w, y1 = b->y + b->h; Color wall = hex(b->color), roof = wall * .78f; roof.a = 1; bool win = b->model.empty() && b->levels > 0 && b->kind != "garage" && b->kind != "warehouse"; wall.a = win ? 1 : .5f; roof.a = 0;
			struct Side { double ax, ay, bx, by; Vector3 n; }; for (Side q : { Side{ x0, y0, x1, y0, Vector3(0, 0, -1) }, Side{ x1, y0, x1, y1, Vector3(1, 0, 0) }, Side{ x1, y1, x0, y1, Vector3(0, 0, 1) }, Side{ x0, y1, x0, y0, Vector3(-1, 0, 0) } }) { float L = (float)((std::abs(q.bx - q.ax) + std::abs(q.by - q.ay)) * .1), lo = (float)((foot - b->base) * .1), hi = (float)((b->top - b->base) * .1); Vector3 p[4] = { place(q.ax, q.ay, foot, ox, oy), place(q.bx, q.by, foot, ox, oy), place(q.ax, q.ay, b->top, ox, oy), place(q.bx, q.by, b->top, ox, oy) }; Vector2 u[4] = { { 0, lo }, { L, lo }, { 0, hi }, { L, hi } }; for (int k : { 0, 1, 2, 1, 3, 2 }) { hv.push_back(p[k]); hn.push_back(q.n); hc.push_back(wall); hu.push_back(u[k]); } }
			Vector3 p[4] = { place(x0, y0, b->top, ox, oy), place(x1, y0, b->top, ox, oy), place(x0, y1, b->top, ox, oy), place(x1, y1, b->top, ox, oy) }; for (int k : { 0, 1, 2, 1, 3, 2 }) { hv.push_back(p[k]); hn.push_back(Vector3(0, 1, 0)); hc.push_back(roof); hu.push_back(Vector2()); } }
		PackedFloat32Array tr; for (auto &t : T.trees) { Vector3 p = place(t.x, t.y, G(t.x, t.y), ox, oy); for (float q : { p.x, p.y, p.z, (float)(t.r * .1) }) tr.push_back(q); }
		out["streets"] = Array::make(v, c); out["lots"] = Array::make(lv, lc); out["houses"] = Array::make(hv, hn, hc, hu); out["trees"] = tr; return out;
	}
	PackedVector3Array water(double x, double y, double size, int n, double ox, double oy) {
		PackedVector3Array v; double st = size / n; pm::Box B{ x, y, size, size }; if (W->lakes_near(B, 100).empty() && W->rivers_near(B, 100).empty()) return v; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { double a = x + i * st, b = y + j * st; auto q = W->water(a + st / 2, b + st / 2, st); if (!q.kind || q.kind == 3) continue; Vector3 p = place(a, b, q.z, ox, oy), r = place(a + st, b, q.z, ox, oy), s = place(a, b + st, q.z, ox, oy), t = place(a + st, b + st, q.z, ox, oy); for (Vector3 k : { p, r, s, r, t, s }) v.push_back(k); } return v;
	}
};
static void begin(ModuleInitializationLevel l) { if (l == MODULE_INITIALIZATION_LEVEL_SCENE) GDREGISTER_CLASS(PmWorld); }
static void end(ModuleInitializationLevel) {}
extern "C" GDExtensionBool GDE_EXPORT pm_start(GDExtensionInterfaceGetProcAddress a, GDExtensionClassLibraryPtr l, GDExtensionInitialization *i) { GDExtensionBinding::InitObject o(a, l, i); o.register_initializer(begin); o.register_terminator(end); o.set_minimum_library_initialization_level(MODULE_INITIALIZATION_LEVEL_SCENE); return o.init(); }
