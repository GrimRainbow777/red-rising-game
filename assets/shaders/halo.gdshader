// The air of a planet beyond its edge, drawn on a flat square through its centre. The planet hides the inner part.
shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never;
#include "res://assets/shaders/tone.gdshaderinc"
#include "res://assets/shaders/air.gdshaderinc"

uniform float amount = 1.0;
uniform vec3 eye = vec3(0.0, 0.0, 4.0);
uniform vec3 sun = vec3(-0.52, 0.5, 0.69);
varying vec2 v_at;

void vertex() {
	// From close by the edge of the planet lies further out on this square, so the square grows with it.
	float far = max(length(eye + vec3(0.0, 0.0, 1.0)), 1.02); VERTEX.xy *= far / sqrt(far * far - 1.0); v_at = VERTEX.xy;
}

void fragment() {
	vec3 from = eye + vec3(0.0, 0.0, 1.0), way = normalize(vec3(v_at, 0.0) - from), left;
	vec3 glow = scatter(from, way, 100.0, sun, left);
	ALBEDO = to_screen(agx(glow) * amount);
}
