// The world near you, put together from its pieces (towns, roads between them, 400 m of country each), and what is there at a place: the ground and
// how high you stand on it, a ceiling, a roof, a wall in the way (world.js from surfaceOffset to solidAt). The pieces are made on a thread of its own.
// A height left out (NAN) asks for whoever is at the bottom of it all.
#pragma once
#include <condition_variable>
#include <mutex>
#include <thread>
#include "town.h"
namespace pm {
struct Stand { double g, surf = 0, ceil = js::INF, conv = 0; const Building *roof = nullptr; enum What { LAND, BRIDGE, RAISED, TUNNEL, OVER, DECK, ROOF, STEP, STATION } what = LAND; double z() const { return g + surf; } };   // conv: how fast an escalator carries you along x
struct FenceBit { const Lot *lot; int side, k; double x0, y0, x1, y1, len; };
class Surface {
public:
	explicit Surface(const std::string &name); ~Surface(); double height(double x, double y) { return land->W.height(x, y); }
	void load(double x, double y, double reach);                       // all that comes within reach, now
	void follow(double x, double y, double reach, double keep);        // the same bit by bit, from the thread; what is further than keep goes
	bool there(double x, double y, double reach); size_t count() const { return units.size(); } size_t made = 0;
	double offset(double x, double y) const;                           // how far the street, a pavement or a lawn is above the land
	double ground(double x, double y), street(double x, double y) { return ground(x, y) + offset(x, y); } Stand stand(double x, double y, double z = NAN);
	bool solid(double x, double y, double hl, double hw, double z, double margin = 2, bool big = false, bool plain = false); bool rail(double x, double y, double r, double z);   // a wall for a body whose floor is at z; the parapets, tunnel walls and columns of a road
	const Building *roof(double x, double y) const, *wall(double x, double y, double r, double z) const, *hit(double x, double y, double hl = 12, double hw = 10) const; double roof_top(double x, double y) const; const Ramp *ramp(double x, double y, double pad = 24) const;
	void fences(double x, double y, double r, const std::function<void(const FenceBit &)> &f) const; template <class F> void each(F &&f) const { for (auto &u : units) f(*u.second->T); }
private:
	struct Area { Box R; double up; }; struct Entry { bool any = false; double x, y, nx, ny, ux, uy, zd, sh, sw, start, reach; int n; struct Block { Box R; double z0, z1; }; std::vector<Block> blocks; };
	struct Unit { std::string key; Box box; std::unique_ptr<Town> T; Grid<Area> areas; Grid<const Street2::Over *> overs, tunnels; Grid<const Ramp *> ramps; Grid<const Lot *> fenced; Grid<std::array<double, 3>> piers; std::unordered_map<const Building *, Entry> entries; }; struct Want { std::string key; Box box; char kind; int64_t i, j; int k; double away; };
	struct Hall { Station *st; double w, zt, zp; int n; struct Island { double lo, hi, c, gb; }; std::vector<Island> islands; struct Seg { double u0, v0, u1, v1, z0, z1; }; std::vector<Seg> walls; };
	// The land itself, with what follows from it alone. There are two: you ask the one while the thread works out the other for where you are going, and
	// then they change places, so that no question has to wait for a lane or a railway to be laid out first.
	struct Land { Skeleton W; std::unordered_map<int64_t, std::vector<std::pair<Road *, const Road::Span *>>> decks; std::unordered_map<int64_t, std::vector<std::unique_ptr<Hall>>> halls; explicit Land(const std::string &n) : W(n) {} std::vector<Want> wanted(double x, double y, double reach); std::optional<double> bridge(double x, double y); const Hall *hall(double x, double y); void warm(double x, double y); }; std::unique_ptr<Land> land, spare; double cx = NAN, cy = NAN;
	std::map<std::string, std::unique_ptr<Unit>> units; std::unordered_map<int64_t, std::vector<Unit *>> cells; const std::vector<Unit *> &at(double x, double y) const;
	static std::unique_ptr<Unit> make(Skeleton &W, const Want &w); void put(std::unique_ptr<Unit> u); std::unique_ptr<Unit> take(const std::string &key);
	std::string name; std::thread hand; std::mutex lock; std::condition_variable wake; std::vector<std::unique_ptr<Unit>> ready, old; struct Goal { double x = NAN, y = NAN, reach = 0; } goal, warmed; bool fresh = false, warm = false, stop = false; void work();   // goal: where you are, for the thread; warmed: what the spare land is ready for
	struct Under { const Street2::Over *F; double s, l, z, g; bool open, lid; }; static std::optional<Under> along(const Grid<const Street2::Over *> &G, double x, double y, double pad); std::optional<Under> over(double x, double y, double pad = 0) const, tunnel(double x, double y, double pad = 0) const;
	struct Up { const Town *T; const Street2 *r; double s, l, z, rise; int k; bool solid() const { return rise < 48; } }; std::vector<Up> raised(double x, double y, double pad); std::optional<Up> raised_at(double x, double y, double z); bool raised_wall(double x, double y, double r, double z), tunnel_wall(double x, double y, double r, double z);
	const Entry &entry(Unit &u, const Building &b); std::optional<double> step(double x, double y);
	std::optional<Stand> platform(double x, double y, double z); bool station_wall(double x, double y, double z, double r);
};
}
