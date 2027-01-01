// Walls and windows up close (stage 1, step 3): what the browser's shader draws on a near wall (brick courses, siding laps, grain),
// and what it can't: rooms behind the glass, and glass that reflects the sky or the buildings opposite.
// g: bays across (a tower's columns) and floors up, as the facade textures have them; a window is where the texture says glass.
uniform ivec4 fac_l;       // the layers of the four old facades: brick, tower, shed, house
uniform ivec4 fac_p;       // their plain ones (brick, shed, house), and the shopfront
uniform int fac_n;         // the first of the eight newer ones; after them stucco's plain one
uniform ivec4 grain_l;     // stone, wood, metal
global uniform vec4 pm_room;   // daylight that reaches a room; a clock (0: standing still)
global uniform float pm_rooms;  // 0: none (Quality.cs)
global uniform vec3 pm_city;   // what the buildings opposite give back

float hs(ivec2 c, int k) { return hi3(c.x, c.y, k); }
int style_of(int li) { return li == fac_l.x || li == fac_p.x ? 1 : li == fac_l.y ? 2 : li == fac_l.z || li == fac_p.y ? 3 : li == fac_l.w || li == fac_p.z ? 5 : li >= fac_n && li < fac_n + 8 ? 8 + li - fac_n : li == fac_n + 8 ? 9 : 0; }

