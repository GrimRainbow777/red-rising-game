// Rings of Saturn, with the shadow of the planet on them.
shader_type spatial;
render_mode unshaded, cull_disabled, blend_mix, depth_draw_never;

uniform sampler2D ring_tex : source_color, repeat_disable, filter_linear_mipmap_anisotropic;
uniform vec2 ring_size = vec2(1.24, 2.27);
uniform vec3 sun = vec3(-0.52, 0.5, 0.69);   // in the space of the rings
uniform float light = 1.0;
uniform float dim = 1.0;
varying vec3 v_at;

void vertex() { v_at = VERTEX; }

void fragment() {
	float r = length(v_at.xz);
	float x = (r - ring_size.x) / (ring_size.y - ring_size.x);
	if (x < 0.0 || x > 1.0) discard;
	vec4 c = texture(ring_tex, vec2(x, 0.5));
	// The planet has radius 1. How far does the ray to the sun pass from its centre?
	float along = dot(v_at, sun);
	float miss = length(v_at - sun * along);
	float shadow = along < 0.0 ? smoothstep(0.96, 1.05, miss) : 1.0;
	float glare = 1.0 + 0.35 * pow(max(dot(normalize(v_at), normalize(vec3(sun.x, 0.0, sun.z))), 0.0), 3.0);
	vec3 col = c.rgb * (0.05 + 1.08 * shadow * glare) * light;
	ALBEDO = col / pow(1.0 + col * col * col, vec3(0.3333)) * dim;
	ALPHA = c.a;
}
