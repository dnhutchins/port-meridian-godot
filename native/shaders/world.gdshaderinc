// What the browser version's MESH_VS and FS do (gl-renderer.js), as far as stage 0 needs it. Written around by World.cs:
//   kind  a value, not a program of its own (each costs some 50 MB of memory with the driver): 0 ground and layers, 1 buildings and 2 props (every version of them is
//         in the mesh, and which shows is decided per building here; props each from one distance to another), 3 a room
//   NEARD the depth lift worked out per pixel (close to the camera, where a big polygon reaches past it)
//   TRANS see-through
//   FAR   a far town's blocks: a shape and its measures (MeshData.FarBlocks), what INST_VS does in the browser
#include "res://shaders/tables.gdshaderinc"
#include "res://shaders/light.gdshaderinc"
#include "res://shaders/wet.gdshaderinc"
uniform sampler2DArray tex : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray mat_tex : filter_linear_mipmap_anisotropic, repeat_enable;
uniform int kind = 0;
uniform vec3 cam;          // where the camera is, whatever is being drawn (in the shadow passes too)
uniform float night_e;     // how lit the lit windows are
uniform vec3 reach_r;      // VIEW, DEEP_R, NEAR_R
uniform sampler2D leaf_tex : filter_linear_mipmap_anisotropic, repeat_disable;   // a spray of leaves (Trees.cs), for bushes and hedges
uniform vec4 hide_props[32]; uniform int hide_n;   // the middles of props that are down and lots whose fence is: they are drawn elsewhere (frame.js, __broken)
uniform vec2 hide_at;      // the centre of the building the camera is in or by
uniform ivec2 origin;      // which kilometre the scene is drawn round
uniform int gnd_l[7]; uniform int gnd_d[7]; uniform sampler2DArray fine_tex : filter_linear_mipmap_anisotropic, repeat_enable;   // the ground's layers, the grain over each, and its textures at 1024
uniform vec2 you;          // in a room: where you stand in the scene
uniform float grass;       // the layer that is grass
uniform float focal_px;    // how many pixels a thing as big as it is far off takes up
uniform float far_reach;   // where the far layer ends
instance uniform vec4 inst; // ground: reach, inner · buildings: lit, near detail there, faded in · props: lit, -, faded in
// how much nearer than it is something on the ground is drawn. Less and less within 30 m: in full it hid the lowest 10 to 30 cm of whatever stands on the road
// (shoes, tyres, posts). So it hides about 5 cm at most, however near. The browser lays down the ground's true depth afterwards; Godot can't.
float lift(float z, float by) { return by * clamp(-z / 30.0, 0.02, 1.0); }
varying flat vec4 v_ex; varying flat vec4 v_mat; varying flat vec2 v_kb; varying vec3 v_n; varying vec3 v_w;
#ifdef FAR
varying flat vec2 v_ab;    // the share of the screen door it has
void vertex() {
  vec3 at = MODEL_MATRIX[3].xyz, A = MODEL_MATRIX[0].xyz, Z = MODEL_MATRIX[1].xyz, R = MODEL_MATRIX[2].xyz; vec2 size = A.xy, cc = (at.xz - cam.xz) * 10.0 + 0.5 * size;
  int pk = int(INSTANCE_CUSTOM.w + 0.5), tone = pk & 255, fl = (pk >> 8) & 15, em = pk >> 12, face = int(UV.x + 0.5), sty = int(COLOR.a + 0.5);
  float dc = length(cc), px = A.z * focal_px / max(dc, 1e-3), a = inst.x, reach = 8800.0; bool tiny = px < 6.0, house = (fl & 4) != 0, hide = dc > far_reach + R.x || px < 3.0;
  if (inst.z >= 0.0) { if ((fl & 1) != 0 && dc < reach + R.x) hide = true; a = max(a, inst.z * (1.0 - smoothstep(reach - 900.0, reach - 100.0, dc))); }   // the town itself is here: it has what is near
  float b = inst.x + inst.y * smoothstep(3.0, 4.2, px); v_ab = vec2(a, b >= 0.999 ? 2.0 : b);
  float z0 = Z.x, z1 = Z.y, pitch = 0.0, wl = 0.0; if (house) { if (tiny) z1 += 0.5 * Z.z; else pitch = Z.z; } else if (tiny) z1 = Z.z;
  float zt = VERTEX.z > 1.5 ? z1 + pitch : VERTEX.z > 0.5 ? z1 : z0; vec3 n = CUSTOM0.xyz, col = COLOR.rgb; vec2 p = face < 7 ? VERTEX.xy * size : 0.5 * size + VERTEX.xy * 0.5 * min(size.x, size.y); int mode = 0; UV = vec2(0.0);
  if (face < 4) {
    mode = 4; float bays = max(1.0, floor((face < 2 ? size.x : size.y) / 43.0 + 0.5)), fsv = 64.0 / (4.0 * ((fl & 2) != 0 ? 38.0 : 29.0)); UV = vec2((CUSTOM0.w * 16.0 * bays + R.y) / 64.0, (zt * fsv + R.z) / 64.0);
    vec2 row = cut_row(sty); float fn = floor(Z.y / FLOOR_H + 1e-6), t = (Z.y - fn * FLOOR_H) / FLOOR_H * 64.0; if (row.x >= 0.0 && Z.y > 0.0 && t > row.x + 0.01 && t < row.y - 0.01) wl = ((fn * FLOOR_H + (row.x - LINE_GAP) / 64.0 * FLOOR_H) * fsv + R.z) / 16.0;   // plain above a row of windows the top cuts
  } else if (face == 4 || face == 5) { col = INSTANCE_CUSTOM.rgb; if (face == 5) n = normalize(vec3(n.xy * pitch, dot(abs(n.xy), 0.5 * size))); }
  v_w = at + vec3(p.x, zt, p.y) * 0.1; v_n = n.xzy; v_kb = vec2(1.0, 0.0); COLOR = vec4(col, 1.0);
  v_ex = vec4(wl * 255.0, float(mode == 4 ? 4 + ((sty >> 3) << 4) : 0), 0.0, float(em)); v_mat = vec4(0.0, float(mode == 4 ? (sty & 7) + tone : 0), 0.0, 0.0);
  VERTEX = (VIEW_MATRIX * vec4(v_w, 1.0)).xyz; NORMAL = (VIEW_MATRIX * vec4(v_n, 0.0)).xyz; POSITION = hide || v_ab.y <= v_ab.x ? vec4(0.0, 0.0, -2.0, 1.0) : PROJECTION_MATRIX * vec4(VERTEX, 1.0);
}
#else
void vertex() {
  v_ex = floor(CUSTOM0 * 255.0 + 0.5); v_mat = floor(CUSTOM1 * 255.0 + 0.5); v_kb = vec2(1.0, CUSTOM2.w * 0.1);
  v_n = CUSTOM3.z > 0.5 ? NORMAL : vec3(0.0); v_w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
  if (kind == 1 || kind == 2) {
  vec3 at = MODEL_MATRIX[3].xyz; vec2 c = at.xz + CUSTOM2.xy; float dc = length(c - cam.xz) * 10.0; int t = int(v_mat.z), fc = int(v_mat.w); bool lit = inst.x > 0.5, hide = false; float k = 1.0;
  vec2 two = floor(CUSTOM3.xy * 255.0 + 0.5);
  if (kind == 2) {
  float reach = two.x + two.y * 256.0;
  hide = dc >= reach || dc < CUSTOM2.z; for (int i = 0; i < hide_n; i++) { vec4 h = hide_props[i >> 1]; if (length(c - ((i & 1) == 0 ? h.xy : h.zw)) < 0.005) hide = true; } k = ((t & 2) != 0 ? inst.z : 1.0) * ((t & 1) != 0 ? 1.0 - smoothstep(reach - 600.0, reach, dc) : 1.0);
  } else {
  float wide = reach_r.x, deep = reach_r.y, near = inst.y > 0.5 ? reach_r.z : 0.0;
  hide = (t & 128) != 0 ? ((t & 1) != 0 ? dc >= deep : (dc < deep || dc >= near)) : ((t & 1) != 0 && dc >= near) || ((t & 2) != 0 && dc < near);
  if (length(c - hide_at) < 0.05) { }   // (stage 0 draws it all the same: the browser version draws it by hand)
  if (!IN_SHADOW_PASS && PROJECTION_MATRIX[3][3] < 0.5) {   // (seen straight on, with no perspective: SDFGI taking the city's shape, which needs every wall)
    vec3 g = (cam - at).xzy * 10.0;     // the camera in the game's own directions
    if (fc >= 5) { vec2 e = two * (2.0 / 255.0) - 1.0; vec3 fn = vec3(e, 1.0 - abs(e.x) - abs(e.y)); if (fn.z < 0.0) fn.xy = (1.0 - abs(fn.yx)) * vec2(fn.x >= 0.0 ? 1.0 : -1.0, fn.y >= 0.0 ? 1.0 : -1.0); if (dot(g, fn) - CUSTOM2.z <= 0.0) hide = true; }
    else if (fc > 0) { vec2 fn = fc == 1 ? vec2(1.0, 0.0) : fc == 2 ? vec2(-1.0, 0.0) : fc == 3 ? vec2(0.0, 1.0) : vec2(0.0, -1.0); if (dot(g.xy, fn) - CUSTOM2.z <= 0.0) hide = true; }
  }
  if ((t & 32) != 0) { float lim = ((t & 64) != 0 ? 1500.0 : 2400.0) * wide; k = inst.z * (1.0 - smoothstep(lim - 300.0, lim, dc)); }
  else { k = inst.z * (1.0 - smoothstep(7900.0, 8700.0, dc)); if ((t & 16) != 0) k *= 1.0 - smoothstep(2688.0 * wide, 3200.0 * wide, dc); }
  }
  if (((t & 4) != 0 && lit) || ((t & 8) != 0 && !lit) || k <= 0.0) hide = true;
  v_kb.x = k; if (hide) VERTEX = vec3(0.0);   // every corner of it: nothing is left to draw
  }
#ifndef NEARD
  if (!IN_SHADOW_PASS && v_kb.y != 0.0) {     // markings lie on the road: the depth of a point a little nearer
    vec4 p = MODELVIEW_MATRIX * vec4(VERTEX, 1.0), q = PROJECTION_MATRIX * vec4(p.xy, min(p.z + lift(p.z, v_kb.y), -0.3), 1.0); POSITION = PROJECTION_MATRIX * p; POSITION.z = q.z / q.w * POSITION.w;
  } else POSITION = PROJECTION_MATRIX * MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
#endif
}
#endif

