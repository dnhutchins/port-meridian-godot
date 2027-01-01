// Compares what the C++ says is at a place with what surface.mjs wrote: check-surface <seed> <file>. Ends with 1 when anything differs by more than a millionth.
#include <chrono>
#include <cstdio>
#include "../cpp/src/surface.h"
using namespace pm;
static std::vector<double> want; static size_t at = 0; static long same = 0, off = 0, bad = 0; static double worst = 0, X, Y, Z;
static void is(const char *what, double v) { double w = want[at++]; if (v == w) { same++; return; } double d = std::abs(v - w) / std::max(1., std::abs(w)); if (d <= 1e-6) { off++; worst = std::max(worst, d); } else if (bad++ < 25) printf("  WRONG %s at %.2f, %.2f, %.2f: %.9g, the game has %.9g\n", what, X, Y, Z, v, w); }
int main(int, char **v) {
	FILE *f = fopen(v[2], "rb"); fseek(f, 0, SEEK_END); want.resize(ftell(f) / 8); rewind(f); if (fread(want.data(), 8, want.size(), f) != want.size()) return 2; fclose(f); Surface S(v[1]); double ms = 0, way_ms = 0; long asked = 0, joins = 0, routes = 0, found = 0; if (v[3]) Surface::limit = atol(v[3]) << 20; auto now = [] { return std::chrono::steady_clock::now(); }; static const char *WHAT[] = { "ground", "surface", "ceiling", "roof", "escalator", "a wall", "a wall (a car)", "a parapet" };
	for (int n = (int)want[at++]; n--;) {
		double cx = want[at++], cy = want[at++], R = want[at++]; int m = (int)want[at++]; S.drop(cx, cy, R + 3000); S.load(cx, cy, R); auto t0 = now(); while (m--) {
			X = want[at++]; Y = want[at++]; Z = NAN; is("the street", S.street(X, Y)); is("the ground", S.ground(X, Y)); is("what lies on the land", S.offset(X, Y)); double t = S.roof_top(X, Y); is("the top of a roof", t > -1e9 ? t : -1); auto *r = S.ramp(X, Y); is("a ramp", r ? r->x + r->y : 0); auto *w = S.wall(X, Y, 30, S.height(X, Y) + 40); is("a wall for an aircraft", w ? w->id : -1); is("a building in the way", S.hit(X, Y) ? 1 : 0); int c = 0; double sum = 0; S.fences(X, Y, 40, [&](const FenceBit &g) { c++; sum += g.x0 + 2 * g.y0 + 3 * g.x1 + 4 * g.y1 + 5 * g.side + g.len; }); is("fences", c); is("where the fences are", sum);
			for (int k = (int)want[at++]; k--;) { double z = want[at++]; Z = z; auto P = S.stand(X, Y, z); double h = std::isnan(z) ? -1e4 : z, a[] = { P.g, P.surf, P.ceil < 1e9 ? P.ceil : -1, P.roof ? (double)P.roof->id : -1, P.conv, (double)S.solid(X, Y, 9, 5, h), (double)S.solid(X, Y, 24, 10, h, 2, true), (double)S.rail(X, Y, 8, h) }; for (int q = 0; q < 8; q++) is(WHAT[q], a[q]); asked++; }
		} ms += std::chrono::duration<double, std::milli>(now() - t0).count();
		// the roads of all pieces as one network, and some ways through it
		X = cx; Y = cy; Z = 0; auto &N = S.roads(); is("how many roads", N.size()); for (size_t k = 0; k < N.size() && bad < 25; k++) { X = k; is("a road's length", N[k].r ? N[k].r->len : -1); is("how many joins a road has", N[k].joins.size()); for (auto &j : N[k].joins) { is("where a road joins", j.s); is("which road it joins", j.to); is("where on that road", j.ts); is("if it ends there", j.end); is("the gap between", j.gap); joins++; } } if (bad) break; auto t1 = now();
		for (int k = (int)want[at++]; k--;) { double a = want[at++], b = want[at++], c = want[at++], d = want[at++]; X = a; Y = b; auto p = S.near_road(a, b), q = S.near_road(c, d); is("the road a route starts on", p.road); is("the road a route ends on", q.road); auto w = S.route(p.road, p.s, q.road, q.s); is("what a route costs", w ? w->cost : -1); is("how many roads it takes", w ? w->legs.size() : 0); if (w) for (auto &g : w->legs) { is("a road of a route", g.road); is("where it gets on", g.s0); is("where it leaves", g.s1); } routes++; found += !!w; } way_ms += std::chrono::duration<double, std::milli>(now() - t1).count(); if (bad) break;
	}
	printf("C++: %ld questions: %.0f ms; %ld joins; %ld routes, %ld of them possible: %.0f ms\n%s: %ld numbers the same to the last bit, %ld by a hair (at most %.1g), %ld wrong\n", asked, ms, joins, routes, found, way_ms, v[1], same, off, worst, bad); return bad ? 1 : 0;
}
