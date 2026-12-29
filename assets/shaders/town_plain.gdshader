// One color and nothing else, in the light of the city: horses, chains and gold for the films (Props.cs).
shader_type spatial;
render_mode cull_disabled;
#include "res://assets/shaders/town.gdshaderinc"
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
const float NIGHT_LIGHT = 0.36, CAVE_LIGHT = 2.0;
#else
const float NIGHT_LIGHT = 0.24, CAVE_LIGHT = 0.62;
#endif
uniform vec3 tint : source_color = vec3(1.0); uniform float metal = 0.0; uniform float rough = 0.6; uniform float glow = 0.0;

void fragment() {
	vec3 n = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, e = (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz; ALBEDO = tint; METALLIC = metal; ROUGHNESS = rough; SPECULAR = 0.3;
	IRRADIANCE = vec4(around(n) * 1.3, 1.0); RADIANCE = vec4(min(mirror_sky(reflect(-e, n), rough), vec3(1.6)) * max(metal, 0.25), 1.0);
	EMISSION = tint * glow + mix(lamp_tint, vec3(1.0), 0.22) * (tint + 0.012) * (0.70 + 0.30 * n.y) * max(night * NIGHT_LIGHT, gloom * CAVE_LIGHT) * (1.0 - 0.65 * metal); FOG = haze((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, CAMERA_POSITION_WORLD);
}