float hi3(int a, int b, int c) { uint h = uint(a) * 374761393u + uint(b) * 668265263u + uint(c) * 1442695041u; h = (h ^ (h >> 13u)) * 1274126177u; h ^= h >> 16u; return float(h) * (1.0 / 4294967296.0); }
float pulse(float x, float w, float a, float b) { w = max(w, 1e-3); float x0 = x - 0.5 * w, x1 = x + 0.5 * w; vec2 f = floor(vec2(x0, x1)), r = vec2(x0, x1) - f, i = f * (b - a) + clamp(r - a, vec2(0.0), vec2(b - a)); return clamp((i.y - i.x) / w, 0.0, 1.0); }
float win_on(ivec2 c) { return step(hi3(c.x, c.y, 191), 0.7); }
vec3 win_col(int tone, bool mixed, ivec2 g) { int t = min(tone, 11); if (mixed && hi3(g.x, g.y, 131) < MIXED) t = 1 + int(hi3(g.x, g.y, 137) * 7.99); return TONES[t]; }
float lit_g(ivec2 ci, int L, int sty, float pm) { ivec2 g = ivec2(ci.x >> L, ci.y >> max(L - 1, 0)); float p = clamp(pm * (0.15 + 1.25 * hi3(g.x >> 2, g.y >> 1, 97 + sty)), 0.0, 1.0); return step(hi3(g.x, g.y, 53 + L * 7 + sty), p); }
// noise over the ground, `cells` of it to a kilometre: a whole number, so that it stays put when the origin moves
float vn(vec2 km, int cells) { vec2 p = km * float(cells), i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); ivec2 a = ivec2(i) + origin * cells; return mix(mix(hi3(a.x, a.y, 7), hi3(a.x + 1, a.y, 7), f.x), mix(hi3(a.x, a.y + 1, 7), hi3(a.x + 1, a.y + 1, 7), f.x), f.y); }

