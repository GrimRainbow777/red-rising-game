// Leaves. Light falls on them as on a round crown, and the wind moves them. INSTANCE_CUSTOM: RGB color of the plant.
// The sprays of a full crown (UV2.y > 0, see tuft in tools/city/kit.py) always turn to the eye, each a little askew: so a crown is soft from every side, and no card is ever seen on its edge.
shader_type spatial;
render_mode cull_disabled;
#include "res://assets/shaders/town.gdshaderinc"

uniform sampler2D leaves : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
varying flat vec3 v_tint;
varying float v_inner;                                       // how much of the sky it sees
varying float v_way;                                         // meters towards the sun until a point is out of its own crown
varying float v_top;                                         // snow lies here: 1 on top of a spray, 0 below
varying flat float v_soft;                                   // 1 for the small sprays of a full crown, 0 for the large cards of old models

vec3 unfold(vec2 e) { vec3 n = vec3(e.x, 1.0 - abs(e.x) - abs(e.y), e.y); if (n.y < 0.0) n.xz = (1.0 - abs(n.zx)) * vec2(n.x >= 0.0 ? 1.0 : -1.0, n.z >= 0.0 ? 1.0 : -1.0); return normalize(n); }

void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz; float s = hash(o.xz * 0.37), own = 0.5; v_soft = step(0.02, UV2.y); v_way = 1.6; v_top = 1.0;
	vec3 r = VERTEX - vec3(0.0, max(VERTEX.y * 0.55, 0.4), 0.0); v_inner = clamp(length(r) / max(VERTEX.y * 0.55, 0.8), 0.0, 1.0); vec3 n = normalize(r + vec3(0.0, 0.25, 0.0));
	if (v_soft > 0.5) {
		// NORMAL is the way from this corner to the middle of the spray and UV2.x how long it is. COLOR.gb is the slope of the crown there, COLOR.a a number of its own.
		vec3 mid = VERTEX + NORMAL * UV2.x; vec2 part = floor(UV * 2.0), corner = sign(UV * 2.0 - part - 0.5) * vec2(1.0, -1.0); own = COLOR.a; bool upright = part.x + part.y < 0.5, hang = UV2.y > 1.01; float see = hang ? UV2.y - 1.0 : UV2.y; n = normalize(unfold(COLOR.gb * 2.0 - 1.0) + n * 0.35);
		// The sun draws the shadows from far away, so there it has only a direction.
		vec3 to = PROJECTION_MATRIX[3][3] > 0.5 ? INV_VIEW_MATRIX[2].xyz : INV_VIEW_MATRIX[3].xyz - (MODEL_MATRIX * vec4(mid, 1.0)).xyz; to = normalize(normalize(to * mat3(MODEL_MATRIX)) + n * 0.30 + 0.45 * (fract(vec3(own * 17.3, own * 51.7, own * 91.1)) - 0.5));
		vec3 u = normalize(cross(vec3(0.013, 1.0, 0.007), to)), v = cross(to, u); float turn = (own * 13.7 - floor(own * 13.7) - 0.5) * (upright ? 0.5 : 6.28) + 0.05 * gale * sin(clock * (1.7 + own) + own * 40.0), tall = upright ? 1.526 : 1.0;
		// The boughs of a pine point away from its trunk and down.
		if (hang) { vec3 tip = vec3(n.x * 0.9, -0.75, n.z * 0.9); turn = turn * 0.7 + atan(-dot(tip, u), dot(tip, v)); }
		vec2 size = vec2(1.0, tall) * UV2.x / sqrt(1.0 + tall * tall);
		vec2 q = corner * size; q = vec2(q.x * cos(turn) - q.y * sin(turn), q.x * sin(turn) + q.y * cos(turn)); vec3 off = u * q.x + v * q.y;
		VERTEX = mid + off + vec3(sin(clock * 2.3 + own * 40.0), 0.6 * cos(clock * 1.9 + own * 70.0), cos(clock * 2.1 + own * 55.0)) * 0.012 * gale;
		// Each spray is a small cloud of its own: bright on top, dark below, round to the light.
		v_way = mix(1.0, 5.5, smoothstep(0.8, 3.0, mid.y)); float cloud = upright && !hang ? 0.35 : 1.0; v_top = off.y / UV2.x * 0.5 + 0.5; v_inner = see * (1.0 + 0.30 * cloud * off.y / UV2.x); n = normalize(n + off / UV2.x * 0.60 * cloud);
	}
	NORMAL = n;
	VERTEX.xz += vec2(0.8, 0.3) * max(gale - 1.0, 0.0) * 0.028 * VERTEX.y * (1.0 + 0.5 * sin(clock * 2.1 + o.x * 0.02 + o.z * 0.013)); VERTEX.xz += 0.018 * (0.4 + 0.6 * gale) * VERTEX.y * vec2(sin(clock * 1.3 + s * 30.0 + VERTEX.y * 0.6), cos(clock * 1.1 + s * 50.0 + VERTEX.x));
	v_tint = INSTANCE_CUSTOM.rgb * mix(0.52, 0.80, s) * mix(vec3(0.88, 0.95, 0.92), vec3(1.12, 1.04, 0.92), own);
}

