// The glow of the Sun: a soft halo with slow streamers.
shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never;
uniform float light = 1.0;
varying vec2 v_at;
float hash(float p) { p = fract(p * 0.1031); p *= p + 33.33; return fract(p * p * 2.0); }
float ring(float a, float n, float t) { float x = a / TAU * n + t, i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(hash(mod(i, n) + 3.0), hash(mod(i + 1.0, n) + 3.0), f); }
void vertex() { v_at = VERTEX.xy; }
void fragment() {
	float r = length(v_at), a = atan(v_at.y, v_at.x) + PI;
	float h = max(r - 1.0, 0.0);
	float s = ring(a, 24.0, 0.0) * 0.5 + ring(a, 57.0, TIME * 0.05) * 0.3 + ring(a, 11.0, -TIME * 0.03) * 0.4;
	float near = exp(-h * 5.5) * 0.95;
	float rays = exp(-h * mix(3.2, 1.05, s)) * 0.42 * (0.35 + s);
	float wide = 0.055 / (0.16 + h * h * 0.55);
	float end = 1.0 - smoothstep(3.6, 6.0, r);
	vec3 c = vec3(1.0, 0.66, 0.28) * near + vec3(1.0, 0.45, 0.14) * rays + vec3(1.0, 0.38, 0.13) * wide;
	// A thin glare across, as in a lens.
	c += vec3(1.0, 0.62, 0.34) * exp(-abs(v_at.y) * 26.0) * exp(-abs(v_at.x) * 0.85) * 0.22;
	ALBEDO = c * end * end * light;
}
