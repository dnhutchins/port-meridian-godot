// What the game's sums need to come out as they do in JavaScript: its rounding, its 32-bit whole numbers, its sine.
#pragma once
#include <algorithm>
#include <cmath>
#include <cstdint>
#include <limits>
#include "../third_party/ieee754.h"
namespace js {
using std::abs, std::floor, std::ceil, std::sqrt;
inline constexpr double PI = 3.141592653589793, INF = std::numeric_limits<double>::infinity();
inline double sin(double a) { return v8::base::ieee754::sin(a); }
inline double cos(double a) { return v8::base::ieee754::cos(a); }
inline double atan2(double a, double b) { return v8::base::ieee754::atan2(a, b); }
inline double asin(double a) { return v8::base::ieee754::asin(a); }
inline double exp(double a) { return v8::base::ieee754::exp(a); }
inline double max(double a, double b) { return a > b ? a : b; }
inline double min(double a, double b) { return a < b ? a : b; }
inline double round(double v) { double r = std::floor(v); return v - r >= .5 ? r + 1 : r; }
inline double sign(double v) { return v > 0 ? 1 : v < 0 ? -1 : 0; }
inline int64_t ifloor(double v) { return (int64_t)std::floor(v); }
inline int64_t iround(double v) { return (int64_t)round(v); }
// Math.hypot: V8 scales by the larger and adds with Kahan's correction; a plain root differs in a third of all cases
inline double hypot(double x, double y) {
	x = std::abs(x); y = std::abs(y); double m = max(x, y); if (m == 0) return 0;
	double a = x / m, b = y / m, sum = a * a, comp = (sum - 0) - a * a, s = b * b - comp, p = sum + s; return std::sqrt(p) * m;
}
inline double clamp(double v, double a, double b) { return max(a, min(b, v)); }
inline double smooth01(double t) { t = clamp(t, 0, 1); return t * t * (3 - 2 * t); }
inline double hash3(int64_t a, int64_t b, int64_t c) {
	uint32_t h = (uint32_t)a * 374761393u + (uint32_t)b * 668265263u + (uint32_t)c * 1442695041u; h = (h ^ (h >> 13)) * 1274126177u; return (h ^ (h >> 16)) / 4294967296.0;
}
struct Rng { uint32_t s; double operator()() { s = s * 1664525u + 1013904223u; return s / 4294967296.0; } };
}
