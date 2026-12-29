// Clear glass of domes and vaults, and still water in basins. UV2.y = 0 glass, 2 water.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://assets/shaders/town.gdshaderinc"
uniform float vault = 0.0;                                   // 1 for the great vaults, which nearly vanish
// Whoever looks straight at a surface gets a hair more than 1 from dot. Without a limit pow makes a black pixel of that, and the glow a white ball around it.
varying flat float v_kind; varying vec3 v_at;

void vertex() { v_kind = UV2.y; v_at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

void fragment() {
	vec3 view = (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz, n = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz; if (!FRONT_FACING) n = -n; ALBEDO = vec3(0.0); SPECULAR = 0.0; ROUGHNESS = 1.0; RADIANCE = vec4(0.0, 0.0, 0.0, 1.0);
	if (v_kind > 1.0) {
		vec2 p = v_at.xz; float t = clock; n = normalize(n + vec3(sin(p.x * 2.1 + t * 1.1) + sin(p.y * 2.7 - t * 0.9 + p.x), 0.0, sin(p.y * 1.9 + t * 1.3) + sin(p.x * 3.1 + p.y + t * 0.7)) * 0.03);
		float f = pow(1.0 - clamp(dot(n, view), 0.0, 1.0), 5.0) * 0.95 + 0.05; EMISSION = mix(vec3(0.03, 0.14, 0.17) * (0.3 + luma(sky_low)) + lamp_tint * night * 0.10, mirror_sky(reflect(-view, n), 0.02), f); ALPHA = 0.94;
	} else if (vault > 0.5) {
		// A vault is nearly nothing where one looks straight through it. Its thin ribs and its rim show that it is there.
		float f = pow(max(1.0 - abs(dot(n, view)), 0.0), 3.5), away = length(v_at - CAMERA_POSITION_WORLD); vec2 w = fwidth(UV), at = abs(fract(UV - 0.5) - 0.5); float rib = max(smoothstep(w.x * 1.2 + 0.008, w.x * 0.2, at.x), smoothstep(w.y * 1.2 + 0.012, w.y * 0.2, at.y)) * (1.0 - smoothstep(0.25, 0.7, max(w.x, w.y)));
		vec3 light = around(n) * 0.5 + sun_tint * sun_power * 0.35 + lamp_tint * night * 0.12; float a = 0.015 + 0.30 * f; EMISSION = mix(mirror_sky(reflect(-view, n), 0.02) * 0.8 + vec3(0.10, 0.14, 0.18) * (0.4 + sun_power), light, rib); ALPHA = mix(a, 0.24, rib);
	} else {
		float f = pow(max(1.0 - abs(dot(n, view)), 0.0), 3.0); vec2 g = UV * 4.0, w = fwidth(g), l = smoothstep(w * 1.5 + 0.03, vec2(0.0), abs(fract(g - 0.5) - 0.5)); float bar = max(l.x, l.y) * (1.0 - smoothstep(0.3, 0.9, max(w.x, w.y)));
		EMISSION = mix(mirror_sky(reflect(-view, n), 0.02) * 0.8 + lamp_tint * night * 0.10, sky_low * 0.25, bar); ALPHA = clamp(mix(0.16 + 0.6 * f, 0.85, bar), 0.0, 1.0);
	}
}
