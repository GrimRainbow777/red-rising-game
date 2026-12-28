// The Sun: grains that boil, dark spots with fringes, bright veins around them, and an edge that is darker and redder than the middle.
shader_type spatial;
render_mode unshaded, cull_back;
uniform float light = 1.0;
global uniform float map_quality;
varying vec3 v_at;

vec3 hash33(vec3 p) { p = fract(p * vec3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return fract((p.xxy + p.yxx) * p.zyx); }
float hash3(vec3 p) { p = fract(p * 0.1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
float noise3(vec3 p) {
	vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(hash3(i), hash3(i + vec3(1, 0, 0)), f.x), mix(hash3(i + vec3(0, 1, 0)), hash3(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash3(i + vec3(0, 0, 1)), hash3(i + vec3(1, 0, 1)), f.x), mix(hash3(i + vec3(0, 1, 1)), hash3(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
// Distance to the nearest of many wandering points: 0 in the middle of a grain, about 1 in the dark lanes between them.
float grains(vec3 p, float t) {
	vec3 i = floor(p), f = fract(p); float a = 9.0, b = 9.0;
	for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) {
		vec3 c = vec3(float(x), float(y), float(z)), h = hash33(i + c), d = c + 0.5 + 0.42 * sin(t + h * 6.2831) - f; float e = dot(d, d);
		if (e < a) { b = a; a = e; } else if (e < b) b = e;
	}
	return 1.0 - smoothstep(0.02, 0.34, sqrt(b) - sqrt(a));
}

void vertex() { v_at = VERTEX; }

void fragment() {
	vec3 p = normalize(v_at); float t = TIME * 0.10;
	vec3 q = p + (vec3(noise3(p * 5.0 + t * 0.4), noise3(p * 5.0 - t * 0.4 + 9.0), noise3(p * 5.0 + 17.0)) - 0.5) * 0.22;
	float broad = noise3(q * 3.1 + 2.0) * 0.6 + noise3(q * 7.3 - t * 0.3) * 0.4;
	float lanes = map_quality > 0.5 ? grains(q * 21.0, t * 4.0) * 0.6 + grains(q * 9.0, t * 2.0) * 0.4 : noise3(q * 24.0 + t);
	float belt = exp(-pow((abs(p.y) - 0.36) / 0.20, 2.0));   // spots keep to two belts
	float active = noise3(q * 4.6 + 31.0) * (0.55 + 0.6 * belt), spot = smoothstep(0.735, 0.80, active), fringe = smoothstep(0.67, 0.76, active);
	float vein = smoothstep(0.50, 0.70, active) * pow(noise3(q * 30.0 - t * 2.0), 2.0) * 2.0;
	float limb = clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0);
	float heat = (0.74 + 0.42 * broad) * (1.0 - 0.42 * lanes) * (1.0 - 0.30 * fringe * (0.6 + 0.4 * lanes)) * (1.0 - 0.45 * spot) + vein * 0.5 * (1.0 - spot);
	heat *= 0.42 + 0.58 * pow(limb, 0.55);
	vec3 c = vec3(1.55, 0.50, 0.085) * heat + vec3(0.55, 1.05, 0.62) * pow(max(heat, 0.0), 2.4);
	c += vec3(1.3, 0.34, 0.06) * pow(1.0 - limb, 4.0);   // the thin red shell around it
	ALBEDO = c * 1.25 * light;
}
