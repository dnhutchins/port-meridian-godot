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
enum class Way { local, avenue, boulevard, bypass, highway, country };
struct Street2 {
	std::vector<Pt> pts; double width; Way kind; bool grid = false, foreign = false, ring = false; std::string name; Pt cul{}; double cul_r = 0; int uid = 0, index = 0; double half = 0, len = 0; std::vector<double> cum;
	struct Junction { double s; int to; double ts; bool end; double gap; }; std::vector<Junction> junctions; struct Taper { bool end; double len, h; }; std::vector<Taper> tapers;
	struct Over { double s0, s1, sc, flat, hw; std::vector<std::array<double, 6>> pts; double x, y, sa = 0, sb = 0; int id = 0; }; std::vector<Over> overs, tunnels;   // pts: x y tx ty ground bed
};
struct Building { double x, y, w, h, base = 0, top = 0, H = 0, roof = 0; int levels = 1, front = -1; std::string kind = "block", model, color; bool deck = false, fill = false; int64_t id = 0; };
struct Tree { double x, y, r; }; struct Lamp { double x, y, dx, dy; }; struct Parked { const char *type; double x, y, a; std::string color; bool drive = false; };
struct Lot { std::string k; Box R; bool mall = false; int items = 0, props = 0, wrecks = 0; struct Stall { double x, y, a; bool alongX; int face; }; std::vector<Stall> stalls; };
struct Ramp { double x, y, h, ca, sa, len, wid, height, rad; std::string style; }; struct Mechanic { double d; std::string name; Box pad, bld; }; struct District { double x, y; std::string type, name; bool air = false; };
struct Throat { int side; double x, y, w; };
class Town {
public:
	Town(Skeleton &W, Settlement *S); void make();   // (not for a metro's cells yet)
	Skeleton &W; Settlement *S; std::vector<std::unique_ptr<Street2>> roads; std::vector<std::unique_ptr<Building>> buildings; std::vector<Tree> trees; std::vector<Lamp> lamps; std::vector<Parked> parked; std::vector<std::unique_ptr<Lot>> lots; std::vector<Ramp> ramps; std::vector<Mechanic> mechanics; std::vector<District> districts; std::vector<Box> parks, runways;
	Box dt, civic, yard; struct { Box R; bool flip = false; Box lot; bool has_lot = false; Pt end, gate; std::vector<Box> pads; } air; std::vector<std::pair<const char *, double>> times;
private:
	using Draw = js::Rng; struct Sample { int ri; double s, x, y, tx, ty, half; }; struct On { double x, y, tx, ty; }; struct Spot { Street2 *r; double s; };
	Draw rand; Box B; std::vector<double> xs, ys; Grid<Sample> hash; Grid<Building *> bgrid; Grid<Lot *> lgrid; size_t lot_n = 0; double total = 0; int uids = 0, parked_fill = 0; std::map<std::string, int> fill_n; std::vector<RailLine *> rails; std::vector<Box> stations30, stations50, stations250; Grid<Pt> crowd; size_t crowd_n = 0; int crowd_last = -1;
	double ground(double x, double y) { return W.height(x, y); } static On on(const Street2 &r, double s);
	template <class F> bool samples(double x, double y, double rad, F &&f) const { using js::ifloor; for (int64_t cx = ifloor((x - rad) / 48), c1 = ifloor((x + rad) / 48); cx <= c1; cx++) for (int64_t cy = ifloor((y - rad) / 48), r1 = ifloor((y + rad) / 48); cy <= r1; cy++) if (auto *a = hash.get(hkey(cx, cy))) for (auto &s : *a) if (f(s)) return true; return false; }
	Street2 *add_road(std::vector<Pt> pts, double width, Way kind); void measure(Street2 &r, int ri); void hash_road(Street2 &r, int ri); void index_roads(); void prepare(); void tapers(); static double half_at(const Street2 &r, double s); void prune(); static bool on_ramp(const Street2 &r, double s, double pad = 0);
	bool near_foreign(double x, double y, double pad) const, clear_of_roads(double x, double y, double w, double h, double margin) const, other_road(double x, double y, int ri, double pad) const, rail_blocked(double x, double y, double w, double h, double pad = 30) const, rail_hit(double x, double y, double w, double h, double pad) const, path_ok(const std::vector<Pt> &p, bool local); double crowding(const std::vector<Pt> &p, double gap); bool try_road(Pt a, Pt b, Draw &rng, double width, Way kind, double most = 1);
	std::string name(Draw &rng, std::set<std::string> &used, const std::vector<std::string> &suf); Box apr(double dx, double dy, double w = 0, double h = 0) const; void layout(Draw &rng); void network(Draw &rng); void link(Draw &rng); void overs(); void tunnels(); void lids();
	const Sample *nearest(double x, double y, double rad) const; std::optional<Spot> random_spot(Draw &r); bool outside_edge(double x, double y, double w, double h); bool reserved(double x, double y, double w, double h); bool hits(double x, double y, double w, double h, double pad = 22) const; bool outside(double x, double y, double w, double h) const; void grid_building(Building *b); void regrid(); Building *add(Building b); bool near_wall(double x, double y, double halfL, double halfW) const;
	void city(); void deck(const Box &I, int face, int iy); void organic(); void place_lamps(); bool lot_at(double x, double y, double r); bool lots_overlap(const Box &R, double pad); void lot_sync(); bool organic_free(const Box &R); const District &district(double x, double y) const; bool by_field(double x, double y) const; std::string area(double x, double y) const;
	void mechanics_(Draw &rr); void mechanic(const std::string &name, double tx, double ty, Draw &rr); bool add_ramp(double x, double y, double h, double len, double wid, double height, const Lot *lot = nullptr, const char *style = ""); void place_ramps(Draw &rr); void seed_parked(); void park(const char *type, double x, double y, double a, std::string color, bool drive = false);
	bool lot_free(const Box &R, double pad = 14, bool yard_ok = false); int front_side(double x, double y, double w, double h) const; Building *fill_building(const Box &R, Building o); void clear_trees(const Box &R, double pad = 6); void lot_lamp(double x, double y, double dx, double dy); Lot *parking(const Box &R, Draw &fr, double occ, bool mall = false, const Throat *T = nullptr); void junk(const Box &R, const char *k, Draw &fr); bool fill_at(const Box &R, const std::string &type, Draw &fr); bool parcel(const Box &R, int front, const std::string &type, Draw &fr, const std::string &ak); void fill(); void rail();
	friend struct Plot;
};
}
