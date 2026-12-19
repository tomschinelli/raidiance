shader_type canvas_item;
#include "fov.gdshaderinc"
varying vec2 world;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy; }
void fragment() { COLOR = vec4(vec3(fov(world)), 1.0); }
