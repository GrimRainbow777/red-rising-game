// Clear glass of domes and vaults, and still water. UV2.y = 0 glass, 2 water.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, shadows_disabled;

uniform float night : hint_range(0, 1) = 0.;
uniform vec3 tint : source_color = vec3(.62, .78, .84);
uniform vec3 water : source_color = vec3(.05, .20, .24);
varying flat float kind;
varying vec3 world;

void vertex() { kind = UV2.y; world = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz; }

void fragment() {
	float edge = pow(1. - clamp(dot(NORMAL, VIEW), 0., 1.), 3.);
	METALLIC = 0.;
	SPECULAR = .6;
	if (kind > 1.) {
		vec2 p = world.xz;
		float a = sin(p.x * 2.1 + TIME * 1.1) + sin(p.y * 2.7 - TIME * .9 + p.x), b = sin(p.y * 1.9 + TIME * 1.3) + sin(p.x * 3.1 + p.y + TIME * .7);
		NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(a, 0., b, 0.)).xyz * .035);
		ALBEDO = water; ROUGHNESS = .06; ALPHA = .94;
		EMISSION = water * .6 * night;
	} else {
		vec2 g = UV * vec2(4., 4.), w = fwidth(g);
		vec2 l = smoothstep(w * 1.5 + .03, vec2(0.), abs(fract(g - .5) - .5));
		float bar = max(l.x, l.y) * (1. - smoothstep(.3, .9, max(w.x, w.y)));
		ALBEDO = mix(tint * .55, vec3(.34, .36, .38), bar);
		ROUGHNESS = mix(.05, .4, bar);
		ALPHA = clamp(mix(.12 + .55 * edge, .85, bar * .8), 0., 1.);
	}
}