#include "res://shaders/wall.gdshaderinc"
global uniform vec4 pm_wind;   // which way and how hard (m/s), a clock
#include "res://shaders/water.gdshaderinc"

void fragment() {
#ifdef FAR
  float door = fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))); if (door < v_ab.x || door >= v_ab.y) discard;
#endif
  if (v_kb.x < 0.999 && fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))) >= v_kb.x) discard;
#ifndef FAR
  if (kind == 3 && inst.x > 0.5 && !IN_SHADOW_PASS) {   // a room, seen from above (frame.js, __room): what stands between you and the eye is cut down to its foot, tall furniture there grows thin. In its shadows it stands whole
    vec2 r = (v_w.xz - you) * 10.0; float dk = r.x + r.y, dd = abs(r.x - r.y), door = fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715))));
    if (inst.x < 1.5) { float k = smoothstep(-2.0, 2.0, dk) * (1.0 - smoothstep(155.0, 170.0, dk)) * (1.0 - smoothstep(0.8, 1.0, dd / min(74.0, 14.0 + 0.9 * max(dk, 0.0))))   /* narrow beside you, wider towards the eye: a wall at your side stays */; if ((v_w.y - 3000.0) * 10.0 > mix(31.0, 4.4, k)) discard; }
    else if (door > 1.0 - 0.72 * smoothstep(0.0, 8.0, dk) * (1.0 - smoothstep(60.0, 76.0, dk)) * (1.0 - smoothstep(28.0, 38.0, dd))) discard;
  }
  if (kind == 2 && !IN_SHADOW_PASS && too_close(VERTEX, FRAGCOORD.xy)) discard;
  if (kind == 0 && inst.x > 0.0 && !IN_SHADOW_PASS) { vec2 g = (v_w.xz - cam.xz) * 10.0; float r2 = dot(g, g); if (r2 > inst.x * inst.x || inst.y > 0.0 && r2 < inst.y * inst.y) discard;
if (inst.y < 0.0) {   // a layer that goes out softly; one with an inner reach has the rest of the screen door there, and gives way to the far towns
      float door = fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))), r = sqrt(r2);
      if (inst.y > -2.0 ? door < smoothstep(0.7, 1.0, r / inst.x) : door >= min(smoothstep(0.7, 1.0, r / -inst.y), 1.0 - smoothstep(7900.0, 8700.0, r))) discard;
    } }
