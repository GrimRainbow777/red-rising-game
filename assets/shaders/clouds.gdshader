// A thin layer of cloud over the globe. It must never hide the provinces under it.
shader_type spatial;
render_mode unshaded, cull_back, blend_mix, depth_draw_never;
#include "planet.gdshaderinc"

uniform sampler2D clouds : repeat_enable, filter_linear_mipmap;
uniform float amount = 0.3;
uniform float shift = 0.0;
uniform vec3 tint : source_color = vec3(1.0);

// Soft bodies of cloud, with the fine threads of the picture only at work inside them.
float veil(vec2 uv) {
	float soft = texture(clouds, uv, 3.2).r * 0.65 + texture(clouds, uv, 4.6).r * 0.35, fine = texture(clouds, uv, 0.6).r;
	return smoothstep(0.04, 0.92, soft * (0.62 + 1.25 * fine));
}

varying vec3 v_pos;
varying vec3 v_east;

void vertex() {
	vec3 pos, up, east; place(UV, 0.007, pos, up, east);
	v_pos = pos; v_east = east; VERTEX = stretch(pos);
}

void fragment() {
	vec3 up = unit((v_pos * bend + vec3(0.0, 0.0, 1.0)) / (1.0 + 0.007 * bend)), east = unit(v_east), north = cross(up, east);
	vec2 uv = vec2(UV.x - 0.5 + centre_lon + shift, UV.y);
	float c = veil(uv);
	// Compare with the cloud a little nearer to the sun for some body.
	vec2 off = vec2(dot(sun, east), -dot(sun, north) * 2.0) * 0.0016;
	float relief = clamp(1.0 + (c - veil(uv + off)) * 1.6, 0.62, 1.3);
	float facing = dot(up, sun);
	float day = smoothstep(-0.14, 0.32, facing);
	vec3 warm = mix(vec3(1.0, 0.5, 0.3), tint, smoothstep(-0.05, 0.4, facing));
	float grazing = 1.0 - max(dot(up, normalize(eye - v_pos)), 0.0);
	ALBEDO = warm * (relief * day + 0.025);
	ALPHA = c * amount * (0.15 + 0.85 * day) * (1.0 - 0.6 * pow(grazing, 4.0));
}
