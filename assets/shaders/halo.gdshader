// The glow of air around a planet, drawn on a flat square through its centre. The planet hides the inner part.
shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never;

uniform vec3 air : source_color = vec3(0.4, 0.6, 1.0);
uniform float amount = 1.0;
uniform float limb = 1.02;       // where the edge of the planet appears on this square
uniform vec2 sun = vec2(-0.7, 0.7);
uniform float thick = 1.0;
varying vec2 v_at;

void vertex() { v_at = VERTEX.xy; }

void fragment() {
	float r = length(v_at) / limb, h = max(r - 1.0, 0.0) / thick;
	float side = smoothstep(-0.95, 0.75, dot(v_at / max(length(v_at), 0.001), normalize(sun)));
	float glow = exp(-h * 34.0) * 0.75 + exp(-h * 11.0) * 0.26 + exp(-h * 3.6) * 0.07;
	glow *= 1.0 - smoothstep(1.35, 1.6, r);
	ALBEDO = air * glow * (0.05 + 0.95 * side) * amount;
}
