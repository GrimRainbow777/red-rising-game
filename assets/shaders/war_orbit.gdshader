// What lies behind a fleet in orbit: stars, the world below with its clouds, air and city lights, and for a moon the giant it belongs to. Everything is worked out for each pixel from the way it looks, so the camera can be anywhere.
// The world has a radius of 1 and stands at the origin. Its province lies at (0, 1, 0).
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "res://assets/shaders/paint.gdshaderinc"
#include "res://assets/shaders/war_noise.gdshaderinc"
#include "res://assets/shaders/tone.gdshaderinc"

uniform mat3 look = mat3(1.0); uniform vec2 span = vec2(1.0, 0.6); uniform vec3 eye = vec3(0.0, 1.1, 0.0); uniform vec3 sun = vec3(0.0, 0.3, 1.0); uniform mat3 turn = mat3(1.0);
uniform sampler2D albedo : source_color, repeat_enable, filter_linear_mipmap; uniform sampler2D veil : repeat_enable, filter_linear_mipmap; uniform sampler2D stars : source_color, repeat_enable, filter_linear_mipmap; uniform sampler2D giant : source_color, repeat_enable, filter_linear_mipmap;
uniform vec3 air = vec3(0.5, 0.7, 1.0); uniform float dense = 1.0;   // color and strength of the air, 0 for none
uniform float covered = 0.4;                                          // how much of the ground lies under clouds
uniform float lamps = 0.5;                                            // city lights on the night side
uniform vec4 far_body = vec4(0.0, 0.0, 0.0, 0.0);                     // centre and radius of the giant, in the space of the look
uniform vec4 dome = vec4(0.4, 0.7, 1.0, 0.0);                         // color of the shield over the province, and its size
uniform float burn = 0.0;                                             // the glow of the attack on the clouds
uniform float gas = 0.0; uniform int fine = 1;
varying vec2 v_at;

void vertex() { v_at = VERTEX.xy; }
vec2 place(vec3 q) { return vec2(atan(q.x, q.z) / TAU + 0.5, 0.5 - asin(clamp(q.y, -1.0, 1.0)) / PI); }

vec3 heaven(vec3 d) {
	vec3 col = pow(to_light(textureLod(stars, place(d.zxy), 1.0).rgb), vec3(1.6)) * 0.30;
	for (int k = 0; k < (fine > 0 ? 2 : 1); k++) {
		vec3 a = abs(d); vec2 p; if (a.x > a.y && a.x > a.z) p = d.yz / a.x + 3.0; else if (a.y > a.z) p = d.xz / a.y + 9.0; else p = d.xy / a.z + 15.0;
		p *= k == 0 ? 70.0 : 150.0; vec2 i = floor(p); float h = hash21(i + float(k) * 71.0); if (h > 0.30) continue; vec2 at = vec2(hash21(i + 5.0), hash21(i + 9.0)) * 0.6 + 0.2;
		float far = length(fract(p) - at) / (span.y * (k == 0 ? 0.11 : 0.22)); col += mix(vec3(1.0, 0.82, 0.66), vec3(0.74, 0.85, 1.0), hash21(i + 2.0)) * exp(-far * far) * (0.06 + 1.1 * pow(hash21(i + 3.0), 12.0)) * 0.8;
	}
	return col;
}

