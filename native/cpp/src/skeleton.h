// The land and what shapes it: world.js up to its "ROADS", line for line where the order of the sums matters. All of it follows from the
// seed alone and is kept once worked out. One Skeleton belongs to one thread.
#pragma once
#include <array>
#include <memory>
#include <optional>
#include <string>
#include <unordered_map>
#include <vector>
#include "js.h"
namespace pm {
struct Pt { double x, y; };
struct Box { double x, y, w, h; };
inline bool in_rect(double x, double y, const Box &r, double pad = 0) { return x >= r.x - pad && x <= r.x + r.w + pad && y >= r.y - pad && y <= r.y + r.h + pad; }
inline bool overlap(const Box &a, const Box &b, double pad = 0) { return a.x < b.x + b.w + pad && a.x + a.w > b.x - pad && a.y < b.y + b.h + pad && a.y + a.h > b.y - pad; }
inline double rect_dist(const Box &r, double x, double y) { return js::hypot(js::max(js::max(r.x - x, 0), x - (r.x + r.w)), js::max(js::max(r.y - y, 0), y - (r.y + r.h))); }
std::string shade(const std::string &colour, double by); std::vector<Pt> resample(const std::vector<Pt> &P, double step);
inline int64_t hkey(int64_t a, int64_t b) { return a * 134217728 + b; }
constexpr double SET_CELL = 30000, CITY_SCALE = 2.2;
constexpr int METRO_B = 4;

struct Metro { std::string key; int64_t ci, cj; std::vector<std::array<int64_t, 2>> cells; bool has(int64_t i, int64_t j) const { for (auto &c : cells) if (c[0] == i && c[1] == j) return true; return false; } };
struct AirBuilding { std::string kind; double x, y, w, h, H; int levels; std::string color; bool front, pier; };
struct Airport { std::string tier; double W = 0, H = 0; std::vector<Box> runways, taxiways, pads; std::vector<AirBuilding> bld; struct Spot { bool jet; double dx, dy; char a; }; std::vector<Spot> spots; struct Ramp { double dx, dy, a; }; std::vector<Ramp> ramps; std::vector<Pt> masts; double lot_dy, lot_w, lot_h; };
struct Site { double x, y; bool flip; int k = 0; };
enum class Kind { city, town, airfield, village };
struct Street { std::vector<Pt> pts; double width; bool avenue; int col, row; };
struct Settlement {
	int64_t i, j, num; std::string key, name; Kind kind; bool spawn; double cx, cy; int cols, rows; double sx, sy; std::vector<double> roadXs, roadYs, phX, phY; double ext; Box box, core;
	double base, relief, outer; const Metro *metro = nullptr; bool metro_core = false; Pt gW, gE, gN, gS; std::unique_ptr<Airport> air; std::vector<Box> pads; std::optional<Site> site;
	struct Side { bool on = false; double amp = 0, fq = 0, ph = 0; int64_t sd = 0; double at(double t) const; }; bool shaped = false; Side L, R, T, B; double rLT = 0, rRT = 0, rLB = 0, rRB = 0;
};
enum class RoadKind { highway, country, lane, interstate, ramp };
struct Road {
	std::string key, name; RoadKind kind; int64_t i = 0, j = 0, num = 0; int dir = 0; double width = 0, half = 0; Box box; const Settlement *A = nullptr, *B = nullptr; Road *ends[2] = { nullptr, nullptr };
	std::vector<Pt> raw, pts_; bool graded = false; std::vector<double> prof, cum; double len = 0; std::unordered_map<int64_t, std::array<int, 2>> grid;
	struct Span { double s0, s1; int k0, k1; double sc; bool node; double under = 62, sin = 1; }; std::vector<Span> spans; std::vector<std::unique_ptr<Road>> ramps; int exit_no = 0; double exit_s = 0; std::string dest; Road *exit_road = nullptr; double exit_x = 0, exit_y = 0; int side = 0; bool on = false;   // side, on: a ramp's
	struct Pole { bool there; double x, y, a; }; std::optional<std::vector<Pole>> poles;   // the line of wires beside it, once asked for

