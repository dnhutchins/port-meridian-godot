shader_type sky;
render_mode use_quarter_res_pass;
uniform vec3 hor; uniform vec3 top; uniform vec3 sun_dir; uniform float stars; uniform float day;
float h(vec3 p) { p = fract(p * vec3(443.897, 441.423, 437.195)); p += dot(p, p.yzx + 19.19); return fract((p.x + p.y) * p.z); }
void sky() {
  float y = EYEDIR.y; vec3 c = mix(hor, top, pow(clamp(y * 1.35 + 0.02, 0.0, 1.0), 0.55)); c = pow(c, vec3(2.2));
  float d = dot(EYEDIR, sun_dir); if (sun_dir.y > -0.06) c += vec3(1.0, 0.86, 0.62) * (smoothstep(0.99955, 0.9998, d) * 6.0 + pow(max(d, 0.0), 220.0) * 0.35 + pow(max(d, 0.0), 12.0) * 0.06) * smoothstep(-0.06, 0.02, sun_dir.y);
  if (!AT_CUBEMAP_PASS && stars > 0.01 && y > 0.0) { vec3 q = floor(EYEDIR * 260.0); float s = h(q); if (s > 0.9965) c += vec3(0.8, 0.85, 1.0) * (s - 0.9965) * 200.0 * stars * smoothstep(0.0, 0.25, y) * smoothstep(0.7, 0.2, length(EYEDIR * 260.0 - q - 0.5)); }
  COLOR = c;
}