void fragment() {
	vec3 ray = normalize(vec3(v_at * span, -1.0)), d = look * ray; float b = dot(eye, d), c = dot(eye, eye) - 1.0, disc = b * b - c, t = -b - sqrt(max(disc, 0.0)); bool hit = disc > 0.0 && t > 0.0; int rounds = fine > 0 ? 5 : 3;
	vec3 col = vec3(0.0);
	if (hit) {
		vec3 p = eye + d * t; vec3 q = turn * p; float foot = t * span.y / 450.0 / max(dot(p, -d), 0.12), day = dot(p, sun); vec2 uv = place(q);
		vec3 base = to_light(textureLod(albedo, uv, max(log2(foot * 652.0), 0.0)).rgb); float grain = gas > 0.0 ? 0.5 : fbm3(p * 46.0, rounds) * 0.6 + fbm3(p * 260.0, rounds) * 0.4 * smoothstep(0.01, 0.002, foot) + 0.2 * smoothstep(0.002, 0.01, foot);
		base *= 0.55 + 0.9 * grain; float lit = smoothstep(-0.10, 0.9, day) * 1.55;
		col = base * (vec3(1.0, 0.93, 0.84) * lit + vec3(0.030, 0.036, 0.055));
		// Cities on the dark side, in nets and clusters.
		float town = smoothstep(0.52, 0.85, fbm3(p * 22.0, rounds) + 0.16 * fbm3(p * 130.0, 3)) * smoothstep(0.45, 0.95, noise3(p * 520.0 + 5.0) + 0.35 * noise3(p * 1300.0)); col += vec3(1.0, 0.66, 0.30) * town * lamps * smoothstep(0.32, -0.05, day) * 1.3;
		// The shield over the province: a glint of glass with a bright rim.
		float off = length(p - vec3(0.0, 1.0, 0.0)); if (dome.w > 0.0 && off < dome.w * 1.6) { float r = off / dome.w; col += dome.rgb * (exp(-pow((r - 1.0) * 14.0, 2.0)) * 1.1 + smoothstep(1.0, 0.0, r) * 0.30 + exp(-r * 3.0) * 0.4); }
		if (covered > 0.0) {
			float far = texture(veil, uv).r; vec3 w = p * 17.0 + fbm3(p * 9.0, 2) * 1.4; float body = fbm3(w, rounds) * 0.62 + far * 0.30 + (fbm3(p * 120.0 + 3.0, rounds) - 0.5) * 0.36;
			float thick = smoothstep(0.66 - covered * 0.55, 0.92 - covered * 0.50, body); float up = clamp(0.55 + (body - fbm3(w + sun * 0.5, 3) * 0.62 - far * 0.30) * 1.7, 0.15, 1.15);
			vec3 cloud = mix(vec3(0.92, 0.95, 1.0), air, 0.18) * (vec3(1.0, 0.94, 0.86) * lit * 0.82 * up + vec3(0.03, 0.04, 0.06)); cloud += mix(vec3(1.0, 0.45, 0.14), dome.rgb, 0.15) * burn * exp(-off * 34.0) * (0.35 + body);
			col = mix(col, cloud, thick * 0.95);
		}
	} else {
		col = heaven(d); vec3 to = far_body.xyz; if (far_body.w > 0.0) {
			float along = dot(to, d), gap = dot(to, to) - along * along, deep = far_body.w * far_body.w - gap; if (deep > 0.0 && along > 0.0) { vec3 n = normalize(d * (along - sqrt(deep)) - to); vec3 g = to_light(texture(giant, place(mat3(vec3(0.94, 0.30, 0.17), vec3(-0.30, 0.95, 0.0), vec3(-0.16, -0.05, 0.98)) * n)).rgb); float l = smoothstep(-0.08, 0.8, dot(n, sun)); col = g * l * (0.35 + 0.65 * sqrt(max(dot(n, -d), 0.0))) * 1.05 + vec3(0.006); }
		}
	}
	// The air: light gathered on the way through a thin shell. Where the sun is low it turns to fire.
	if (dense > 0.0) {
		float H = 0.013, top = 1.0 + H * 5.0, b2 = b * b - dot(eye, eye) + top * top; if (b2 > 0.0) {
			float t0 = max(-b - sqrt(b2), 0.0), t1 = hit ? t : -b + sqrt(b2); if (t1 > t0) {
				int n = fine > 0 ? 12 : 6; float part = (t1 - t0) / float(n), deep = 0.0; vec3 sum = vec3(0.0); float jitter = hash21(v_at * 917.0);
				for (int i = 0; i < n; i++) { vec3 p = eye + d * (t0 + (float(i) + jitter) * part); float r = length(p), rho = exp(-(r - 1.0) / H) * part / H; deep += rho; float s = dot(p / r, sun); sum += rho * exp(-deep * 0.16) * mix(vec3(1.0, 0.36, 0.12), air, smoothstep(-0.10, 0.34, s)) * smoothstep(-0.22, 0.14, s); }
				float toward = max(dot(d, sun), 0.0); col = col * exp(-deep * 0.11 * dense) + sum * dense * (0.105 + 0.20 * pow(toward, 8.0));
			}
		}
	}
	// The sun itself, a small hard light.
	if (!hit) { float s = max(dot(d, sun), 0.0); col += vec3(1.0, 0.92, 0.80) * (pow(s, 9000.0) * 6.0 + pow(s, 700.0) * 0.55 + pow(s, 60.0) * 0.10); }
	ALBEDO = paint(1.0 - exp(-col * 1.35) + max(col - 1.6, 0.0) * 0.4, OUTPUT_IS_SRGB);
}
