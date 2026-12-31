// The living picture on a side of the holoCan: a camera moves inside a still picture, near things move more than far ones, and sparks, snow or dust drift in front of it.
// Every channel has its own taste: the Society warm and calm, the Legions hard and gray, the Circuit golden, and the holoNet raw.
shader_type canvas_item;
render_mode unshaded;

uniform sampler2D now : repeat_disable, filter_linear_mipmap;
uniform sampler2D was : repeat_disable, filter_linear_mipmap;
uniform sampler2D deep : repeat_disable, filter_linear;      // how near everything is, white is close by
uniform float has_deep = 0.0;
uniform vec4 shot = vec4(0.5, 0.5, 1.0, 0.0);     // the middle of what the camera sees, its zoom and its roll
uniform vec4 shot_was = vec4(0.5, 0.5, 1.0, 0.0);
uniform vec2 slide = vec2(0.0);                   // how far the camera has moved sideways, for what stands near
uniform float past = 0.0;                         // 1 shows the picture before
uniform int taste = 0;                            // the channel
uniform int air = 0;                              // 0 clear, 1 sparks, 2 fire from the sky, 3 snow, 4 dust, 5 petals, 6 gold
uniform float soft = 0.0;                         // a bought picture flatters
uniform float dim = 1.0;
uniform float clock = 0.0;

float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }

vec2 aim(vec2 uv, vec4 s) { vec2 p = (uv - 0.5) * vec2(1.0, 0.5625); float c = cos(s.w), n = sin(s.w); p = vec2(p.x * c - p.y * n, p.x * n + p.y * c) / s.z; return clamp(p * vec2(1.0, 1.7778) + s.xy, 0.001, 0.999); }

// Without a measured depth the ground in front is near and the sky far, which is right for most pictures.
float near_at(vec2 p) { return mix(smoothstep(0.30, 1.05, p.y) * 0.8, texture(deep, p).r, has_deep); }

vec3 look(vec2 uv) {
	vec2 p = aim(uv, shot);
	for (int i = 0; i < 3; i++) p = aim(uv, shot) + slide * (near_at(p) - 0.35);
	p = clamp(p, 0.001, 0.999); vec3 c = texture(now, p).rgb;
	if (soft > 0.0) { vec2 w = vec2(0.0042, 0.0075); vec3 s = (texture(now, p + w).rgb + texture(now, p - w).rgb + texture(now, p + w * vec2(1.0, -1.0)).rgb + texture(now, p + w * vec2(-1.0, 1.0)).rgb) * 0.25; c = mix(c, max(c, s) * 1.04 + 0.03, soft * 0.62); }
	return c;
}

// One spark, flake or petal in every cell of a grid that drifts.
float specks(vec2 uv, float cells, vec2 drift, float size, float seed, vec2 squeeze) {
	vec2 g = uv * vec2(cells * 1.7778, cells) - drift * cells; vec2 i = floor(g), f = fract(g) - 0.5; float h = hash(i + seed), k = hash(i * 1.3 + seed + 5.0);
	vec2 o = (vec2(hash(i + seed + 11.0), k) - 0.5) * 0.7 + 0.12 * vec2(sin(clock * (1.0 + h * 2.0) + h * 40.0), cos(clock * 0.9 + k * 40.0));
	return step(0.52, h) * smoothstep(size, size * 0.2, length((f - o) * squeeze)) * (0.4 + 0.6 * k);
}

