// The light that lamps and shop windows throw on the ground, by night only. The kit lays it a little above the ground around a model.
// UV.y = 0 at the light and 1 where it ends. UV2.x = kind of lamp (25 warm, 26 cool, 27 red), UV2.y = strength.
shader_type spatial;
render_mode blend_add, unshaded, depth_draw_never, shadows_disabled, cull_disabled, fog_disabled;
#include "res://assets/shaders/town.gdshaderinc"
varying flat vec3 v_tone; varying float v_far;

void vertex() {
	v_tone = (UV2.x < 25.5 ? lamp_tint : UV2.x < 26.5 ? vec3(0.35, 0.72, 1.0) : vec3(1.0, 0.26, 0.08)) * UV2.y; vec3 at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; v_far = 1.0 - haze(at, CAMERA_POSITION_WORLD).a;
	if (max(night, gloom) < 0.02) VERTEX *= 0.0;
}

void fragment() { float f = clamp(1.0 - UV.y, 0.0, 1.0); f *= OUTPUT_IS_SRGB ? f * f * 1.25 : f; ALBEDO = v_tone * f * 0.26 * max(night, gloom) * v_far; }
