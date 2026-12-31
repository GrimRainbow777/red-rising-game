// The land around a besieged city: a plain with mountains around it. Heights are in units of a hundred meters, and the city stands at the origin.
shader_type spatial;
render_mode unshaded, cull_back, shadows_disabled;
#include "res://assets/shaders/paint.gdshaderinc"
#include "res://assets/shaders/war_noise.gdshaderinc"

uniform vec3 sun = vec3(0.0, 0.3, 1.0); uniform vec3 eye = vec3(0.0); uniform vec3 soil : source_color = vec3(0.45, 0.28, 0.20); uniform vec3 green : source_color = vec3(0.25, 0.32, 0.18); uniform float lush = 0.5;
uniform vec3 horizon = vec3(0.42, 0.34, 0.30); uniform float haze = 0.010; uniform float dome = 15.0; uniform float paved = 1.0; uniform float meadow = 0.0; uniform vec3 shield = vec3(0.4, 0.7, 1.0); uniform float shine = 1.0; uniform float burn = 0.0; uniform vec4 flash = vec4(0.0);
uniform vec4 scars[32]; uniform int scarred = 0; uniform int fine = 1;   // where something came down: x, z, seconds since then, size
varying vec3 v_p; varying float v_h;

// Low houses in blocks with lanes between them, for the ground of a town: 1 on a roof, 0 in a lane.
float roofs(vec2 q) { vec2 f = abs(fract(q) - 0.5); return smoothstep(0.42, 0.36, f.x) * smoothstep(0.42, 0.36, f.y) * step(0.16, hash21(floor(q))); }
float height(vec2 p) { float r = length(p), far = smoothstep(34.0, 105.0, r); return far * far * (pow(fbm2(p * 0.030 + 4.0, 5), 1.5) * 34.0 + 2.0) + (fbm2(p * 0.16, 3) - 0.5) * 1.3 * smoothstep(15.0, 30.0, r) - 0.02; }
void vertex() { vec3 p = VERTEX; v_h = height(p.xz); p.y += v_h; v_p = p; VERTEX = p; }

