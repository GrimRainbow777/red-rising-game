// One orbit. The line is brightest just behind its planet.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never;
uniform vec3 tint : source_color = vec3(0.5, 0.65, 0.95);
uniform float head = 0.0;     // where the planet is, in turns
uniform float light = 1.0;
uniform float gap = 0.0;      // half the width of the planet, in turns
void fragment() {
	float behind = fract(UV.x - head);
	float clear = smoothstep(gap, gap * 1.15 + 0.0001, min(behind, 1.0 - behind));
	ALBEDO = tint * (0.16 + 0.75 * pow(max(1.0 - behind, 0.001), 4.0)) * light * clear;
}
