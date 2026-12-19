shader_type canvas_item;
render_mode unshaded;
uniform sampler2D los_mask : filter_linear, repeat_disable;
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable;
// 0 faint glow, 1 blurred glow, 2 Twilight only, 3 dimmed glow, 4 black
uniform int look = 0;
uniform float twilight_level = 0.16;
uniform float outside_brightness = 0.5;
uniform float outside_glow = 0.18;

vec3 squash(vec3 c, float keep) {
	float m = max(max(c.r, c.g), max(c.b, 0.0001));
	float target = m <= twilight_level ? m : twilight_level + (m - twilight_level) * keep;
	return c * (target / m);
}

void fragment() {
	float seen = texture(los_mask, SCREEN_UV).r;
	vec3 here = texture(screen, SCREEN_UV).rgb;
	vec3 hidden = vec3(0.0);
	if (look == 0) {
		hidden = squash(here, outside_glow);
	} else if (look == 1) {
		vec3 blur = vec3(0.0);
		for (int x = -2; x <= 2; x++) {
			for (int y = -2; y <= 2; y++) {
				blur += textureLod(screen, SCREEN_UV + vec2(float(x), float(y)) * 12.0 * SCREEN_PIXEL_SIZE, 4.0).rgb;
			}
		}
		blur /= 25.0;
		hidden = squash(here, 0.0) + max(blur - twilight_level, 0.0) * 0.22;
	} else if (look == 2) {
		hidden = squash(here, 0.0);
	} else if (look == 3) {
		hidden = squash(here, outside_glow) * outside_brightness;
	}
	COLOR = vec4(mix(hidden, here, seen), 1.0);
}
