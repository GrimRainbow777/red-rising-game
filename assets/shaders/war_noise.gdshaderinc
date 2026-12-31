// Noise for the scenes of war.
float hash21(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float hash31(vec3 p) { p = fract(p * 0.1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
// The corners stay small whole numbers, or two cells do not agree on the corner they share and a straight edge is seen between them.
float noise2(vec2 p) { vec2 i = floor(p), f = p - i; i = mod(i, 1024.0); vec2 j = mod(i + 1.0, 1024.0); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash21(i), hash21(vec2(j.x, i.y)), f.x), mix(hash21(vec2(i.x, j.y)), hash21(j), f.x), f.y); }
float noise3(vec3 p) {
	vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); vec2 o = vec2(0.0, 1.0);
	return mix(mix(mix(hash31(i), hash31(i + o.yxx), f.x), mix(hash31(i + o.xyx), hash31(i + o.yyx), f.x), f.y), mix(mix(hash31(i + o.xxy), hash31(i + o.yxy), f.x), mix(hash31(i + o.xyy), hash31(i + 1.0), f.x), f.y), f.z);
}
float fbm2(vec2 p, int rounds) { float s = 0.0, a = 0.5, all = 0.0; for (int i = 0; i < rounds; i++) { s += a * noise2(p); all += a; p = mat2(vec2(0.80, 0.60), vec2(-0.60, 0.80)) * p * 2.03 + 11.7; a *= 0.52; } return s / all; }
float fbm3(vec3 p, int rounds) { float s = 0.0, a = 0.5, all = 0.0; for (int i = 0; i < rounds; i++) { s += a * noise3(p); all += a; p = p.yzx * 2.03 + 7.3; a *= 0.52; } return s / all; }
