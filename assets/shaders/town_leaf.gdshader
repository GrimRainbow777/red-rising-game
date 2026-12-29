// Leaves on cards. Light falls on them as on a round crown, and the wind moves them. INSTANCE_CUSTOM: RGB color of the plant.
shader_type spatial;
render_mode cull_disabled;
#include "res://assets/shaders/town.gdshaderinc"

uniform sampler2D leaves : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
varying flat vec3 v_tint;
varying float v_inner;

void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz; float s = hash(o.xz * 0.37);
	vec3 r = VERTEX - vec3(0.0, max(VERTEX.y * 0.55, 0.4), 0.0); v_inner = clamp(length(r) / max(VERTEX.y * 0.55, 0.8), 0.0, 1.0); NORMAL = normalize(r + vec3(0.0, 0.25, 0.0));
	VERTEX.xz += 0.018 * VERTEX.y * vec2(sin(clock * 1.3 + s * 30.0 + VERTEX.y * 0.6), cos(clock * 1.1 + s * 50.0 + VERTEX.x));
	v_tint = INSTANCE_CUSTOM.rgb * mix(0.52, 0.80, s);
}

void fragment() {
	vec4 c = texture(leaves, UV); vec3 leaf = mix(c.rgb * 0.7, v_tint * (0.45 + 1.5 * luma(c.rgb)), 0.75);
	leaf = max(mix(vec3(luma(leaf)), leaf, 1.4), vec3(0.0));
	ALBEDO = leaf * mix(0.42, 1.12, v_inner); ALPHA = clamp((c.a - 0.42) / max(fwidth(c.a), 0.0001) + 0.5, 0.0, 1.0); ALPHA_SCISSOR_THRESHOLD = 0.5; ROUGHNESS = 0.75; SPECULAR = 0.08; BACKLIGHT = leaf * 0.25; RADIANCE = vec4(0.0, 0.0, 0.0, 1.0);
	if (!FRONT_FACING) NORMAL = -NORMAL;
	IRRADIANCE = vec4(around((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz) * mix(0.45, 1.0, v_inner), 1.0); EMISSION = leaf * lamp_tint * night * 0.10;
	FOG = haze((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, CAMERA_POSITION_WORLD);
}
