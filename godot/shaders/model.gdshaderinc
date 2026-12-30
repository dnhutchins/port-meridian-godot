// A vehicle's parts, each kind of part one MultiMesh. INSTANCE_CUSTOM: glow, material (1 glass, 2 paint, 4 metal), alpha,
// texture layer + 256 * mode. COLOR is the part's own times the vehicle's.
#include "res://shaders/light.gdshaderinc"
#include "res://shaders/wet.gdshaderinc"
uniform sampler2DArray tex : filter_linear_mipmap_anisotropic, repeat_enable;
varying flat vec4 v_c;
void vertex() { v_c = INSTANCE_CUSTOM; }
void fragment() {
  if (!IN_SHADOW_PASS && too_close(VERTEX, FRAGCOORD.xy)) discard;
  vec3 c = COLOR.rgb; int mode = int(v_c.w / 256.0), mat = int(v_c.y + 0.5); if (mode > 0) { vec4 t = texture(tex, vec3(UV, v_c.w - float(mode) * 256.0)); if (mode == 2 && t.a < 0.5) discard; c *= t.rgb * 2.0; }
  vec3 a = pow(clamp(c, 0.0, 1.0), vec3(2.2)); if (!FRONT_FACING) NORMAL = -NORMAL; if (dot(NORMAL, VIEW) < 0.0) NORMAL = -NORMAL;
  ALBEDO = a; float hi = max(c.r, max(c.g, c.b)), sat = hi > 0.0 ? 1.0 - min(c.r, min(c.g, c.b)) / hi : 0.0;   // (a coloured lamp as strong as a white one would turn white)
  EMISSION = pow(max(c, 0.0), vec3(2.2)) * v_c.x * mix(2.5, 1.0, sat) + a * given_back((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
  if (mat == 1) { ROUGHNESS = 0.06; SPECULAR = 0.8; } else if (mat == 2) { ROUGHNESS = 0.42; METALLIC = 0.15; CLEARCOAT = 0.8; CLEARCOAT_ROUGHNESS = 0.06; } else if (mat == 4) { ROUGHNESS = 0.32; METALLIC = 0.85; } else { ROUGHNESS = 0.8; SPECULAR = 0.3; }
  ROUGHNESS = mix(ROUGHNESS, min(ROUGHNESS, 0.24), pm_wet.x * 0.8);
  vec3 ld, ls; lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz, mat == 2 ? 0.16 : ROUGHNESS, CAMERA_POSITION_WORLD, ld, ls); EMISSION += a * ld + ls;
#ifdef TRANS
  ALPHA = v_c.z;
#endif
}
