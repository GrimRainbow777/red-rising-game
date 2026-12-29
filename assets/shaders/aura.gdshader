// The ring of light around a moon or station that shows its owner.
shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never;
#include "res://assets/shaders/tone.gdshaderinc"
uniform vec3 owner : source_color = vec3(0.7);
uniform vec3 mark : source_color = vec3(1.0, 0.95, 0.8);
uniform float strength = 1.0;
uniform float selected = 0.0;
uniform float hover = 0.0;
uniform float pixel = 0.01;      // one pixel, where the ring has radius 1
uniform vec2 sun = vec2(-0.7, 0.7);
varying vec2 v_at;
void vertex() { v_at = VERTEX.xy; }
void fragment() {
	float r = length(v_at), a = atan(v_at.y, v_at.x);
	float side = 0.55 + 0.45 * dot(v_at / max(r, 0.001), normalize(sun));
	float wide = pixel * (0.9 + 0.6 * hover);
	float ring = 1.0 - smoothstep(wide, wide + pixel * 1.3, abs(r - 1.0));
	float glow = exp(-abs(r - 1.0) * (r < 1.0 ? 6.0 : 9.0));
	vec3 c = to_light(owner) * (ring * (0.35 + 0.55 * side) + glow * (0.13 + 0.10 * side + 0.16 * hover)) * strength;
	// Four arcs that walk around the selected one.
	float arc = smoothstep(0.10, 0.16, abs(fract(a / TAU * 4.0 - TIME * 0.12) - 0.5) - 0.06);
	float outer = 1.0 - smoothstep(pixel * 1.6, pixel * 2.9, abs(r - 1.0 - pixel * 7.0));
	c += to_light(mark) * (outer * arc * 1.15 + glow * 0.16) * selected;
	c *= 1.0 - smoothstep(1.35, 1.6, r);
	ALBEDO = to_screen(c);
}
