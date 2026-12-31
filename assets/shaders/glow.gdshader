// All light around ships: engines, beams, fire, blasts, fountains. Every one is a strip that faces the camera, and all of them are one draw call.
// The matrix of an instance is no real matrix: its columns are the two ends of the strip, and (kind, half width, unused).
// INSTANCE_CUSTOM = (life from 0 to 1, seed). Colors are premultiplied: with an alpha of 0 they add light, with more they also cover what is behind.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, skip_vertex_transform, fog_disabled;
#include "res://assets/shaders/paint.gdshaderinc"
varying flat vec4 v_what;   // kind, life, seed, length divided by width
varying vec2 v_at;
varying vec4 v_tint;

float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
// The corners are whole numbers below 256. With larger ones two cells do not agree on the corner they share, and smoke gets straight edges.
float noise(vec2 p) { vec2 i = floor(p), f = p - i; i = mod(i, 256.0); vec2 j = mod(i + 1.0, 256.0); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(vec2(j.x, i.y)), f.x), mix(hash(vec2(i.x, j.y)), hash(j), f.x), f.y); }
float bell(float x) { return exp(-x * x); }

void vertex() {
	vec3 a = (VIEW_MATRIX * vec4(MODEL_MATRIX[0].xyz, 1.0)).xyz, b = (VIEW_MATRIX * vec4(MODEL_MATRIX[1].xyz, 1.0)).xyz; float kind = MODEL_MATRIX[2].x, wide = MODEL_MATRIX[2].y;
	vec3 mid = (a + b) * 0.5, along = b - a, eye = normalize(mid); along -= eye * dot(along, eye); float len = length(along);
	bool round = len < wide * 0.05; along = round ? vec3(1.0, 0.0, 0.0) : along / len; vec3 side = normalize(cross(along, eye));
	// The strip reaches past both ends by its width, except for those that start at a point.
	vec2 p = VERTEX.xy; v_at = p; float grow = (kind > 2.5 && kind < 4.5) || kind > 6.5 ? 0.0 : wide;
	VERTEX = round ? mid + (along * p.x + side * p.y) * wide : mix(a, b, p.x * 0.5 + 0.5) + along * p.x * grow + side * p.y * wide;
	if (kind > 8.5) { vec3 axis = normalize(b - a), one = normalize(cross(axis, vec3(0.31, 0.95, 0.03))); VERTEX = a + (one * p.x + cross(axis, one) * p.y) * wide; round = true; }   // a ring lies in a plane of its own, with b on its axis
	v_what = vec4(kind, INSTANCE_CUSTOM.xy, round ? 1.0 : (len * 0.5 + grow) / wide); v_tint = COLOR; NORMAL = vec3(0.0, 0.0, 1.0);
}

