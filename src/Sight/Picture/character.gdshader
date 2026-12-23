shader_type canvas_item;
// light_only ignores Twilight and makes a character only as opaque as the Light that reaches them.
render_mode light_only;

uniform sampler2D line_of_sight : filter_linear, repeat_disable, hint_default_black;

void fragment() {
	COLOR.a *= texture(line_of_sight, SCREEN_UV).r;
}