void fragment() {
	vec2 p = v_p.xz; float r = length(p), away = length(v_p - eye); int rounds = fine > 0 ? 5 : 3; float e = 0.05 + away * 0.004;
	float bump = fine > 0 ? smoothstep(70.0, 10.0, away) : 0.0, h0 = height(p) + fbm2(p * 2.2, 4) * 0.22 * bump; vec3 n = normalize(vec3(h0 - height(p + vec2(e, 0.0)) - fbm2((p + vec2(e, 0.0)) * 2.2, 4) * 0.22 * bump, e, h0 - height(p + vec2(0.0, e)) - fbm2((p + vec2(0.0, e)) * 2.2, 4) * 0.22 * bump));
	float a = fbm2(p * 0.21, rounds), b = fbm2(p * 1.9 + 7.0, rounds), steep = 1.0 - n.y; vec3 base = mix(soil * (0.55 + 0.8 * b), green * (0.45 + 0.9 * b), smoothstep(0.62 - lush * 0.35, 0.72 - lush * 0.30, a) * lush * smoothstep(0.35, 0.15, steep)); base = mix(base, soil * vec3(0.52, 0.50, 0.52), smoothstep(0.12, 0.45, steep));
	base *= 0.62 + 0.80 * fbm2(p * 0.075 + 3.0, rounds);
	// Fields and roads near the city, and its paved floor below the shield.
	vec2 plot = p * 0.42; float lane = min(abs(fract(plot.x) - 0.5), abs(fract(plot.y) - 0.5)); base *= mix(1.0, 0.72 + 0.5 * hash21(floor(plot + 0.5)), smoothstep(40.0, 18.0, r) * 0.7); float town = smoothstep(dome * 0.96, dome * 0.84, r) * paved; vec2 q = mat2(vec2(0.94, 0.34), vec2(-0.34, 0.94)) * p * 2.3 + (noise2(p * 0.16) - 0.5) * 0.8;
	base = mix(base, green * (0.65 + 1.1 * b), smoothstep(dome * 1.10, dome * 0.70, r) * meadow * smoothstep(0.30, 0.52, a * 0.7 + b * 0.3));
	if (town > 0.0) { float roof = roofs(q), dim = roofs(q + sun.xz * 0.34) * (1.0 - roof), kind = hash21(floor(q)), flat_ = smoothstep(0.9, 2.2, max(fwidth(q.x), fwidth(q.y))); vec3 tiles = mix(vec3(0.30, 0.28, 0.27), soil * 0.75, kind) * (0.55 + 0.75 * hash21(floor(q) + 9.0)); base = mix(base, mix(mix(vec3(0.12, 0.115, 0.12) * (1.0 - 0.55 * dim), tiles, roof), vec3(0.15), flat_) * (0.7 + 0.6 * b), town); }
	vec3 glow = vec3(0.0); for (int i = 0; i < scarred; i++) { vec4 s = scars[i]; float q = length(p - s.xy) / s.w; if (q < 1.6) { float k = smoothstep(1.3, 0.35, q + (b - 0.5) * 0.9); base = mix(base, vec3(0.030, 0.026, 0.024), k * 0.85); glow += vec3(1.0, 0.33, 0.08) * k * smoothstep(0.45, 0.72, b + 0.12) * exp(-s.z * 0.55) * 1.5; } }
	float d = max(dot(n, sun), 0.0); vec3 col = base * (vec3(1.0, 0.80, 0.60) * d * 1.7 + mix(horizon, vec3(0.5, 0.6, 0.8), 0.4) * (0.30 + 0.25 * n.y));
	// The shield lights the land around its edge, and the sky burns above it.
	float edge = exp(-abs(r - dome) * 0.34); col += (base * 1.5 + 0.015) * shield * shine * edge * 1.1; col += base * vec3(1.0, 0.42, 0.14) * burn * 0.55; col += base * flash.rgb * flash.a; col += glow;
	// Roads run out to all sides, with lights along them and small towns where they meet.
	float round = atan(p.x, p.y) / TAU * 9.0 + (noise2(p * 0.09) - 0.5) * 1.1, road = abs(fract(round) - 0.5) / 9.0 * TAU * r, ring = min(abs(r - 27.0 - (noise2(p * 0.07) - 0.5) * 5.0), abs(r - 44.0 - (noise2(p * 0.05 + 3.0) - 0.5) * 9.0)), way = min(road, ring), outside = smoothstep(dome, dome + 1.0, r) * smoothstep(95.0, 50.0, r);
	float village = smoothstep(0.60, 0.78, noise2(p * 0.24 + 11.0)) * outside * smoothstep(dome + 7.0, dome + 10.0, r); float along = road < ring ? r * 2.6 : atan(p.x, p.y) * 60.0; vec2 cell = p * 3.2, plot2 = floor(cell); float house = step(0.35, hash21(plot2)) * step(max(abs(fract(cell.x) - 0.5), abs(fract(cell.y) - 0.5)), 0.34); col *= mix(1.0, 0.45 + house * (0.5 + 0.9 * hash21(plot2 + 3.0)), village * 0.85);
	col = mix(col, horizon * 0.35, smoothstep(0.16, 0.05, way) * outside * 0.55); col += vec3(1.0, 0.64, 0.30) * outside * (exp(-way * way * 110.0) * (0.16 + 1.2 * smoothstep(0.30, 0.10, abs(fract(along) - 0.5))) * 0.55 + village * step(0.70, hash21(plot2 + 7.0)) * house * 1.1);
	float lamps = step(0.74, hash21(floor(p * 7.0))) * smoothstep(0.16, 0.05, length(fract(p * 7.0) - 0.5)) * town * smoothstep(60.0, 20.0, away); col += vec3(1.0, 0.70, 0.36) * lamps;
	col = mix(col, horizon * 0.80 + vec3(1.0, 0.40, 0.14) * burn * 0.10, 1.0 - exp(-max(away - 4.0, 0.0) * haze)); ALBEDO = paint(1.0 - exp(-col * 1.25), OUTPUT_IS_SRGB);
}
