// Silk of the spiderworms: webs between girders, and curtains that hang from them. UV.x across in threads, UV.y from the middle outwards for a web (UV2.x = 0) or down for a curtain (UV2.x = 1).
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://assets/shaders/town.gdshaderinc"
varying flat float v_kind; varying vec3 v_at;

void vertex() {
	v_kind = UV2.x; v_at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; float free = v_kind > 0.5 ? UV.y : sin(clamp(UV.y, 0.0, 1.0) * PI) * 0.4;
	VERTEX += NORMAL * free * 0.5 * sin(clock * 0.9 + v_at.x * 0.31 + v_at.z * 0.27 + UV.x * 0.4);
}

void fragment() {
	vec2 w = fwidth(UV * vec2(1.0, v_kind > 0.5 ? 1.0 : 9.0)); float a, blur = smoothstep(0.3, 1.0, w.x);
	if (v_kind > 0.5) { float fold = sin(UV.x * 2.1 + sin(UV.y * 3.0 + UV.x * 0.3)) * 0.5 + 0.5, thread = mix(smoothstep(0.35, 0.0, abs(fract(UV.x * 3.0) - 0.5)), 0.4, smoothstep(0.2, 0.8, w.x * 3.0)); a = 0.16 + 0.34 * fold * fold + 0.18 * thread; a *= smoothstep(1.0, 0.86, UV.y + 0.10 * hash(vec2(floor(UV.x * 1.7), 2.0))); }
	else { float ring = abs(fract(UV.y * 9.0 + 0.12 * sin(fract(UV.x) * PI)) - 0.5), ray = abs(fract(UV.x) - 0.5); a = max(smoothstep(0.42, 0.5, ring + w.y * 0.5), smoothstep(0.46, 0.5, ray + w.x * 0.5)) * 0.6 + 0.05; a = mix(a, 0.2, max(blur, smoothstep(0.3, 1.0, w.y))); }
	float rim = pow(max(1.0 - abs(dot(NORMAL, VIEW)), 0.0), 2.0); ALBEDO = vec3(0.86, 0.85, 0.80); ROUGHNESS = 0.45; SPECULAR = 0.6; ALPHA = clamp(a + rim * 0.15, 0.0, 0.92);
	IRRADIANCE = vec4(around((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz) * 1.4, 1.0); RADIANCE = vec4(0.0, 0.0, 0.0, 1.0); EMISSION = vec3(0.86, 0.85, 0.80) * lamp_tint * 0.10 * max(night, gloom);
	FOG = haze(v_at, CAMERA_POSITION_WORLD);
}
