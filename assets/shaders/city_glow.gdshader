// Light that lamps and shop windows throw on the ground: added to whatever lies there, by night only.
// UV.y = 0 at the light, 1 where it ends. UV2.x = layer of the lamp (25 warm, 26 cool, 27 red), UV2.y = strength.
shader_type spatial;
render_mode blend_add, unshaded, depth_draw_never, shadows_disabled, cull_disabled, fog_disabled;

uniform float night : hint_range(0, 1) = 0.;
uniform float street : hint_range(0, 3) = 1.;
varying flat vec3 tone;

void vertex() {
	tone = (UV2.x < 25.5 ? vec3(1., .62, .30) : UV2.x < 26.5 ? vec3(.35, .72, 1.) : vec3(1., .26, .08)) * UV2.y;
	if (night < .01) VERTEX *= 0.;
}

void fragment() {
	float f = clamp(1. - UV.y, 0., 1.);
	ALBEDO = tone * f * f * .26 * night * street;
	ALPHA = 1.;
}
