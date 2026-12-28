// Orders on the map. Every ribbon carries UV = (0 to 1 along, pixels across), COLOR = (kind, unused, length / 2000, alpha).
// Kind 0 is a move, 0.25 an attack, 0.5 the trail of an Iron Rain, 0.75 its impact.
shader_type canvas_item;
render_mode blend_mix;
void fragment() {
	float kind = COLOR.r, len = COLOR.b * 2000.0, a0 = COLOR.a;
	if (kind > 0.65) {
		// The impact: rings that spread and fade. UV runs from -1 to 1 here.
		float r = length(UV), t = TIME * 0.55, sum = 0.0;
		for (int i = 0; i < 3; i++) { float k = fract(t + float(i) / 3.0); sum += exp(-abs(r - k * 0.95) * 34.0) * (1.0 - k) * 1.3; }
		sum += exp(-r * 9.0) * 1.2 + exp(-abs(r - 0.42) * 60.0) * 0.6;
		COLOR = vec4(mix(vec3(1.0, 0.30, 0.10), vec3(1.0, 0.86, 0.62), clamp(sum - 0.45, 0.0, 1.0)), clamp(sum, 0.0, 1.0) * (1.0 - smoothstep(0.9, 1.0, r)) * a0);
	} else if (kind > 0.4) {
		float t = UV.x, y = abs(UV.y);
		float wide = mix(0.4, 3.4, t * t);
		float core = 1.0 - smoothstep(wide * 0.5, wide * 0.5 + 1.2, y);
		float glow = exp(-y / (1.5 + 3.5 * t)) * 0.75;
		float run = pow(fract(t * 1.4 - TIME * 0.9), 6.0);
		float all = clamp((core + glow) * (t * t * 0.9 + 0.08 + run * 0.8), 0.0, 1.0);
		COLOR = vec4(mix(vec3(1.0, 0.33, 0.10), vec3(1.0, 0.94, 0.80), clamp(core * (0.35 + t * 0.6 + run), 0.0, 1.0)), all * a0);
	} else {
		float s = UV.x * len, y = abs(UV.y), left = len - s;
		float head = 21.0;
		float wide = left < head ? left / head * 10.5 : mix(2.2, 4.4, UV.x);
		float d = y - wide;
		float body = 1.0 - smoothstep(-0.9, 0.5, d);
		float dark = (1.0 - smoothstep(0.4, 3.4, d)) * 0.62;
		vec3 tint = kind > 0.1 ? vec3(1.0, 0.36, 0.13) : vec3(0.95, 0.97, 1.0);
		vec3 deep = kind > 0.1 ? vec3(0.62, 0.10, 0.03) : vec3(0.46, 0.54, 0.68);
		// Chevrons run towards the target.
		float flow = fract((s - y * 1.1) / 24.0 - TIME * 1.5);
		float wave = smoothstep(0.0, 0.18, flow) * (1.0 - smoothstep(0.42, 0.72, flow));
		vec3 c = mix(mix(deep, tint, 0.35), tint, left < head ? 1.0 : wave);
		c += tint * 0.18 * (1.0 - smoothstep(0.0, wide, y));
		float all = max(body, dark) * (0.35 + 0.65 * smoothstep(0.0, 0.25, UV.x));
		COLOR = vec4(mix(vec3(0.015, 0.02, 0.04), c, body), all * a0);
	}
}
