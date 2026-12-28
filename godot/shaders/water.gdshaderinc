// Water (stage 2): waves that go with the wind, the bank showing through where it is shallow. p: a place (m), deep: 0 at the bank, 1 out in the middle.
// The waves repeat every kilometre, as all noise here does, so that nothing jumps when the scene's middle moves.
float waves(vec2 km, float t, float far) {
  vec2 w = normalize(pm_wind.xy + vec2(0.3, 0.1)) * 0.001; float h = 0.55 * vn(km + w * t * 0.9, 130) + 0.30 * vn(km.yx - w * t * 0.7, 370);
  if (far < 1.0) h += (1.0 - far) * (0.13 * vn(km + w.yx * t * 0.6, 1100) + 0.05 * vn(km.yx + w * t * 0.5, 3300)); return h;
}
vec3 water_normal(vec2 p, float dist, float deep) {
  float t = pm_wet.z, far = smoothstep(25.0, 140.0, dist), e = mix(0.10, 1.2, far), blow = clamp(0.35 + 0.05 * length(pm_wind.xy), 0.35, 1.2) * mix(0.35, 1.0, deep); vec2 km = p * 0.001;
  float h = waves(km, t, far), hx = waves(km + vec2(e * 0.001, 0.0), t, far), hz = waves(km + vec2(0.0, e * 0.001), t, far);
  return normalize(vec3((h - hx) / e * 0.42 * blow, 1.0, (h - hz) / e * 0.42 * blow));
}
