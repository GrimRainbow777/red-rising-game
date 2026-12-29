// Satellites and small ships around a world, one little square each. MapSwarm.cs explains what the vertices carry.
shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never;
#include "res://assets/shaders/tone.gdshaderinc"

uniform float centre_lon = 0.0;   // in radians
uniform float centre_lat = 0.0;
uniform vec3 sun = vec3(-0.52, 0.5, 0.69);
uniform float amount = 1.0;
uniform float span = 1.0;
uniform vec3 middle = vec3(0.0, 0.0, -1.0);   // where the centre of the world lies
varying float v_lit;

void vertex() {
	// Around the pole of its orbit, then with the slant of the orbit, then with the globe under the camera.
	float a = VERTEX.y + TIME * VERTEX.z, high = VERTEX.x * span, lean = CUSTOM0.x, node = CUSTOM0.y - centre_lon;
	vec3 p = vec3(sin(a), 0.0, cos(a)); p = vec3(p.x, p.z * sin(lean), p.z * cos(lean)); p = vec3(p.x * cos(node) + p.z * sin(node), p.y, p.z * cos(node) - p.x * sin(node));
	float ct = cos(centre_lat), st = sin(centre_lat); p = vec3(p.x, p.y * ct - p.z * st, p.y * st + p.z * ct);
	// In the shadow of the world only their own lamps are left.
	float along = dot(p, sun), aside = length(p * high - sun * along * high), day = along < 0.0 ? smoothstep(0.96, 1.04, aside / span) : 1.0;
	v_lit = mix(0.55, 1.0, day) * (0.75 + 0.25 * sin(TIME * 2.0 + CUSTOM0.z * 40.0)) * COLOR.a * ((p.z > 0.0 && length(p.xy) * high < 1.0 && middle.z < 0.0) ? 0.40 : 1.0);
	vec4 at = MODELVIEW_MATRIX * vec4(p * high + middle, 1.0); vec4 clip = PROJECTION_MATRIX * at;
	// About as large as a star, however near the camera is, and a little larger from close by.
	float px = mix(1.6, 3.2, COLOR.a * COLOR.a) * (1.0 + 0.5 * clamp(2.2 / max(-at.z, 0.01) - 0.5, 0.0, 1.5)); clip.xy += UV * px * 2.0 / VIEWPORT_SIZE * clip.w; POSITION = clip;
}

void fragment() {
	float r = length(UV);
	ALBEDO = to_screen(COLOR.rgb * (exp(-r * r * 5.0) + 0.6 * exp(-r * r * 22.0)) * v_lit * amount * 1.3);
}
