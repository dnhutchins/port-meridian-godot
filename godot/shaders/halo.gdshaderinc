// The glow round a lamp's head, and (BEAM) the cone of light under it that rain and mist show. One row a lamp, as Lamps.cs writes it:
// COLOR its light, INSTANCE_CUSTOM how far off it is seen, and which way it leans.
#include "res://shaders/light.gdshaderinc"
uniform float air;     // how much there is in the air to light up: 0 clear, 1 thick
uniform vec3 cam;
uniform float focal_px;
varying float share; varying float down;
void vertex() {
  vec3 at = MODEL_MATRIX[3].xyz; float d = distance(at, cam);
#ifdef BEAM
  float end = 220.0; share = air * (1.0 - smoothstep(0.6 * end, end, d)) * smoothstep(1.0, 5.0, d); down = -VERTEX.y; vec3 w = at + VERTEX * vec3(6.5, 5.6, 6.5) + vec3(INSTANCE_CUSTOM.y, 0.0, INSTANCE_CUSTOM.z) * down * 3.0;
  VERTEX = (VIEW_MATRIX * vec4(w, 1.0)).xyz; NORMAL = normalize((VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); POSITION = share <= 0.002 || pm_lamp_at.z <= 0.001 ? vec4(0.0, 0.0, -2.0, 1.0) : PROJECTION_MATRIX * vec4(VERTEX, 1.0);
#else
  float end = INSTANCE_CUSTOM.x; share = (0.20 + 0.55 * air) * (1.0 - smoothstep(0.8 * end, end, d)) * smoothstep(0.6, 4.0, d); down = 0.0;
  vec4 v = VIEW_MATRIX * vec4(at - vec3(0.0, 0.12, 0.0), 1.0); v.xy += VERTEX.xy * max(1.1 + 2.6 * air, 3.0 * d / focal_px) * 2.0; v.z += 0.35; VERTEX = v.xyz; POSITION = pm_lamp_at.z <= 0.001 ? vec4(0.0, 0.0, -2.0, 1.0) : PROJECTION_MATRIX * v;
#endif
}
void fragment() {
#ifdef BEAM
  float edge = abs(dot(normalize(NORMAL), normalize(VIEW))), f = edge * edge * (1.0 - down) * (1.0 - down) * 0.22;
#else
  float r = length(UV * 2.0 - 1.0), f = max(0.0, 1.0 - r); f = f * f * f * 0.8 + 0.5 * exp(-r * r * 60.0);
#endif
  ALBEDO = COLOR.rgb * f * share * pm_lamp_at.z; ALPHA = 1.0;
}
