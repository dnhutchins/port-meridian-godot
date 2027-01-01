// The light that comes back from what the sun shines on: the ground from below, and the sunny side of a street into the shady one.
// Worked out from the way a surface faces, so it costs nothing and needs no card for it; screen-space or SDFGI light goes on top.
global uniform vec3 pm_bounce;   // what sunny ground gives back (0 at night)
global uniform vec3 pm_to_sun;   // along the ground
global uniform float pm_close;   // seen from behind: what stands right before the lens (a post, a parked van) is thin up to so far off (m); 0 from a seat
bool too_close(vec3 at, vec2 pixel) { float d = length(at) / max(pm_close, 0.01); return d < 1.0 && fract(52.9829189 * fract(dot(floor(pixel), vec2(0.06711056, 0.00583715)))) >= smoothstep(0.35, 1.0, d); }
global uniform float pm_low;     // 1 with the sun on the horizon: bumps made for a high sun would throw waves over the road
vec3 given_back(vec3 n) { return pm_bounce * (0.55 * clamp(0.55 - 0.45 * n.y, 0.0, 1.0) + 0.5 * max(0.0, -dot(n, pm_to_sun)) * (1.0 - abs(n.y))); }

// The lights that stand still (Lamps.cs): street lamps, masts, tunnels, shops, entrances, roof signs. Not Godot's own lights: there are
// hundreds in view, and a lamp left out because there are too many goes on and off as you drive. Every square of 16 m knows the eight
// that matter there; each comes in over the last fifth of its way. The nearest street lamps are Godot's as well, for their shadows:
// what those give is left out here (pm_near), so that one becomes the other without a step.
global uniform sampler2D pm_lamps : filter_nearest, repeat_disable;   // four texels a light: place and reach · colour and how far off it is seen · direction and its cone's edge · lowest place it reaches, kind
global uniform sampler2D pm_lamp_grid : filter_nearest, repeat_disable;
global uniform sampler2D pm_lamp_walls : filter_linear, repeat_enable;   // a row for each street lamp: how far off the walls are, in 64 directions (frame.js, __walls)
global uniform vec4 pm_lamp_at;   // the grid's corner in the scene (m), how bright the lamps burn, a square's side
global uniform vec4 pm_near;      // round where, and how far, the lamps are Godot's
// p, n, v: a place, the way it faces, the way to the eye; dif is for its colour, spec what it mirrors. No n: something small in the air.
void lamps(vec3 p, vec3 n, vec3 v, float rough, vec3 cam, out vec3 dif, out vec3 spec) {
  dif = spec = vec3(0.0); if (pm_lamp_at.z <= 0.001) return;
  ivec2 size = textureSize(pm_lamp_grid, 0), c = ivec2(floor((p.xz - pm_lamp_at.xy) / pm_lamp_at.w)); if (c.x < 0 || c.y < 0 || c.x >= size.x || c.y * 2 >= size.y) return;
  bool faces = dot(n, n) > 0.5; float al = max(rough * rough, 0.015), a2 = al * al, nv = max(dot(n, v), 0.05); bool done = false;
  for (int k = 0; k < 2 && !done; k++) {
    vec4 four = texelFetch(pm_lamp_grid, ivec2(c.x, c.y * 2 + k), 0);
    for (int i = 0; i < 4; i++) {
      int id = int(four[i]) - 1; if (id < 0) { done = true; break; } ivec2 t = ivec2((id & 255) * 4, id >> 8);
      vec4 a = texelFetch(pm_lamps, t, 0); vec3 l = a.xyz + vec3(pm_lamp_at.x, 0.0, pm_lamp_at.y) - p; float d2 = dot(l, l); if (d2 >= a.w * a.w) continue;
      float d = sqrt(d2); l /= max(d, 1e-3); float nl = faces ? dot(n, l) : 0.5; if (nl <= 0.0) continue;   // (the cheapest to rule out comes first: most lamps of a square don't reach a place)
      vec4 q = texelFetch(pm_lamps, t + ivec2(2, 0), 0); float f = 1.0; if (q.w > -1.5) { float e = (1.0 - dot(-l, q.xyz)) / (1.0 - q.w); if (e >= 1.0) continue; f -= pow(max(e, 1e-4), 0.8); }
      vec4 z = texelFetch(pm_lamps, t + ivec2(3, 0), 0); if (p.y < z.x) continue;
      if (z.y < 0.5) {   // a street lamp. The nearest are Godot's; and a wall between: no light behind it. The way there is |x| + |z|, which makes it even along a wall
        if (pm_near.w > 0.0) { f *= smoothstep(0.75 * pm_near.w, pm_near.w, distance(a.xyz + vec3(pm_lamp_at.x, 0.0, pm_lamp_at.y), pm_near.xyz)); if (f <= 0.0) continue; }
        vec2 w = -l.xz * d; float s = abs(w.x) + abs(w.y); if (s > 1.0) { float u = w.y >= 0.0 ? 1.0 - w.x / s : 3.0 + w.x / s, k = textureLod(pm_lamp_walls, vec2((u * 16.0 + 0.5) / 64.0, (float(id) + 0.5) / 4096.0), 0.0).r; if (k > 0.0) f *= 1.0 - smoothstep(0.5, 1.1, s - 2.0 / k); }
        if (f <= 0.0) continue;
      }
      vec4 b = texelFetch(pm_lamps, t + ivec2(1, 0), 0); float nd = d2 / (a.w * a.w); nd = 1.0 - nd * nd; f *= nd * nd * pow(max(d, 0.3), -1.1) * (1.0 - smoothstep(0.8 * b.w, b.w, distance(l.xz * d + p.xz, cam.xz)));   // as Godot's own
      dif += b.rgb * f * nl;
      if (faces) { vec3 h = normalize(l + v); float nh = max(dot(n, h), 0.0), e = nh * nh * (a2 - 1.0) + 1.0; spec += b.rgb * f * nl * a2 / (e * e) * 0.5 / mix(2.0 * nl * nv, nl + nv, al) * (0.04 + 0.96 * pow(1.0 - max(dot(v, h), 0.0), 5.0)); }
    }
  }
  dif *= pm_lamp_at.z; spec = min(spec * pm_lamp_at.z, vec3(12.0));
}
