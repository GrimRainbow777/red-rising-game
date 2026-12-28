// Clear glass of domes and vaults, and still water in basins. UV2.y = 0 glass, 2 water.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://assets/shaders/town.gdshaderinc"
uniform float vault = 0.0;                                   // 1 for the great vaults, which nearly vanish
varying flat float v_kind; varying vec3 v_at;

void vertex() { v_kind = UV2.y; v_at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

void fragment() {
	vec3 view = (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz, n = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz; if (!FRONT_FACING) n = -n; ALBEDO = vec3(0.0); SPECULAR = 0.0; ROUGHNESS = 1.0; RADIANCE = vec4(0.0, 0.0, 0.0, 1.0);
	if (v_kind > 1.0) {
		vec2 p = v_at.xz; float t = clock; n = normalize(n + vec3(sin(p.x * 2.1 + t * 1.1) + sin(p.y * 2.7 - t * 0.9 + p.x), 0.0, sin(p.y * 1.9 + t * 1.3) + sin(p.x * 3.1 + p.y + t * 0.7)) * 0.03);
		float f = pow(1.0 - max(dot(n, view), 0.0), 5.0) * 0.95 + 0.05; EMISSION = mix(vec3(0.03, 0.14, 0.17) * (0.3 + luma(sky_low)) + lamp_tint * night * 0.10, mirror_sky(reflect(-view, n), 0.02), f); ALPHA = 0.94;
	} else {
		float f = pow(1.0 - abs(dot(n, view)), 3.0); vec2 g = UV * 4.0, w = fwidth(g), l = smoothstep(w * 1.5 + 0.03, vec2(0.0), abs(fract(g - 0.5) - 0.5)); float bar = max(l.x, l.y) * (1.0 - smoothstep(0.3, 0.9, max(w.x, w.y))) * (1.0 - vault);
		EMISSION = mix(mirror_sky(reflect(-view, n), 0.02) * mix(0.8, 0.5, vault) + lamp_tint * night * 0.10 * (1.0 - vault), sky_low * 0.25, bar); ALPHA = mix(clamp(mix(0.16 + 0.6 * f, 0.85, bar), 0.0, 1.0), 0.02 + 0.26 * f, vault);
	}
}
