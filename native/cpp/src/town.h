// A town on the land: world.js from its "ROADS" on and parcels.js, as far as the streets, the buildings and what fills the ground between them.
// Every draw of a random number comes in the game's order. The raised ring of a metro and its street grid are not here yet (step 2).
#pragma once
#include <functional>
#include <set>
#include <map>
#include "skeleton.h"
namespace pm {
template <class T> struct Grid {   // lists by cell, remembering the order in which the cells came (the game goes through them in that order)
	std::unordered_map<int64_t, int> at; std::vector<std::vector<T>> lists;
	void clear() { at.clear(); lists.clear(); } std::vector<T> &operator[](int64_t k) { auto [f, fresh] = at.try_emplace(k, (int)lists.size()); if (fresh) lists.emplace_back(); return lists[f->second]; }
	const std::vector<T> *get(int64_t k) const { auto f = at.find(k); return f == at.end() ? nullptr : &lists[f->second]; }
};
enum class Way { local, avenue, boulevard, bypass, highway, country, expressway, ramp };
struct Street2 {
	std::vector<Pt> pts; double width; Way kind; bool grid = false, foreign = false, ring = false, want_cul = false;
	bool raised = false, loop = false, link = false, turn = false, on = false; int side = 0, twin = -1; double foot = 0; std::vector<double> z; std::vector<std::array<double, 3>> piers;   // a raised road: a height for each of its points, its columns
	 std::string name; Pt cul{}; double cul_r = 0; int uid = 0, index = 0; double half = 0, len = 0; std::vector<double> cum;
	struct Junction { double s; int to; double ts; bool end; double gap; }; std::vector<Junction> junctions; struct Taper { bool end; double len, h; }; std::vector<Taper> tapers;
	struct Over { double s0, s1, sc, flat, hw; std::vector<std::array<double, 6>> pts; double x, y, sa = 0, sb = 0; int id = 0; }; std::vector<Over> overs, tunnels;   // pts: x y tx ty ground bed
};
struct Wing { double x, y, w, h, z0, top; double cut[4] = { 0, 0, 0, 0 }; int ridge = -1, into = -1; bool over = false; };   // ridge: 1 a gable along x, 0 along y, -1 a flat roof
enum : unsigned { HOUSE = 1, TERRACE = 2, SHOP = 4, NO_SHOP = 8, PART = 16, CIVIC = 32, MALL = 64, BANK = 128, STORE = 256, SCHOOL = 512, WORKSHOP = 1024, DOCKS = 2048, RIDGE_X = 4096, RIDGE_Y = 8192 };   // what a building is beside its kind
struct Building { unsigned is = 0; std::string shape; std::vector<Wing> wings; double x, y, w, h, base = 0, top = 0, H = 0, roof = 0; int levels = 1, front = -1; std::string kind = "block", model, color; bool deck = false, fill = false; int64_t id = 0; };
struct Tree { double x, y, r; }; struct Lamp { double x, y, dx, dy; }; struct Parked { const char *type; double x, y, a; std::string color; bool drive = false; };
struct Lot { std::string k; Box R; bool mall = false, airport = false; int items = 0, props = 0, wrecks = 0; struct Stall { double x, y, a; bool alongX; int face; }; std::vector<Stall> stalls; };
struct Ramp { double x, y, h, ca, sa, len, wid, height, rad; std::string style; }; struct Mechanic { double d; std::string name; Box pad, bld; }; struct District { double x, y; std::string type, name; bool air = false; };
struct Throat { int side; double x, y, w; };
class Town {
public:
	Town(Skeleton &W, Settlement *S); void make();   // (not for a metro's cells yet)
	Skeleton &W; Settlement *S; std::vector<std::unique_ptr<Street2>> roads; std::vector<std::unique_ptr<Building>> buildings; std::vector<Tree> trees; std::vector<Lamp> lamps; std::vector<Parked> parked; std::vector<std::unique_ptr<Lot>> lots; std::vector<Ramp> ramps; std::vector<Mechanic> mechanics; std::vector<District> districts; std::vector<Box> parks, runways;
	Box dt, civic, yard; struct { Box R; bool flip = false; Box lot; bool has_lot = false; Pt end, gate; std::vector<Box> pads; } air; std::vector<std::pair<const char *, double>> times;
private:
	using Draw = js::Rng; struct Sample { int ri; double s, x, y, tx, ty, half; };
	struct Turn { double x, y, tx, ty; }; struct Ring { std::vector<Turn> C; std::vector<double> z; int N = 0; int m(int i) const { return ((i % N) + N) % N; } Pt at(int i, double l) const { auto &p = C[m(i)]; return { p.x - p.ty * l, p.y + p.tx * l }; } };
	struct Span { int lo, hi; }; struct RingRamp { Street2 *o; int side, on, f, i0, n, nm; std::vector<Pt> pts; std::vector<double> zs; double ts; int lo, hi; double h; }; struct Raised { std::vector<Pt> pts; std::vector<double> z; int reach = 0, lead = 0; }; struct Foot { Street2 *o; double s, x, y, nx, ny, g0, v; };
	struct Spot2 { int i; double bend, x, y, ox, oy, R = 0; std::vector<Turn> A; bool tried = false, can = false; int lead[2] = { 0, 0 }; }; struct Stack { Raised out, back, right, left; Span in, outer; std::vector<RingRamp> got; Foot F; std::string name; }; struct Bend { std::vector<Pt> pts; int je, nm, reach; }; struct Cell { int ri, k; bool pier; }; struct Up { int ri; double s, l, z; int k; double rise = 0; };
	Grid<Cell> xgrid; std::vector<Box> keep, stations60; std::vector<Station *> stops; bool has_spawn = false; double spawn_x = 0, spawn_y = 0;
	void metro_grid(Draw &rng); void build_ring(); std::optional<std::vector<Pt>> ring_route(int salt); Ring ring_line(const std::vector<Pt> &route); std::vector<RingRamp> ring_ramps(const Ring &G); std::optional<std::vector<RingRamp>> choose(const std::vector<RingRamp> &all, int N, const Stack *K); std::optional<Stack> plan_stack(const Ring &G, const std::vector<RingRamp> &all); std::vector<Turn> link_line(const Spot2 &J, const Foot &F); bool stack_roads(Spot2 &J, const std::vector<Turn> &A, const Foot *F, const Ring &G, Stack &out); static Bend stack_bend(const Ring &G, int i, const std::vector<Turn> &A, int q, double l0, double l1, double l2, double merge, int lead, double R); void lay_ring(const Ring &G, const std::vector<RingRamp> &got, const Stack *K); void lay_stack(const Stack &K, int inner, int outer); int put_raised(std::vector<Pt> pts, std::vector<double> z, double width, Way kind, std::string name);
	bool barred(double x, double y, double c, double edge) const; std::vector<Up> raised_hits(double x, double y, double pad); bool raised_over(double x, double y, double w, double h, double margin) const; const Sample *nearest_on(double x, double y, double rad, int ri) const;
	struct On { double x, y, tx, ty; }; struct Spot { Street2 *r; double s; };
	Draw rand; Box B; std::vector<double> xs, ys; Grid<Sample> hash; Grid<Building *> bgrid; Grid<Lot *> lgrid; size_t lot_n = 0; double total = 0; int uids = 0, parked_fill = 0; std::map<std::string, int> fill_n; std::vector<RailLine *> rails; std::vector<Box> stations30, stations50, stations250; Grid<Pt> crowd; size_t crowd_n = 0; int crowd_last = -1;
	double ground(double x, double y) { return W.height(x, y); } static On on(const Street2 &r, double s);
	template <class F> bool samples(double x, double y, double rad, F &&f) const { using js::ifloor; for (int64_t cx = ifloor((x - rad) / 48), c1 = ifloor((x + rad) / 48); cx <= c1; cx++) for (int64_t cy = ifloor((y - rad) / 48), r1 = ifloor((y + rad) / 48); cy <= r1; cy++) if (auto *a = hash.get(hkey(cx, cy))) for (auto &s : *a) if (f(s)) return true; return false; }
	Street2 *add_road(std::vector<Pt> pts, double width, Way kind); void measure(Street2 &r, int ri); void hash_road(Street2 &r, int ri); void index_roads(); void prepare(); void tapers(); static double half_at(const Street2 &r, double s); void prune(); static bool on_ramp(const Street2 &r, double s, double pad = 0);
	bool near_foreign(double x, double y, double pad) const, clear_of_roads(double x, double y, double w, double h, double margin) const, other_road(double x, double y, int ri, double pad) const, rail_blocked(double x, double y, double w, double h, double pad = 30) const, rail_hit(double x, double y, double w, double h, double pad) const, path_ok(const std::vector<Pt> &p, bool local); double crowding(const std::vector<Pt> &p, double gap); bool try_road(Pt a, Pt b, Draw &rng, double width, Way kind, double most = 1);
	std::string name(Draw &rng, std::set<std::string> &used, const std::vector<std::string> &suf); Box apr(double dx, double dy, double w = 0, double h = 0) const; void layout(Draw &rng); void network(Draw &rng); void link(Draw &rng); void overs(); void tunnels(); void lids();
	const Sample *nearest(double x, double y, double rad) const; std::optional<Spot> random_spot(Draw &r); bool outside_edge(double x, double y, double w, double h); bool reserved(double x, double y, double w, double h); bool hits(double x, double y, double w, double h, double pad = 22) const; bool outside(double x, double y, double w, double h) const; void grid_building(Building *b); void regrid(); Building *add(Building b); bool near_wall(double x, double y, double halfL, double halfW) const;
	void city(); void deck(const Box &I, int face, int iy); void organic(); void place_lamps(); bool lot_at(double x, double y, double r); bool lots_overlap(const Box &R, double pad); void lot_sync(); bool organic_free(const Box &R); const District &district(double x, double y) const; bool by_field(double x, double y) const; std::string area(double x, double y) const;
	void mechanics_(Draw &rr); void mechanic(const std::string &name, double tx, double ty, Draw &rr); bool add_ramp(double x, double y, double h, double len, double wid, double height, const Lot *lot = nullptr, const char *style = ""); void place_ramps(Draw &rr); void seed_parked(); void park(const char *type, double x, double y, double a, std::string color, bool drive = false);
	bool lot_free(const Box &R, double pad = 14, bool yard_ok = false); void shapes(); bool pitched(const Building &b) const; std::optional<std::array<bool, 4>> shop_sides(const Building &b, bool pitched) const; bool building_at(double x, double y, double r, const Building *not_this) const; int front_side(double x, double y, double w, double h) const; Building *fill_building(const Box &R, Building o); void clear_trees(const Box &R, double pad = 6); void lot_lamp(double x, double y, double dx, double dy); Lot *parking(const Box &R, Draw &fr, double occ, bool mall = false, const Throat *T = nullptr, bool airport = false); void junk(const Box &R, const char *k, Draw &fr); bool fill_at(const Box &R, const std::string &type, Draw &fr); bool parcel(const Box &R, int front, const std::string &type, Draw &fr, const std::string &ak); void fill(); void rail();
	friend struct Plot;
};
}