// ---- a room: a box a bay wide (a tower's: two columns), a floor high. f: where in its front the eye's ray comes in, r: how far the
// ray goes across, up (in rooms) and in (metres) for each metre of its way
vec3 room(vec2 f, vec3 r, ivec2 id, int sty, float lit, vec3 tone) {
  bool home = sty == 1 || sty == 5 || sty == 8 || sty == 9 || sty == 15, works = sty == 3 || sty == 13; float deep = (home ? 4.2 : 6.5) + 2.0 * hs(id, 301), h1 = hs(id, 302), h2 = hs(id, 303), h3 = hs(id, 304);
  r.z = max(r.z, 1e-3); vec2 lo = vec2(0.015, 0.05), hi = vec2(0.985, 0.94); f = clamp(f, lo, hi);
  float tx = abs(r.x) < 1e-5 ? 1e5 : ((r.x > 0.0 ? hi.x : lo.x) - f.x) / r.x, ty = abs(r.y) < 1e-5 ? 1e5 : ((r.y > 0.0 ? hi.y : lo.y) - f.y) / r.y, tz = deep / r.z, t = min(tz, min(tx, ty));
  vec2 q = f + r.xy * t; float z = r.z * t, w = z / deep;
  vec3 paint = home ? mix(vec3(0.62, 0.54, 0.44), mix(vec3(0.46, 0.55, 0.52), vec3(0.66, 0.48, 0.42), h2), h1) : works ? vec3(0.42, 0.40, 0.37) : mix(vec3(0.66, 0.66, 0.62), vec3(0.50, 0.56, 0.62), h1 * h1), c = paint; float shine = 0.0;
  if (t == ty) {
    if (r.y > 0.0) {   // the ceiling, and what hangs there
      c = vec3(0.72); vec2 p = vec2(q.x, z); if (home) shine = 1.0 - smoothstep(0.35, 0.55, length((p - vec2(0.5, deep * 0.45)) * vec2(4.3, 1.0))); else { vec2 e = abs(fract(vec2(p.x * 2.0, p.y / 2.2)) - 0.5); shine = step(e.x, works ? 0.06 : 0.17) * step(e.y, 0.30); }
    } else c = home ? mix(vec3(0.30, 0.20, 0.13), vec3(0.34, 0.31, 0.28), step(0.5, h3)) * (0.9 + 0.1 * step(0.5, fract(q.x * 12.0))) : vec3(0.22, 0.23, 0.25);
  } else if (t == tz) {   // the back wall: a door, or a picture, or shelves
    float dx = q.x - 0.22 - 0.5 * h2; if (h3 < 0.5) { if (abs(dx) < 0.10 && q.y < 0.74) c = home ? vec3(0.36, 0.25, 0.17) : vec3(0.30, 0.31, 0.33); }
    else if (home) { if (abs(dx) < 0.14 && abs(q.y - 0.58) < 0.12) c = 0.7 * vec3(hs(id, 305), hs(id, 306), hs(id, 307)); } else if (q.y < 0.72 && abs(dx) < 0.3) { ivec2 b = ivec2(floor(vec2(q.x * 46.0, q.y * 9.0))); c = fract(q.y * 9.0) < 0.12 ? vec3(0.4) : vec3(0.25) + 0.35 * vec3(hs(b, 308), hs(b, 309), hs(b, 310)); }
  } else c *= 0.86;
  // something standing in the room, flat, facing the window
  float zf = deep * (0.22 + 0.4 * h2), tf = zf / r.z; vec2 p = f + r.xy * tf; float x = p.x - 0.3 - 0.4 * h1; bool on = false; vec3 k = vec3(0.0); float glow_f = 0.0;
  if (tf < t) {
    if (home) {
      if (h3 < 0.55) { on = abs(x) < 0.27 && p.y < 0.30 || abs(abs(x) - 0.25) < 0.035 && p.y < 0.35; k = 0.42 * vec3(0.35 + 0.65 * hs(id, 311), 0.35 + 0.5 * hs(id, 312), 0.35 + 0.5 * hs(id, 313)); }   // a sofa
      else { on = abs(x) < 0.30 && abs(p.y - 0.29) < 0.02 || abs(abs(x) - 0.26) < 0.015 && p.y < 0.29; k = vec3(0.24, 0.15, 0.09); }                                                                 // a table
      float lx = x - (h2 < 0.5 ? 0.36 : -0.36); if (abs(lx) < 0.06 - 0.10 * (p.y - 0.60) && p.y > 0.50 && p.y < 0.62) { on = true; k = vec3(0.75, 0.62, 0.45); glow_f = 1.0; } else if (abs(lx) < 0.008 && p.y < 0.5) { on = true; k = vec3(0.1); }   // a standing lamp
    } else if (!works) { float d = fract(p.x * 2.0) - 0.5; on = abs(d) < 0.42 && abs(p.y - 0.28) < 0.02 || abs(abs(d) - 0.38) < 0.02 && p.y < 0.28 || abs(d) < 0.15 && abs(p.y - 0.42) < 0.07 || abs(d + 0.05) < 0.12 && p.y < 0.36 && h3 < 0.6; k = abs(p.y - 0.42) < 0.07 && abs(d) < 0.15 ? vec3(0.05) : vec3(0.20, 0.19, 0.19); }   // desks and their screens
    else { on = p.y < 0.2 + 0.4 * hs(ivec2(int(floor(p.x * 5.0)), id.y), 314); k = vec3(0.26, 0.21, 0.16); }                                                                                       // racks
  }
  if (on) { c = k; z = zf; q = p; w = z / deep; shine = 0.0; }
  c = pow(c, vec3(1.6)); vec3 wc = pow(tone, vec3(2.2));
  float bulb = 0.75 / (0.75 + 2.2 * ((q.x - 0.5) * (q.x - 0.5) + (q.y - 0.95) * (q.y - 0.95) + (home ? (w - 0.45) * (w - 0.45) : 0.12)));
  vec3 a = c * wc * bulb * 1.15 + wc * (shine * (home ? 2.6 : 1.9) + glow_f * 1.3), d = c * pm_room.rgb * (0.02 + 0.15 * exp(-z * 0.6));   // its lamps; and by day, what comes in
  float tv = 0.0; if (home && hs(id, 315) < 0.16) { float s = floor(pm_room.w * 3.0); tv = 0.5 + 0.5 * hi3(id.x * 7 + id.y, int(s), 316); }   // a television, when the lamps are out
  return a * lit + d + (1.0 - lit) * tv * min(1.0, 20.0 * max(0.0, 0.04 - pm_room.g)) * c * vec3(0.30, 0.48, 1.0) * 0.8 / (0.5 + 3.0 * (w - 0.7) * (w - 0.7) + 2.0 * (q.y - 0.4) * (q.y - 0.4));
}
// how much of the sky is in the glass, not the buildings opposite: r the mirrored ray (world), up: how high over the street the pane is (m)
float sky_in(vec3 r, float up) {
  float az = atan(r.z, r.x) * 5.0, e = r.y / max(length(r.xz), 1e-3), k = floor(az), line = (24.0 + 34.0 * hi3(int(k), 5, 321) - up) / 30.0;
  return smoothstep(line - 0.03, line + 0.03, e);
}

// what is there instead of the sky: a front of its own colour, with rows of darker windows, some of them lit at night
vec3 across(vec3 r, float up, float wide) {
  float az = atan(r.z, r.x) * 5.0, k = floor(az), h = hi3(int(k), 7, 322), e = r.y / max(length(r.xz), 1e-3); vec2 g = vec2(fract(az) * (5.0 + floor(4.0 * h)), (e * 30.0 + up) / 3.2), w = max(fwidth(g), vec2(wide)); float win = pulse(g.x, w.x, 0.2, 0.8) * pulse(g.y, w.y, 0.3, 0.85);
  vec3 c = mix(mix(vec3(1.15, 0.95, 0.78), vec3(0.85, 0.95, 1.10), h), vec3(0.85, 0.52, 0.38), step(0.75, hi3(int(k), 9, 323))) * (0.55 + 0.7 * hi3(int(k), 11, 324)); if (e * 30.0 + up < 0.0) return pm_city * vec3(0.40, 0.42, 0.45);
  return pm_city * c * (1.0 - 0.72 * win) + win * step(0.72, hi3(int(floor(g.x)) + int(k) * 16, int(floor(g.y)), 325)) * vec3(0.30, 0.24, 0.15) * max(0.0, 1.0 - 12.0 * pm_city.g);
}

