// Asteroids of the belt, lit from the Sun in the middle.
shader_type spatial;
render_mode unshaded, cull_back;
#include "res://assets/shaders/tone.gdshaderinc"
uniform float light = 1.0;
varying vec3 v_world;
varying vec3 v_n;
void vertex() {
	// Beside a world the camera can stand close to the belt. Stones there would drift past like boulders, so they shrink away.
	VERTEX *= smoothstep(3.0, 7.0, distance(MODEL_MATRIX[3].xyz, CAMERA_POSITION_WORLD));
	v_world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; v_n = mat3(MODEL_MATRIX) * NORMAL;
}
void fragment() {
	vec3 n = normalize(v_n), l = normalize(-v_world), v = normalize(CAMERA_POSITION_WORLD - v_world);
	float d = max(dot(n, normalize(l + v * 0.7)), 0.0);
	ALBEDO = to_screen(agx(COLOR.rgb * (d * 0.55 + 0.012) * light));
}
