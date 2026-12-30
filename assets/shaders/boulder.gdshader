// A rock that drifts near the stations of the Belt. It turns slowly, and its small craters and dust are worked out here.
shader_type spatial;
render_mode unshaded, cull_back;
#include "res://assets/shaders/tone.gdshaderinc"
uniform vec3 sun = vec3(-0.58, 0.43, 0.69);
uniform float light = 1.0;
uniform float clock = 0.0;
varying vec3 v_rock;
varying vec3 v_n;
varying vec3 v_x;
varying vec3 v_y;
varying vec3 v_z;
varying vec3 v_tint;
varying float v_fine;

float hash(vec3 p) { p = fract(p * 0.3183099 + vec3(0.11, 0.17, 0.13)); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float noise(vec3 x) {
	vec3 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
// Bowls with a raised edge, one in most cells of a grid.
float bowls(vec3 p) {
	vec3 i = floor(p); float h = 0.0;
	for (int k = 0; k < 8; k++) { vec3 c = i + vec3(float(k & 1), float(k >> 1 & 1), float(k >> 2 & 1)); float s = hash(c + 5.0), r = 0.20 + 0.34 * s * s, d = length(p - c - 0.24 * (vec3(hash(c), hash(c + 1.7), hash(c + 3.1)) - 0.5)) / r; h += (smoothstep(0.9, 1.05, d) * smoothstep(1.5, 1.05, d) * 0.45 - smoothstep(1.0, 0.25, d)) * r; }
	return h;
}
// What is smaller than a pixel (px, in lengths of the stone) would only flicker, so it is left out.
float ground(vec3 p, float px) { return bowls(p * 2.1) * 0.20 + bowls(p * 5.3 + 7.0) * 0.075 * smoothstep(0.06, 0.02, px) + noise(p * 9.0) * 0.050 * smoothstep(0.05, 0.015, px) + noise(p * 24.0) * 0.022 * smoothstep(0.018, 0.005, px); }

void vertex() {
	// The axis and the speed of its spin.
	vec3 a = normalize(INSTANCE_CUSTOM.xyz * 2.0 - 1.0); float t = clock * (INSTANCE_CUSTOM.w - 0.5) * 0.5 + INSTANCE_CUSTOM.w * 40.0, c = cos(t), s = sin(t);
	mat3 turn = mat3(vec3(c + a.x * a.x * (1.0 - c), a.y * a.x * (1.0 - c) + a.z * s, a.z * a.x * (1.0 - c) - a.y * s), vec3(a.x * a.y * (1.0 - c) - a.z * s, c + a.y * a.y * (1.0 - c), a.z * a.y * (1.0 - c) + a.x * s), vec3(a.x * a.z * (1.0 - c) + a.y * s, a.y * a.z * (1.0 - c) - a.x * s, c + a.z * a.z * (1.0 - c)));
	v_rock = VERTEX; v_tint = COLOR.rgb; v_fine = COLOR.a;
	mat3 m = mat3(normalize(MODEL_MATRIX[0].xyz), normalize(MODEL_MATRIX[1].xyz), normalize(MODEL_MATRIX[2].xyz)) * turn; v_x = m[0]; v_y = m[1]; v_z = m[2];
	VERTEX = turn * VERTEX; v_n = NORMAL;
}
void fragment() {
	vec3 n = normalize(v_n);
	if (v_fine > 0.5) {
		float px = length(fwidth(v_rock)), e = max(0.018, px * 1.5), h = ground(v_rock, px); vec3 g = (vec3(ground(v_rock + vec3(e, 0, 0), px), ground(v_rock + vec3(0, e, 0), px), ground(v_rock + vec3(0, 0, e), px)) - h) / e;
		n = normalize(n - (g - n * dot(g, n)) * 0.95);
	}
	vec3 w = normalize(mat3(v_x, v_y, v_z) * n); float d = dot(w, normalize(sun));
	float dust = noise(v_rock * 3.1 + 2.0) * 0.6 + noise(v_rock * 11.0) * 0.4; vec3 c = to_light(v_tint) * mix(0.62, 1.30, dust);
	// A little light comes back from the dust of the Belt on the dark side.
	ALBEDO = to_screen(agx(c * (max(d, 0.0) * 2.6 + 0.030 + 0.045 * max(-d * 0.6 + w.y * 0.4, 0.0)) * light));
}
