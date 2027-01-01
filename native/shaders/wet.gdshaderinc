// Rain on the ground and the walls (stage 1, step 5).
global uniform vec4 pm_wet;   // how wet it is, how hard it rains, a clock, -
global uniform sampler2D pm_cover : filter_nearest, repeat_disable; global uniform vec4 pm_cover_at;   // what is overhead (Rain.cs): how high the topmost thing is, seen from above; its corner and side (m; 0: not known), and the height it counts from
// is there open sky over a place?
bool open_sky(vec3 p) { if (pm_cover_at.z <= 0.0) return true; vec2 q = (p.xz - pm_cover_at.xy) / pm_cover_at.z; if (q.x <= 0.0 || q.y <= 0.0 || q.x >= 1.0 || q.y >= 1.0) return true; return textureLod(pm_cover, q, 0.0).r * 64.0 + pm_cover_at.w < p.y + 0.35; }
float w_h(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
// the rings the drops make: how they tilt the water at a place (m)
vec2 rings(vec2 p, float hard) {
  vec2 t = vec2(0.0);
  for (int k = 0; k < 2; k++) {
    vec2 q = p * (k == 0 ? 3.1 : 4.7) + float(k) * 7.3, c = floor(q); float h = w_h(c + float(k) * 31.0), age = fract(pm_wet.z * (1.1 + 0.5 * h) + h * 17.0), on = step(w_h(c + floor(pm_wet.z * (1.1 + 0.5 * h) + h * 17.0) * 3.7), 0.25 + 0.65 * hard);
    vec2 d = fract(q) - 0.5 - 0.3 * (vec2(w_h(c + 3.1), w_h(c + 9.7)) - 0.5); float r = length(d), at = age * 0.42, wave = sin((r - at) * 46.0) * exp(-abs(r - at) * 22.0) * (1.0 - age) * on * step(r, 0.48); t += d / max(r, 1e-3) * wave;
  }
  return t;
}
