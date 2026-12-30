// The dark stone that the laws of a House are cut into: fine grain, a few long veins, and edges that catch the light from above.
shader_type canvas_item;

uniform vec2 size = vec2(400.0, 200.0);
uniform float seed = 0.0;
uniform vec4 gild : source_color = vec4(0.0);   // the metal of the House on a law that is in force. Its alpha is the strength
uniform float words = 0.0;                         // how far down the text runs. The sign steps back behind it
uniform sampler2D relief : filter_linear_mipmap;   // the sign of the law, cut into the stone at the right
varying vec2 at;

float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}
float clouds(vec2 p) { return noise(p) * 0.5 + noise(p * 2.03 + 7.1) * 0.27 + noise(p * 4.1 + 3.3) * 0.15 + noise(p * 8.3) * 0.08; }
// A vein runs slantwise through the whole stone, wanders, and grows thin and strong by turns.
float vein(vec2 p, float tilt, float apart, float width) {
	float across = p.y - p.x * tilt + (clouds(p / 110.0 + tilt * 9.0) - 0.5) * 150.0 + (noise(p / 23.0) - 0.5) * 9.0, d = abs(fract(across / apart) - 0.5) * apart;
	return exp(-d * d / (width * width)) * smoothstep(0.35, 0.8, noise(p / 95.0 + 5.0 + tilt * 3.0));
}

float sign_at(vec2 uv) { if (min(uv.x, uv.y) < 0.0 || max(uv.x, uv.y) > 1.0) return 0.0; vec4 t = textureLod(relief, uv, 0.6); return t.a * (0.35 + 0.65 * t.r); }

void vertex() { at = VERTEX; }
void fragment() {
	vec2 p = at + seed * vec2(613.0, 271.0);
	float broad = clouds(p / 170.0), grain = hash(floor(p)) - 0.5;
	float veins = vein(p, 0.55, 230.0, 1.1) + vein(p + 900.0, 0.34, 370.0, 2.2) * 0.45 + vein(p, -0.9, 510.0, 0.8) * 0.6;
	vec3 col = vec3(0.074, 0.076, 0.084) * (0.72 + 0.62 * broad) + grain * 0.011 + veins * vec3(0.072, 0.073, 0.078);
	col = mix(col, col * 0.70 + gild.rgb * (0.060 + 0.05 * broad + veins * 0.20), gild.a);
	// The light comes from above and a little from the left, so the far edge of every cut catches it.
	float big = min(size.y - 86.0, 128.0) - 14.0 * gild.a; vec2 uv = (at - vec2(size.x - big - 22.0, 24.0)) / big; float e = 1.4 / big, cut = sign_at(uv);
	float edge = sign_at(uv - vec2(e * 0.6, e)) - sign_at(uv + vec2(e * 0.6, e));
	float back = mix(0.42, 1.0, smoothstep(words - 14.0, words + 26.0, at.y)); cut *= back; edge *= back * 1.25;
	col *= 1.0 - cut * 0.46; col += edge * mix(vec3(0.115), gild.rgb * 0.36, gild.a) + cut * gild.rgb * gild.a * 0.10;
	vec2 d = min(at, size - at);
	col += vec3(0.16) * (1.0 - step(1.0, at.y)) + vec3(0.09) * (1.0 - step(1.0, at.x)) - vec3(0.05) * (1.0 - step(2.0, min(size.x - at.x, size.y - at.y)));
	float line = step(5.0, min(d.x, d.y)) * (1.0 - step(6.0, min(d.x, d.y))); col = mix(col, mix(vec3(0.30), gild.rgb, gild.a), line * (0.42 + 0.45 * gild.a));
	COLOR = vec4(col, COLOR.a);
}
