// The inside of a building (interiors.js): its rooms, walls, furniture and people, all from a number that comes of the building's place. A little space
// of its own: x runs along the front wall (0 to L), y from the back wall (0) to the front one (D), where the way out is.
#pragma once
#include <string>
#include <vector>
#include "js.h"
namespace pm {
namespace in {
constexpr double WALL = 4, HIGH = 30, DOOR = 20, EXIT = 22, BODY = 5;   // a wall's thickness and height, the widths of doors, a person's radius
struct Rect { double x, y, w, h; }; struct Spot { double x, y, a = 0; };
enum : int { LOOSE = 1, ON_WALL = 2, FLAT = 4, POT = 8, LEAF = 16 };   // what a piece is: not in your way, hung on a wall, flat on the floor, round like a pot, a bush
enum Side { FRONT, BACK, LEFT, RIGHT, INNER };
struct Room : Rect { const char *kind; int floor; const char *pattern; }; struct Wall : Rect { Side side; }; struct Item : Rect { double z0, z1; int color, is, glow; bool solid() const { return !(is & LOOSE); } };
struct Person { double x, y, a; const char *role; int shirt, pants, skin, hair; bool sit; }; struct Light { double x, y, r; }; struct Window { Side side; double a0, a1; }; struct DoorWay { double x, y; bool vert; double w; int hinge, swing; };
struct Exit { Side side; double at, x = 0, y = 0; Spot spawn{ 0, 0 }; bool closed = false; }; struct Ask { Side side; double t; };
struct Spec { std::string kind; double L, D; uint32_t seed; double exit = .5; std::vector<Ask> exits; bool unit = false; };   // exits: of a building with several doors, each and where it is along its wall (0 to 1)
struct Plan {
	std::string kind; bool shop = false; double L, D; int wall_color; std::vector<Room> rooms; std::vector<Wall> walls; std::vector<Item> items; std::vector<Person> people; std::vector<Light> lights; std::vector<Window> windows; std::vector<DoorWay> doors; std::vector<Exit> exits; std::vector<int> door_exit; bool has_till = false; Spot till{ 0, 0 };
	std::vector<Rect> solids; std::vector<std::vector<int>> grid; int gw = 0, gh = 0; void index(); bool blocked(double x, double y, double radius = BODY) const;   // is a person standing there clear of every wall, piece of furniture and person?
};
Plan make(const Spec &spec);
}
}
