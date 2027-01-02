// Falling rain: streaks in a box round the camera, the same ones over and over. They have the light of the air and of the lamps they
// pass, and lean with the wind and with your own speed.
#include "res://shaders/light.gdshaderinc"
#include "res://shaders/wet.gdshaderinc"
uniform vec3 cam; uniform vec3 wind; uniform vec3 going; uniform vec3 air; uniform float focal_px; uniform float cab;   // m, m/s, m/s, light, -, 1 inside a car
varying float share; varying vec3 lit;
float r_h(int i, int k) { uint h = uint(i) * 374761393u + uint(k) * 668265263u; h = (h ^ (h >> 13u)) * 1274126177u; h ^= h >> 16u; return float(h) * (1.0 / 4294967296.0); }
void vertex() {
  int i = INSTANCE_ID; const vec3 B = vec3(30.0, 18.0, 30.0); vec3 fall = vec3(wind.x, -8.5 - 2.0 * r_h(i, 4), wind.z), p = vec3(r_h(i, 1), r_h(i, 2), r_h(i, 3)) * B + fall * pm_wet.z; p = mod(p - cam + 0.5 * B, B) - 0.5 * B + cam;
  vec3 rel = fall - going, dir = normalize(rel); float d = distance(p, cam), len = 0.20 + 0.022 * length(rel); vec3 side = normalize(cross(dir, p - cam) + 1e-5); float w = max(0.0035, 0.7 * d / focal_px);
  vec3 at = p + side * VERTEX.x * w * 2.0 + dir * VERTEX.y * len; share = (0.005 / w) * step(r_h(i, 5), pm_wet.y * 1.15) * smoothstep(0.5, 1.6, d) * (1.0 - smoothstep(10.0, 15.0, d)) * (cab > 0.5 ? smoothstep(2.2, 2.6, d) : 1.0);
  if (share > 0.0 && !open_sky(p)) share = 0.0;   // under a roof, a bridge, an awning
  vec3 a, b; if (share > 0.0) lamps(p, vec3(0.0), vec3(0.0, 1.0, 0.0), 1.0, cam, a, b); lit = air * 1.3 + a * 0.9;
  VERTEX = (VIEW_MATRIX * vec4(at, 1.0)).xyz; POSITION = share <= 0.0 ? vec4(0.0, 0.0, -2.0, 1.0) : PROJECTION_MATRIX * vec4(VERTEX, 1.0);
}
void fragment() { ALBEDO = lit; ALPHA = share * 0.9 * (1.0 - abs(UV.y * 2.0 - 1.0)); }
