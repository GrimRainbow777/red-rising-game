// One orbit of the chart: a fine circle with a scale of degrees. The line is brightest just behind its planet.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never;
#include "res://assets/shaders/tone.gdshaderinc"
uniform vec3 tint : source_color = vec3(0.94);
uniform float head = 0.0;     // where the planet is, in turns
uniform float light = 1.0;
uniform float gap = 0.0;      // half the width of the planet, in turns
void fragment() {
	float behind = fract(UV.x - head);
	float clear = smoothstep(gap, gap * 1.15 + 0.0001, min(behind, 1.0 - behind));
	ALBEDO = to_screen(to_light(tint) * (0.13 + 0.10 * UV.y + 0.60 * pow(max(1.0 - behind, 0.001), 4.0)) * light * clear);
}
