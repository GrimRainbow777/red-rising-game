// The Milky Way behind everything, drawn on a square far away in front of the camera, with thousands of faint stars that are always one pixel small.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "res://assets/shaders/tone.gdshaderinc"

uniform sampler2D stars : source_color, repeat_enable, filter_linear;   // clouds of light without single stars, much brighter than they are shown
uniform mat3 turn = mat3(1.0);
uniform vec2 span = vec2(1.0, 0.6);   // half size of the view at distance 1
uniform float grain = 0.002;          // one pixel, in halves of the screen height
uniform float light = 1.0;
global uniform float map_quality;
varying vec2 v_at;

void vertex() { v_at = UV * 2.0 - 1.0; }

vec4 hash4(vec3 p) { vec4 q = fract(vec4(p.xyzx) * vec4(0.1031, 0.1030, 0.0973, 0.1099)); q += dot(q, q.wzxy + 33.33); return fract((q.xxyz + q.yzzw) * q.zywx); }

// One star, or none, in every cell of a net over the six sides of a cube.
vec3 dust(vec3 d, float cells, float often, float px) {
	vec3 a = abs(d); vec2 p; float side;
	if (a.x > a.y && a.x > a.z) { p = d.yz / a.x; side = d.x > 0.0 ? 1.0 : 2.0; } else if (a.y > a.z) { p = d.xz / a.y; side = d.y > 0.0 ? 3.0 : 4.0; } else { p = d.xy / a.z; side = d.z > 0.0 ? 5.0 : 6.0; }
	p *= cells; vec4 h = hash4(vec3(floor(p), side * 17.0 + cells)); if (h.x > often) return vec3(0.0);
	float far = length(fract(p) - 0.2 - 0.6 * h.yz) / cells / px, much = pow(h.w, 20.0);
	return mix(vec3(1.0, 0.80, 0.62), vec3(0.72, 0.84, 1.0), fract(h.w * 37.0)) * (0.022 + 0.85 * much) * exp(-far * far * 1.8);
}

void fragment() {
	vec3 way = vec3(v_at.x * span.x, -v_at.y * span.y, -1.0), d = turn * normalize(way);
	vec2 uv = vec2(atan(d.x, d.z) / TAU + 0.5, 0.5 - asin(clamp(d.y, -1.0, 1.0)) / PI);
	vec3 haze = to_light(textureLod(stars, uv, 0.0).rgb); float dense = clamp(dot(haze, vec3(0.33)) * 3.0, 0.0, 1.0);
	vec3 col = haze * haze * 0.070 + haze * 0.034;
	float px = grain * span.y / length(way);
	col += dust(d, 58.0, 0.34 + 0.4 * dense, px);
	if (map_quality > 0.5) col += dust(d, 135.0, 0.10 + 0.9 * dense, px) * 0.60;
	if (map_quality > 1.5) col += (dust(d, 260.0, dense, px) * 0.60 + dust(d, 430.0, dense * 1.2, px) * 0.50) * (0.4 + dense);
	ALBEDO = to_screen(col * light);
}
