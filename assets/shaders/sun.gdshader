// The Sun: grains that boil, dark spots with fringes, bright veins around them, and an edge that is darker and redder than the middle.
shader_type spatial;
render_mode unshaded, cull_back;
#include "res://assets/shaders/tone.gdshaderinc"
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
	float broad = noise3(q * 3.1 + 2.0) * 0.6 + noise3(q * 7.3 - t * 0.3) * 0.4, px = length(fwidth(p));
	// Grains smaller than a few pixels would only flicker. From far away there is slow mottling a few pixels wide instead.
	float seen = smoothstep(0.022, 0.006, px), small = 1.0 - seen, lanes = 0.30;
	if (small > 0.0) lanes = mix(0.30, clamp(0.40 + (0.5 - noise3(q * 5.5 + t * 0.6) * 0.55 - noise3(q * 12.0 - t) * 0.45) * 3.4, 0.0, 1.0), small * smoothstep(0.14, 0.06, px));
	if (map_quality > 0.5 && seen > 0.0) lanes = mix(lanes, grains(q * 23.0, t * 4.0) * 0.65 + grains(q * 9.0, t * 2.0) * 0.35, seen);
	float belt = exp(-pow((abs(p.y) - 0.30) / 0.15, 2.0));   // spots keep to two belts
	float region = noise3(p * 3.3 + 31.0) * belt, active = noise3(q * 13.0 + 7.0) * 0.72 + noise3(q * 29.0) * 0.28 + (region - 0.62) * 0.9;
	float spot = smoothstep(0.735, 0.80, active), fringe = smoothstep(0.65, 0.75, active);
	float vein = smoothstep(0.36, 0.62, region) * pow(noise3(q * 26.0 - t * 2.0), 2.0) * 1.3;
	float limb = clamp(dot(normalize(NORMAL), normalize(VIEW)), 0.0, 1.0);
	float heat = (0.86 + 0.40 * broad) * (1.0 - 0.46 * lanes) * (1.0 - 0.28 * fringe * (0.6 + 0.4 * lanes)) * (1.0 - 0.42 * spot) + vein * 0.4 * (1.0 - spot);
	heat *= 0.40 + 0.66 * pow(limb, 0.60); heat *= 1.0 - 0.16 * small;
	vec3 c = vec3(1.70, 0.56, 0.095) * heat + vec3(0.60, 1.20, 0.80) * pow(max(heat, 0.0), 2.6);
	c += vec3(1.5, 0.52, 0.12) * pow(1.0 - limb, 3.0);   // the thin red shell around it
	// Only the hottest places pass 1 and feed the glow, so the grains stay visible.
	ALBEDO = to_screen((1.0 - exp(-c * 1.15)) * vec3(1.24, 1.14, 0.98) * light);
}
