// A sign of the Rising in red paint on a wall that was made for its place, such as rock. UV = place in the row of signs, see tools/make_marks.py.
shader_type spatial;
#include "res://assets/shaders/town.gdshaderinc"
uniform sampler2D marks : repeat_disable, filter_linear_mipmap_anisotropic;

void fragment() {
	ALPHA = texture(marks, UV).a; ALPHA_SCISSOR_THRESHOLD = 0.45; vec3 c = vec3(0.70, 0.02, 0.03); ALBEDO = c; ROUGHNESS = 0.9; SPECULAR = 0.2; EMISSION = c * lamp_tint * night * 0.10;
	RADIANCE = vec4(0.0, 0.0, 0.0, 1.0); IRRADIANCE = vec4(around((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz), 1.0); FOG = haze((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, CAMERA_POSITION_WORLD);
}
