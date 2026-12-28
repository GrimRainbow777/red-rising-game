// Everything that flashes on the map while a turn is played back. All of it is one mesh, so it is one draw call.
// UV = the place inside a square, from -1 to 1, plus 4 x kind across and 4 x seed down. COLOR = (tint, time from 0 to 1).
// Colors are premultiplied: with an alpha of 0 they add light, with more they also cover what is below.
shader_type canvas_item;
render_mode blend_premul_alpha;

float hash(float n) { return fract(sin(n * 12.9898) * 43758.5453); }
float noise(float x) { float i = floor(x), f = fract(x); return mix(hash(i), hash(i + 1.0), f * f * (3.0 - 2.0 * f)); }

void fragment() {
	float kind = floor((UV.x + 2.0) / 4.0), seed = floor((UV.y + 2.0) / 4.0), t = COLOR.a;
	vec2 p = UV - 4.0 * vec2(kind, seed);
	vec3 tint = COLOR.rgb, light = vec3(0.0); float cover = 0.0, r = length(p), a = atan(p.y, p.x) / TAU + 0.5, end = 1.0 - smoothstep(0.82, 1.0, r), left = 1.0 - t;
	if (kind < 0.5) {
		// 0: a flash.
		light = (mix(tint, vec3(1.0), exp(-r * 7.0)) * (exp(-r * r * 7.0) * 0.8 + exp(-r * 16.0) * 1.4)) * left * left * end;
	} else if (kind < 1.5) {
		// 1: a shock wave that slows down.
		float at = 0.06 + 0.86 * (1.0 - left * left * left), thin = mix(26.0, 60.0, t);
		light = (mix(tint, vec3(1.0), 0.35) * exp(-abs(r - at) * thin) + tint * smoothstep(at * 0.4, at, r) * step(r, at) * 0.22) * left * 1.5 * end;
	} else if (kind < 2.5) {
		// 2: a burst of sparks. Each slice of the circle throws one of them. Most stay close, a few fly far, and all of them sink a little.
		vec2 q = p + vec2(0.0, -0.20 * t * t); r = length(q); a = atan(q.y, q.x) / TAU + 0.5;
		for (int k = 0; k < 3; k++) {
			float n = k == 0 ? 19.0 : k == 1 ? 31.0 : 47.0, s = a * n, i = mod(floor(s), n) + seed * 41.0 + float(k) * 97.0, h1 = hash(i + 1.0), h2 = hash(i + 7.7), life = mix(0.45, 1.0, hash(i + 3.3));
			float g = min(t / life, 1.0), head = mix(0.10, 0.94, h1 * h1) * (1.0 - pow(1.0 - g, 2.4)), len = 0.02 + 0.30 * (1.0 - g) * head;
			float along = smoothstep(head - len, head, r) * (1.0 - smoothstep(head, head + 0.010, r)), side = abs(fract(s) - 0.5 - (h2 - 0.5) * 0.7) * r * TAU / n;
			float line = exp(-side * side * mix(14000.0, 4200.0, h1)) * along * (0.30 + 0.70 * noise(t * 34.0 + i * 3.0)) * (1.0 - g);
			light += mix(mix(tint, vec3(1.0, 0.42, 0.10), 0.5), vec3(1.0, 0.94, 0.80), along * along * (1.0 - g)) * line * 3.6;
		}
		light += tint * exp(-r * 8.0) * left * left * 1.2;
	} else if (kind < 3.5) {
		// 3: rays that turn slowly behind a crown.
		float b = a * TAU, beam = pow(0.5 + 0.5 * cos(b * 9.0 + t * 1.6 + seed), 4.0) * 0.7 + pow(0.5 + 0.5 * cos(b * 14.0 - t * 2.2), 6.0) * 0.6 + 0.12;
		float grown = smoothstep(0.0, 0.3, t) * smoothstep(0.0, 0.3, left), far = r / max(smoothstep(0.0, 0.4, t), 0.01);
		light = (mix(tint, vec3(1.0, 0.95, 0.8), 0.35) * beam * exp(-far * 2.3) + tint * exp(-far * 5.0) * 0.8) * grown * 1.5 * end;
	} else if (kind < 4.5) {
		// 4: the pulse of an uprising, like a heart: two beats, and a glow that stays a while.
		float sum = exp(-r * 5.0) * smoothstep(0.0, 0.1, t) * smoothstep(0.0, 0.5, left) * 0.9;
		for (int i = 0; i < 4; i++) { float k = clamp(t * 1.9 - (i > 1 ? 0.62 : 0.0) - mod(float(i), 2.0) * 0.16, 0.0, 1.0); sum += exp(-abs(r - k * 0.9) * 24.0) * (1.0 - k) * step(0.001, k) * 1.5; }
		light = mix(tint, vec3(1.0, 0.75, 0.65), clamp(sum - 0.7, 0.0, 0.6)) * sum * end;
	} else if (kind < 5.5) {
		// 5: a soft wave of color.
		float at = pow(t, 0.75) * 0.86, wave = exp(-pow((r - at) * 7.0, 2.0)) + 0.35 * smoothstep(at, 0.0, r);
		light = mix(tint, vec3(1.0), 0.18) * wave * smoothstep(0.0, 0.6, left) * 0.95 * end;
	} else if (kind < 6.5) {
		// 6: a wall that holds. Its arcs flare up where the attack hits.
		float ring = exp(-abs(r - 0.70) * 46.0) * 1.3 + exp(-abs(r - 0.70) * 12.0) * 0.35, arcs = 0.45 + 0.55 * step(0.12, abs(fract(a * 6.0 + t * 0.25) - 0.5));
		light = mix(tint, vec3(1.0), 0.45 * left) * (ring * arcs + tint * 0.10 * step(r, 0.70)) * smoothstep(0.0, 0.08, t) * left * 1.5 * end;
	} else if (kind < 7.5) {
		// 7: a falling ship of an Iron Rain, with its trail of fire. It flies towards +x.
		float x = (p.x + 1.0) * 0.5, y = abs(p.y), heat = noise(x * 34.0 - t * 40.0 + seed * 9.0);
		float core = exp(-pow(y / (0.04 + 0.16 * x), 2.0)) * pow(x, 1.9), glow = exp(-y * 3.4) * pow(x, 2.6) * 0.75;
		light = (mix(vec3(1.0, 0.26, 0.05), vec3(1.0, 0.90, 0.66), smoothstep(0.25, 0.95, core)) * core * (0.75 + 0.5 * heat) * 1.8 + vec3(1.0, 0.36, 0.09) * glow) * (1.0 - smoothstep(0.965, 1.0, x)) * (1.0 - smoothstep(0.75, 1.0, y)) * t;
	} else if (kind < 8.5) {
		// 8: a column on the march. The seed is its length in steps of 4 pixels, and it is 26 pixels wide.
		float len = seed * 4.0, ahead = (1.0 - p.x) * 0.5 * len, y = abs(p.y) * 13.0, back = (p.x + 1.0) * 0.5;
		float wide = ahead < 19.0 ? ahead * 0.56 : mix(1.2, 3.6, back), d = y - wide, body = 1.0 - smoothstep(-0.8, 0.6, d), dark = (1.0 - smoothstep(0.4, 3.0, d)) * 0.6, on = smoothstep(0.0, 0.45, back) * t;
		vec3 c = mix(tint, vec3(1.0), ahead < 19.0 ? 0.40 : 0.10 + 0.32 * smoothstep(0.4, 0.0, abs(fract(ahead / 22.0) - 0.5)));
		light = (c * body + tint * exp(-max(d, 0.0) * 0.28) * 0.30) * on; cover = max(body, dark) * on;
	} else if (kind < 9.5) {
		// 9: a warship seen from above, nose towards +x.
		float w = p.x > 0.35 ? (1.0 - p.x) * 0.42 : p.x > -0.45 ? 0.27 - (p.x - 0.35) * 0.05 : 0.31 + (p.x + 0.45) * 0.55, d = max(abs(p.y) - w, -p.x - 0.80);
		float hull = 1.0 - smoothstep(-0.03, 0.03, d), ridge = 1.0 - smoothstep(0.0, 0.10, abs(p.y)), jet = exp(-length(vec2((p.x + 0.86) * 2.2, p.y * 4.5)) * 2.6);
		light = (mix(vec3(0.30, 0.33, 0.40), tint, 0.35) * (0.75 + 0.8 * ridge) * hull + mix(tint, vec3(1.0), 0.6) * jet * 1.3) * t; cover = hull * t;
	} else {
		// 10: a soft shade behind an emblem.
		cover = exp(-r * r * 3.2) * 0.72 * t * end;
	}
	COLOR = vec4(light, cover);
}
