// The dark stone that the laws of a House are cut into: fine grain, a few long veins, and edges that catch the light from above.
shader_type canvas_item;

uniform vec2 size = vec2(400.0, 200.0);
uniform float seed = 0.0;
uniform vec4 gild : source_color = vec4(0.0);   // the metal of the House on a law that is in force. Its alpha is the strength
varying vec2 at;

float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}
float clouds(vec2 p) { return noise(p) * 0.5 + noise(p * 2.03 + 7.1) * 0.27 + noise(p * 4.1 + 3.3) * 0.15 + noise(p * 8.3) * 0.08; }

void vertex() { at = VERTEX; }
void fragment() {
	vec2 p = at + seed * vec2(613.0, 271.0);
	float broad = clouds(p / 150.0), grain = hash(floor(p)) - 0.5;
	// Veins lie where a slow noise crosses its middle.
	float bend = clouds(p / 90.0 + 40.0) * 2.4, vein = 1.0 - smoothstep(0.0, 0.030, abs(noise(vec2(p.x * 0.35 + p.y, p.y * 0.35 - p.x) / 210.0 + bend) - 0.5)); vein *= smoothstep(0.45, 0.75, noise(p / 120.0 + 9.0));
	vec3 col = vec3(0.078, 0.080, 0.088) * (0.72 + 0.62 * broad) + grain * 0.012 + vein * vec3(0.040, 0.041, 0.044);
	col = mix(col, col * 0.75 + gild.rgb * (0.055 + 0.05 * broad + vein * 0.09), gild.a);
	vec2 d = min(at, size - at);
	col += vec3(0.16) * (1.0 - step(1.0, at.y)) + vec3(0.09) * (1.0 - step(1.0, at.x)) - vec3(0.05) * (1.0 - step(2.0, min(size.x - at.x, size.y - at.y)));
	float line = step(5.0, min(d.x, d.y)) * (1.0 - step(6.0, min(d.x, d.y))); col = mix(col, mix(vec3(0.30), gild.rgb, gild.a), line * (0.42 + 0.45 * gild.a));
	COLOR = vec4(col, COLOR.a);
}
