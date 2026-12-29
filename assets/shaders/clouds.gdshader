// A thin layer of cloud over the globe. It must never hide the provinces under it.
shader_type spatial;
render_mode unshaded, cull_back, blend_mix, depth_draw_never;
#include "res://assets/shaders/planet.gdshaderinc"
#include "res://assets/shaders/tone.gdshaderinc"
#include "res://assets/shaders/air.gdshaderinc"

uniform sampler2D clouds : repeat_enable, filter_linear_mipmap_anisotropic;
uniform float amount = 0.3;
uniform float shift = 0.0;
uniform vec3 tint : source_color = vec3(1.0);

// Soft bodies of cloud with ragged edges. From close by, noise eats into them where the picture has no more detail.
float veil(vec2 uv, float bias, float torn) {
	float soft = texture(clouds, uv, bias + 2.6).r, fine = texture(clouds, uv, bias).r;
	return smoothstep(0.12, 1.18, soft * 0.45 + fine * (0.35 + 0.75 * soft) - torn * (1.0 - fine));
}

varying vec3 v_pos;
varying vec3 v_east;

void vertex() {
	vec3 pos, up, east; place(UV, 0.006, pos, up, east);
	v_pos = pos; v_east = east; VERTEX = stretch(pos);
}

void fragment() {
	vec3 up = unit((v_pos * bend + vec3(0.0, 0.0, 1.0)) / (1.0 + 0.006 * bend)), east = unit(v_east), north = cross(up, east);
	vec2 uv = vec2(UV.x - 0.5 + centre_lon + shift, UV.y);
	float px = length(fwidth(uv)) * 2048.0, torn = 0.0;
	if (map_quality > 1.5 && px < 1.2) { vec2 q = uv * vec2(1100.0, 550.0); torn = (noise(q) * 0.5 + noise(q * 2.3 + 5.0) * 0.3 + noise(q * 5.1 + 9.0) * 0.2) * 0.30 * smoothstep(1.2, 0.5, px); }
	float c = veil(uv, 0.0, torn);
	// Compare with the cloud a little nearer to the sun: the side in the light is bright and the other one is gray.
	float facing = dot(up, sun); vec2 off = vec2(dot(sun, east) / max(sin(uv.y * PI), 0.2), -dot(sun, north) * 2.0) * 0.0011 / max(facing, 0.3);
	float body = clamp(1.0 + (c - veil(uv + off, 0.8, torn)) * 1.5, 0.42, 1.45);
	float grazing = 1.0 - max(dot(up, normalize(eye - v_pos)), 0.0);
	ALBEDO = to_screen(agx(to_light(tint) * (sunlight(facing) * (max(facing, 0.0) * 1.75 + 0.18) * body * SUNLIGHT + vec3(0.010, 0.013, 0.020))));
	ALPHA = c * amount * (0.35 + 0.65 * smoothstep(-0.10, 0.12, facing)) * (1.0 - 0.8 * pow(clamp(grazing, 0.0, 1.0), 5.0));
}
