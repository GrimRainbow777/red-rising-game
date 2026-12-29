// Leaves on cards. Light falls on them as on a round crown, and the wind moves them.
// INSTANCE_CUSTOM rgb = tint (0,0,0 = none), for autumn, red lichen or blue gardens.
shader_type spatial;
render_mode cull_disabled, depth_prepass_alpha;
#include "city.gdshaderinc"

uniform sampler2D leaves : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform float wind = 1.;
varying flat vec3 tint;
varying float inner;

void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz;
	float s = hash3(floor(o * 5.) * .17);
	vec3 r = VERTEX - vec3(0., max(VERTEX.y * .55, .4), 0.);
	inner = clamp(length(r) / max(VERTEX.y * .55, .8), 0., 1.);
	NORMAL = normalize(r + vec3(0., .25, 0.));
	float k = wind * .035 * VERTEX.y;
	VERTEX.xz += k * vec2(sin(TIME * 1.3 + s * 30. + VERTEX.y * .6), cos(TIME * 1.1 + s * 50. + VERTEX.x)) * .5;
	tint = (INSTANCE_CUSTOM.r + INSTANCE_CUSTOM.g + INSTANCE_CUSTOM.b > 0. ? INSTANCE_CUSTOM.rgb : vec3(1.)) * mix(vec3(.80, .90, .82), vec3(1.12, 1.05, .85), s);
}

void fragment() {
	vec4 c = texture(leaves, UV);
	vec3 leaf = mix(vec3(dot(c.rgb, vec3(.3, .6, .1))), c.rgb, .78);
	ALBEDO = leaf * tint * mix(.42, .95, inner);
	ALPHA = clamp((c.a - .42) / max(fwidth(c.a), .0001) + .5, 0., 1.);
	ALPHA_SCISSOR_THRESHOLD = .5;
	NORMAL = normalize(FRONT_FACING ? NORMAL : -NORMAL);      // the engine turns the back sides, but a crown has none
	ROUGHNESS = .75;
	SPECULAR = .25;
	BACKLIGHT = c.rgb * tint * .22;
}
