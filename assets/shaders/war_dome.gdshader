// The shield over a city. It is hardly to be seen until something strikes it, and ends two hundred meters above the ground.
// When its generators fail, it goes out from one eighth on, one part after another.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_premul_alpha, shadows_disabled;
#include "res://assets/shaders/paint.gdshaderinc"
#include "res://assets/shaders/war_noise.gdshaderinc"

uniform vec3 tint = vec3(0.4, 0.7, 1.0); uniform float power = 1.0;   // brightness; it flares above 1
uniform float fails = 0.0;                                              // 0 whole, 1 gone. The break begins at `first`.
uniform float first = 0.0; uniform float clock = 0.0; uniform int fine = 1; uniform float radius = 15.0;
uniform vec4 blows[24]; uniform int struck = 0;                          // where it was struck, in units of its own radius, and how many seconds ago
varying vec3 v_p; varying vec3 v_n; varying vec3 v_way;

void vertex() { v_p = VERTEX; v_n = normalize(mat3(MODEL_MATRIX) * NORMAL); vec3 w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; v_way = w - CAMERA_POSITION_WORLD; }

// A net of hexagons: distance to the next line.
float comb(vec2 p) { p *= vec2(1.0, 1.1547); vec2 a = mod(p, vec2(1.0, 2.0)) - vec2(0.5, 1.0), b = mod(p + vec2(0.5, 1.0), vec2(1.0, 2.0)) - vec2(0.5, 1.0); a.y *= 0.866; b.y *= 0.866; vec2 g = dot(a, a) < dot(b, b) ? a : b; g = abs(g); return 0.5 - max(dot(g, vec2(0.5, 0.866)), g.x); }

void fragment() {
	vec3 v = normalize(v_way); float face = abs(dot(normalize(v_n), v)), rim = pow(max(1.0 - face, 0.0), 2.6), round = atan(v_p.x, v_p.z) / TAU + 0.5, high = v_p.y; vec2 net = vec2(round * 150.0, high * 26.0), top = v_p.xz * 25.0; float crown = smoothstep(0.40, 0.44, high); float away = length(v_way), seen = smoothstep(90.0, 14.0, away) * float(fine);
	float line = smoothstep(0.075, 0.015, mix(comb(net), comb(top), crown)) * seen * smoothstep(0.03, 0.05, abs(high - 0.42)), flow = noise2(vec2(round * 60.0, high * 7.0 - clock * 0.35)) * noise2(vec2(round * 23.0 + clock * 0.2, high * 16.0)); vec3 sheen = mix(tint, vec3(0.55, 0.95, 0.90), noise2(vec2(round * 14.0, high * 4.0 + clock * 0.1)) * 0.45); sheen = mix(sheen, vec3(0.80, 0.62, 1.0), noise2(vec2(round * 19.0 + 7.0, high * 5.0 - clock * 0.13)) * 0.35);
	float light = 0.050 + rim * 0.62 + flow * 0.30 + line * 0.085, foot = exp(-max(high - 0.0, 0.0) * 26.0) * 0.75; light += foot;
	for (int i = 0; i < struck; i++) { float q = distance(v_p, blows[i].xyz), age = blows[i].w; light += (exp(-pow((q - age * 0.34) * 24.0, 2.0)) * 0.85 + exp(-q * q * 130.0) * 1.7 + line * exp(-q * 7.0) * 2.2 + exp(-q * 9.0) * 0.35) * exp(-age * 3.4); }
	light *= power; float milk = clamp((power - 1.0) * 0.35, 0.0, 0.7);
	if (fails > 0.0) {
		// The eighths tear off along rough lines. A straight cut between two of them looks like a hole in the picture.
		float part = floor(round * 8.0 + (noise2(vec2(high * 21.0, floor(round * 8.0 + 0.5))) - 0.5) * 0.34 + (noise2(vec2(high * 90.0, 3.0 + floor(round * 8.0 + 0.5))) - 0.5) * 0.10), order = abs(fract(part / 8.0 - first + 0.5 + 0.0625) - 0.5) * 2.0, rough = fbm2(vec2(round * 64.0, high * 9.0), 4), gone = (fails * 1.55 - order * 0.85) * 1.6 - rough * 0.55 + (1.0 - high) * 0.12;
		float on = 1.0 - smoothstep(0.0, 0.10, gone); light = light * on * (0.75 + 0.5 * step(0.4, hash21(vec2(floor(clock * 24.0), part)))) + (smoothstep(-0.055, 0.0, gone) * on * 1.5 + smoothstep(0.0, 0.05, gone) * smoothstep(0.45, 0.05, gone) * line * 2.0); milk *= on;
	}
	vec3 col = mix(sheen, vec3(1.0), clamp(light * 0.42, 0.0, 0.8)) * light; ALBEDO = paint(col, OUTPUT_IS_SRGB); ALPHA = milk;
}
