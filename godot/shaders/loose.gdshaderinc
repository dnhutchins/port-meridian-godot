// What is new every step (fire, smoke, sparks, points of light far off, a car's underside). Its colours come with the sun's
// shading already in them (shadeN in the game), so all that is missing is the light of the time of day; what shines has its own.
#include "res://shaders/light.gdshaderinc"
uniform sampler2DArray tex;
uniform vec3 light;

varying flat float shines; varying float rim;

void vertex() {   // VERTEX.x: which corner; they are the transform's columns
  rim = VERTEX.x > 0.5 ? 1.0 : 0.0;
  vec4 p = VIEW_MATRIX * vec4(VERTEX.x < 0.5 ? MODEL_MATRIX[0].xyz : VERTEX.x < 1.5 ? MODEL_MATRIX[1].xyz : MODEL_MATRIX[2].xyz, 1.0); VERTEX = p.xyz; NORMAL = vec3(0.0, 0.0, 1.0); shines = INSTANCE_CUSTOM.x; POSITION = PROJECTION_MATRIX * p;
  if (INSTANCE_CUSTOM.y > 0.0 && p.z < -0.3) { vec4 q = PROJECTION_MATRIX * vec4(p.xy, min(p.z + INSTANCE_CUSTOM.y * 0.1, -0.3), 1.0); POSITION.z = q.z / q.w * POSITION.w; }
}
void fragment() {
  if (too_close(VERTEX, FRAGCOORD.xy)) discard;
  ALBEDO = shines > 0.5 && shines < 1.5 ? pow(COLOR.rgb, vec3(2.2)) * 1.6 : pow(clamp(COLOR.rgb * light, 0.0, 1.0), vec3(2.2));
  if (shines > 1.5) {   // smoke: the sun in it, and the lamps' light
    ALBEDO *= 1.0 + 1.1 * smoothstep(0.35, 0.9, light.g); vec3 ld, ls; lamps((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, vec3(0.0), vec3(0.0), 1.0, CAMERA_POSITION_WORLD, ld, ls); ALBEDO += pow(COLOR.rgb, vec3(2.2)) * ld * 0.5;
  }
#ifdef TRANS
  ALPHA = shines > 0.5 && shines < 1.5 ? mix(pow(COLOR.a, 2.5), COLOR.a, smoothstep(0.25, 0.6, COLOR.a)) : COLOR.a;   // (a thin glow, laid over in linear light, would be a disc)
  if (shines > 1.5) { float s = 1.0 - rim; ALPHA *= s * s * (3.0 - 2.0 * s); }   // smoke: soft towards the rim
#endif
}
