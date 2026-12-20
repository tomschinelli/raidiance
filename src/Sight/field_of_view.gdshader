shader_type canvas_item;
// Draws the mask: black, turned white where the Raider's hidden light reaches inside their field of view.

uniform float half_angle;
uniform float side_softness;
uniform float always_seen_radius;

// The surface is centred on the Raider's eye and turned the way they aim.
varying vec2 from_eye;

void vertex() {
	from_eye = VERTEX;
}

void fragment() {
	COLOR = vec4(0.0, 0.0, 0.0, 1.0);
}

void light() {
	float off_aim = abs(atan(from_eye.y, from_eye.x));
	float in_front = 1.0 - smoothstep(half_angle - side_softness, half_angle + side_softness, off_aim);
	float close_by = 1.0 - smoothstep(always_seen_radius * 0.7, always_seen_radius, length(from_eye));
	LIGHT = vec4(LIGHT_COLOR.rgb * max(in_front, close_by), LIGHT_COLOR.a);
}
