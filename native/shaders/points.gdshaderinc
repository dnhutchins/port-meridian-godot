// Points that shine by themselves (lights.cpp, Picture::Point): beacons on towers, an airport's lights, lamps of raised roads far off, the lit lamp of a
// signal. Each is a small square that faces you, never less than about a pixel; what makes it change is worked out here, so that nothing has to be sent anew.
// The transform's columns: size, least size on the screen, how far it is seen · its other colour · from how far off, and the way a signal looks (x, z).
// INSTANCE_CUSTOM: its kind and three numbers of that. COLOR.a: 0 always lit, 1 when the lamps are, 2 when an airport's are.
uniform vec3 cam; uniform float focal_px; uniform float far_reach; uniform vec2 on; uniform float clock;   // on: the lamps, the airports'
instance uniform vec4 inst;
void vertex() {
  vec3 at = MODEL_MATRIX[3].xyz; vec4 how = vec4(MODEL_MATRIX[0].xyz, MODEL_MATRIX[2].x), c = INSTANCE_CUSTOM; int kind = int(c.x + 0.5); vec2 to = cam.xz - at.xz; float d = length(to), up = 0.0;
  bool lit = d < min(how.z, far_reach) && d >= how.w && (COLOR.a < 0.5 || (COLOR.a < 1.5 ? on.x : on.y) > 0.5); vec3 col = COLOR.rgb, other = MODEL_MATRIX[1].xyz;
  if (kind == 1 && to.x < c.y) col = other;
  if (kind == 2 && degrees(atan(cam.y - at.y, max(d, 0.1))) <= c.y) col = other;
  if (kind == 3 && mod(clock - c.y, c.z) >= c.w) lit = false;
  vec3 side = vec3(INV_VIEW_MATRIX[0].x, 0.0, INV_VIEW_MATRIX[0].z); side = normalize(side + vec3(1e-5, 0.0, 0.0)); float size = max(how.x, how.y * d / focal_px) * 0.5, high = size;
  if (kind == 4) {   // (signalState: ten seconds green, three yellow, thirteen red; the two roads in turn)
    vec2 face = vec2(MODEL_MATRIX[2].y, MODEL_MATRIX[2].z); float p = mod(clock + c.y, 26.0); int s = c.y < 0.0 ? 2 : c.z < 0.5 ? (p < 10.0 ? 2 : p < 13.0 ? 1 : 0) : (p < 13.0 ? 0 : p < 23.0 ? 2 : 1);
    col = s == 0 ? vec3(1.0, 0.231, 0.184) : s == 1 ? vec3(1.0, 0.69, 0.0) : vec3(0.235, 1.0, 0.478); at.y -= float(2 - s) * 0.3; side = vec3(-face.y, 0.0, face.x); size = 0.11; high = 0.1; if (dot(to, face) <= 0.0) lit = false;
  }
  vec3 w = at + side * VERTEX.x * 2.0 * size + vec3(0.0, VERTEX.y * 2.0 * high, 0.0); vec4 v = VIEW_MATRIX * vec4(w, 1.0); VERTEX = v.xyz; NORMAL = vec3(0.0, 0.0, 1.0); COLOR = vec4(col, 1.0); POSITION = lit ? PROJECTION_MATRIX * v : vec4(0.0, 0.0, -2.0, 1.0);
  if (lit && v.z < -0.3) { vec4 q = PROJECTION_MATRIX * vec4(v.xy, min(v.z + (kind == 4 ? 0.1 : 0.2), -0.3), 1.0); POSITION.z = q.z / q.w * POSITION.w; }
}
void fragment() { ALBEDO = pow(COLOR.rgb, vec3(2.2)) * 1.6; }
