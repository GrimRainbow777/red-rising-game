// Orders on the map, like the flight lines of a star chart. Every ribbon carries UV = (0 to 1 along, pixels across), COLOR = (kind, unused, length / 2000, alpha).
// Kind 0 is a move, 0.25 an attack, 0.5 the trail of an Iron Rain, 0.75 its impact.
shader_type canvas_item;
render_mode blend_mix;
const vec3 WHITE = vec3(0.945, 0.945, 0.933), RED = vec3(1.0, 0.31, 0.243);
float box(vec2 p, vec2 half_size) { vec2 q = abs(p) - half_size; return length(max(q, vec2(0.0))) + min(max(q.x, q.y), 0.0); }
void fragment() {
	float kind = COLOR.r, len = COLOR.b * 2000.0, a0 = COLOR.a;
	if (kind > 0.65) {
		// The impact: rings that spread and fade, inside a still one with a scale of degrees. UV runs from -1 to 1 here.
		float r = length(UV), t = TIME * 0.45, sum = 0.0, turn = atan(UV.y, UV.x) / TAU;
		for (int i = 0; i < 2; i++) { float k = fract(t + float(i) / 2.0); sum += exp(-abs(r - k * 0.80) * 46.0) * (1.0 - k) * 1.1; }
		sum += exp(-r * 11.0) * 0.9;
		float tick = step(abs(fract(turn * 36.0) - 0.5), 0.06) * step(0.86, r) * step(r, 0.93) + step(abs(fract(turn * 4.0) - 0.5), 0.012) * step(0.70, r) * step(r, 0.98);
		float ring = 1.0 - smoothstep(0.006, 0.020, abs(r - 0.86));
		float all = clamp(sum + ring * 0.9 + tick * 0.9, 0.0, 1.0) * (1.0 - smoothstep(0.96, 1.0, r));
		COLOR = vec4(mix(RED, vec3(1.0, 0.92, 0.88), clamp(sum - 0.75, 0.0, 1.0)), all * a0);
	} else if (kind > 0.4) {
		float t = UV.x, y = abs(UV.y);
		float wide = mix(0.4, 3.0, t * t);
		float core = 1.0 - smoothstep(wide * 0.5, wide * 0.5 + 1.0, y);
		float glow = exp(-y / (1.2 + 2.8 * t)) * 0.6;
		float run = pow(fract(t * 1.4 - TIME * 0.9), 6.0);
		float all = clamp((core + glow) * (t * t * 0.9 + 0.08 + run * 0.8), 0.0, 1.0);
		COLOR = vec4(mix(RED, vec3(1.0, 0.95, 0.92), clamp(core * (0.25 + t * 0.55 + run), 0.0, 1.0)), all * a0);
	} else {
		bool attack = kind > 0.1;
		float s = UV.x * len, y = abs(UV.y), left = len - s, px = fwidth(UV.y);
		float head = attack ? 18.0 : 14.0, wide = attack ? 7.5 : 6.0, d;
		if (attack) {
			// One clean stroke with a scale along one side, as on the plot of a flight. Light runs along it to the target.
			d = y - 1.15; d = max(d, head - 3.0 - left);
			float unit = floor(s / 9.0 + 0.5), high = mod(unit, 4.0) < 0.5 ? 7.0 : 4.0;
			float tick = box(vec2(s - unit * 9.0, UV.y + high * 0.5), vec2(0.5, high * 0.5)); d = min(d, max(tick, head + 5.0 - left));
			d = min(d, length(vec2(s - 3.5, UV.y)) - 3.4);
		} else {
			// The dashes run towards the target over ticks that stand still.
			float along = (fract((s - TIME * 26.0) / 15.0) - 0.5) * 15.0;
			d = box(vec2(along, y), vec2(4.4, 0.9)); d = max(d, head - 3.0 - left);
			d = min(d, box(vec2(s - 1.0, y), vec2(0.9, 5.0)));
		}
		// The head: a full triangle for an attack, an open one for a move.
		float slope = wide / head, flank = (y - left * slope) / sqrt(1.0 + slope * slope), tip = max(flank, left - head);
		if (!attack) tip = abs(tip + 1.0) - 1.0;
		d = min(d, tip);
		float body = 1.0 - smoothstep(-0.2 * px, 0.9 * px, d);
		float dark = (1.0 - smoothstep(0.6, 3.2, d)) * 0.62;
		float all = max(body, dark), run = attack ? pow(fract((s - TIME * 70.0) / 95.0), 7.0) * 0.75 * step(head - 3.0, left) : 0.0;
		COLOR = vec4(mix(vec3(0.02, 0.02, 0.026), attack ? mix(RED, vec3(1.0, 0.95, 0.92), run) : WHITE, body), all * a0);
	}
}
