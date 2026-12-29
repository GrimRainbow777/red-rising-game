// The light around the Sun: its white corona with streamers, arcs of fire along the edge, and what a lens makes of so much light.
shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never;
#include "res://assets/shaders/tone.gdshaderinc"
uniform float light = 1.0;
global uniform float map_quality;
varying vec2 v_at;

float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
// Noise around a circle. n is a whole number, so that it meets itself again.
float ring(float a, float n, float y) {
	float x = a / TAU * n, i = floor(x), f = fract(x), j = floor(y), g = fract(y); f = f * f * (3.0 - 2.0 * f); g = g * g * (3.0 - 2.0 * g);
	return mix(mix(hash(vec2(mod(i, n), j)), hash(vec2(mod(i + 1.0, n), j)), f), mix(hash(vec2(mod(i, n), j + 1.0)), hash(vec2(mod(i + 1.0, n), j + 1.0)), f), g);
}

void vertex() { v_at = VERTEX.xy; }

void fragment() {
	float r = length(v_at), a = atan(v_at.y, v_at.x) + PI, h = max(r - 1.0, 0.0), t = TIME;
	// Streamers: broad at the foot, thin further out, bent a little, longer beside the belts than over the poles.
	float lean = a + 0.10 * sin(a * 3.0 + t * 0.03) * h, belts = 0.62 + 0.38 * abs(cos(a));
	float s = ring(lean, 9.0, t * 0.02) * 0.45 + ring(lean, 26.0, t * 0.05 + 7.0) * 0.35 + ring(lean, 83.0, t * 0.09 + h * 0.7 + 3.0) * 0.20;
	float rays = exp(-h * mix(5.0, 1.15, smoothstep(0.25, 0.80, s) * belts)) * (0.25 + 0.9 * s);
	vec3 c = vec3(1.0, 0.80, 0.58) * exp(-h * 8.0) * 0.85 + vec3(1.0, 0.70, 0.42) * rays * 0.34 + vec3(1.0, 0.55, 0.26) * 0.030 / (0.12 + h * h * 0.9);
	if (map_quality > 0.5 && h < 0.45) {
		// Arcs of fire that stand on the edge and lean over.
		for (int i = 0; i < 6; i++) {
			float k = float(i), life = t * 0.013 + k * 0.37, born = floor(life), age = fract(life), seat = hash(vec2(k, born)) * TAU, size = 0.03 + 0.07 * hash(vec2(k + 9.0, born));
			vec2 up = vec2(cos(seat), sin(seat)), q = v_at - up; q = vec2(dot(q, vec2(-up.y, up.x)), dot(q, up)); q.x *= 1.0 + 0.5 * hash(vec2(k, born + 4.0));
			float w = length(q * vec2(0.75, 1.0)) - size * (0.6 + 0.4 * age); w += (ring(atan(q.y, q.x) + PI, 11.0, t * 0.2 + k) - 0.5) * size * 0.35;
			c += vec3(1.0, 0.27, 0.07) * (exp(-w * w * 14000.0) * 0.55 + exp(-abs(w) * 55.0) * 0.22) * sin(age * PI) * smoothstep(-0.02, 0.02, r - 1.0);
		}
	}
	// A restrained glare: six thin rays and a short streak.
	float star = pow(abs(cos(a * 3.0 + 0.4)), 160.0) * exp(-h * 1.5) * 0.10;
	c += vec3(1.0, 0.80, 0.60) * (star + exp(-abs(v_at.y) * 34.0) * exp(-abs(v_at.x) * 1.1) * 0.14);
	float end = 1.0 - smoothstep(3.2, 6.0, r);
	ALBEDO = to_screen(c * end * end * light);
}
