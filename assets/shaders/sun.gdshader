// The Sun: slow boiling grains, dark spots, and a bright edge.
shader_type spatial;
render_mode unshaded, cull_back;
uniform float light = 1.0;
varying vec3 v_at;
float hash3(vec3 p) { p = fract(p * 0.1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
float noise3(vec3 p) {
	vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hash3(i), hash3(i + vec3(1, 0, 0)), f.x), mix(hash3(i + vec3(0, 1, 0)), hash3(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash3(i + vec3(0, 0, 1)), hash3(i + vec3(1, 0, 1)), f.x), mix(hash3(i + vec3(0, 1, 1)), hash3(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
void vertex() { v_at = VERTEX; }
void fragment() {
	vec3 p = normalize(v_at);
	float t = TIME * 0.12;
	vec3 q = p * 3.2 + vec3(noise3(p * 4.0 + t), noise3(p * 4.0 - t + 9.0), noise3(p * 4.0 + 17.0)) * 1.4;
	float big = noise3(q + t * 0.6) * 0.6 + noise3(q * 2.3 - t) * 0.4;
	float grain = noise3(p * 34.0 + t * 3.0) * 0.5 + noise3(p * 17.0 - t * 2.0) * 0.5;
	float heat = big * 0.62 + grain * 0.38;
	float spot = smoothstep(0.30, 0.20, big);
	float limb = max(dot(normalize(NORMAL), normalize(VIEW)), 0.0);
	vec3 c = mix(vec3(0.95, 0.20, 0.02), vec3(1.0, 0.62, 0.16), smoothstep(0.25, 0.55, heat));
	c = mix(c, vec3(1.0, 0.93, 0.70), smoothstep(0.50, 0.78, heat));
	c *= 1.0 - spot * 0.55;
	c *= 0.70 + 0.55 * limb;
	c += vec3(1.0, 0.45, 0.10) * pow(1.0 - limb, 3.0) * 0.9;
	ALBEDO = c * light;
}
