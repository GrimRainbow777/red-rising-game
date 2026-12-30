// The ring around a moon or station that shows its owner: a fine line in the color of the House with a scale of degrees, as on an instrument.
shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never;
#include "res://assets/shaders/tone.gdshaderinc"
uniform vec3 owner : source_color = vec3(0.7);
uniform vec3 mark : source_color = vec3(1.0);
uniform float strength = 1.0;
uniform float selected = 0.0;
uniform float hover = 0.0;
uniform float pixel = 0.01;      // one pixel, where the ring has radius 1
uniform vec2 sun = vec2(-0.7, 0.7);
varying vec2 v_at;
void vertex() { v_at = VERTEX.xy; }
// A tick at every so many degrees, from one radius to another, wide pixels wide.
float tick(float r, float turn, float count, float from, float to, float wide) {
	float off = abs(fract(turn * count + 0.5) - 0.5) / count * TAU * r;
	return (1.0 - smoothstep(pixel * wide * 0.5, pixel * (wide * 0.5 + 0.9), off)) * smoothstep(from - pixel, from, r) * (1.0 - smoothstep(to, to + pixel, r));
}
float line(float r, float at, float wide) { return 1.0 - smoothstep(pixel * wide * 0.5, pixel * (wide * 0.5 + 0.9), abs(r - at)); }
void fragment() {
	float r = length(v_at), turn = atan(v_at.y, v_at.x) / TAU;
	float side = 0.6 + 0.4 * dot(v_at / max(r, 0.001), normalize(sun));
	float ring = line(r, 1.0, 1.4 + 0.9 * hover), scale = tick(r, turn, 72.0, 1.0, 1.0 + pixel * 3.5, 1.0) * 0.55 + tick(r, turn, 12.0, 1.0, 1.0 + pixel * 7.0, 1.2);
	float glow = exp(-abs(r - 1.0) * (r < 1.0 ? 9.0 : 14.0));
	vec3 c = to_light(owner) * (max(ring, scale * 0.8) * (0.45 + 0.5 * side) + glow * (0.0025 + 0.0035 * side + 0.02 * hover)) * strength;
	// The chosen one gets a second ring, broken at the four quarters, with a long tick in every gap.
	float far = 1.0 + pixel * 13.0, gap = smoothstep(0.020, 0.024, abs(fract(turn * 4.0 + 0.5) - 0.5) / 4.0);
	c += to_light(mark) * (line(r, far, 1.6) * gap + tick(r, turn, 4.0, 1.0 + pixel * 6.0, 1.0 + pixel * 21.0, 1.8)) * selected;
	c *= 1.0 - smoothstep(1.35, 1.6, r);
	ALBEDO = to_screen(c);
}
