// The real houses of a city that is attacked, seen from outside its shield in the last light. They are the models of the city view, one hundredth of their size.
// UV is the place on a surface, UV2.x its number, COLOR as in town_wall.gdshaderinc: R shade in corners, A part in the color of the owner. INSTANCE_CUSTOM is the tint of the house and a random number, plus 1 for trees.
shader_type spatial;
render_mode unshaded, cull_back, shadows_disabled;
#include "res://assets/shaders/paint.gdshaderinc"
#include "res://assets/shaders/war_noise.gdshaderinc"

uniform sampler2DArray sheet : source_color, repeat_enable, filter_linear_mipmap_anisotropic; uniform sampler2DArray sheet_data : repeat_enable, filter_linear_mipmap_anisotropic;
uniform vec3 owner : source_color = vec3(0.9, 0.7, 0.2); uniform vec3 lamp : source_color = vec3(1.0, 0.68, 0.36); uniform vec3 stone : source_color = vec3(0.6);
uniform vec3 sun = vec3(0.0, 0.3, 1.0); uniform vec3 eye = vec3(0.0); uniform vec3 horizon = vec3(0.42, 0.34, 0.30); uniform float haze = 0.010; uniform vec3 shield = vec3(0.4, 0.7, 1.0); uniform float shine = 1.0; uniform float burn = 0.0; uniform float lit = 1.0; uniform float clock = 0.0; uniform bool plain = false;
const float windows[32] = float[32](0., 0., 0., 2.02, 8.04, 4.04, 4.04, 4.04, 0., 0., 0., 4.04, 4.04, 0., 0., 3.01, 0., 0., 0., 0., 0., 0., 0., 0., 0., 0., 0., 0., 0., 0., 4.04, 0.);
varying vec4 v_own; varying vec3 v_p; varying vec3 v_n; varying flat float v_layer;

float hash(vec2 p) { p = fract(p * vec2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return fract((p.x + p.y) * p.x); }
void vertex() { v_own = plain ? vec4(stone, 0.5) : INSTANCE_CUSTOM; v_layer = UV2.x; v_p = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; v_n = normalize(mat3(MODEL_MATRIX) * NORMAL + vec3(0.0, 1e-5, 0.0)); }

void fragment() {
	int layer = int(v_layer + 0.5); vec4 c = texture(sheet, vec3(UV, float(layer))); float glass = texture(sheet_data, vec3(UV, float(layer))).a, seed = fract(v_own.a); vec3 n = normalize(v_n); bool sign_ = layer >= 24 && layer <= 27 || layer >= 30;
	float grey = dot(c.rgb, vec3(0.3, 0.6, 0.1)); vec3 base = mix(mix(c.rgb, vec3(grey), 0.4) * v_own.rgb * 1.7, owner * (0.35 + 0.8 * grey), COLOR.a) * mix(1.0, COLOR.r, 0.8);
	// Trees: bunches of leaves that catch the light one by one. They are smoothed away where they would be smaller than a point of the picture.
	if (v_own.a > 0.995) {
		vec3 q = v_p * 75.0; float near = smoothstep(1.2, 0.3, length(fwidth(q))); if (near > 0.0) { float a = noise3(q), b = noise3(q * 2.7 + 5.0); n = normalize(n + (vec3(a, b, noise3(q + 17.0)) - 0.5) * 1.5 * near); base *= mix(1.0, 0.45 + 0.75 * a + 0.35 * b, near); }
	}
	// The low sun from one side, the burning sky above, and the shield all around.
	float d = max(dot(n, sun), 0.0), away = length(v_p - eye), deep = smoothstep(0.0, 1.1, v_p.y); vec3 col = base * (vec3(1.0, 0.74, 0.50) * d * 1.9 * (0.35 + 0.65 * deep) + mix(horizon, vec3(0.45, 0.58, 0.85), 0.45) * (0.62 + 0.45 * n.y) * (0.55 + 0.45 * deep) + shield * shine * (0.10 + 0.16 * max(n.y, 0.0)) + vec3(1.0, 0.42, 0.14) * burn * 0.16);
	vec3 r = reflect(normalize(v_p - eye), n); col += glass * (1.0 - float(sign_)) * mix(horizon, vec3(1.0, 0.62, 0.34), pow(max(dot(r, sun), 0.0), 6.0)) * 0.30;
	float w = windows[layer]; if (w > 0.0) { vec2 grid = vec2(floor(w), round(fract(w) * 100.0)), cell = floor(UV * grid), span = fwidth(UV * grid); float blur = smoothstep(0.4, 1.3, max(span.x, span.y)), on = mix(step(0.56, hash(cell + floor(seed * 91.0))), 0.40 * (0.6 + 0.8 * hash(floor(cell / 3.0) + seed * 37.0)), blur); col += lamp * on * glass * lit * 1.25; }
	if (sign_) col = c.rgb * lit * 1.5; col += lamp * exp(-max(v_p.y, 0.0) * 9.0) * 0.55 * lit * base;
	col = mix(col, horizon * 0.80 + vec3(1.0, 0.40, 0.14) * burn * 0.10, 1.0 - exp(-max(away - 4.0, 0.0) * haze)); ALBEDO = paint(1.0 - exp(-col * 1.25), OUTPUT_IS_SRGB);
}
