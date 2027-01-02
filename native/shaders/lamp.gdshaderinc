// Street lamps far off as points of light: LAMP_VS of the browser version's gl-renderer.js. One faces the camera, and is never less than about a pixel.
uniform sampler2DArray tex;
uniform vec3 cam;
uniform float focal_px;
uniform float far_reach;
uniform float night_e;
instance uniform vec4 inst;   // -, share, the town's own fade-on (below 0: it isn't here)

void vertex() {
  vec3 at = MODEL_MATRIX[3].xyz; float d = distance(at.xz, cam.xz) * 10.0, k = inst.y; if (inst.z >= 0.0) k *= inst.z * smoothstep(3600.0, 4200.0, d) + 1.0 - inst.z;
  float thin = d > 6000.0 ? pow(6000.0 / d, 0.95) : 1.0; bool hide = d > far_reach || d < 300.0 || (thin < 1.0 && INSTANCE_CUSTOM.x > thin) || k < 0.05;
  float s = max(8.0 * sqrt(max(k, 0.0)), 1.15 * d / focal_px) * 0.05; vec4 v = VIEW_MATRIX * vec4(at, 1.0); v.xy += VERTEX.xy * s; VERTEX = v.xyz; NORMAL = vec3(0.0, 0.0, 1.0);
  POSITION = hide ? vec4(0.0, 0.0, -2.0, 1.0) : PROJECTION_MATRIX * v; if (!hide) { vec4 q = PROJECTION_MATRIX * vec4(v.xy, min(v.z + 0.2, -0.3), 1.0); POSITION.z = q.z / q.w * POSITION.w; }
}
void fragment() { ALBEDO = pow(COLOR.rgb, vec3(2.2)) * 1.3; }