void fragment() {
	// Small pictures of leaves have holes of single pixels, so they are closed a little.
	vec2 texel = max(abs(dFdx(UV)), abs(dFdy(UV))) * vec2(textureSize(leaves, 0)); vec4 c = texture(leaves, UV); float cover = c.a * (1.0 + 0.05 * max(log2(max(texel.x, texel.y)), 0.0)); vec3 leaf = mix(c.rgb * 0.7, v_tint * (0.45 + 1.5 * luma(c.rgb)), 0.75);
	leaf = max(mix(vec3(luma(leaf)), leaf, 1.12), vec3(0.0));
	leaf = mix(leaf, vec3(luma(leaf)) * vec3(0.72, 0.95, 0.84), moon * 0.72);                 // a yellow tree is no lamp at night
	leaf = mix(leaf, vec3(0.62, 0.66, 0.72), frost * 0.75 * smoothstep(0.30, 0.8, v_inner) * smoothstep(0.30, 0.62, v_top + 0.5 * (luma(c.rgb) - 0.3))); ALBEDO = leaf * mix(mix(0.38, 0.60, v_soft), 0.96 + 0.16 * v_soft, v_inner); ALPHA = clamp((cover - 0.42) / max(fwidth(cover), 0.0001) + 0.5, 0.0, 1.0); ALPHA_SCISSOR_THRESHOLD = 0.5; ROUGHNESS = 0.75; SPECULAR = 0.08; BACKLIGHT = leaf * vec3(1.05, 1.0, 0.55) * mix(0.25, 0.22 + 0.34 * v_inner, v_soft); RADIANCE = vec4(0.0, 0.0, 0.0, 1.0);
	if (!FRONT_FACING) NORMAL = -NORMAL;
	// Soft shadows are made of dots, and a crown of cards would lie in its own shadow everywhere. So it asks for the shadow outside of itself, nearer to the sun, and the slope alone makes its dark side.
	vec3 beam = (VIEW_MATRIX * vec4(beam_at, 0.0)).xyz; LIGHT_VERTEX = VERTEX + beam * v_way; BACKLIGHT *= mix(1.0, mix(0.12, 1.0, smoothstep(-0.75, 0.45, dot(NORMAL, beam))), v_soft);
	IRRADIANCE = vec4(around((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz) * mix(0.45 + 0.35 * v_soft, 1.0 + 0.45 * v_soft, v_inner) + moonlight(vec3(0.0, 1.0, 0.0)) * 0.45, 1.0);   // some of the moon trickles through, or the crown would be black from below
	// Below an open sky hardly any light of the lamps reaches the leaves.
	EMISSION = leaf * lamp_tint * (night - moon * 0.85) * 0.05;
	FOG = haze((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, CAMERA_POSITION_WORLD);
}
