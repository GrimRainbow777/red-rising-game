// Leaves on cards. Light falls on them as on a round crown, and the wind moves them. INSTANCE_CUSTOM: RGB color of the plant.
shader_type spatial;
render_mode cull_disabled;
#include "res://assets/shaders/town.gdshaderinc"

uniform sampler2D leaves : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
varying flat vec3 v_tint;
varying float v_inner;                                       // how much of the sky it sees
varying flat float v_soft;                                   // 1 for the small sprays of a full crown, 0 for the large cards of old models

vec3 unfold(vec2 e) { vec3 n = vec3(e.x, 1.0 - abs(e.x) - abs(e.y), e.y); if (n.y < 0.0) n.xz = (1.0 - abs(n.zx)) * vec2(n.x >= 0.0 ? 1.0 : -1.0, n.z >= 0.0 ? 1.0 : -1.0); return normalize(n); }

void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz; float s = hash(o.xz * 0.37), own = 0.5; v_soft = step(0.02, UV2.y);
	vec3 r = VERTEX - vec3(0.0, max(VERTEX.y * 0.55, 0.4), 0.0); v_inner = clamp(length(r) / max(VERTEX.y * 0.55, 0.8), 0.0, 1.0); vec3 n = normalize(r + vec3(0.0, 0.25, 0.0));
	// A spray of a crown carries the slope of the crown at its place, so the many small cards take the light as one round body.
	if (v_soft > 0.5) { n = normalize(unfold(COLOR.gb * 2.0 - 1.0) + n * 0.35); v_inner = UV2.y; own = fract(UV2.y * 91.7); VERTEX += vec3(sin(clock * 2.3 + own * 40.0), 0.6 * cos(clock * 1.9 + own * 70.0), cos(clock * 2.1 + own * 55.0)) * 0.020 * gale * (0.4 + UV.y); }
	NORMAL = n;
	VERTEX.xz += vec2(0.8, 0.3) * max(gale - 1.0, 0.0) * 0.028 * VERTEX.y * (1.0 + 0.5 * sin(clock * 2.1 + o.x * 0.02 + o.z * 0.013)); VERTEX.xz += 0.018 * (0.4 + 0.6 * gale) * VERTEX.y * vec2(sin(clock * 1.3 + s * 30.0 + VERTEX.y * 0.6), cos(clock * 1.1 + s * 50.0 + VERTEX.x));
	v_tint = INSTANCE_CUSTOM.rgb * mix(0.52, 0.80, s) * mix(vec3(0.86, 0.94, 0.90), vec3(1.14, 1.05, 0.92), own);
}

void fragment() {
	vec4 c = texture(leaves, UV); vec3 leaf = mix(c.rgb * 0.7, v_tint * (0.45 + 1.5 * luma(c.rgb)), 0.75);
	leaf = max(mix(vec3(luma(leaf)), leaf, 1.12), vec3(0.0));
	leaf = mix(leaf, vec3(luma(leaf)) * vec3(0.72, 0.95, 0.84), moon * 0.72);                 // a yellow tree is no lamp at night
	leaf = mix(leaf, vec3(0.62, 0.66, 0.72), frost * 0.75 * smoothstep(0.35, 0.8, v_inner)); ALBEDO = leaf * mix(mix(0.38, 0.60, v_soft), 0.96 + 0.16 * v_soft, v_inner); ALPHA = clamp((c.a - 0.42) / max(fwidth(c.a), 0.0001) + 0.5, 0.0, 1.0); ALPHA_SCISSOR_THRESHOLD = 0.5; ROUGHNESS = 0.75; SPECULAR = 0.08; BACKLIGHT = leaf * vec3(1.05, 1.0, 0.55) * mix(0.25, 0.30 + 0.45 * v_inner, v_soft); RADIANCE = vec4(0.0, 0.0, 0.0, 1.0);
	if (!FRONT_FACING) NORMAL = -NORMAL;
	// The slope is not that of the card, so a card would throw a dotted shadow on itself. It asks for the shadow a little nearer to the sun.
	LIGHT_VERTEX = VERTEX + (VIEW_MATRIX * vec4(beam_at, 0.0)).xyz * mix(1.6, 0.75, v_soft);
	IRRADIANCE = vec4(around((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz) * mix(0.45 + 0.35 * v_soft, 1.0 + 0.45 * v_soft, v_inner), 1.0);
	// Below an open sky hardly any light of the lamps reaches the leaves.
	EMISSION = leaf * lamp_tint * (night - moon * 0.85) * 0.05;
	FOG = haze((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, CAMERA_POSITION_WORLD);
}