#endif
#ifdef NEARD
  if (IN_SHADOW_PASS) DEPTH = FRAGCOORD.z; else { vec4 q = PROJECTION_MATRIX * vec4(0.0, 0.0, min(VERTEX.z + lift(VERTEX.z, v_kb.y), -0.3), 1.0); DEPTH = v_kb.y == 0.0 ? FRAGCOORD.z : q.z / q.w; }
#endif
  vec3 c = COLOR.rgb; int mb = int(v_ex.y), mode = mb & 15, mat = int(v_mat.x), tb = int(v_mat.y); float gloss = 0.04, cav = 1.0, ev = 0.0; vec3 glow = vec3(0.0), inside = vec3(0.0); float pane = 0.0, up = 0.0, sheen = 0.5; ivec2 pid = ivec2(0);   // pane: how much of the pixel is glass
  vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), N = dot(v_n, v_n) > 0.1 ? normalize((VIEW_MATRIX * vec4(v_n, 0.0)).xyz) : normalize(cross(dx, dy)); if (dot(N, VIEW) < 0.0) N = -N;
  if (mode == 4) {
    int sty = (tb & 7) | ((mb >> 4) << 3), tone = (tb >> 3) & 15; bool mixed = (tb & 128) != 0; vec2 g = UV * vec2(sty == 2 ? 8.0 : 4.0, 4.0), w = min(fwidth(g), vec2(64.0)); ivec2 ci = ivec2(floor(g)); float px = max(w.x, w.y);
    vec4 gl, fr; vec3 gc, fv; float wall, lit, pm, off = sty == 1 ? 27.0 / 64.0 : 0.0;
    if (sty == 2) { gl = vec4(0.0625, 1.0, 0.265625, 1.0); fr = gl; gc = vec3(0.35, 0.44, 0.54); wall = 0.78; fv = vec3(1.16); pm = 0.5; lit = step(hi3((ci.x & 7) >> 1, ci.y & 3, 21), 0.5) * win_on(ivec2(ci.x >> 1, ci.y)); }
    else if (sty == 3) { gl = vec4(7.0, 57.0, 41.0, 54.0) / 64.0; fr = vec4(6.0, 58.0, 40.0, 55.0) / 64.0; gc = vec3(0.3, 0.36, 0.42); wall = 0.95; fv = vec3(1.1); pm = 0.25; lit = step(hi3(ci.x & 3, ci.y & 3, 31), 0.25) * win_on(ci); }
    else if (sty == 4) { gl = vec4(0.0, 1.0, 0.36, 0.86); fr = gl; gc = vec3(0.2, 0.21, 0.23); wall = 0.92; fv = vec3(0.92); pm = 0.55; lit = 0.55; }
    else if (sty == 5) { gl = vec4(24.0, 40.0, 19.0, 48.0) / 64.0; fr = vec4(21.0, 43.0, 15.0, 51.0) / 64.0; gc = vec3(0.3, 0.36, 0.46); wall = 0.97; fv = vec3(1.26); pm = 0.42; lit = step(hi3(ci.x & 3, ci.y & 3, 11), 0.42) * win_on(ci); }
    else if (sty >= 8) { int k = min(sty - 8, F_WIN.length() - 1); gl = F_WIN[k]; fr = F_FRM[k]; gc = F_GLS[k]; wall = F_VAL[k].x; pm = F_VAL[k].y; fv = F_TRM[k]; off = F_VAL[k].z; lit = step(hi3(ci.x & 3, ci.y & 3, 11), pm) * win_on(ci); }
    else { gl = vec4(10.0, 28.0, 16.0, 53.0) / 64.0; fr = vec4(7.0, 30.0, 12.0, 58.0) / 64.0; gc = vec3(0.28, 0.34, 0.45); wall = 0.92; fv = vec3(1.14); pm = 0.42; lit = step(hi3(ci.x & 3, ci.y & 3, 11), 0.42) * win_on(ci); }
    float glass = pulse(g.x, w.x, gl.x, gl.y) * pulse(g.y, w.y, gl.z, gl.w), frame = max(0.0, pulse(g.x, w.x, fr.x, fr.y) * pulse(g.y, w.y, fr.z, fr.w) - glass);
    if (off > 0.0) { float g2 = pulse(g.x - off, w.x, gl.x, gl.y) * pulse(g.y, w.y, gl.z, gl.w); frame = max(frame, max(0.0, pulse(g.x - off, w.x, fr.x, fr.y) * pulse(g.y, w.y, fr.z, fr.w) - g2)); glass += g2; }
    if (mat == 5 || (v_ex.x > 0.0 && g.y >= v_ex.x / 255.0)) { glass = 0.0; frame = 0.0; }
    c *= wall * (1.0 - glass - frame) + fv * frame + gc * glass; gloss = mix(0.05, 0.9, glass);
    float lv = clamp(log2(max(w.x * 1.6, 1e-3)), 0.0, 4.0); int L = int(lv); if (sty != 4) lit = mix(L == 0 ? lit : lit_g(ci, L, sty, pm), lit_g(ci, L + 1, sty, pm), smoothstep(0.55, 1.0, fract(lv)));
    ivec2 gq = L == 0 ? ci : ivec2(ci.x >> L, ci.y >> max(L - 1, 0)); glow = win_col(tone, mixed, gq); ev = min(0.92, glass * lit * (1.0 + 1.1 * smoothstep(0.5, 3.0, px))) * v_ex.w / 255.0 * night_e * (0.8 + 0.2 * hi3(gq.x, gq.y, 139));
    pane = glass; pid = ci; up = g.y * (sty == 2 ? 3.8 : 2.9); sheen = sty == 2 || sty == 11 ? 1.0 : 0.65; inside = pow(glow, vec3(2.2)) * ev * 0.42 + gc * pm_room.rgb * 0.04 * glass; glow = vec3(0.0);
  } else if (mode > 0) {
    vec3 uvl = vec3(UV, v_ex.x); vec4 t = texture(tex, uvl); if (mode == 2 && t.a < 0.5) discard;
    vec4 m = texture(mat_tex, uvl); vec2 cut = vec2(0.0); int gk = -1; if (mode == 1) for (int k = 0; k < 7; k++) if (gnd_l[k] == int(v_ex.x)) gk = k;
    if (gk >= 0) {   // ground: its finer self, and close by a grain over it, turned, at four times the measure
      if (gk != 4) { float f = float(gk > 4 ? gk - 1 : gk) * 3.0; t.rgb = texture(fine_tex, vec3(UV, f)).rgb; m = vec4(texture(fine_tex, vec3(UV, f + 1.0)).rg, texture(fine_tex, vec3(UV, f + 2.0)).rg); if (gk == 0) t.rgb = mix(t.rgb, texture(fine_tex, vec3(mat2(vec2(0.8, -0.6), vec2(0.6, 0.8)) * UV * 0.37 + vec2(0.31, 0.17), f)).rgb, 0.18 + 0.25 * vn(v_w.xz * 0.001, 110)); }
      float near = 1.0 - smoothstep(7.0, 25.0, -VERTEX.z); if (near > 0.002) { const mat2 D = mat2(vec2(0.6, 0.8), vec2(-0.8, 0.6)); vec3 q = vec3(D * UV * 4.0 + vec2(0.53, 0.71), float(gnd_d[gk])); t.rgb *= mix(vec3(1.0), texture(tex, q).rgb * 2.0, 0.55 * near); cut = transpose(D) * (texture(mat_tex, q).rg * 2.0 - 1.0) * 0.7 * near; }
    }
    if (v_ex.x == grass) t.rgb = mix(t.rgb, texture(tex, vec3(mat2(vec2(0.8, -0.6), vec2(0.6, 0.8)) * UV * 0.37 + vec2(0.31, 0.17), v_ex.x)).rgb, 0.3 + 0.45 * vn(v_w.xz * 0.001, 110));   // so that the tiles don't show
    c *= t.rgb * 2.0 * (gk >= 0 ? mix(1.0, m.a, 0.7) : 1.0); gloss = m.b; cav = m.a;
    if (v_ex.x == grass) { vec2 q = v_w.xz * 0.001; float a = vn(q, 22) * 0.65 + vn(q, 90) * 0.35, b = vn(q, 310); c *= mix(vec3(1.0), vec3(1.14, 1.05, 0.74), smoothstep(0.56, 0.82, a) * 0.85) * mix(vec3(1.0), vec3(0.82, 0.98, 0.80), smoothstep(0.44, 0.18, a) * 0.8) * mix(vec3(1.0), vec3(0.80, 0.88, 0.77), smoothstep(0.62, 0.86, b) * 0.5); }
    int li = int(v_ex.x), sty = mode == 3 ? style_of(li) : 0; bool plain = li == fac_p.x || li == fac_p.y || li == fac_p.z || li == fac_n + 8; vec2 g = UV * vec2(sty == 2 ? 8.0 : 4.0, 4.0);
    if (sty > 0) {   // a near wall
      int part = part_of(sty, plain, g); c *= courses(part, g, cut); float wk = 1.0 - smoothstep(7.0, 25.0, -VERTEX.z);
      if (part > 0 && wk > 0.002) { vec2 q = UV * vec2(12.0, 8.0) + vec2(0.37, 0.61); float dl = float(part == 3 ? grain_l.y : part == 4 ? grain_l.z : grain_l.x); c *= mix(vec3(1.0), texture(tex, vec3(q, dl)).rgb * 2.0, 0.45 * wk); cut += (texture(mat_tex, vec3(q, dl)).rg * 2.0 - 1.0) * 0.3 * wk; }
    }
    vec2 nxy = (m.rg * 2.0 - 1.0 + cut) * (1.0 - smoothstep(60.0, 140.0, -VERTEX.z)) * (1.0 - 0.72 * pm_low), du = dFdx(UV), dv = dFdy(UV); vec3 p2 = cross(dy, N), p1 = cross(N, dx), T = p2 * du.x + p1 * dv.x, B = p2 * du.y + p1 * dv.y; float mx = max(dot(T, T), dot(B, B));
    if (mx > 1e-24) { float im = inversesqrt(mx); vec3 b = normalize(T * im * nxy.x + B * im * nxy.y + N * sqrt(max(0.05, 1.0 - dot(nxy, nxy)))); if (dot(b, N) > 0.2) N = b; }
    if (mode == 3) {
      vec3 flat_n = normalize(cross(dx, dy)); if (dot(flat_n, VIEW) < 0.0) flat_n = -flat_n;
      // the eye's ray in the wall's own measures: tiles across and up, and metres in, for each metre of its way
      vec3 a1 = cross(dy, flat_n), a2 = cross(flat_n, dx); float det = dot(dx, a1); det = abs(det) < 1e-12 ? 1e-12 : det; vec3 gu = (a1 * du.x + a2 * dv.x) / det, gv = (a1 * du.y + a2 * dv.y) / det, ray = -VIEW; vec3 r = vec3(dot(ray, gu), dot(ray, gv), -dot(ray, flat_n));
      if (sty > 0) {
        ivec2 wi = ivec2(floor(g)), id = sty == 2 ? ivec2(wi.x >> 1, wi.y) : wi; bool mixed = (tb & 128) != 0; vec3 tone = win_col((tb >> 3) & 15, mixed, id); float lamp = v_ex.w / 255.0 * night_e * win_on(id) * (0.8 + 0.2 * hi3(id.x, id.y, 139)), on = smoothstep(0.3, 0.7, t.a) * lamp;
        pane = plain ? 0.0 : smoothstep(0.62, 0.80, m.b); pid = wi; up = g.y * (sty == 2 ? 3.8 : 2.9); sheen = sty == 2 || sty == 11 ? 1.0 : sty == 14 ? 0.8 : 0.6;
        float wide = max(fwidth(g).x, fwidth(g).y), k = pm_rooms * (1.0 - smoothstep(0.10, 0.34, wide)); vec2 per = vec2(sty == 2 ? 4.0 : 4.0, 4.0);   // rooms to a tile
        vec3 far_off = pow(tone, vec3(2.2)) * on * 0.42 + pm_room.rgb * 0.02; inside = far_off; if (pane > 0.0 && k > 0.0) inside = mix(far_off, room(sty == 2 ? vec2(fract(g.x * 0.5), fract(g.y)) : fract(g), vec3(r.xy * per, r.z), id, sty, on, tone), k);
        ev = t.a * lamp * (1.0 - pane) * 0.55; glow = tone * min(t.rgb * 1.5, vec3(1.0));   // a blind or a curtain, lit from behind
        inside *= pane;
      } else if (li == fac_p.w) {   // a shop: its shelves stand half a metre behind the glass
        pane = smoothstep(0.80, 0.93, m.b) * step(0.21, fract(UV.y)); vec2 q = UV + r.xy / max(r.z, 0.25) * 0.5, tl = fract(q); float row = fract(UV.y), k = v_ex.w / 255.0 * night_e; vec3 tone = pow(TONES[min((tb >> 3) & 15, 11)], vec3(2.2)); pid = ivec2(floor(UV * vec2(2.0, 1.0))); up = 1.5; sheen = 0.6;
        vec4 s = textureGrad(tex, vec3(q, v_ex.x), dFdx(UV), dFdy(UV)); bool shelf = row < 0.77 && tl.y > 0.22 && tl.y < 0.76 && fract(q.x * 2.0) > 0.05; vec3 thing = shelf ? pow(clamp(s.rgb * 2.0 * 0.62, 0.0, 1.0), vec3(2.2)) : row < 0.77 ? vec3(0.05) : vec3(0.16);
        inside = pane * thing * (tone * k * 1.5 + pm_room.rgb * 0.45); ev = 0.0;
      } else { ev = t.a * v_ex.w / 255.0 * night_e; glow = win_col((tb >> 3) & 15, (tb & 128) != 0, ivec2(floor(UV * 4.0))) * min(t.rgb * 2.0, vec3(1.0)); }
      if (pane > 0.0) N = normalize(mix(N, flat_n, pane));
    }
  }
  if (mat == 8) {   // a spray on a bush or a hedge: cut out, and lit as part of it
    vec4 t = texture(leaf_tex, UV); vec2 px = fwidth(UV) * 512.0; if (t.a * (1.0 + 0.35 * max(0.0, log2(max(max(px.x, px.y), 1.0)))) < 0.5) discard; c *= t.rgb * vec3(1.80, 1.66, 1.20); gloss = 0.02; N = normalize((VIEW_MATRIX * vec4(v_n, 0.0)).xyz);
  }
  if (mat == 1) gloss = 0.93; else if (mat == 3) gloss = 0.95; else if (mat == 4) gloss = max(gloss, 0.55);
  NORMAL = N; ALBEDO = pow(clamp(c, 0.0, 1.0), vec3(2.2)) * (1.0 - 0.8 * ev); ROUGHNESS = clamp(1.0 - gloss * 0.92, 0.06, 1.0); METALLIC = mat == 4 ? 0.5 : 0.0; SPECULAR = mix(0.25, 0.7, gloss); AO = cav; AO_LIGHT_AFFECT = 0.3;
  if (mat == 7 || mat == 3) {   // water: open, or a pool (its tiles are painted, and it is never deep)
    float dist = -VERTEX.z, deep = mat == 7 ? UV.x : 0.5, edge = mat == 7 ? deep + 0.10 * (vn(v_w.xz * 0.001, 700) - 0.5) : 1.0; if (edge < 0.012) discard;   // (a bank that isn't drawn with a ruler)
    vec3 w = water_normal(v_w.xz, dist, mat == 7 ? deep : 0.15); if (pm_wet.y > 0.01 && dist < 26.0) { vec2 r = open_sky(v_w) ? rings(v_w.xz, pm_wet.y) * (1.0 - smoothstep(10.0, 26.0, dist)) : vec2(0.0); w = normalize(w + vec3(r.x, 0.0, r.y) * 0.22); }
    N = normalize((VIEW_MATRIX * vec4(w, 0.0)).xyz); NORMAL = N; if (mat == 7) { vec3 body = pow(clamp(c, 0.0, 1.0), vec3(2.2)); ALBEDO = mix(vec3(0.115, 0.105, 0.062), body * 0.42, smoothstep(0.0, 0.45, deep)); } else ALBEDO *= 0.8;
    ROUGHNESS = 0.05 + 0.13 * smoothstep(30.0, 900.0, dist); SPECULAR = 0.5; METALLIC = 0.0; AO = 1.0;
  }
  if (pm_wet.x > 0.001 && mat != 3 && mat != 7 && pane < 0.5) {   // rain: darker and smoother, a film of water over the grain, puddles where it is flat
    vec3 flat_v = normalize(cross(dx, dy)); if (dot(flat_v, VIEW) < 0.0) flat_v = -flat_v; float up = smoothstep(0.45, 0.9, (INV_VIEW_MATRIX * vec4(flat_v, 0.0)).y), soft = mode > 0 && v_ex.x == grass ? 0.3 : 1.0, w = pm_wet.x * mix(0.25, 1.0, up) * soft;
    ALBEDO *= 1.0 - 0.55 * w * (1.0 - gloss * 0.6); ROUGHNESS = mix(ROUGHNESS, min(ROUGHNESS, 0.20), w); SPECULAR = mix(SPECULAR, 0.5, w); vec3 wet_n = normalize(mix(N, flat_v, w * mix(0.8, 1.0, smoothstep(15.0, 70.0, -VERTEX.z))));
    if (up > 0.5 && soft > 0.9) {
      vec2 km = v_w.xz * 0.001; float pn = vn(km, 45) * 0.30 + vn(km, 130) * 0.35 + vn(km, 390) * 0.35, th = 0.59 - 0.14 * pm_wet.x, pool = smoothstep(th, th + 0.06, pn) * up * smoothstep(0.15, 0.5, pm_wet.x), near = 1.0 - smoothstep(10.0, 26.0, -VERTEX.z);
      vec2 r = near > 0.0 && pm_wet.y > 0.01 && open_sky(v_w) ? rings(v_w.xz, pm_wet.y) * near : vec2(0.0); wet_n = normalize(mix(wet_n, flat_v, pool) + (VIEW_MATRIX * vec4(r.x, 0.0, r.y, 0.0)).xyz * mix(0.10, 0.22, pool)); ROUGHNESS = mix(ROUGHNESS, 0.04, pool); ALBEDO *= 1.0 - 0.45 * pool;
    }
    N = wet_n; NORMAL = N;
  }
  if (pane > 0.004) {   // glass: what is in it is the sky or the street, what is behind it shines through
    vec2 tilt = vec2(hi3(pid.x, pid.y, 331), hi3(pid.x, pid.y, 332)) - 0.5; vec3 a = normalize(abs(N.y) < 0.99 ? cross(vec3(0.0, 1.0, 0.0), N) : vec3(1.0, 0.0, 0.0)); vec3 gn = normalize(N + (a * tilt.x + cross(N, a) * tilt.y) * (sheen > 0.9 ? 0.030 : 0.018));
    vec3 back = (INV_VIEW_MATRIX * vec4(reflect(-VIEW, gn), 0.0)).xyz; float sky_k = sky_in(back, up), f0 = 0.16 * sheen * sheen, fr = f0 + (1.0 - f0) * pow(1.0 - clamp(dot(gn, VIEW), 0.0, 1.0), 5.0);
    NORMAL = normalize(mix(N, gn, pane)); ALBEDO *= 1.0 - pane; ROUGHNESS = mix(ROUGHNESS, 0.07, pane); SPECULAR = mix(SPECULAR, sheen * mix(0.25, 1.0, sky_k), pane); AO = mix(AO, 1.0, pane); inside = inside * (1.0 - fr) + across(back, up, 0.05) * 0.8 * fr * (1.0 - sky_k) * pane;
  }
  EMISSION = inside + pow(clamp(glow, 0.0, 1.0), vec3(2.2)) * ev * 0.6 + pow(clamp(c, 0.0, 1.0), vec3(2.2)) * v_ex.z / 255.0 * (mat == 1 || v_ex.z < 180.0 ? 0.4 : 0.9) + ALBEDO * cav * given_back((INV_VIEW_MATRIX * vec4(N, 0.0)).xyz);
  vec3 ld, ls; lamps(v_w, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz, ROUGHNESS, CAMERA_POSITION_WORLD, ld, ls); EMISSION += ALBEDO * ld + ls * min(1.0, SPECULAR * 2.0);
#ifdef TRANS
  ALPHA = COLOR.a;
#endif
}
