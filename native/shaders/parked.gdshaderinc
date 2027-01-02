// What stands parked (cars.gd): a whole vehicle in one mesh, many of it at once. What a part is made of comes with its corners: CUSTOM0 its own colour and what
// tints it, CUSTOM1 its material, texture, and how that is used. INSTANCE_CUSTOM: the paint, and 1 for each of 16 its seats, 16 if one sees in, 32 if its second colour is gold.
// The materials are model.gdshaderinc's, version 0.1's.
#include "res://shaders/light.gdshaderinc"
#include "res://shaders/wet.gdshaderinc"
uniform sampler2DArray tex : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec2 eye;              // where you were when those close by were last chosen (cars.gd)
uniform vec2 from_to;          // m: this one is drawn from so far to so far
varying flat vec4 v_c; varying flat float v_k;
const vec3 CLOTH[6] = { vec3(131.0, 120.0, 109.0), vec3(109.0, 120.0, 131.0), vec3(165.0, 139.0, 108.0), vec3(141.0, 133.0, 122.0), vec3(91.0, 109.0, 138.0), vec3(140.0, 90.0, 82.0) };
void vertex() {
  vec4 a = floor(CUSTOM0 * 255.0 + 0.5), b = floor(CUSTOM1 * 255.0 + 0.5); int w = int(a.w), who = w & 7, s = int(INSTANCE_CUSTOM.w + 0.5); bool see = (s & 16) != 0; vec3 c = a.rgb / 255.0; float alpha = 1.0;
  if (who == 1) c *= INSTANCE_CUSTOM.rgb; else if (who == 2 && see) { c *= vec3(1.72, 1.4, 1.36); alpha = (w & 16) != 0 ? 0.6 : 0.68; } else if (who == 3) c *= CLOTH[(s & 15) % 6] / 255.0; else if (who == 4 && (s & 32) != 0) c *= vec3(201.0, 165.0, 74.0) / vec3(47.0, 93.0, 138.0); else if (who == 5 && see) alpha = 0.55;
  COLOR = vec4(c, 1.0); v_c = vec4(0.0, b.x, alpha, b.z * 256.0 + b.y); float d = distance(MODEL_MATRIX[3].xz, eye);
  v_k = from_to.y > 0.0 ? 1.0 - smoothstep(0.85 * from_to.y, from_to.y, distance(MODEL_MATRIX[3].xz, CAMERA_POSITION_WORLD.xz)) : 1.0; if (d < from_to.x || v_k <= 0.0 || ((w & 8) != 0 && see)) VERTEX = vec3(0.0);
}
void fragment() {
  if (!IN_SHADOW_PASS && too_close(VERTEX, FRAGCOORD.xy)) discard;
  if (v_k < 0.999 && fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))) >= v_k) discard;
  vec3 c = COLOR.rgb; int mode = int(v_c.w / 256.0), mat = int(v_c.y + 0.5); if (mode > 0) { vec4 t = texture(tex, vec3(UV, v_c.w - float(mode) * 256.0)); if (mode == 2 && t.a < 0.5) discard; c *= t.rgb * 2.0; }
  vec3 a = pow(clamp(c, 0.0, 1.0), vec3(2.2)); if (!FRONT_FACING) NORMAL = -NORMAL; if (dot(NORMAL, VIEW) < 0.0) NORMAL = -NORMAL;
  ALBEDO = a; EMISSION = a * given_back((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
  if (mat == 1) { ROUGHNESS = 0.06; SPECULAR = 0.8; } else if (mat == 2) { ROUGHNESS = 0.42; METALLIC = 0.15; CLEARCOAT = 0.8; CLEARCOAT_ROUGHNESS = 0.06; } else if (mat == 4) { ROUGHNESS = 0.32; METALLIC = 0.85; } else { ROUGHNESS = 0.8; SPECULAR = 0.3; }
  ROUGHNESS = mix(ROUGHNESS, min(ROUGHNESS, 0.24), pm_wet.x * 0.8);
  vec3 ld, ls; lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz, mat == 2 ? 0.16 : ROUGHNESS, CAMERA_POSITION_WORLD, ld, ls); EMISSION += a * ld + ls;
#ifdef TRANS
  ALPHA = v_c.z;
#endif
}
