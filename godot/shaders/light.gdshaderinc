// The light that comes back from what the sun shines on: the ground from below, and the sunny side of a street into the shady one.
// Worked out from the way a surface faces, so it costs nothing and needs no card for it; screen-space or SDFGI light goes on top.
global uniform vec3 pm_bounce;   // what sunny ground gives back (0 at night)
global uniform vec3 pm_to_sun;   // along the ground
global uniform float pm_low;     // 1 with the sun on the horizon: bumps made for a high sun would throw waves over the road
vec3 given_back(vec3 n) { return pm_bounce * (0.55 * clamp(0.55 - 0.45 * n.y, 0.0, 1.0) + 0.5 * max(0.0, -dot(n, pm_to_sun)) * (1.0 - abs(n.y))); }
