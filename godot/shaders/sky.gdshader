shader_type sky;
render_mode use_quarter_res_pass;
// The sky, in light and not in screen colours (stage 1). `hor` and `top` are the game's own for the hour and the weather, so a
// cartridge's look still decides; the sun's glow, the side of the sky away from it, the clouds and the town's glow are worked out here.
// Below the horizon it is haze, then the dim ground: Godot's fog takes its colour from here, by direction. What the sunny ground and
// fronts give back is in light.gdshaderinc.
uniform vec3 hor; uniform vec3 top; uniform vec3 sun_dir; uniform vec3 sun_col; uniform vec3 town;
uniform float stars; uniform float day; uniform float dusk; uniform float cloud; uniform float dark; uniform float bright = 1.0; uniform float t; uniform float flash;
float h(vec3 p) { p = fract(p * vec3(443.897, 441.423, 437.195)); p += dot(p, p.yzx + 19.19); return fract((p.x + p.y) * p.z); }
float h2(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h2(i), h2(i + vec2(1, 0)), f.x), mix(h2(i + vec2(0, 1)), h2(i + vec2(1, 1)), f.x), f.y); }
float fbm(vec2 p, int n) { float a = 0.5, s = 0.0; for (int i = 0; i < n; i++) { s += a * vn(p); p = mat2(vec2(1.6, 1.2), vec2(-1.2, 1.6)) * p + 7.3; a *= 0.5; } return s; }
float thick(vec2 p, int n) { float cover = mix(0.66, 0.16, cloud); return smoothstep(cover, cover + mix(0.26, 0.42, cloud), fbm(p + 0.35 * fbm(p * 0.7 + 3.1, 3), n)); }
vec4 clouds(vec3 d) {   // light, and how much of the sky behind is hidden
  if (d.y < 0.015) return vec4(0.0);
  vec2 p = d.xz / (d.y + 0.09) * 0.9 + vec2(t * 0.004, t * 0.0017); float a = thick(p, 5); if (a < 0.004) return vec4(0.0);
  vec2 l = normalize(sun_dir.xz + 1e-4) * 0.16; float deep = thick(p + l, 3) * 0.6 + thick(p + l * 2.2, 3) * 0.4, near = max(dot(d, sun_dir), 0.0);
  float lit = exp(-2.1 * deep) * (0.55 + 0.45 * (1.0 - a)) + pow(near, 10.0) * (1.0 - a) * 0.8;
  vec3 base = mix(pow(hor, vec3(2.2)), pow(top, vec3(2.2)), 0.35) * bright; float grey = dot(base, vec3(0.3, 0.5, 0.2));
  vec3 c = mix(base, vec3(grey), 0.55) * (1.0 - 0.45 * dark) + sun_col * lit * 0.62 * (1.0 - 0.85 * cloud) + town * (0.35 + 0.65 * a) * smoothstep(0.9, 0.05, d.y) + vec3(0.8, 0.86, 1.0) * flash * a;
  return vec4(c, a * smoothstep(0.015, 0.16, d.y) * 0.96);
}
void sky() {
  float y = EYEDIR.y;
  if (AT_QUARTER_RES_PASS) { vec4 q = clouds(EYEDIR); COLOR = q.rgb; ALPHA = q.a; }
  else {
    vec3 H = pow(hor, vec3(2.2)) * bright, T = pow(top, vec3(2.2)) * bright; T *= mix(vec3(1.0), vec3(0.66, 0.90, 1.18), day * (1.0 - cloud)); vec2 to_sun = normalize(sun_dir.xz + 1e-4), at = normalize(EYEDIR.xz + 1e-5); float toward = dot(to_sun, at), d = dot(EYEDIR, sun_dir), up = max(y, 0.0);
    H = mix(H, mix(vec3(0.17, 0.2, 0.32) * bright * 0.7, H * vec3(1.25, 1.0, 0.8), smoothstep(-0.9, 0.9, toward)), dusk * 0.8);
    vec3 c = mix(H, T, 1.0 - exp(-up * 4.2)) ; c = mix(c, c * 0.86, smoothstep(0.3, 1.0, up));
    float seen = (1.0 - cloud * 0.95) * smoothstep(-0.07, 0.03, sun_dir.y);
    c += sun_col * (pow(max(d, 0.0), 6.0) * 0.05 + pow(max(d, 0.0), 40.0) * 0.10 + pow(max(d, 0.0), 500.0) * 0.5) * seen;
    c += town * exp(-up * 7.0) * 0.8;
    if (!AT_CUBEMAP_PASS) {
      c += sun_col * smoothstep(0.99990, 0.99996, d) * 14.0 * seen;
      float m = dot(EYEDIR, -sun_dir); if (sun_dir.y < 0.0) c += (vec3(0.8, 0.86, 1.0) * smoothstep(0.99988, 0.99993, m) * 1.4 + vec3(0.2, 0.25, 0.4) * pow(max(m, 0.0), 400.0) * 0.12) * (1.0 - cloud) * smoothstep(0.0, -0.06, sun_dir.y);
      if (stars > 0.01 && y > 0.0) { vec3 q = floor(EYEDIR * 260.0); float s = h(q); if (s > 0.9965) c += vec3(0.8, 0.85, 1.0) * (s - 0.9965) * 200.0 * stars * (1.0 - cloud) * smoothstep(0.02, 0.35, y) * smoothstep(0.7, 0.2, length(EYEDIR * 260.0 - q - 0.5)); }
      vec4 q = QUARTER_RES_COLOR; c = mix(c, q.rgb, q.a);
    } else if (y > 0.0) { vec4 q = clouds(EYEDIR); c = mix(c, q.rgb, q.a); }
    else c = mix(c, H * 0.22, smoothstep(0.12, 0.7, -y));
    COLOR = c;
  }
}
