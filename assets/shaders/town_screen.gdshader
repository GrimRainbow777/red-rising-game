// A news screen of any shape: UV is the place in the picture, (0, 0) top left. It shines a little by day and strongly at night.
shader_type spatial;
render_mode specular_disabled;
#include "res://assets/shaders/town.gdshaderinc"
#include "res://assets/shaders/town_news.gdshaderinc"

void fragment() {
	vec3 c = news_at(UV, dFdx(UV), dFdy(UV)); ALBEDO = c * 0.15; ROUGHNESS = 0.4; EMISSION = c * mix(0.95, 1.45, max(night, gloom)); RADIANCE = vec4(0.0, 0.0, 0.0, 1.0);
	FOG = haze((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, CAMERA_POSITION_WORLD);
}
