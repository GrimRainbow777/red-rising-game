// Any planet or moon that only has to look good: the Solar System view, gas giants and moons.
shader_type spatial;
render_mode unshaded, cull_back;
#include "planet.gdshaderinc"

uniform sampler2D albedo : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D normals : hint_normal, repeat_enable, filter_linear_mipmap;
uniform sampler2D ring_tex : source_color, repeat_disable, filter_linear_mipmap;
uniform float relief = 0.0;
uniform vec3 air : source_color = vec3(0.4, 0.6, 1.0);
uniform float air_amount = 1.0;
uniform float gas = 0.0;         // bands of a gas giant slowly slide past each other
uniform float light = 1.0;
uniform float dim = 1.0;         // below 1 for worlds that are not part of the match
uniform float hover = 0.0;
uniform float lump = 0.0;
uniform vec3 ring_up = vec3(0.0, 1.0, 0.0);
uniform vec2 ring_size = vec2(0.0);   // inner and outer radius, or 0 without rings

varying vec3 v_pos;
varying vec3 v_east;

void vertex() {
	// Small moons are not round. The bumps are tied to the ground, so they turn with it.
	vec3 q = vec3(cos((UV.x - 0.5 + centre_lon) * TAU), sin((UV.x - 0.5 + centre_lon) * TAU), UV.y * PI);
	float round_off = lump * sin(q.z) * (0.10 * q.x * q.x - 0.07 * q.y * q.x + 0.05 * sin(q.z * 3.0 + q.y * 2.0) - 0.06);
	vec3 pos, up, east; place(UV, round_off, pos, up, east);
	v_pos = pos; v_east = east; VERTEX = pos;
}

void fragment() {
	vec2 uv = vec2(UV.x - 0.5 + centre_lon, UV.y);
	vec3 up = v_pos * bend + vec3(0.0, 0.0, 1.0), east = unit(v_east);
	up /= max(length(up), 0.001);   // the bumps of small moons change the length
	vec3 north = cross(up, east);
	vec3 look = normalize(eye - v_pos);
	vec3 ground;
	if (gas > 0.0) {
		// Two copies of the picture move at the speed of their band and fade into each other, so nothing ever stretches.
		float lat = UV.y * PI, wind = (sin(lat * 14.0) * 0.6 + sin(lat * 5.0)) * 0.0045 * gas;
		float t1 = fract(TIME * 0.02), t2 = fract(TIME * 0.02 + 0.5);
		vec2 swirl = vec2(noise(uv * vec2(60.0, 40.0)) - 0.5, noise(uv.yx * vec2(50.0, 70.0)) - 0.5) * 0.0012 * gas;
		vec3 a = textureGrad(albedo, uv + swirl + vec2(wind * (t1 - 0.5) * 8.0, 0.0), dFdx(uv), dFdy(uv)).rgb;
		vec3 b = textureGrad(albedo, uv + swirl + vec2(wind * (t2 - 0.5) * 8.0, 0.0), dFdx(uv), dFdy(uv)).rgb;
		ground = mix(a, b, abs(t1 * 2.0 - 1.0));
	} else ground = texture(albedo, uv).rgb;

	vec3 n = up;
	if (relief > 0.0) n = bend_normal((texture(normals, uv).xy * 2.0 - 1.0) * relief, east, north, up);

	float facing = dot(up, sun);
	float day = smoothstep(-0.14, 0.32, facing);
	vec3 warm = mix(vec3(1.0, 0.58, 0.36), vec3(1.0, 0.98, 0.94), smoothstep(-0.05, 0.4, facing));
	float shade = 1.0;
	if (ring_size.y > 0.0) {
		// Follow the light back to the plane of the rings.
		vec3 p = v_pos + vec3(0.0, 0.0, 1.0);
		float s = dot(sun, ring_up), t = -dot(p, ring_up) / (abs(s) < 0.001 ? 0.001 : s);
		float r = length(p + sun * t);
		if (t > 0.0 && r > ring_size.x && r < ring_size.y) shade = 1.0 - textureLod(ring_tex, vec2((r - ring_size.x) / (ring_size.y - ring_size.x), 0.5), 2.0).a * 0.72;
	}
	vec3 col = ground * (warm * (max(dot(n, sun), 0.0) * 1.5 * shade + 0.12) * day + vec3(0.022, 0.030, 0.052) + air * 0.02) * light;

	float grazing = 1.0 - max(dot(up, look), 0.0);
	float lit = smoothstep(-0.30, 0.45, facing);
	float haze = pow(grazing, 3.2) * air_amount;
	col *= mix(1.0, 1.0 - 0.55 * pow(grazing, 2.5), gas);
	col = mix(col, air * (0.95 * lit + 0.02), clamp(haze * 0.8, 0.0, 0.9) * (0.2 + 0.8 * lit));
	col += air * pow(grazing, 1.8) * 0.09 * lit * air_amount;
	col += (ground * 0.35 + air * 0.25 * pow(grazing, 2.0)) * hover;
	ALBEDO = film(col) * dim;
}
