// Compares the C++ land with the numbers land.mjs wrote: check-land <seed> <file>. Ends with 1 when anything differs by more than a millionth.
#include <chrono>
#include <cstdio>
#include "../cpp/src/skeleton.h"
using namespace pm;
static std::vector<double> want; static size_t at = 0; static long same = 0, off = 0, bad = 0; static double worst = 0;
static void is(const char *what, double v) { double w = at < want.size() ? want[at] : NAN; at++; if (v == w) { same++; return; } double d = std::abs(v - w) / std::max(1., std::abs(w)); if (!(d <= 1e-6)) { if (bad++ < 12) printf("  WRONG %s: %.12g, the game has %.12g\n", what, v, w); } else { off++; worst = std::max(worst, d); } }
static double word(const std::string &s) { long h = 7; for (size_t i = 0; i < s.size(); i++) { if ((unsigned char)s[i] == 0xe2) { h = (h * 31 + '-') % 1000003; i += 2; } else h = (h * 31 + s[i]) % 1000003; } return h; }
static double ms(auto t) { return std::chrono::duration<double, std::milli>(std::chrono::steady_clock::now() - t).count(); }
int main(int, char **v) {
	FILE *f = fopen(v[2], "rb"); fseek(f, 0, SEEK_END); want.resize(ftell(f) / 8); rewind(f); if (fread(want.data(), 8, want.size(), f) != want.size()) return 2; fclose(f);
	auto now = [] { return std::chrono::steady_clock::now(); }; auto t0 = now(); Skeleton W(v[1]); Box R{ -75000, -75000, 150000, 150000 }; W.height(0, 0);
	auto towns = W.settlements_near(R); is("towns", towns.size()); for (auto *S : towns) { double w[] = { word(S->name), S->cx, S->cy, S->base, S->outer, S->box.x, S->box.y, S->box.w, S->box.h, S->air ? S->air->W : 0, S->air ? S->air->H : 0, S->gE.x, S->gE.y, W.town_inset(S, S->cx + 3000, S->cy - 2000), S->air ? (double)S->air->bld.size() : 0 }; for (double x : w) is(S->name.c_str(), x); }
	auto sum = [](auto &l, auto f) { double t = 0; for (auto &p : l) t += f(p); return t; }; auto one = [](double x) { return x; };
	auto roads = W.highways_near(R); is("roads", roads.size()); for (auto *H : roads) { auto &P = H->pts(); double w[] = { word(H->name), (double)P.size(), sum(P, [](Pt p) { return p.x; }), sum(P, [](Pt p) { return p.y; }), H->box.x, H->box.y }; for (double x : w) is(H->key.c_str(), x); }
	auto lakes = W.lakes_near(R); is("lakes", lakes.size()); for (auto *L : lakes) for (double x : { L->x, L->y, L->R, L->L }) is("a lake", x); auto rivers = W.rivers_near(R); is("rivers", rivers.size()); for (auto *Q : rivers) for (double x : { (double)Q->pts.size(), sum(Q->wl, one), sum(Q->w, one) }) is("a river", x);
	auto rails = W.rails_near(R); is("railways", rails.size()); for (auto *L : rails) for (double x : { word(L->name), (double)L->path->pts.size(), sum(L->path->pts, [](Pt p) { return p.x; }), sum(L->z, one), sum(L->mode, [](uint8_t m) { return (double)m; }), sum(L->gw, [](float g) { return (double)g; }), (double)L->bridges, (double)L->flyovers }) is(L->name.c_str(), x);
	double made = ms(t0); int N = (int)want[at]; is("places", N); auto t = now(); std::vector<double> z(N); for (int i = 0; i < N; i++) z[i] = W.height(want[at + i * 4], want[at + i * 4 + 1]); double took = ms(t); for (int i = 0; i < N; i++) { at += 2; is("height", z[i]); is("water", W.water(want[at - 3], want[at - 2]).z); }
	t = now(); double q = 0; for (int j = 0; j < 400; j++) for (int i = 0; i < 400; i++) q += W.height(i * 10 + 3, j * 10 + 3); printf("C++: %zu towns, %zu roads, %zu lakes, %zu rivers, %zu railways made in %.0f ms; %d places %.0f ms; 400 by 400 in town %.0f ms (%.6f)\n%s: %ld numbers the same to the last bit, %ld by a hair (at most %.1g), %ld wrong\n", towns.size(), roads.size(), lakes.size(), rivers.size(), rails.size(), made, N, took, ms(t), q / 160000, v[1], same, off, worst, bad); return bad ? 1 : 0;
}
