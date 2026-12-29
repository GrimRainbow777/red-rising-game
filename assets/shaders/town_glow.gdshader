// The shine around lamps at night. UV2 is not used; COLOR is the light, its alpha the strength by day.
shader_type spatial;
render_mode blend_add, depth_draw_never, cull_disabled, shadows_disabled, unshaded, fog_disabled;
#include "res://assets/shaders/town.gdshaderinc"
varying float v_on;

void vertex() {
	vec3 at = MODEL_MATRIX[3].xyz; float size = length(MODEL_MATRIX[0].xyz), away = length(at - CAMERA_POSITION_WORLD); v_on = max(max(night, gloom), COLOR.a);
	size *= 1.0 + away * 0.0011; vec3 e = (VIEW_MATRIX * vec4(at, 1.0)).xyz; e *= 1.0 - min(1.5 / away, 0.2); VERTEX = (inverse(MODELVIEW_MATRIX) * vec4(e + vec3(VERTEX.xy * size, 0.0), 1.0)).xyz; v_on *= smoothstep(4.0, 16.0, away) * smoothstep(4200.0, 900.0, away);
}

void fragment() {
	float r = length(UV * 2.0 - 1.0), a = pow(max(0.0, 1.0 - r), 2.6) * 0.55 + smoothstep(0.16, 0.0, r) * 0.9;
	// Where light is added as it is and not as a stored color, the same curve would look like a ball of fog.
	a = OUTPUT_IS_SRGB ? a : pow(a, 1.75);
	ALBEDO = COLOR.rgb * a * v_on;
}
