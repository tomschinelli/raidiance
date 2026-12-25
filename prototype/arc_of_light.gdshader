shader_type canvas_item;
// PROTOTYPE, throwaway. The light that a swing leaves in the air, in whole art pixels, turned with the Raider's aim.

uniform int look = 1;
// All angles in radians: where the swing begins, how wide it is in all, and how far the sword has come.
uniform float start = 0.0;
uniform float span = 2.27;
uniform float now = 0.0;
uniform float side = 1.0;
uniform float reach = 62.0;
// From 1 (fresh) to 0 (gone).
uniform float left = 1.0;

const float SIZE = 160.0;
const vec3 DEEP = vec3(0.29, 0.18, 0.66);
const vec3 MID = vec3(0.48, 0.34, 0.95);
const vec3 PALE = vec3(0.70, 0.61, 1.0);
const vec3 WHITE = vec3(0.95, 0.92, 1.0);

float noise(vec2 spot) {
	return fract(sin(dot(spot, vec2(12.9898, 78.233))) * 43758.5453);
}

void fragment() {
	vec2 spot = floor(UV * SIZE) - SIZE / 2.0 + 0.5;
	float out_by = length(spot);
	float along = mod((atan(spot.y, spot.x) - start) * side + PI, TAU) - PI;
	float behind = now - along;
	float from_edge = reach - out_by;
	// Every other pixel, so that the steps between the colours run into each other as in pixel art.
	float checker = mod(floor(spot.x) + floor(spot.y), 2.0) - 0.5;
	vec4 colour = vec4(0.0);
	if (along >= 0.0 && behind >= 0.0 && from_edge >= 0.0) {
		if (look == 1) {
			float strength = left * (1.0 - behind / 1.5) * (0.25 + 0.75 * smoothstep(16.0, reach, out_by)) + checker * 0.1;
			if (out_by > 18.0) {
				colour = strength > 0.62 ? vec4(PALE, 0.9) : strength > 0.38 ? vec4(MID, 0.75) : strength > 0.14 ? vec4(DEEP, 0.55) : vec4(0.0);
			}
		} else if (look == 2) {
			float thick = 2.0 + 24.0 * sin(PI * clamp(along / span, 0.0, 1.0));
			float depth = from_edge / thick + checker * 0.08;
			if (depth < 1.0 && noise(spot) < left * 1.3) {
				colour = depth < 0.2 || behind * out_by < 4.0 ? vec4(WHITE, 1.0) : depth < 0.45 ? vec4(PALE, 0.95) : depth < 0.72 ? vec4(MID, 0.85) : vec4(DEEP, 0.65);
			}
		} else {
			float strength = left * (1.0 - behind / 1.1) + checker * 0.25;
			if (from_edge < 4.0 && strength > 0.25) {
				colour = from_edge < 2.0 ? vec4(PALE, 0.9) : vec4(DEEP, 0.7);
			}
		}
	}
	COLOR = colour;
}
