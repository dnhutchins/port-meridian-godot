// Smoke from stacks and the flames of flares (drawPlumes): every puff is a square that faces you, and where it is by now is worked out here from the clock.
// The transform's columns: which puff, how wide the stack is (m), when it starts · two numbers of its own, kind (0 smoke, 1 a flame, 2 its heart) · how bright
#include "res://shaders/light.gdshaderinc"
uniform vec3 cam; uniform vec3 light; uniform vec3 blow; uniform float clock; uniform float dark;   // blow: which way, how hard; dark: 1 at night
varying flat vec4 v_c; varying vec2 v_p; varying flat float v_kind;
void vertex() {
  vec3 at = MODEL_MATRIX[3].xyz, a0 = MODEL_MATRIX[0].xyz, a1 = MODEL_MATRIX[1].xyz; v_kind = a1.z; v_p = VERTEX.xy * 2.0; vec3 side = normalize(vec3(INV_VIEW_MATRIX[0].x, 0.0, INV_VIEW_MATRIX[0].z) + 1e-5), w; bool gone = false;
  if (a1.z < 0.5) {
    float a = fract(clock / 80.0 + a0.x / 24.0 + a0.z), age = a * 80.0, drift = age * (blow.z * 1.5 + 0.6), size = a0.y * 1.1 + 0.6 + a * 21.0, d = distance(at.xz, cam.xz), al = 0.58 * (1.0 - a) * min(1.0, a * 40.0) * (1.0 - 0.4 * dark);
    vec3 c = at + vec3(blow.x * drift + sin(age * 0.4 + a0.x) * a, 5.5 * (1.0 - exp(-age / 5.0)) + age * 0.11, blow.y * drift + cos(age * 0.37 + a0.x) * a); gone = al < 0.02;
    al = min(1.0, al * 1.5) * mix(1.0, 0.7, smoothstep(250.0, 500.0, d)) * mix(1.0, 0.7, smoothstep(700.0, 1200.0, d));   // (0.1 has fewer puffs further off, and they came and went)
    float g = floor(mix(MODEL_MATRIX[2].x, 110.0, dark) * (0.94 + 0.06 * sin(a0.x * 1.7 + a1.x)) + 0.5) / 255.0; v_c = vec4(g, g, min(1.0, g + 5.0 / 255.0), al); w = c + side * v_p.x * size + vec3(0.0, v_p.y * size * 0.8, 0.0);
  } else {
    float f = 0.75 + 0.25 * sin(clock * 13.0 + a1.x) * sin(clock * 7.3 + a1.y); bool heart = a1.z > 1.5; w = at + (VERTEX.y < 0.0 ? side * sign(VERTEX.x) * (heart ? 0.45 : 0.9) : vec3(blow.x, 0.0, blow.y) * (heart ? 0.4 : 0.6) * blow.z + vec3(0.0, heart ? 1.56 * f : 2.6 * f, 0.0)) - (heart ? normalize(at - cam) * 0.1 : vec3(0.0));
    v_c = vec4(heart ? vec3(1.0, 0.941, 0.69) : vec3(1.0, 0.69, 0.251), 1.0);
  }
  VERTEX = (VIEW_MATRIX * vec4(w, 1.0)).xyz; NORMAL = vec3(0.0, 0.0, 1.0); POSITION = gone ? vec4(0.0, 0.0, -2.0, 1.0) : PROJECTION_MATRIX * vec4(VERTEX, 1.0);
}
void fragment() {
  if (v_kind > 0.5) { ALBEDO = pow(v_c.rgb, vec3(2.2)) * 1.6; ALPHA = 1.0; }
  else {
    float rim = max(abs(v_p.y), max(abs(dot(v_p, vec2(0.866, 0.5))), abs(dot(v_p, vec2(-0.866, 0.5))))) / 0.866, s = 1.0 - rim; if (s <= 0.0) discard;   // (six sides, as 0.1 has them)
    vec3 ld, ls; lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, vec3(0.0), vec3(0.0), 1.0, CAMERA_POSITION_WORLD, ld, ls);
    ALBEDO = pow(clamp(v_c.rgb * light, 0.0, 1.0), vec3(2.2)) * (1.0 + 1.1 * smoothstep(0.35, 0.9, light.g)) + pow(v_c.rgb, vec3(2.2)) * ld * 0.5; ALPHA = v_c.a * s * s * (3.0 - 2.0 * s);
  }
}
