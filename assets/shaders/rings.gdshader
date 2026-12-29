// Rings of Saturn: ice from dust to boulders, with the shadow of the planet on them.
shader_type spatial;
render_mode unshaded, cull_disabled, blend_mix, depth_draw_never;
#include "res://assets/shaders/tone.gdshaderinc"

uniform sampler2D ring_tex : source_color, repeat_disable, filter_linear_mipmap_anisotropic;
uniform vec2 ring_size = vec2(1.24, 2.27);
uniform vec3 sun = vec3(-0.52, 0.5, 0.69);   // in the space of the rings
uniform vec3 eye = vec3(0.0, 0.0, 5.0);      // the same for the camera
uniform float light = 1.0;
uniform float dim = 1.0;
global uniform float map_quality;
varying vec3 v_at;

void vertex() { v_at = VERTEX; }

float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }

void fragment() {
	float r = length(v_at.xz), x = (r - ring_size.x) / (ring_size.y - ring_size.x), wide = fwidth(x);
	if (x < 0.0 || x > 1.0) discard;
	vec4 c = texture(ring_tex, vec2(x, 0.5)); c.rgb = to_light(c.rgb);
	// The planet has radius 1. How far does the ray to the sun pass from its centre? The edge of the shadow is soft and a little red from its air.
	float along = dot(v_at, sun), miss = length(v_at - sun * along);
	vec3 shadow = along < 0.0 ? smoothstep(vec3(0.985, 0.987, 0.989), vec3(1.022, 1.024, 1.026), vec3(miss)) : vec3(1.0);
	vec3 look = normalize(eye - v_at);
	// Seen from the lit side ice throws the light back, and from the other side only the thin parts shine through.
	float back = pow(max(dot(look, sun), 0.0), 6.0), through = sign(look.y) == sign(sun.y) ? 1.0 : 0.35 * (1.0 - c.a * 0.7);
	float bright = through * (0.78 + 0.45 * back);
	float a = atan(v_at.z, v_at.x);
	if (map_quality > 0.5) {
		// Faint spokes and clumps that travel with the ice, and single large pieces that catch the sun for a moment.
		float speed = TIME * 0.02 / pow(r, 1.5);
		vec2 cell = vec2(floor(x * 420.0), floor((a / TAU + speed) * 2400.0 * r)); float one = hash(cell);
		bright *= 1.0 + (hash(vec2(floor(x * 900.0), 3.0)) - 0.5) * 0.10 * smoothstep(0.004, 0.001, wide);
		float flash = step(0.9965, one) * pow(0.5 + 0.5 * sin(TIME * (0.7 + 2.0 * fract(one * 7913.0)) + one * 9000.0), 12.0);
		bright += flash * 2.6 * c.a;
	}
	vec3 lit = c.rgb * c.rgb * mix(vec3(1.0), c.rgb, 0.2) * 1.0 * bright * shadow * 3.0 + c.rgb * vec3(0.010, 0.012, 0.018);
	ALBEDO = to_screen(expose(lit * light) * dim);
	ALPHA = smoothstep(0.0, 1.0, c.a) * smoothstep(0.0, wide * 1.5, x) * smoothstep(0.0, wide * 1.5, 1.0 - x);
}
