// The Milky Way behind everything, drawn on a square far away in front of the camera.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;

uniform sampler2D stars : source_color, repeat_enable, filter_linear;
uniform mat3 turn = mat3(1.0);
uniform vec2 span = vec2(1.0, 0.6);   // half size of the view at distance 1
uniform float light = 1.0;
varying vec2 v_at;

void vertex() { v_at = UV * 2.0 - 1.0; }

void fragment() {
	vec3 d = turn * normalize(vec3(v_at.x * span.x, -v_at.y * span.y, -1.0));
	vec2 uv = vec2(atan(d.x, d.z) / TAU + 0.5, 0.5 - asin(clamp(d.y, -1.0, 1.0)) / PI);
	ALBEDO = textureLod(stars, uv, 0.0).rgb * light;
}
