// Trees (Trees.cs): LEAF the sprays, else the wood; SOLID the simple ones far off. Every tree is in the picture at each of its three
// levels of detail, and which one draws a pixel is a screen door by distance, so that none is ever swapped for another.
#include "res://shaders/light.gdshaderinc"
#include "res://shaders/wet.gdshaderinc"
global uniform vec4 pm_wind;   // which way and how hard (m/s), a clock
uniform sampler2D leaf_tex : filter_linear_mipmap_anisotropic, repeat_disable;
uniform vec3 cam;
uniform vec2 lod;              // m: where the finer one ends (0: there is none), where this one does
varying flat vec2 v_door; varying vec3 v_out; varying flat vec3 v_at;
void vertex() {
  // (ph: 18 and 27 whole turns a kilometre: the scene's middle moves by kilometres, and no tree may skip a beat)
  vec3 at = MODEL_MATRIX[3].xyz; float d = distance(at.xz, cam.xz); v_at = at; v_door = vec2(lod.x > 0.0 ? 1.0 - smoothstep(0.82 * lod.x, lod.x, d) : 0.0, 1.0 - smoothstep(0.82 * lod.y, lod.y, d));
  vec3 w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; float h = max(w.y - at.y, 0.0), ph = at.x * 0.113097 + at.z * 0.169646, blow = length(pm_wind.xy);
  w.xz += pm_wind.xy * h * h * 0.00055 * (0.55 + 0.45 * sin(pm_wind.z * 1.3 + ph));
#ifdef LEAF
  w += normalize(MODEL_MATRIX[1].xyz + 1e-4) * 0.0 + vec3(sin(pm_wind.z * (3.1 + 2.0 * UV2.x) + UV2.x * 40.0 + ph), 0.6 * sin(pm_wind.z * (4.3 + UV2.x) + UV2.x * 17.0), cos(pm_wind.z * (2.7 + 2.0 * UV2.x) + UV2.x * 23.0)) * 0.012 * min(blow, 14.0) * UV2.y;
#endif
  v_out = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); bool hide = v_door.y <= v_door.x + 0.004 || IN_SHADOW_PASS && !(v_door.x < 0.5 && v_door.y >= 0.5);
  VERTEX = (VIEW_MATRIX * vec4(w, 1.0)).xyz; NORMAL = (VIEW_MATRIX * vec4(v_out, 0.0)).xyz; POSITION = hide ? vec4(0.0, 0.0, -2.0, 1.0) : PROJECTION_MATRIX * vec4(VERTEX, 1.0);
}
void fragment() {
  if (!IN_SHADOW_PASS) { float door = fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))); if (door < v_door.x || door >= v_door.y) discard; }
  vec3 c; float rough = 0.8;
#ifdef LEAF
  vec4 t = texture(leaf_tex, UV); vec2 px = fwidth(UV) * 512.0; float a = t.a * (1.0 + 0.35 * max(0.0, log2(max(max(px.x, px.y), 1.0))));   // (small in the picture, a spray would grow thin)
  ALPHA = min(a, 1.0); ALPHA_SCISSOR_THRESHOLD = 0.5; ALPHA_ANTIALIASING_EDGE = 0.3; ALPHA_TEXTURE_COORDINATE = UV * 512.0;
  vec3 face = normalize(cross(dFdx(VERTEX), dFdy(VERTEX))); if (!IN_SHADOW_PASS) ALPHA *= smoothstep(0.10, 0.32, abs(dot(face, normalize(VERTEX))));   // (a card seen from its edge would be a smear)
  c = COLOR.rgb * t.rgb * 1.6; rough = 0.62; vec3 n = normalize(v_out); BACKLIGHT = pow(clamp(c, 0.0, 1.0), vec3(2.2)) * vec3(0.55, 0.60, 0.25);
#else
  vec3 n = normalize(v_out); if (UV2.x > 0.5) {    // bark: long ridges that split and join, each broken across
    float w = UV.x * 6.2832, y = UV.y, e = 2.2 * sin(y * 5.3 + 3.0 * w) + 1.3 * sin(y * 11.7 - 5.0 * w) + 0.7 * sin(y * 27.0 + 8.0 * w), a = 15.0 * w + e, ridge = 1.0 - abs(sin(a * 0.5)), gap = smoothstep(0.55, 1.0, ridge), over = smoothstep(0.75, 1.0, abs(sin(y * 19.0 + floor(a / 6.2832) * 2.4))), far = clamp(max(fwidth(a) * 0.5, 0.0), 0.0, 1.0);
    c = mix(mix(vec3(0.42, 0.37, 0.31), vec3(0.34, 0.29, 0.24), 0.5 + 0.5 * sin(y * 3.7 + 2.0 * w)) * (1.0 - 0.25 * over), vec3(0.15, 0.12, 0.10), gap); c = mix(c, vec3(0.31, 0.265, 0.22), far); rough = 0.95; vec3 across = normalize(cross(vec3(0.0, 1.0, 0.0), n) + 1e-4); n = normalize(n + across * cos(a * 0.5) * sign(sin(a * 0.5)) * gap * 0.8 * (1.0 - far)); } else c = COLOR.rgb;
#endif
  ALBEDO = pow(clamp(c, 0.0, 1.0), vec3(2.2)) * (1.0 - 0.25 * pm_wet.x); ROUGHNESS = mix(rough, 0.35, pm_wet.x * 0.7); SPECULAR = 0.25; NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
  vec3 p = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, ld, ls; lamps(p, n, (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz, 1.0, CAMERA_POSITION_WORLD, ld, ls); EMISSION = ALBEDO * (given_back(n) + ld * 1.2);
}
