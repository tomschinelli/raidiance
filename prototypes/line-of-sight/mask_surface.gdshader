shader_type canvas_item;
#include "fov.gdshaderinc"
varying vec2 world;
void vertex() { world = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy; }
// Black, turned white where the sight light reaches. CanvasModulate cannot dim black.
void fragment() { COLOR = vec4(0.0, 0.0, 0.0, 1.0); }
void light() { LIGHT = vec4(LIGHT_COLOR.rgb * fov(world), LIGHT_COLOR.a); }