// ---- the wall itself. Which part of it a point is on: 0 not plain wall, 1 brick, 2 stone or plaster, 3 siding, 4 sheet metal (textures.js, WALL; facades.js)
bool in_r(vec2 q, vec4 r) { return q.x >= r.x && q.x < r.y && q.y >= r.z && q.y < r.w; }
int part_of(int sty, bool plain, vec2 g) {
  vec2 q = fract(g) * 64.0;
  if (sty == 1) { if (q.y < 2.0) return 2; if (!plain) for (float o = 0.0; o < 28.0; o += 27.0) if (in_r(q, vec4(7.0 + o, 31.0 + o, 12.0, 15.0)) || in_r(q, vec4(9.0 + o, 29.0 + o, 15.0, 54.0)) || in_r(q, vec4(8.0 + o, 30.0 + o, 54.0, 59.0))) return 0; return 1; }
  if (sty == 2) return q.x * 0.5 >= 2.0 && q.y < 16.0 ? 2 : 0;
  if (sty == 3) return !plain && in_r(q, vec4(6.0, 58.0, 40.0, 55.0)) ? 0 : 4;
  if (sty == 5) { if (q.y < 3.0) return 0; if (!plain && (in_r(q, vec4(21.0, 43.0, 15.0, 52.0)) || in_r(q, vec4(14.0, 50.0, 18.0, 49.0)))) return 0; return 3; }
  if (sty >= 8) { if (plain) return 2; int k = sty - 8; q /= 64.0; if (in_r(q, F_FRM[k]) || F_VAL[k].z > 0.0 && in_r(q - vec2(F_VAL[k].z, 0.0), F_FRM[k])) return 0; return int(F_VAL[k].w + 0.5); }
  return 0;
}
// brick courses (37 a floor, 19 stretchers a bay) and siding laps at true size: the colour's factor, and the bump
vec3 courses(int part, vec2 g, inout vec2 bump) {
  vec2 gw = fwidth(g); const float JH = 0.133, JV = 0.044, JF = 0.133 + 0.867 * 0.044; const vec3 MORT = vec3(1.12, 1.14, 1.16);
  if (part == 1) {
    float cu = (fract(g.y) * 64.0 - 2.0) * (37.0 / 62.0), kf = floor(g.y) * 37.0 + floor(cu), cs = kf + fract(cu), wcs = gw.y * (64.0 * 37.0 / 62.0), bs = g.x * 19.0 + 0.5 * mod(kf, 2.0), wbs = gw.x * 19.0;
    float j = pulse(cs, wcs, 0.0, JH); j += (1.0 - j) * pulse(bs, wbs, 0.0, JV); float aa = 1.0 - smoothstep(0.35, 0.9, max(wbs, wcs)), id = hi3(int(floor(bs)), int(kf), 143), sh = 1.0 + aa * (0.22 * (id - 0.5) - (id > 0.94 ? 0.16 : 0.0) + 0.0096);
    float ny = fract(cs), nx = fract(bs), d1 = (ny - JH) / 0.06, d2 = (ny - floor(ny + 0.5)) / 0.06, d3 = (nx - JV) / 0.02, d4 = (nx - floor(nx + 0.5)) / 0.02;
    bump.y -= (exp(-d1 * d1) - exp(-d2 * d2)) * 0.5 * (1.0 - smoothstep(0.03, 0.15, wcs)); bump.x -= (exp(-d3 * d3) - exp(-d4 * d4)) * 0.5 * (1.0 - smoothstep(0.01, 0.06, wbs));
    return mix((vec3(1.0) - JF * MORT) / (1.0 - JF) * sh, MORT, j);
  }
  if (part == 3) { float bc = (fract(g.y) * 64.0 - 3.0) * 0.25, wb = gw.y * 16.0, f = fract(bc), s = pulse(bc, wb, 0.0, 0.11), ab = 1.0 - smoothstep(0.15, 0.6, wb); return vec3(mix(mix(1.01, 1.06 - 0.1 * clamp((f - 0.11) / 0.89, 0.0, 1.0), ab), 0.70, s) / 0.976); }
  return vec3(1.0);
}
