shader_type canvas_item;
// For the strip that shows the front of a wall: it faces the bottom of the screen, so Light from behind cannot reach it.

// How far in front a Light Source has to be to light the strip fully, as the sine of its angle to the wall.
const float FULLY_IN_FRONT = 0.3;

void light() {
	float from_front = smoothstep(0.0, FULLY_IN_FRONT, LIGHT_DIRECTION.y);
	LIGHT = vec4(COLOR.rgb * LIGHT_COLOR.rgb * LIGHT_ENERGY * from_front, LIGHT_COLOR.a);
}
