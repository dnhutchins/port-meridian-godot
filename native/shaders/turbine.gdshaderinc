// Wind turbines (drawTurbine), one mesh for near and far: it turns by the clock, and no part of it gets thinner than about a pixel.
// The transform's first column: which way it looks, where its blades stand. UV.x: 0 the tower, 1 its head, 2 a blade, 3 the spinner; VERTEX as that part needs it
#include "res://shaders/light.gdshaderinc"
#include "res://shaders/wet.gdshaderinc"
uniform vec3 cam; uniform float focal_px; uniform float clock;
varying flat vec3 v_c;
void vertex() {
  vec3 at = MODEL_MATRIX[3].xyz, v = VERTEX, n = NORMAL; float yaw = MODEL_MATRIX[0].x, px = distance(at.xz, cam.xz) * 1.1 / focal_px; vec3 f = vec3(cos(yaw), 0.0, sin(yaw)), s = vec3(-f.z, 0.0, f.x), w, hub = at + vec3(0.0, 80.0, 0.0); int part = int(UV.x + 0.5);
  if (part == 0) { float r = v.y < 0.5 ? max(2.1, px) : max(1.218, px * 0.8); w = at + vec3(v.x * r, v.y < 0.5 ? -0.5 : 78.6, v.z * r); v_c = vec3(0.902, 0.910, 0.898); }
  else if (part == 1) { w = hub - f * 1.2 + f * v.x + s * v.z + vec3(0.0, v.y, 0.0); n = f * n.x + s * n.z + vec3(0.0, n.y, 0.0); v_c = vec3(0.882, 0.890, 0.878); }
  else if (part == 2) { float a = clock * 1.6 + MODEL_MATRIX[0].y + UV.y * 2.0944, c = cos(a), q = sin(a), e = v.y * max(1.0, px * 2.0); w = hub + f * 4.4 + s * (c * v.x - q * e) + vec3(0.0, q * v.x + c * e, 0.0); n = f; v_c = vec3(0.933, 0.941, 0.929); }
  else { w = hub + f * (4.4 + v.x) + s * v.y + vec3(0.0, v.z, 0.0); n = f * n.x + s * n.y + vec3(0.0, n.z, 0.0); v_c = vec3(0.914, 0.922, 0.910); }
  VERTEX = (VIEW_MATRIX * vec4(w, 1.0)).xyz; NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
}
void fragment() {
  if (dot(NORMAL, VIEW) < 0.0) NORMAL = -NORMAL; vec3 a = pow(v_c, vec3(2.2)), ld, ls, n = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz; ALBEDO = a; ROUGHNESS = mix(0.8, 0.4, pm_wet.x); SPECULAR = 0.3; EMISSION = a * given_back(n);
  lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, n, (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz, 0.8, CAMERA_POSITION_WORLD, ld, ls); EMISSION += a * ld + ls;
}
