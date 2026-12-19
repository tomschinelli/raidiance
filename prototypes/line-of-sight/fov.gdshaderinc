// How much of a spot falls inside the Raider's field of view, 0 to 1.
uniform vec2 eye;
uniform float facing;
uniform float half_angle = 3.2; // above PI: all round
uniform float side_fade = 0.3;
uniform float range = 0.0; // 0: no distance fade
uniform float near = 26.0; // always seen around the Raider

float fov(vec2 p) {
	vec2 d = p - eye;
	float r = length(d);
	float seen = 1.0;
	if (half_angle < 3.14) {
		float a = atan(d.y, d.x) - facing;
		a = abs(atan(sin(a), cos(a)));
		seen = 1.0 - smoothstep(half_angle - side_fade, half_angle + side_fade, a);
	}
	if (range > 0.0) {
		seen *= 1.0 - smoothstep(range * 0.5, range, r);
	}
	return max(seen, 1.0 - smoothstep(near * 0.7, near, r));
}
