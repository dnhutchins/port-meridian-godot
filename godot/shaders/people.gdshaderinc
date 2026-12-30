// People (People.cs). A corner stands as in the file, in the game's axes (x ahead, y to the side, z up) and tenths of a metre; up to four bones
// move it. A bone is three rows of a matrix, from the figure at rest to where it is now. CUSTOM0 the bones, CUSTOM1 how much of each, CUSTOM2 which of
// the person's nine colours it takes (9: its own) and what it is made of. INSTANCE_CUSTOM: the person's line in the texture, their share of the screen door.
#include "res://shaders/light.gdshaderinc"
#include "res://shaders/wet.gdshaderinc"
uniform sampler2D bones : filter_nearest, repeat_disable;
varying flat vec2 v_is; varying vec3 v_rest; varying vec3 v_wn;
void vertex() {
  int who = int(INSTANCE_CUSTOM.x + 0.5), slot = int(CUSTOM2.x * 255.0 + 0.5); ivec4 b = ivec4(CUSTOM0 * 255.0 + 0.5); vec4 q = vec4(VERTEX, 1.0), m = vec4(NORMAL, 0.0); vec3 p = vec3(0.0), n = vec3(0.0);
  for (int k = 0; k < 4; k++) {
    float w = CUSTOM1[k]; if (w < 0.002) continue; int i = b[k] * 3; vec4 r0 = texelFetch(bones, ivec2(i, who), 0), r1 = texelFetch(bones, ivec2(i + 1, who), 0), r2 = texelFetch(bones, ivec2(i + 2, who), 0);
    p += w * vec3(dot(r0, q), dot(r1, q), dot(r2, q)); n += w * vec3(dot(r0, m), dot(r1, m), dot(r2, m));
  }
  v_rest = VERTEX; v_is = vec2(CUSTOM2.y * 255.0, INSTANCE_CUSTOM.y); if (slot < 9) COLOR.rgb *= texelFetch(bones, ivec2(63 + slot, who), 0).rgb;
  vec3 at = (MODEL_MATRIX * vec4(p.xzy * 0.1, 1.0)).xyz; v_wn = n.xzy; VERTEX = (VIEW_MATRIX * vec4(at, 1.0)).xyz; NORMAL = normalize((VIEW_MATRIX * vec4(v_wn, 0.0)).xyz);
}
float hash2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash2(i), hash2(i + vec2(1.0, 0.0)), f.x), mix(hash2(i + vec2(0.0, 1.0)), hash2(i + vec2(1.0, 1.0)), f.x), f.y); }
void fragment() {
  if (v_is.y < 0.999) { float door = fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))); if (v_is.y >= 0.0 ? door >= v_is.y : door < -v_is.y) discard; }   // under 0: the part of the door the other level of detail leaves
  if (dot(NORMAL, VIEW) < 0.0) NORMAL = -NORMAL;
  vec3 c = COLOR.rgb, r = v_rest; int fin = int(v_is.x + 0.5);   // far: how far off it looks (through a long lens things are nearer)
  float far = length(VERTEX) * 21.6 / PROJECTION_MATRIX[1][1], nr = 1.0 - smoothstep(18.0, 60.0, far), md = 1.0 - smoothstep(60.0, 220.0, far), rim = pow(1.0 - max(dot(NORMAL, VIEW), 0.0), 3.0), rough = 0.85, bump = 0.0; vec2 q = vec2(r.x + r.y, r.z); SPECULAR = 0.3;
  if (fin == 1 || fin == 8) {   // cloth, and a rib
    c *= 1.0 + 0.10 * (vn(q * 34.0) - 0.5) * nr + 0.07 * (vn(q * 3.1) - 0.5) * md; c += c * rim * 0.25; rough = 0.92;
    if (fin == 8) c *= 1.0 - 0.13 * (0.5 - 0.5 * cos(abs(r.y) < 2.1 ? atan(r.y, r.x) * 70.0 : r.x * 46.0)) * (1.0 - smoothstep(30.0, 90.0, far));
  } else if (fin == 2) { c *= 1.0 + 0.05 * (vn(q * 24.0) - 0.5) * nr; rough = 0.52; SPECULAR = 0.42; BACKLIGHT = vec3(0.10, 0.028, 0.016); }   // skin: light comes red through its edges
  else if (fin == 3) {   // hair: strands, and a shine across them
    float s = vn(vec2(atan(r.y, r.x) * 22.0 + r.y * 13.0, r.z * 2.2 + r.x * 1.6)) - 0.5, f = vn(vec2(r.y * 46.0 + r.x * 7.0, r.z * 5.0 + r.x * 4.0)) - 0.5; c *= 1.0 + (0.5 * s + 0.45 * f * nr) * md * mix(1.0, 0.4, smoothstep(0.2, 0.7, c.g)); NORMAL = normalize(NORMAL + vec3(s, f, s) * 0.3 * md); rough = 0.46; SPECULAR = 0.5;
  } else if (fin == 4) { c *= 1.0 + (0.20 * (vn(vec2(q.x * 30.0, q.y * 4.5)) - 0.5) + 0.05 * sin((q.x + q.y) * 150.0) * nr) * md; rough = 0.94; SPECULAR = 0.2; }   // denim: long slubs, a slanting twill close by
  else if (fin == 5) { c *= 1.0 + 0.16 * (vn(q * 9.0) - 0.5) * md; rough = 0.5; SPECULAR = 0.5; }   // leather
  else if (fin == 6) { rough = 0.06; SPECULAR = 0.6; }   // an eye
  else if (fin == 7) { rough = 0.28; METALLIC = 0.85; }
  float wet = pm_wet.x * smoothstep(-0.2, 0.8, v_wn.y); if (fin != 6) { c *= 1.0 - 0.22 * wet; rough = mix(rough, min(rough, 0.38), wet * 0.7); }   // what the rain falls on
  vec3 a = pow(clamp(c, 0.0, 1.0), vec3(2.2)), wn = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz; ALBEDO = a; ROUGHNESS = rough; EMISSION = a * given_back(wn);
  vec3 ld, ls; lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, wn, (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz, rough, CAMERA_POSITION_WORLD, ld, ls); EMISSION += a * ld + ls;
}
