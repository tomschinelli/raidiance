shader_type canvas_item;
// Draws the mask: black, turns white if hidden light in the LineOfSight scene reach a pixel. 

void fragment() {
    // full black in order for the black mask to also hide the Twilight.
	COLOR = vec4(0.0, 0.0, 0.0, 1.0);
}

void light() {
	LIGHT = vec4(LIGHT_COLOR.rgb , LIGHT_COLOR.a);
}