void fragment() {
	vec2 uv = UV;
	// The holoNet arrives in pieces: here and there a block of the picture is late.
	if (taste == 3) { vec2 block = floor(uv * vec2(20.0, 11.25)); float late = step(0.985, hash(block + floor(clock * 3.0) * 7.1)); uv = mix(uv, (floor(uv * vec2(80.0, 45.0)) + 0.5) / vec2(80.0, 45.0), late * 0.92); }
	vec3 c = look(uv); if (past > 0.0) c = mix(c, texture(was, aim(uv, shot_was)).rgb, past);

	if (air == 1) { vec3 fire = vec3(1.0, 0.52, 0.18); c += fire * (specks(uv, 7.0, vec2(clock * 0.035, -clock * 0.11), 0.028, 3.0, vec2(1.0)) + 0.7 * specks(uv, 12.0, vec2(-clock * 0.03, -clock * 0.09), 0.035, 9.0, vec2(1.0))); }
	else if (air == 2) { vec2 r = vec2(uv.x + uv.y * 0.42, uv.y); c += vec3(1.0, 0.62, 0.30) * 0.75 * (specks(r, 5.0, vec2(0.0, clock * 0.34), 0.040, 5.0, vec2(5.0, 0.32)) + 0.6 * specks(r, 9.0, vec2(0.0, clock * 0.25), 0.050, 21.0, vec2(5.0, 0.36))); }
	else if (air == 3) { c += vec3(0.92, 0.96, 1.0) * 0.72 * (specks(uv, 7.0, vec2(-clock * 0.09, clock * 0.05), 0.045, 3.0, vec2(1.0)) + specks(uv, 13.0, vec2(-clock * 0.06, clock * 0.035), 0.045, 9.0, vec2(1.0)) + 0.6 * specks(uv, 22.0, vec2(-clock * 0.04, clock * 0.02), 0.05, 31.0, vec2(1.0))); }
	else if (air == 4) { c += vec3(1.0, 0.86, 0.66) * 0.20 * (specks(uv, 6.0, vec2(clock * 0.015, clock * 0.006), 0.040, 3.0, vec2(1.0)) + specks(uv, 11.0, vec2(-clock * 0.012, -clock * 0.008), 0.040, 9.0, vec2(1.0))); }
	else if (air == 5) { float a = specks(uv, 6.0, vec2(clock * 0.02, clock * 0.085), 0.060, 3.0, vec2(1.0, 0.55 + 0.4 * sin(clock * 2.0))) + specks(uv, 10.0, vec2(-clock * 0.015, clock * 0.065), 0.060, 9.0, vec2(0.6 + 0.4 * sin(clock * 1.6), 1.0)); c = mix(c, vec3(0.80, 0.16, 0.14), clamp(a, 0.0, 1.0) * 0.75); }
	else if (air == 6) { float a = specks(uv, 8.0, vec2(clock * 0.012, clock * 0.045), 0.050, 3.0, vec2(1.0, 0.45 + 0.5 * abs(sin(clock * 2.3)))) + 0.7 * specks(uv, 14.0, vec2(-clock * 0.01, clock * 0.035), 0.050, 9.0, vec2(1.0)); c += vec3(1.0, 0.80, 0.38) * a * 0.6; }

	float light = dot(c, vec3(0.3, 0.59, 0.11)), noise = hash(floor(UV * vec2(1120.0, 630.0) * 0.5) + floor(clock * 24.0) * 3.7) - 0.5;
	if (taste == 0) c = mix(c, c * c * (3.0 - 2.0 * c), 0.35) * vec3(1.04, 1.0, 0.95) * 1.05;
	else if (taste == 1) { c = mix(vec3(light), c, 0.62); c = (c - 0.42) * 1.22 + 0.40; c *= vec3(0.95, 1.0, 1.05); c += noise * 0.052; }
	else if (taste == 2) { c = mix(vec3(light), c, 1.24); c = c * vec3(1.10, 1.01, 0.86) + vec3(0.030, 0.018, 0.0); }
	else { c = mix(vec3(light), c, 0.55); c = (c - 0.40) * 1.32 + 0.36; c *= vec3(0.95, 1.05, 0.96); c = floor(c * 15.0 + 0.5 + noise * 0.8) / 15.0; c += noise * 0.06; }
	COLOR = vec4(max(c, 0.0) * dim, COLOR.a);
}
