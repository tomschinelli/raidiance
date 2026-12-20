shader_type canvas_item;
// Covers the whole screen and darkens what is outside Line of Sight, leaving a faint glow where there is Light.
render_mode unshaded;

uniform sampler2D line_of_sight : filter_linear, repeat_disable, hint_default_black;
uniform sampler2D screen : hint_screen_texture, filter_linear, repeat_disable;
uniform float glow;
uniform float brightness;
global uniform float twilight_intensity;

// How bright the floor is drawn; what is brighter than this in Twilight must be lit.
const float FLOOR_INTENSITY = 0.45;

vec3 outside(vec3 color) {
	float intensity = max(max(color.r, color.g), max(color.b, 0.0001));
	float unlit = min(intensity, twilight_intensity * FLOOR_INTENSITY);
	float dimmed = unlit + (intensity - unlit) * glow;
	return color * (dimmed / intensity) * brightness;
}

void fragment() {
	vec3 here = texture(screen, SCREEN_UV).rgb;
	COLOR = vec4(mix(outside(here), here, texture(line_of_sight, SCREEN_UV).r), 1.0);
}