	const std::vector<Pt> &pts();
};
struct Lake { int64_t ci, cj; int k; double x, y, R, L, z0; Pt out; bool dry; double m; };
struct River { std::vector<Pt> pts; std::vector<double> wl, w; Box box; };
struct Station { std::string key; int64_t bi, bj; Settlement *S; double x, y, z; Box airport; bool flip; bool linked = false, neighboured = false; std::vector<Station *> links, nb; };
struct RailPath { std::string key; Station *A, *B; std::vector<Pt> pts; std::vector<double> cum; Box box; };
struct RailLine { std::string key, name; Station *A, *B; const RailPath *path; std::vector<double> z, g; std::vector<uint8_t> mode; std::vector<float> gw; std::unordered_map<int64_t, std::vector<int>> grid; Box box; int bridges = 0, flyovers = 0; };
struct WindFarm { struct Turbine { double x, y, ph; }; std::vector<Turbine> turbines; double wind; Box box; };
struct Water { double z; int kind; };   // 0 none, 1 lake, 2 river, 3 playa

class Skeleton {
public:
	uint32_t seed = 0;
	explicit Skeleton(const std::string &name);
	size_t weight() const;   // about how many bytes all it has worked out takes up
	double raw_terrain(double x, double y) const, biome(double x, double y) const, moisture(double x, double y) const;
	double land(double x, double y), height(double x, double y);   // before the roads are graded in, and after
	Settlement *settlement(int64_t i, int64_t j); double town_inset(Settlement *S, double x, double y);
	Road *highway(int64_t i, int64_t j, int dir), *lane(int64_t i, int64_t j, int k), *interstate(int64_t a, int64_t b, int dir);
	std::vector<Settlement *> settlements_near(const Box &b, double pad = 0);
	std::vector<Road *> trunks_near(const Box &b, double pad = 0), lanes_near(const Box &b, double pad = 0), interstates_near(const Box &b, double pad = 0), highways_near(const Box &b, double pad = 0);
	std::vector<Lake *> lakes_near(const Box &b, double pad = 0); std::vector<River *> rivers_near(const Box &b, double pad = 0); std::vector<RailLine *> rails_near(const Box &b, double pad = 0);
	Water water(double x, double y, double pad = 0); bool by_river(const River &R, double x, double y, double within) const; std::vector<WindFarm *> wind_farms_near(const Box &b, double pad = 0); const std::vector<Road::Pole> &poles_of(Road *H); Road *grade(Road *H);
	std::vector<Street> grid_streets(const Settlement &S) const;
	friend class Town; friend class Surface; friend class Picture;
private:
	int32_t sn; template <class K, class V> using Kept = std::unordered_map<K, std::unique_ptr<V>>;
	Kept<int64_t, Metro> metros; Kept<int64_t, Settlement> towns; Kept<int64_t, Road> hways, lane_sk, segs; Kept<int64_t, Lake> lakes; Kept<const Lake *, River> rivers; Kept<int64_t, Station> stations; Kept<int64_t, WindFarm> winds; Kept<std::string, RailPath> paths; Kept<std::string, RailLine> lines;
	std::unordered_map<int64_t, std::optional<std::array<int64_t, 2>>> hubs; std::unordered_map<int64_t, std::vector<River *>> river_cells; std::unordered_map<int64_t, std::vector<Road *>> hw_cells; std::unordered_map<int64_t, std::vector<RailLine *>> rail_cells;
	struct Node { double x, y, z; int64_t I, J; }; std::unordered_map<int64_t, Node> nodes;
	int64_t lh_i = INT64_MIN, lh_j = 0; std::array<Settlement *, 9> lh{};
	uint32_t seed_of(int64_t a, uint32_t b = 0, uint32_t c = 0) const; static int64_t unit_num(int64_t t, int64_t a, int64_t b) { return t * 68719476736 + (a + 131072) * 262144 + (b + 131072); }
	double vnz(double x, double y, int32_t s) const;
	const Metro *metro_at(int64_t bi, int64_t bj), *metro_of(int64_t i, int64_t j); bool city_roll(int64_t i, int64_t j) const; const std::optional<std::array<int64_t, 2>> &region_hub(int64_t bi, int64_t bj);
	std::unique_ptr<Airport> airport_plan(const Settlement &S); static std::array<Site, 4> airport_sites(const Airport &A, double gy0, double gy1, double ccx); void shape_town(Settlement *S);
	Lake *lake_at(int64_t ci, int64_t cj, int k); River *river_of(Lake *L); struct Way { std::vector<Pt> pts; std::vector<double> zs; bool lake = false; }; std::optional<Way> river_path(const Lake &L, const Lake *T, const std::vector<Settlement *> &sets); const std::vector<River *> &rivers_at(double x, double y); double carve(double x, double y, double z);
	WindFarm *wind_farm(int64_t i, int64_t j); static bool rail_hit(const std::vector<RailLine *> &l, double x, double y, double w, double h, double pad); static bool near_line(const std::vector<Road *> &l, double x, double y, double pad); static void grade_grid(Road *H); double grade_at(Road *H, double x, double y); double prof_near(Road *T, int q, double g);
	int ist_i() const, ist_j() const; bool ist_row(int64_t J) const, ist_col(int64_t I) const; std::string ist_name(int dir, int64_t c) const; std::vector<Box> ist_keep(const Box &b); const Node &ist_node(int64_t I, int64_t J);
	std::optional<std::vector<Pt>> ist_route(Pt S0, Pt S1, int dir, double band); struct Cross { double s; Road *T; int q; double g, sin, deck, half, x, y; bool node; }; void interchange(Road *H, const Cross &X);
	Site intl_site(Settlement *S); Station *station_at(int64_t bi, int64_t bj); const std::vector<Station *> &neighbours(Station *s), &links(Station *s); double slot_off(Station *s, Station *o); const RailPath *rail_path(Station *A, Station *B); RailLine *rail_line(Station *A, Station *B); std::vector<const RailPath *> paths_near(const Box &b); std::optional<double> rail_bed(const RailLine &L, double x, double y, double z) const;
};
}
