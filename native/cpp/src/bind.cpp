// What GDScript sees of the C++: one class, PmWorld. Places are the game's own units (10 cm), x east and y south; what is to be drawn comes in
// metres round a middle that the caller names, with y up, as Godot has it. One PmWorld belongs to one thread.
#include <functional>
#include <godot_cpp/classes/ref_counted.hpp>
#include <godot_cpp/core/class_db.hpp>
#include <godot_cpp/godot.hpp>
#include <godot_cpp/variant/utility_functions.hpp>
#include "skeleton.h"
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
		ClassDB::bind_method(D_METHOD("ground", "x", "y", "size", "cells", "ox", "oy"), &PmWorld::ground); ClassDB::bind_method(D_METHOD("lines", "x", "y", "size", "ox", "oy"), &PmWorld::lines); ClassDB::bind_method(D_METHOD("water", "x", "y", "size", "cells", "ox", "oy"), &PmWorld::water);
	}
public:
	void start(const String &name) { W = std::make_unique<pm::Skeleton>(name.utf8().get_data()); }
	double height(double x, double y) { return W->height(x, y); }
	PackedFloat64Array heights(const PackedFloat64Array &p) { PackedFloat64Array o; o.resize(p.size() / 2); for (int64_t i = 0; i < o.size(); i++) o.set(i, W->height(p[i * 2], p[i * 2 + 1])); return o; }
	Array towns(const PackedFloat64Array &b) { Array out; static const char *K[] = { "city", "town", "airfield", "village" }; for (auto *S : W->settlements_near({ b[0], b[1], b[2], b[3] })) { Dictionary d; d["name"] = text(S->name); d["kind"] = K[(int)S->kind]; d["x"] = S->cx; d["y"] = S->cy; d["base"] = S->base; out.push_back(d); } return out; }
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
	PackedVector3Array water(double x, double y, double size, int n, double ox, double oy) {
		PackedVector3Array v; double st = size / n; pm::Box B{ x, y, size, size }; if (W->lakes_near(B, 100).empty() && W->rivers_near(B, 100).empty()) return v; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { double a = x + i * st, b = y + j * st; auto q = W->water(a + st / 2, b + st / 2, st); if (!q.kind || q.kind == 3) continue; Vector3 p = place(a, b, q.z, ox, oy), r = place(a + st, b, q.z, ox, oy), s = place(a, b + st, q.z, ox, oy), t = place(a + st, b + st, q.z, ox, oy); for (Vector3 k : { p, r, s, r, t, s }) v.push_back(k); } return v;
	}
};
static void begin(ModuleInitializationLevel l) { if (l == MODULE_INITIALIZATION_LEVEL_SCENE) GDREGISTER_CLASS(PmWorld); }
static void end(ModuleInitializationLevel) {}
extern "C" GDExtensionBool GDE_EXPORT pm_start(GDExtensionInterfaceGetProcAddress a, GDExtensionClassLibraryPtr l, GDExtensionInitialization *i) { GDExtensionBinding::InitObject o(a, l, i); o.register_initializer(begin); o.register_terminator(end); o.set_minimum_library_initialization_level(MODULE_INITIALIZATION_LEVEL_SCENE); return o.init(); }
