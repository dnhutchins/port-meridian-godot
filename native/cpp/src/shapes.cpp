// What a building's plot is filled with (shapes.js): an L, a U, a ring round a courtyard, a tower on a base, a stepped top, a house with a cross wing.
// Worked out from the building and its place alone, once the town is done; nothing else in it depends on them.
#include "town.h"
namespace pm {
using std::string, std::vector; using js::max, js::min, js::abs, js::ifloor, js::hash3, js::iround;
struct Ask { int si; std::array<bool, 4> keep; bool pitched, flats, docks; double floor; std::function<bool(int)> open; };
static string plan(Building &b, const Ask &f, const std::function<double(int)> &h) {
	constexpr double LEAST = 58; int si = f.si; double fl = f.floor, L = si < 2 ? b.w : b.h, D = si < 2 ? b.h : b.w, base = b.base, H = b.top - base; int n = (int)ifloor(H / fl + .05), lo = si < 2 ? 2 : 0, hi = lo + 1, back = si ^ 1; vector<Wing> &W = b.wings; auto keep = [&](int i) { return f.keep[i]; };
	auto make = [&](double a0, double a1, double o0, double o1, double top, double z0) { double lx = a1 - a0, d = o1 - o0; return si == 0 ? Wing{ b.x + a0, b.y + o0, lx, d, z0, top } : si == 1 ? Wing{ b.x + a0, b.y + b.h - o1, lx, d, z0, top } : si == 2 ? Wing{ b.x + o0, b.y + a0, d, lx, z0, top } : Wing{ b.x + b.w - o1, b.y + a0, d, lx, z0, top }; };
	auto wing = [&](double a0, double a1, double o0, double o1, double top, double z0) -> Wing & { W.push_back(make(a0, a1, o0, o1, top, z0)); return W.back(); }; auto full = [&](double a0, double a1, double o0, double o1) -> Wing & { return wing(a0, a1, o0, o1, b.top, base); }; auto low = [&](double a0, double a1, double o0, double o1, double top) -> Wing & { return wing(a0, a1, o0, o1, top, base); }; auto less = [&](int k) { return base + max(fl, (n - k) * fl); }; auto at = [&](int k, double p, double q) { return p + h(k) * (q - p); }; auto cut4 = [](Wing &w, double c) { for (double &q : w.cut) q = c; };
	if (f.pitched) {
		int rx = b.is & RIDGE_X ? 1 : b.is & RIDGE_Y ? 0 : -1; if ((b.is & TERRACE) || (rx >= 0 && rx != (si < 2)) || min(L, D) < 84 || h(1) > .72) return ""; int ax = si < 2; double a = max(38, L * at(2, .4, .52)); bool left = h(3) < .5; double a0 = left ? 0 : L - a, a1 = left ? a : L, top = n >= 2 && h(4) < .4 ? base + fl : b.top;
		if (h(5) < .5) { double o = min(D * at(6, .22, .32), D - 52); if (o >= 16 && L - a >= 44) { full(0, L, o, D).ridge = ax; auto &w = low(a0, a1, 0, o, top); w.ridge = !ax; w.into = back; return "front wing"; } } double o = D * at(6, .56, .68); full(0, L, 0, o).ridge = ax; auto &w = low(a0, a1, o, D, top); w.ridge = !ax; w.into = si; return "back wing";
	}
	if (b.kind == "tower") {
		double m = min(L, D), r = h(1); auto F = [&](double k) { return base + js::round(k) * fl; };
		if (r < .3) { double p = F(at(2, 2.6, 5.4)), i = m * at(3, .1, .2), j = m * at(4, .08, .2), s = m * .07, mid = F(n * at(5, .6, .8)); low(0, L, 0, D, p); if (n > 15 && h(6) < .5) { wing(i, L - i, j, D - j, mid, p); wing(i + s, L - i - s, j + s, D - j - s, b.top, mid); } else { auto &w = wing(i, L - i, j, D - j, b.top, p); if (h(7) < .3) cut4(w, m * .13); } return "base"; }
		if (r < .58) { double z1 = F(n * at(2, .36, .5)), z2 = F(n * at(3, .64, .78)), i = m * at(4, .06, .1), j = i + m * at(5, .06, .1); low(0, L, 0, D, z1); wing(i, L - i, i, D - i, z2, z1); wing(j, L - j, j, D - j, b.top, z2); return "steps"; }
		if (r < .73) { double a = L * at(2, .42, .58), t = F(n * at(3, .62, .84)), i = D * at(4, 0, .12); bool l = h(5) < .5; double p = F(at(6, 2, 4)); low(0, L, 0, D, p); if (l) { wing(0, a, i, D - i, t, p); wing(a, L, 0, D, b.top, p); } else { wing(0, a, 0, D, b.top, p); wing(a, L, i, D - i, t, p); } return "pair"; }
		if (r < .88) { cut4(full(0, L, 0, D), m * at(2, .13, .2)); return "cut"; } double z = F(js::round(n * .68)), i = m * .13; low(0, L, 0, D, z); wing(i, L - i, i, D - i, b.top, z); return "step";
	}
	if (min(L, D) < 118) return "";
	if (b.kind == "warehouse") {
		if (min(L, D) < 130 || H < 60) return ""; double r = h(1), t = base + max(44, H * at(2, .5, .68)); vector<int> notch; for (int s : { lo, hi }) if (!keep(s) && !keep(back)) notch.push_back(s);
		if (r < .3) { double o = D * at(3, .64, .76); full(0, L, 0, o); low(0, L, o, D, t); return "aisle"; } if (r < .55 && !f.docks) { double a = max(LEAST, L * at(3, .2, .32)); if (h(4) < .5) { low(0, a, 0, D, t); full(a, L, 0, D); } else { full(0, L - a, 0, D); low(L - a, L, 0, D, t); } return "office"; }
		if (r < .8 && !notch.empty() && !f.docks) { bool right = notch.size() > 1 ? h(4) < .5 : notch[0] == hi; double a = L * at(3, .5, .66), o = D * at(5, .45, .6), q = h(6) < .5 ? t : b.top; full(0, L, 0, o); if (right) low(0, a, o, D, q); else low(L - a, L, o, D, q); return "L"; } return "";
	}
	double r = h(1), big = min(L, D); string kind; bool free = !keep(back), n0 = free && !keep(lo), n1 = free && !keep(hi);
	if (r < .2 && n >= 3 && big >= 235 && free) {
		double t = max(LEAST, big * at(2, .24, .29)), m = 32; vector<int> sides; for (int s : { back, lo, hi }) if (!keep(s) && f.open(s)) sides.push_back(s);
		if (L - 2 * t > 108 && D - 2 * t > 108 && !sides.empty()) { int s = sides[ifloor(h(3) * sides.size())], k = h(4) < .5 && n >= 4 ? 1 : 0; double zp = base + 58, bt = less(k); kind = "court"; full(0, L, 0, t); auto run = [&](double a0, double a1, double o0, double o1, bool thru, double top, bool along) { if (!thru) { low(a0, a1, o0, o1, top); return; } double c = along ? (a0 + a1) / 2 : (o0 + o1) / 2; if (along) { low(a0, c - m, o0, o1, top); wing(c - m, c + m, o0, o1, top, zp).over = true; low(c + m, a1, o0, o1, top); } else { low(a0, a1, o0, c - m, top); wing(a0, a1, c - m, c + m, top, zp).over = true; low(a0, a1, c + m, o1, top); } }; run(0, t, t, D - t, s == lo, b.top, false); run(L - t, L, t, D - t, s == hi, b.top, false); run(0, L, D - t, D, s == back, bt, true); }
	}
	if (kind.empty() && r < .34 && f.flats && !keep(0) && !keep(1) && !keep(2) && !keep(3) && n >= 2 && L >= 178 && D >= 130) { double g = max(60, L * at(2, .3, .4)), o = min(D - LEAST, D * at(3, .28, .42)), a = (L - g) / 2; kind = "forecourt"; full(0, a, 0, o); full(L - a, L, 0, o); full(0, L, o, D); }
	if (kind.empty() && r < .48 && free && L >= 190) { double g = L * at(2, .28, .42), a = (L - g) * at(3, .4, .6), o = D * at(4, .42, .58); int k = n >= 4 && h(5) < .4 ? 1 : 0; if (min(min(a, L - g - a), o) >= LEAST) { kind = "U"; full(0, L, 0, o); low(0, a, o, D, less(k)); low(a + g, L, o, D, h(6) < .5 ? b.top : less(k)); } }
	if (kind.empty() && r < .72 && (n0 || n1)) { bool right = n0 && n1 ? h(2) < .5 : n1; double a = L * at(3, .42, .6), o = D * at(4, .4, .58), t = n >= 3 && h(5) < .5 ? less(1 + (n >= 6 && h(6) < .5 ? 1 : 0)) : b.top; if (min(min(min(L - a, a), o), D - o) >= 48) { kind = "L"; full(0, L, 0, o); if (right) low(0, a, o, D, t); else low(L - a, L, o, D, t); } }
	if (kind.empty() && r < .84 && n >= 3) { double a = L * at(2, .3, .46), t = less(1 + (int)ifloor(h(3) * std::min(3, n - 2))); if (a >= LEAST) { kind = "low"; if (h(4) < .5) { low(0, a, 0, D, t); full(a, L, 0, D); } else { full(0, L - a, 0, D); low(L - a, L, 0, D, t); } } }
	if (W.empty()) full(0, L, 0, D); if (kind.empty() && n >= 4 && h(8) < .6) { double z = less(1 + (n >= 7 ? (int)ifloor(h(9) * 3) : 0)), i = min(42, big * .16), s = h(10) < .5 ? i : 0; kind = "setback"; W.clear(); low(0, L, 0, D, z); wing(s, L - s, i, D - (h(11) < .5 ? i : 0), b.top, z); }
	if (keep(si) && !b.fill && big >= 150 && h(12) < .6) { int s = keep(lo) && (!keep(hi) || h(13) < .5) ? lo : keep(hi) ? hi : -1; if (s >= 0) { double c = 26 + h(14) * 12; int cx = si < 2 ? s == 3 : si == 3, cy = si < 2 ? si == 1 : s == 1, q = cy ? (cx ? 2 : 3) : cx ? 1 : 0; double X = cx ? b.x + b.w : b.x, Y = cy ? b.y + b.h : b.y; for (auto &w : W) if (abs((cx ? w.x + w.w : w.x) - X) < .01 && abs((cy ? w.y + w.h : w.y) - Y) < .01 && min(w.w, w.h) > c * 1.6) { for (double &k : w.cut) k = 0; w.cut[q] = c; if (kind.empty()) kind = "corner"; } } }
	if (kind.empty()) W.clear(); return kind;
}
bool Town::pitched(const Building &b) const { if (b.is & HOUSE) return true; double cx = b.x + b.w / 2, cy = b.y + b.h / 2; if (b.kind != "block" || b.fill || b.levels > 2 || min(b.w, b.h) >= 190 || area(cx, cy) == "downtown") return false; auto &t = district(cx, cy).type; return (t == "suburb" || t == "residential") && hash3(b.id, 1, 71) < .85; }
std::optional<std::array<bool, 4>> Town::shop_sides(const Building &b, bool pitch) const {
	if (!(b.is & SHOP) || (b.is & HOUSE) || pitch || b.front < 0) return {}; std::array<bool, 4> S{}; S[b.front] = true; if (b.fill) return S; double cx = b.x + b.w / 2, cy = b.y + b.h / 2; string zone = area(cx, cy); if (zone != "downtown") zone = district(cx, cy).type; double odds = zone == "downtown" ? .9 : zone == "uptown" ? .55 : zone == "residential" ? .2 : zone == "suburb" ? .06 : 0; if (!(hash3(b.id, 5, 71) < odds)) return {};
	if (zone == "downtown" || zone == "uptown") for (int s = 0; s < 4; s++) { if (s == b.front) continue; double nx = s == 2 ? -1 : s == 3 ? 1 : 0, ny = s == 0 ? -1 : s == 1 ? 1 : 0, mx = s < 2 ? cx : s == 2 ? b.x : b.x + b.w, my = s < 2 ? (s == 0 ? b.y : b.y + b.h) : cy; if (nearest(mx + nx * 45, my + ny * 45, 60)) S[s] = true; } return S;
}
bool Town::building_at(double x, double y, double r, const Building *not_this) const { for (int64_t gx = ifloor((x - r) / 200); gx <= ifloor((x + r) / 200); gx++) for (int64_t gy = ifloor((y - r) / 200); gy <= ifloor((y + r) / 200); gy++) if (auto *a = bgrid.get(hkey(gx, gy))) for (auto *q : *a) if (q != not_this && x + r > q->x && x - r < q->x + q->w && y + r > q->y && y - r < q->y + q->h) return true; return false; }
void Town::shapes() {
	auto clear = [&](const Building &b, int s, double off, double r) { double nx = s == 2 ? -1 : s == 3 ? 1 : 0, ny = s == 0 ? -1 : s == 1 ? 1 : 0; return !building_at(b.x + b.w / 2 + nx * (b.w / 2 + off), b.y + b.h / 2 + ny * (b.h / 2 + off), r, &b); };
	for (auto &q : buildings) {
		Building &b = *q; if (!b.model.empty() || b.deck || (b.is & (PART | CIVIC | MALL | BANK | STORE | SCHOOL | WORKSHOP)) || b.kind == "garage" || b.front < 0) continue; double cx = b.x + b.w / 2, cy = b.y + b.h / 2; if (b.kind != "tower" && in_rect(cx, cy, air.R, 0)) continue;
		bool pitch = pitched(b); auto sh = shop_sides(b, pitch); int64_t seed = ifloor(hash3(iround(cx), iround(cy), W.seed) * 2147483647); bool flats = false; if (b.kind == "block" && !sh && !pitch) { auto &t = district(cx, cy).type; if (area(cx, cy) != "downtown" && t != "industrial") flats = t == "uptown" ? !(hash3(b.id, 11, 71) < .5) : b.levels >= 3; }
		b.shape = plan(b, { b.front, sh.value_or(std::array<bool, 4>{}), pitch, flats, !!(b.is & DOCKS), b.kind == "tower" ? 38. : 29., [&](int s) { return clear(b, s, 24, 20); } }, [&](int k) { return hash3(seed, k, 83); });
	}
	for (auto &q : buildings) if (q->model == "shed" && !clear(*q, q->front, 11, 5)) for (int s : { q->front ^ 1, (q->front + 2) % 4, ((q->front + 2) % 4) ^ 1 }) if (clear(*q, s, 11, 5)) { q->front = s; break; }   // a shed whose door is up against something faces another way
}
}
