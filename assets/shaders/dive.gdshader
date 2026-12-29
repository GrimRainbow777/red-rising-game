// The way down to a city. Sheets of cloud lie at different heights, and each one grows until the camera has passed through it.
shader_type canvas_item;
render_mode unshaded, blend_mix;

uniform float amount = 0.0;       // 0 for a clear sky, 1 when nothing but cloud is left
uniform float height = 0.0;       // logarithm of the height, falling
uniform float drift = 0.0;        // seconds, for the wind
uniform vec2 middle = vec2(0.5);
uniform float shape = 1.7;        // width by height of the picture
uniform vec3 lit : source_color = vec3(1.0);
uniform vec3 shade : source_color = vec3(0.6, 0.7, 0.8);
uniform int kind = 0;             // 0 clouds, 1 dust, 2 the hull of a station
uniform int fine = 1;

float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}
float billow(vec2 p, int rounds) {
	float sum = 0.0, part = 0.5, all = 0.0;
	for (int i = 0; i < rounds; i++) { sum += part * noise(p); all += part; p = mat2(vec2(0.80, 0.60), vec2(-0.60, 0.80)) * p * 2.03 + 11.7; part *= 0.52; }
	return sum / all;
}

void fragment() {
	vec2 at = (UV - middle) * vec2(shape, 1.0);
	int sheets = fine > 0 ? 5 : 3, rounds = fine > 0 ? 5 : 3;
	float open = 1.0; vec3 col = vec3(0.0);
	if (kind == 2) {
		// Plates of the hull with their seams, and rows of small lights that rush by.
		for (int i = 0; i < sheets; i++) {
			float way = fract(-height * 0.42 + float(i) / float(sheets)), size = exp2((1.0 - way) * 4.2) * 1.3, on = smoothstep(0.0, 0.25, way) * smoothstep(1.0, 0.8, way);
			vec2 p = at * size + float(i) * 7.3, cell = floor(p * 2.0), in_cell = fract(p * 2.0);
			float plate = hash(cell + float(i) * 31.0), soft = 0.02 + 0.10 * way;
			float seam = 1.0 - smoothstep(0.0, soft, min(min(in_cell.x, 1.0 - in_cell.x), min(in_cell.y, 1.0 - in_cell.y)));
			vec3 metal = mix(shade * 0.7, lit * 0.42, plate * 0.7) * (1.0 - 0.6 * seam);
			float lamp = step(0.80, hash(cell * 1.7 + 3.0)) * exp(-pow(length((in_cell - 0.5) * vec2(1.0, 4.0)) * 7.0, 2.0));
			float a = smoothstep(1.02 - amount * 1.25, 1.22 - amount * 1.25, plate) * on;
			col += open * a * (metal + vec3(1.0, 0.76, 0.42) * lamp * 1.1); open *= 1.0 - a;
		}
	} else {
		for (int i = 0; i < sheets; i++) {
			float way = fract(-height * 0.36 + float(i) / float(sheets)), size = exp2((1.0 - way) * 3.4), on = smoothstep(0.0, 0.3, way) * smoothstep(1.0, 0.72, way);
			vec2 p = at * size * (kind == 1 ? vec2(0.9, 2.2) : vec2(1.0)) + vec2(float(i) * 17.31, float(i) * 9.7) + vec2(drift * 0.05, 0.0) * size;
			float body = billow(p * 1.5, rounds), thick = smoothstep(0.70 - amount * 0.62, 0.92 - amount * 0.50, body) * on * (kind == 1 ? 0.8 : 1.0);
			// The side towards the light is brighter.
			float sun = clamp(0.62 + (body - billow(p * 1.5 + vec2(-0.16, -0.20), max(rounds - 2, 2))) * 2.6 + (body - 0.5) * 0.5, 0.0, 1.0);
			col += open * thick * mix(shade, lit, sun); open *= 1.0 - thick;
		}
	}
	float full = smoothstep(0.72, 1.0, amount);
	vec3 plain = kind == 2 ? shade : mix(lit, shade, 0.12);
	float a = mix(1.0 - open, 1.0, full);
	col = mix(col + open * plain * full, plain, full * full);
	COLOR = vec4(col / max(a, 0.001), clamp(a, 0.0, 1.0));
}
