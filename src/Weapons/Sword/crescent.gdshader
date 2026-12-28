shader_type canvas_item;
// Draws a crescent of light around the middle of the node, in whole art pixels. It begins on the axis that points right
// and is thickest halfway. Light needs no other Light to be seen, so it is unshaded.
render_mode unshaded;

uniform vec4 edge_colour : source_color = vec4(0.95, 0.92, 1.0, 1.0);
uniform vec4 bright_colour : source_color = vec4(0.70, 0.61, 1.0, 0.95);
uniform vec4 violet_colour : source_color = vec4(0.48, 0.34, 0.95, 0.85);
uniform vec4 deep_colour : source_color = vec4(0.29, 0.18, 0.66, 0.65);
// In pixels.
uniform float thinnest = 2.0;
uniform float thickest = 26.0;
uniform float leading_edge = 4.0;

// The game sets these. Angles are in radians, and swept is negative for a blade that goes to the left.
uniform float reach = 64.0;
uniform float width = 2.27;
uniform float swept = 0.0;
uniform float freshness = 1.0;

varying vec2 place;

float random(vec2 pixel) {
	return fract(sin(dot(pixel, vec2(12.9898, 78.233))) * 43758.5453);
}

vec4 colour_at(float depth) {
	if (depth < 0.2) {
		return edge_colour;
	}
	if (depth < 0.45) {
		return bright_colour;
	}
	return depth < 0.72 ? violet_colour : deep_colour;
}

void vertex() {
	place = VERTEX;
}

void fragment() {
	vec2 pixel = floor(place) + 0.5;
	float radius = length(pixel);
	float turn = swept < 0.0 ? -1.0 : 1.0;
	float along = mod(atan(pixel.y, pixel.x) * turn, TAU);
	float behind_blade = abs(swept) - along;

	float thickness = mix(thinnest, thickest, sin(PI * min(along / width, 1.0)));
	// Every second pixel counts as a little deeper, so that the colours run into each other as in pixel art.
	float dither = mod(floor(place.x) + floor(place.y), 2.0) * 0.08 - 0.04;
	float depth = (reach - radius) / thickness + dither;

	bool is_inside = behind_blade >= 0.0 && radius <= reach && depth < 1.0;
	// It fades pixel by pixel. At first it is whole for a moment.
	bool is_left = random(pixel) < freshness * 1.3;
	COLOR = vec4(0.0);
	if (is_inside && is_left) {
		COLOR = behind_blade * radius < leading_edge ? edge_colour : colour_at(depth);
	}
}
