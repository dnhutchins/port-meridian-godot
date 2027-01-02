// A lamp mirrored in the wet street: its picture stands on its head under the ground, drawn long, and shows only where the ground is.
// Screen-space reflections have no lamp that is above the picture, and most are. One row a lamp (Lamps.cs), as in halo.gdshaderinc.
#include "res://shaders/light.gdshaderinc"
#include "res://shaders/wet.gdshaderinc"
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest; uniform sampler2D nr_tex : hint_normal_roughness_texture, filter_nearest;
uniform vec3 cam;
varying flat vec3 lamp; varying flat float share; varying flat float low;
void vertex() {
  lamp = MODEL_MATRIX[3].xyz; low = INSTANCE_CUSTOM.w; float d = distance(lamp, cam), high = lamp.y - low; vec3 at = vec3(lamp.x, low - high, lamp.z), to = normalize(vec3(cam.x - lamp.x, 0.0, cam.z - lamp.z) + 1e-5), side = vec3(to.z, 0.0, -to.x);
  share = pm_wet.x * (1.0 - smoothstep(0.7 * INSTANCE_CUSTOM.x, INSTANCE_CUSTOM.x, d)) * step(low, cam.y) * smoothstep(3.0, 9.0, d);
  VERTEX = (VIEW_MATRIX * vec4(at + side * VERTEX.x * (1.6 + 0.012 * d) + vec3(0.0, VERTEX.y * high * 1.9, 0.0), 1.0)).xyz; POSITION = share <= 0.003 || pm_lamp_at.z <= 0.001 ? vec4(0.0, 0.0, -2.0, 1.0) : PROJECTION_MATRIX * vec4(VERTEX, 1.0);
}
void fragment() {
  vec4 q = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, textureLod(depth_tex, SCREEN_UV, 0.0).r, 1.0); vec3 p = (INV_VIEW_MATRIX * vec4(q.xyz / q.w, 1.0)).xyz; vec4 nr = textureLod(nr_tex, SCREEN_UV, 0.0); vec3 n = (INV_VIEW_MATRIX * vec4(normalize(nr.xyz * 2.0 - 1.0), 0.0)).xyz; float rough = nr.a;
  float ground = smoothstep(0.75, 0.95, n.y) * (1.0 - smoothstep(0.8, 2.2, abs(p.y - low))) * (1.0 - smoothstep(0.30, 0.55, rough)); if (ground <= 0.0 || distance(p.xz, CAMERA_POSITION_WORLD.xz) > distance(lamp.xz, CAMERA_POSITION_WORLD.xz)) discard;
  // the lamp behind a house isn't mirrored in front of it
  vec4 l = PROJECTION_MATRIX * VIEW_MATRIX * vec4(lamp, 1.0); vec2 u = l.xy / l.w * 0.5 + 0.5; float seen = 1.0; if (l.w > 0.0 && all(greaterThan(u, vec2(0.0))) && all(lessThan(u, vec2(1.0)))) { seen = 0.0; for (int i = 0; i < 4; i++) seen += 0.25 * step(textureLod(depth_tex, u + vec2(float(i & 1) - 0.5, float(i >> 1) - 0.5) * 0.006, 0.0).r, l.z / l.w * 1.02 + 0.0002); }
  float x = UV.x * 2.0 - 1.0, y = UV.y * 2.0 - 1.0, sharp = 1.0 - smoothstep(0.03, 0.3, rough), wob = n.x * 3.0 + n.z * 2.0; x += wob * 0.35; float f = exp(-x * x * mix(7.0, 60.0, sharp)) * exp(-y * y * mix(4.0, 26.0, sharp)) * mix(0.55, 2.2, sharp);
  float look = 1.0 - max(dot(normalize(cam - p), vec3(0.0, 1.0, 0.0)), 0.0), fr = 0.03 + 0.97 * pow(look, 5.0);
  ALBEDO = COLOR.rgb * pm_lamp_at.z * share * ground * seen * f * fr * 10.0; ALPHA = 1.0;
}