void fragment() {
	float kind = v_what.x + 0.5, t = v_what.y, seed = v_what.z, left = 1.0 - t; vec2 p = clamp(v_at, -1.0, 1.0); vec3 light = vec3(0.0); float cover = 0.0, r = length(p);
	if (kind < 1.0) {
		// Star: a round light with a hard heart.
		light = v_tint.rgb * (exp(-r * r * 9.0) * 0.55 + exp(-r * r * 70.0) * 1.6) * smoothstep(1.0, 0.7, r);
	} else if (kind < 2.0) {
		// Beam: a thin line of light with a soft glow, and round ends. Without light, and with an alpha, it is the shade below a ship.
		vec2 q = vec2(max(abs(p.x) * v_what.w - v_what.w + 1.0, 0.0), p.y); float d = length(q); light = (v_tint.rgb * exp(-d * d * 14.0) * 0.8 + mix(v_tint.rgb, vec3(1.0), 0.6 * step(0.001, v_tint.r + v_tint.b)) * exp(-d * d * 220.0) * 2.4) * smoothstep(1.0, 0.7, d); cover = v_tint.a * exp(-d * d * 3.0) * smoothstep(1.0, 0.7, d);
	} else if (kind < 3.0) {
		// Fire: a falling thing with a tail of flame. It flies towards b.
		float x = p.x * 0.5 + 0.5, heat = noise(vec2(x * v_what.w * 0.9 + TIME * 14.0 + seed * 9.0, p.y * 2.0 + seed)), y = abs(p.y) * (1.0 + 0.5 * (heat - 0.5) * (1.0 - x));
		float core = bell(y / (0.05 + 0.20 * x * x)) * x * x, glow = exp(-y * 4.2) * x * x * x * 0.7; float tip = (1.0 - x) * 2.0 * v_what.w, from = length(vec2(tip - 1.0, p.y)), head = exp(-from * from * 7.0) * smoothstep(1.0, 0.6, from);
		light = (mix(v_tint.rgb, vec3(1.0, 0.90, 0.70), smoothstep(0.3, 0.95, core)) * core * (0.6 + 0.7 * heat) * 1.9 + v_tint.rgb * glow + mix(v_tint.rgb, vec3(1.0, 0.94, 0.8), 0.7) * head * 1.5) * smoothstep(1.0, 0.75, abs(p.y)) * smoothstep(0.0, 1.0, tip);
	} else if (kind < 4.0) {
		// Jet: the fire of an engine, from a to b. It begins round and soft, because a straight edge would hang in space beside the bell.
		float x = p.x * 0.5 + 0.5, y = abs(p.y), out_of = x * 2.0 * v_what.w - y * y * 0.9, wide = mix(0.42, 0.10, x), flick = 0.86 + 0.14 * sin(TIME * 37.0 + seed * 5.0);
		light = (v_tint.rgb * bell(y / (wide * 1.7)) + mix(v_tint.rgb, vec3(1.0), 0.8) * bell(y / (wide * 0.55)) * 1.8 * (1.0 - x)) * pow(1.0 - x, 1.7) * flick * smoothstep(-0.1, 0.7, out_of) * smoothstep(1.0, 0.8, y);
	} else if (kind < 5.0) {
		// Fountain: jets of ice that rise from cracks and fade into space.
		float x = p.x * 0.5 + 0.5, sum = 0.0;
		for (int i = 0; i < 4; i++) { float k = float(i), lean = (hash(vec2(k, seed)) - 0.5) * 0.9, y = p.y - lean * x; float wide = 0.03 + 0.20 * x; sum += bell(y / wide) * (0.65 + 0.7 * noise(vec2(x * 9.0 - TIME * 1.6 + k * 7.0, y * 5.0 + k * 3.0))) * (0.05 / wide + 0.35); }
		light = v_tint.rgb * sum * pow(1.0 - x, 1.4) * 0.8 * smoothstep(1.0, 0.7, abs(p.y));
	} else if (kind < 6.0) {
		// Blast: a ball of fire that cools down to smoke.
		vec2 q = p * (1.0 + 0.6 * left); float puff = noise(q * 3.2 + seed * 13.0) * 0.6 + noise(q * 7.0 - seed * 5.0 + t) * 0.4, size = 0.25 + 0.62 * (1.0 - left * left * left), rim = smoothstep(1.0, 0.8, r), ball = smoothstep(size, size * 0.35, r + (puff - 0.5) * 0.55) * rim;   // nothing may reach the edge of the strip, or a big blast shows a square
		float hot = clamp(ball * (1.5 - t * 1.75) + (puff - 0.5) * 0.7 * ball, 0.0, 1.2); vec3 c = mix(vec3(0.05, 0.012, 0.005), v_tint.rgb, smoothstep(0.05, 0.45, hot)); c = mix(c, vec3(1.0, 0.78, 0.44) * (0.65 + 0.85 * puff) * min(1.25, max(v_tint.r, v_tint.b) * 2.4), smoothstep(0.62, 1.15, hot));
		light = c * ball * smoothstep(1.0, 0.6, t) + v_tint.rgb * exp(-r * 5.0) * left * left * left * left * 2.6 * rim; cover = ball * 0.75 * smoothstep(0.0, 0.25, t) * smoothstep(1.0, 0.55, t) * v_tint.a; light *= mix(1.0, 0.8, t);
	} else if (kind < 7.0) {
		// Smoke: a dark cloud.
		float puff = noise(p * 2.6 + seed * 7.0) * 0.6 + noise(p * 6.0 + seed - t * 1.5) * 0.4; cover = smoothstep(0.25, 0.75, puff * 1.3 - r * 0.9 + 0.35) * v_tint.a * smoothstep(0.0, 0.2, t) * smoothstep(1.0, 0.4, t) * smoothstep(1.0, 0.8, r); light = v_tint.rgb * cover;
	} else if (kind < 8.0) {
		// Umbrella: the plume of a volcano on a moon without air. It rises from a and falls back in a wide arch.
		float x = p.x * 0.5 + 0.5, y = p.y, arch = 0.80 - 0.62 * y * y, rain = 0.6 + 0.6 * noise(vec2(atan(y, x) * 9.0 + seed, length(vec2(x, y)) * 7.0 - TIME * 0.9));
		float shell = bell((x - arch) / 0.10) * smoothstep(1.0, 0.75, abs(y)), veil = smoothstep(arch + 0.04, arch - 0.35, x) * 0.28 * smoothstep(0.95, 0.4, abs(y)), stem = bell(y / (0.035 + 0.10 * x)) * smoothstep(arch, 0.0, x) * 1.3;
		light = v_tint.rgb * (shell * 0.9 + veil + stem) * rain;
	} else if (kind < 9.0) {
		// Swing: a blade that the eye still sees where it was a moment ago. The tip is at a, and it has no hard line in it, so that many of them side by side become one sheet of light.
		light = v_tint.rgb * bell(p.y * 2.1) * smoothstep(1.0, 0.7, abs(p.y)) * pow(0.5 - 0.5 * p.x, 1.2);
	} else {
		// Ring: a wave of sound, a thin circle around the way from a to b. How thin it is, is given in shares of its radius.
		float off = (r - 0.9) / max(t, 0.001); light = (v_tint.rgb * bell(off * 0.8) * 0.8 + mix(v_tint.rgb, vec3(1.0), 0.6) * bell(off * 3.0) * 1.6) * smoothstep(1.0, 0.96, r);
	}
	// Light on light adds up to less in Forward+.
	ALBEDO = paint(light * (OUTPUT_IS_SRGB ? 1.0 : 1.15), OUTPUT_IS_SRGB); ALPHA = cover;
}
