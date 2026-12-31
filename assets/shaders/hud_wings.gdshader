shader_type canvas_item;
uniform vec2 room; uniform float unit; uniform vec4 ink : source_color; uniform vec4 lit : source_color; uniform vec4 back : source_color; uniform float share; uniform float steps; uniform float dim;
uniform float reach; const float R = 36.0, GAP = 6.0;
float in_(float far, float px) { return 1.0 - smoothstep(-px, px, far); }
float seg(vec2 p, vec2 a, vec2 b) { vec2 n = normalize(vec2(b.y - a.y, a.x - b.x)); return dot(p - a, n); }
void fragment() {
	vec2 p = (UV - 0.5) * room / unit; float px = 0.55 * fwidth(p.x), d = length(p), x = abs(p.x); vec4 c = vec4(ink.rgb, 0.0);
	// The wings: three bars whose inner ends follow the ring and whose outer ends are cut like feathers.
	float root = R + GAP, span = reach, t = p.x < 0.0 ? 0.5 - 0.5 * (x - root) / span : 0.5 + 0.5 * (x - root) / span; float wing = 0.0;
	for (int i = 0; i < 3; i++) { float y = p.y + 16.2 - 9.8 * float(i), tip = root + span * (1.0 - 0.2 * float(i)) - y * 1.15; wing = max(wing, min(min(smoothstep(-px, px, y), smoothstep(-px, px, 3.4 - y)), smoothstep(-px, px, tip - x))); }
	wing *= smoothstep(-px, px, d - root);
	if (wing > 0.0) {
		float past = in_((t - share) * 2.0 * span, px), tick = dim * 0.62;
		if (steps > 0.5) { float w = 2.0 * span / steps, near = abs(fract(t * steps) - 0.5) * w; tick = dim * (0.30 + 0.70 * in_(near - 0.55, px)); }
		c = vec4(mix(ink.rgb, lit.rgb, past), wing * max(past * lit.a, tick * (1.0 - past)));
	}
	// The disc, a strong ring and a fine one inside it.
	float disc = in_(d - R, px); c = mix(c, vec4(back.rgb, 1.0), disc * back.a); if (back.a < 0.01 && disc > 0.0) c = mix(c, vec4(ink.rgb, 0.0), disc);
	float line = max(in_(abs(d - R + 1.15) - 1.15, px), 0.42 * in_(abs(d - R + 4.6) - 0.38, px));
	// The pyramid. Its uppermost stone stands apart.
	vec2 q = vec2(x, p.y); float edge = max(seg(q, vec2(0.0, -27.6), vec2(24.4, 14.8)), p.y - 14.8), cap = -14.6, wide = 2.15;
	float body = max(in_(abs(edge + wide * 0.5) - wide * 0.5, px) * smoothstep(-px, px, p.y - cap - 1.3), in_(max(edge, abs(p.y - cap - 2.2) - 0.9), px));
	float tip = in_(max(edge, p.y - cap + 1.3), px); line = max(line, body);
	c = mix(c, vec4(ink.rgb, 1.0), line * ink.a); c = mix(c, vec4(lit.rgb, 1.0), tip * lit.a); COLOR = vec4(c.rgb, c.a * COLOR.a);   // the alpha that comes in fades it with its panel
}
