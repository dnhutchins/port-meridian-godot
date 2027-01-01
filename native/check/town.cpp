// Compares the C++ towns with what town.mjs wrote: check-town <seed> <file>. Ends with 1 when anything differs by more than a millionth.
#include <cstdio>
#include "../cpp/src/town.h"
using namespace pm;
static std::vector<double> want; static size_t at = 0; static long same = 0, off = 0, bad = 0; static double worst = 0;
static void is(const char *what, size_t i, double v) { double w = at < want.size() ? want[at] : NAN; at++; if (v == w) { same++; return; } double d = std::abs(v - w) / std::max(1., std::abs(w)); if (!(d <= 1e-6)) { if (bad++ < 14) printf("  WRONG %s %zu: %.12g, the game has %.12g\n", what, i, v, w); } else { off++; worst = std::max(worst, d); } }
static double word(const std::string &s) { long h = 7; for (unsigned char c : s) h = (h * 31 + c) % 1000003; return h; }
int main(int, char **v) {
	FILE *f = fopen(v[2], "rb"); fseek(f, 0, SEEK_END); want.resize(ftell(f) / 8); rewind(f); if (fread(want.data(), 8, want.size(), f) != want.size()) return 2; fclose(f); Skeleton W(v[1]); W.height(0, 0);
	for (int n = (int)want[at++]; n-- && !bad;) {
		int i = (int)want[at++], j = (int)want[at++]; at++; Settlement *S = W.settlement(i, j); Town T(W, S); T.make(); double ms = 0; for (auto &t : T.times) ms += t.second; auto sum = [](auto &l, auto f) { double t = 0; for (auto &p : l) t += f(p); return t; };
#define ALL(list, ...) is("how many " #list, 0, T.list.size()); { size_t k = 0; for (auto &o : T.list) { for (double x : __VA_ARGS__) is(#list, k, x); k++; } }
		ALL(roads, { (double)o->pts.size(), o->width, o->len, sum(o->pts, [](Pt p) { return p.x; }), sum(o->pts, [](Pt p) { return p.y; }), (double)o->junctions.size(), (double)o->overs.size(), (double)o->tunnels.size(), sum(o->z, [](double z) { return z; }), (double)o->piers.size() }) if (bad) break; ALL(districts, { o.x, o.y, word(o.type), word(o.name) }) ALL(mechanics, { o.pad.x, o.pad.y, o.bld.x, o.bld.y }) ALL(ramps, { o.x, o.y, o.h, o.len, o.height })
		ALL(lots, { word(o->k), o->R.x, o->R.y, o->R.w, o->R.h, (double)o->stalls.size(), (double)o->items, (double)o->props, (double)o->wrecks }) ALL(buildings, { o->x, o->y, o->w, o->h, o->base, o->top, (double)o->levels, (double)o->front, word(o->kind), word(o->model), word(o->color), word(o->shape), (double)o->wings.size(), sum(o->wings, [](auto &w) { return w.x + 2 * w.y + 3 * w.w + 4 * w.h + 5 * w.z0 + 6 * w.top + (w.cut[0] + 2 * w.cut[1] + 3 * w.cut[2] + 4 * w.cut[3]) + w.ridge + 2 * w.into; }) }) ALL(trees, { o.x, o.y, o.r }) ALL(lamps, { o.x, o.y, o.dx, o.dy }) ALL(parked, { word(o.type), o.x, o.y, o.a, word(o.color) })
		printf("C++: %s, %zu streets, %zu buildings, %zu lots, %zu trees, %zu lamps, %zu parked: %.0f ms (", S->name.c_str(), T.roads.size(), T.buildings.size(), T.lots.size(), T.trees.size(), T.lamps.size(), T.parked.size(), ms); for (auto &t : T.times) if (t.second >= 1) printf("%s %.0f; ", t.first, t.second); printf(")\n");
	}
	printf("%s: %ld numbers the same to the last bit, %ld by a hair (at most %.1g), %ld wrong\n", v[1], same, off, worst, bad); return bad ? 1 : 0;
}
