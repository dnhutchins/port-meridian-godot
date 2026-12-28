// Rain on the windscreen, from inside the car: drops that bend what is behind them, some running down (up, at speed). Only over what
// is farther off than the car itself.
#include "res://shaders/wet.gdshaderinc"
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap, repeat_disable; uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
uniform float aspect; uniform float speed;   // m/s
vec3 drop(vec2 uv, float n, float run, float seed) {   // its slope, and how much of the place it covers
  vec2 q = uv * vec2(n, n * mix(1.0, 0.45, run)); float col = w_h(vec2(floor(q.x), seed)); q.y += run * (pm_wet.z * (0.10 + 0.25 * col) * (1.0 - min(speed / 14.0, 2.2)) + col * 9.0); vec2 c = floor(q), f = fract(q) - 0.5; float h = w_h(c + seed), life = fract(h * 7.0 + pm_wet.z * (0.05 + 0.10 * h)); if (h > 0.25 + 0.5 * pm_wet.y) return vec3(0.0);
  f -= (vec2(w_h(c + seed + 5.0), w_h(c + seed + 11.0)) - 0.5) * 0.5; f.y /= mix(1.0, 1.0 + 2.0 * run * step(0.0, f.y), run); float r = 0.10 + 0.16 * w_h(c + seed + 17.0), d = length(f) / r; return vec3(f / r, 1.0) * (1.0 - smoothstep(0.75, 1.0, d)) * smoothstep(0.0, 0.06, life) * (1.0 - smoothstep(0.85, 1.0, life));
}
void vertex() { POSITION = vec4(VERTEX.xy * 2.0, 1.0, 1.0); }
void fragment() {
  vec4 q = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, textureLod(depth_tex, SCREEN_UV, 0.0).r, 1.0); float far = -q.z / q.w; if (far < 1.9 && q.w > 1e-6) discard;
  vec2 uv = vec2(SCREEN_UV.x * aspect, SCREEN_UV.y); vec3 a = drop(uv, 26.0, 0.0, 1.0), b = drop(uv + 0.37, 44.0, 0.0, 2.0), c = drop(uv, 11.0, 1.0, 3.0), s = a.z > b.z ? a : b; if (c.z > s.z) s = c; if (s.z < 0.02) discard;
  vec3 back = textureLod(screen_tex, clamp(SCREEN_UV - s.xy * vec2(1.0 / aspect, 1.0) * 0.045, vec2(0.002), vec2(0.998)), 1.5).rgb; float rim = dot(s.xy, s.xy);
  ALBEDO = back * (1.12 - 0.45 * rim * step(s.y, 0.0)); ALPHA = s.z * 0.9;
}
