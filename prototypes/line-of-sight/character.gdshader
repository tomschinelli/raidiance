shader_type canvas_item;
// light_only: skips the Twilight and is only as opaque as the Light that reaches it.
render_mode light_only;
uniform sampler2D los_mask : filter_linear, repeat_disable;
uniform float use_mask = 1.0;

void fragment() {
	COLOR.a *= mix(1.0, texture(los_mask, SCREEN_UV).r, use_mask);
}
