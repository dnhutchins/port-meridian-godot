// The world near you, put together from its pieces (towns, roads between them, 400 m of country each), and what is there at a place: the ground and
// how high you stand on it, a ceiling, a roof, a wall in the way (world.js from surfaceOffset to solidAt). The pieces are made on a thread of its own.
// A height left out (NAN) asks for whoever is at the bottom of it all.
#pragma once
#include <condition_variable>
#include <memory>
#include <mutex>
#include <thread>
#include <unordered_set>
#include "town.h"
namespace pm {
struct Stand { double g, surf = 0, ceil = js::INF, conv = 0; const Building *roof = nullptr; enum What { LAND, BRIDGE, RAISED, TUNNEL, OVER, DECK, ROOF, STEP, STATION } what = LAND; double z() const { return g + surf; } };   // conv: how fast an escalator carries you along x
struct FenceBit { const Lot *lot; int side, k; double x0, y0, x1, y1, len; };
double wing_dist(const Wing &w, double x, double y);   // how far off it is, or 0 and less inside
class Surface {
	friend class Picture;
public:
	explicit Surface(const std::string &name); ~Surface(); double height(double x, double y) { return land->W.height(x, y); }
	void load(double x, double y, double reach);                       // all that comes within reach, now
	void drop(double x, double y, double keep);                        // what is that far or further goes, now
	static size_t limit;                                               // a memory of the land larger than this (bytes) is given up for a fresh one
	void follow(double x, double y, double reach, double keep);        // the same bit by bit, from the thread; what is further than keep goes
	bool there(double x, double y, double reach, bool anywhere = false);   // (anywhere: even far from where you are; it may take a while to say)
	 uint32_t number() const { return land->W.seed; } size_t count() const { return units.size(); } size_t made = 0;
	double offset(double x, double y) const;                           // how far the street, a pavement or a lawn is above the land
	double ground(double x, double y), street(double x, double y) { return ground(x, y) + offset(x, y); } Stand stand(double x, double y, double z = NAN);
	bool solid(double x, double y, double hl, double hw, double z, double margin = 2, bool big = false, bool plain = false); bool rail(double x, double y, double r, double z);   // a wall for a body whose floor is at z; the parapets, tunnel walls and columns of a road
	const Building *roof(double x, double y) const, *wall(double x, double y, double r, double z) const, *hit(double x, double y, double hl = 12, double hw = 10) const; double roof_top(double x, double y) const; const Ramp *ramp(double x, double y, double pad = 24) const;
	void fences(double x, double y, double r, const std::function<void(const FenceBit &)> &f) const; template <class F> void each(F &&f) const { for (auto &u : units) f(*u.second->T); }
	// ---- the roads of all pieces as one network. A road has a number for as long as its piece is there; where pieces meet, their roads join
	struct Join { double s; int to; double ts; bool end; double gap; }; struct Way { const Town *T = nullptr; const Street2 *r = nullptr; std::vector<Join> joins; }; const std::vector<Way> &roads() const { return net; }   // (a number without a road: T is null)
	struct Spot { int road = -1; double s = 0, x = 0, y = 0; }; Spot near_road(double x, double y, double reach = 300) const; struct Leg { int road; double s0, s1; }; struct Route { double cost; std::vector<Leg> legs; }; std::optional<Route> route(int r0, double s0, int r1, double s1); std::vector<Pt> line(const Route &R, double step = 40) const;   // the cheapest way by road, and the line it takes
private:
	struct Sign { char k; double x, y, a, a2 = 0; std::string t1, t2, t3; int n = 0; bool flag = false; };   // b name of a street, s stop, y give way, l limit, d dead end, x crossing, t town, h interstate, g guide, e exit, a billboard
	struct Trash { struct Piece_ { double x, y, a, w, h, s; const Street2 *r; uint8_t kind, c; }; struct Dirt { Pt a, b; double lat, w, s, al; const Street2 *r; }; Grid<Piece_> pieces; Grid<Dirt> dirt; int stage = 0; size_t next = 0; bool done = false; /* (how far it has come) */ };  std::string area(double x, double y) const;   // (scatter.cpp) in squares of 25.6 m: litter, and the dirt along kerbs
	struct Area { Box R; double up; bool soft = false; /* something may grow there */ }; struct Mark { double x, y, tx, ty, half; }; struct Entry { bool any = false; double x, y, nx, ny, ux, uy, zd, sh, sw, start, reach; int n; struct Block { Box R; double z0, z1; }; std::vector<Block> blocks; };
	struct Unit { std::shared_ptr<Skeleton> home; std::string key; Box box; int64_t order = 0; std::vector<int> roads; std::unordered_set<int64_t> streets; Grid<const Piece *> pieces; Grid<const Joint *> joints; Grid<const Lot *> lots; Grid<const Building *> houses; std::vector<Sign> signs; bool signed_ = false; std::unique_ptr<Trash> trash; std::vector<std::vector<std::array<double, 12>>> casts; std::vector<char> cast; std::vector<std::array<uint8_t, 64>> round; std::vector<double> lamp_z;   /* (lights.cpp) what each building throws on the street; how far off the walls round each lamp are, and how high it stands (NAN: not looked at yet) */ Grid<int> stands, posts, woods;   /* (woods: trees, by squares of 160 m) */ Grid<int> parked;   /* street furniture, lamps, by their numbers */ Grid<Mark> crossings, covers;   /* by squares of 140 m, as the picture is made; covers: of manholes */ std::unique_ptr<Town> T; Grid<Area> areas; Grid<const Street2::Over *> overs, tunnels; Grid<const Ramp *> ramps; Grid<const Lot *> fenced; Grid<std::array<double, 3>> piers; std::unordered_map<const Building *, Entry> entries; }; struct Want { std::string key; Box box; char kind; int64_t i, j; int k; double away; };
	struct Hall { Station *st; double w, zt, zp; int n; struct Island { double lo, hi, c, gb; }; std::vector<Island> islands; struct Seg { double u0, v0, u1, v1, z0, z1; }; std::vector<Seg> walls; };
	// The land itself, with what follows from it alone. There are two: you ask the one while the thread works out the other for where you are going, and
	// then they change places, so that no question has to wait for a lane or a railway to be laid out first.
	struct Land { Skeleton W; std::unordered_map<int64_t, std::vector<std::pair<Road *, const Road::Span *>>> decks; std::unordered_map<int64_t, std::vector<std::unique_ptr<Hall>>> halls; explicit Land(const std::string &n) : W(n) {} std::vector<Want> wanted(double x, double y, double reach); std::optional<double> bridge(double x, double y, int dir = -1); const Hall *hall(double x, double y); void warm(double x, double y); }; std::unique_ptr<Land> land, spare; double cx = NAN, cy = NAN;
	std::map<std::string, std::unique_ptr<Unit>> units; std::unordered_map<int64_t, std::vector<Unit *>> cells; const std::vector<Unit *> &at(double x, double y) const;
	static std::unique_ptr<Unit> make(const std::shared_ptr<Skeleton> &W, const Want &w); std::shared_ptr<Skeleton> own; int64_t orders = 0; std::vector<Way> net; std::vector<int> spare_numbers; struct Node { int road; double s; std::vector<std::pair<int, double>> adj; }; std::vector<Node> nodes; std::vector<std::vector<int>> by_road; bool mapped = false; void link(Unit &u), unlink(const std::vector<Unit *> &gone), map_roads(); template <class F> void streets_near(double x, double y, double rad, F &&f) const; void put(std::unique_ptr<Unit> u); std::unique_ptr<Unit> take(const std::string &key);
	std::string name; std::thread hand; std::mutex lock; std::condition_variable wake; std::vector<std::unique_ptr<Unit>> ready, old; struct Goal { double x = NAN, y = NAN, reach = 0; } goal, warmed; bool fresh = false, warm = false, stop = false; void work();   // goal: where you are, for the thread; warmed: what the spare land is ready for
	struct Under { const Street2::Over *F; double s, l, z, g; bool open, lid; }; static std::optional<Under> along(const Grid<const Street2::Over *> &G, double x, double y, double pad); std::optional<Under> over(double x, double y, double pad = 0) const, tunnel(double x, double y, double pad = 0) const;
	struct Up { const Town *T; const Street2 *r; double s, l, z, rise; int k; bool solid() const { return rise < 48; } }; std::vector<Up> raised(double x, double y, double pad); std::optional<Up> raised_at(double x, double y, double z); bool raised_wall(double x, double y, double r, double z), tunnel_wall(double x, double y, double r, double z);
	const std::vector<Sign> &signs(Unit &u); bool strew(Unit &u, double ms); const Entry &entry(Unit &u, const Building &b); std::optional<double> step(double x, double y);
	std::optional<Stand> platform(double x, double y, double z); bool station_wall(double x, double y, double z, double r);
};
template <class F> void Surface::streets_near(double x, double y, double rad, F &&f) const { auto &U = at(x, y); for (int64_t gx = js::ifloor((x - rad) / 48); gx <= js::ifloor((x + rad) / 48); gx++) for (int64_t gy = js::ifloor((y - rad) / 48); gy <= js::ifloor((y + rad) / 48); gy++) for (auto *u : U) if (auto *l = u->T->hash.get(hkey(gx, gy))) for (auto &q : *l) { auto &r = *u->T->roads[q.ri]; if (!r.foreign) f(q, r); } }
}
