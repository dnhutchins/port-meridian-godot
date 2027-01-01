// What is to be seen: the shapes that game.js draws, written down as polygons and packed for the graphics card exactly as mesh.js packs them, so that
// the shaders of 0.1 can draw them as they are. A Picture looks at a Surface (the pieces of world that are loaded) and belongs to the same thread.
#pragma once
#include "surface.h"
namespace pm {
struct Col { double r, g, b, a = 1; }; Col col(const char *css);   // '#rrggbb', 'rgb(r,g,b)' or 'rgba(r,g,b,a)'
enum Tex : int { NO_TEX = -1, GRASS, ASPHALT, D_ASPHALT, D_STONE, D_GRASS, D_WOOD, D_METAL, SLABS, CONCRETE, TILES, GRAVEL, ROCK, WATER, ROOF, ROOF_TILES, LEAVES, BARK, METAL, FACADE_BRICK, FACADE_BRICK_PLAIN, FACADE_HOUSE, FACADE_HOUSE_PLAIN, FACADE_TOWER, FACADE_INDUSTRIAL, FACADE_INDUSTRIAL_PLAIN, FACADE_STONE, FACADE_STUCCO, FACADE_FRAME, FACADE_RIBBON, FACADE_DECO, FACADE_LOFT, FACADE_PANEL, FACADE_ROW, FACADE_STUCCO_PLAIN, SHOPFRONT, SIGN_TEXT, FONT, GRAFFITI, PLANKS, CARPET, FLOOR_TILE, CHECKER, PLATE, LINER };
struct Vert { double x, y, z, u = NAN, v = NAN; bool smooth = false; double nx = 0, ny = 0, nz = 0; };   // u, v: left out, the place itself; smooth: a direction of its own
struct Shade { double nx = 0, ny = 0, nz = 0, k = 1; bool plain = false; };   // the way a face looks, and a factor; plain: lit the same from everywhere
inline Shade face(double x, double y, double z) { return { x, y, z }; } inline constexpr double U = NAN;
struct Packed { std::vector<uint8_t> verts; std::vector<uint32_t> idx; std::vector<int> sizes; size_t opaque = 0; double ox = 0, oy = 0; };   // 40 bytes a corner; sizes: how many corners each polygon has
class Recorder {
public:
	void poly(const std::vector<Vert> &p, const Col &c, Shade s, Tex t = NO_TEX, double bias = 0, double su = 1, double sv = 1, double ou = 0, double ov = 0, double night = 1); int emit = 0, tone = 0, mat = 0; double lift = 0;   // lift: added to every bias
	Packed pack(double ox, double oy) const; bool empty() const { return recs.empty(); } void clear() { pts.clear(); recs.clear(); emit = tone = mat = 0; lift = 0; }
private:
	struct Rec { uint32_t at, n; Col c; Shade s; Tex t; double bias, su, sv, ou, ov, night; int state; }; std::vector<Vert> pts; std::vector<Rec> recs;
};
struct Eye { double x, y, z; };
class Picture {
public:
	Picture(Surface &S, double view) : S(S), VIEW(view), FAR(4400 * view) {} Surface &S; double VIEW, FAR; Recorder R; Eye eye{ 0, 0, 0 }; bool all = true, tie = true; Box only{ 0, 0, 0, 0 };   /* (to compare: fields and marks whose middle is in it) */ double night = 0, sight = 0, paths = 2200, ruts = 650;   // (paths, ruts: how far dirt tracks and the wheel marks in them are drawn)    all: every side of a thing, not only those that face the eye; tie: where roads meet, a hair of depth by the road says which is on top (off to compare)
	static constexpr double CHUNK = 1400; static int band(double away, double view); static constexpr double AT[6] = { 1000, 2000, 2700, 3300, 3700, 5000 };
	void land(int64_t ix, int64_t iy); void roads(int64_t ix, int64_t iy, int band);              // a square of 140 m: its ground; its roads as detailed as that distance asks for
	void bridges(), overpasses(), tunnels(), tracks(), surfaces(), water(); void grass(int64_t ix, int64_t iy); static constexpr double TUFTS = 256;   // what grows in a square of 25.6 m
	void fields(const Box &B, bool rows), marks(const Box &B, bool covers);   // what of them lies in a box: ploughed fields and crops; the crossings and the covers of manholes
	                         // what is not in the squares: all of it round the eye
	void box(double x, double y, double heading, double length, double width, double z0, double z1, const Col &c, const Col *top = nullptr, Tex t = NO_TEX, double dens = 0); void rect(double x, double y, double w, double h, double up, const Col &c, double bias, Tex t = NO_TEX, double dens = 1);
private:
	double H(double x, double y) { return S.height(x, y); } Vert on(double x, double y, double up) { return { x, y, H(x, y) + up }; } std::string land_colour(double h, double x, double y); void cell(double x, double y, double s); void triangle(const Vert &a, const Vert &b, const Vert &c, const Col &col); Vert corner(double x, double y); double urban(double x, double y); std::unordered_map<int64_t, double> urbans; std::unordered_map<int64_t, int> wets; std::unordered_map<std::string, Col> colours; struct Hole { double x, y, rad; const Street2::Over *F; }; std::vector<Hole> ramps;
	struct Strip { double width, up; Col c; double bias = 0, lateral = 0, crossfall = 0; Tex t = NO_TEX; double dens = 0, s0 = NAN, s1 = NAN, width1 = NAN, lateral1 = NAN; const Pt *na = nullptr, *nb = nullptr; int kerb = 0; double ha = 0, hb = 0; }; const Street2 *carried = nullptr, *raised = nullptr, *deck = nullptr; double bed(double x, double y); void strip(Pt a, Pt b, const Strip &s);
	void kerb_face(Pt a, Pt b, int side, double s0, double s1); void joint(const Joint &j, bool near, bool far); void dropped(const Run &r, Pt a, Pt b, Pt na, Pt nb, int side, double ha, double hb, bool near); void raised_piece(const Town &T, const Piece &p, double d); void piece(const Town &T, const Piece &p, double d); void centre_line(const Street2 &r, const Piece &p, double sa, double sb);
};
}
