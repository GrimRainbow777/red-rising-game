// Any planet or moon that only has to look good: the Solar System view, gas giants and moons.
shader_type spatial;
render_mode unshaded, cull_back;
#include "res://assets/shaders/planet.gdshaderinc"
#include "res://assets/shaders/tone.gdshaderinc"
#include "res://assets/shaders/air.gdshaderinc"

uniform sampler2D albedo : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D normals : hint_normal, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D ring_tex : source_color, repeat_disable, filter_linear_mipmap;
uniform sampler2D fields : repeat_enable, filter_linear;   // city lights in alpha, the sea in green
uniform float lived = 0.0;       // 1 for a world with seas and cities, once their picture is loaded
uniform float lamp_day = 0.0;    // how much of the city lights is left at noon
uniform float relief = 0.0;
uniform float gas = 0.0;         // bands of a gas giant slowly slide past each other
uniform vec4 storm = vec4(0.0);  // the great storm that turns on itself: longitude in turns and latitude in uv, and its two half widths
uniform float ice = 0.0;         // how much a frozen ground shines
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

// The picture of a gas giant, moved on by its winds for the time "t", which runs from -0.5 to 0.5.
vec3 blown(vec2 uv, float wind, float t, vec2 dx, vec2 dy) {
	uv.x += wind * t;
	if (storm.z > 0.0) {
		vec2 d = vec2(fract(uv.x - storm.x + 0.5) - 0.5, uv.y - storm.y) / storm.zw; float e = length(d), turn = 2.2 * t * smoothstep(1.15, 0.5, e);
		if (e < 1.2) uv += (vec2(d.x * cos(turn) - d.y * sin(turn), d.x * sin(turn) + d.y * cos(turn)) - d) * storm.zw;
	}
	return textureGrad(albedo, uv, dx, dy).rgb;
}

void fragment() {
	vec2 uv = vec2(UV.x - 0.5 + centre_lon, UV.y);
	vec3 up = v_pos * bend + vec3(0.0, 0.0, 1.0), east = unit(v_east);
	up /= max(length(up), 0.001);   // the bumps of small moons change the length
	vec3 north = cross(up, east);
	vec3 look = normalize(eye - v_pos);
	vec2 slope = vec2(0.0); vec3 ground;
	if (gas > 0.0) {
		// Two copies of the picture move at the speed of their band and fade into each other, so nothing ever stretches.
		float lat = UV.y * PI, wind = (sin(lat * 14.0) * 0.6 + sin(lat * 5.0)) * 0.036 * gas;
		vec2 dx = dFdx(uv), dy = dFdy(uv), at = uv * vec2(1.0, 2.2);
		// Eddies push the bands about, large ones slowly and small ones faster.
		vec2 swirl = (vec2(noise(at * 26.0 + TIME * 0.02), noise(at.yx * 24.0 - TIME * 0.017)) - 0.5) * 0.0022 + (vec2(noise(at * 90.0 + TIME * 0.05), noise(at.yx * 84.0 - TIME * 0.04)) - 0.5) * 0.0009;
		float t1 = fract(TIME * 0.012), t2 = fract(TIME * 0.012 + 0.5);
		ground = mix(blown(uv + swirl * gas, wind, t1 - 0.5, dx, dy), blown(uv + swirl * gas, wind, t2 - 0.5, dx, dy), abs(t1 * 2.0 - 1.0));
	} else ground = texture(albedo, uv).rgb;
	ground = to_light(ground);
	// The pictures of the giants are bright all over. In truth their belts are far darker than their zones.
	if (gas > 0.0) ground = pow(ground, vec3(mix(1.0, 1.45, gas))) * 0.74;
	if (relief > 0.0) slope = (texture(normals, uv).xy * 2.0 - 1.0) * relief;
	vec3 n = bend_normal(slope, east, north, up);

	float facing = dot(up, sun), day = smoothstep(-0.10, 0.22, facing);
	float shade = 1.0;
	if (ring_size.y > 0.0) {
		// Follow the light back to the plane of the rings.
		vec3 p = v_pos + vec3(0.0, 0.0, 1.0);
		float s = dot(sun, ring_up), t = -dot(p, ring_up) / (abs(s) < 0.001 ? 0.001 : s);
		float r = length(p + sun * t), x = (r - ring_size.x) / (ring_size.y - ring_size.x);
		if (t > 0.0) shade = 1.0 - textureLod(ring_tex, vec2(clamp(x, 0.0, 1.0), 0.5), 1.5).a * smoothstep(0.0, 0.01, x) * smoothstep(1.0, 0.99, x) * 0.86;
	}
	// Clouds of a gas giant are soft: light seeps a little way around the edge of the day.
	float direct = max(dot(n, sun), 0.0); direct = mix(direct, max((facing + 0.12) / 1.12, 0.0), gas * 0.6);
	vec3 white = gas > 0.0 ? mix(vec3(1.0, 0.45, 0.22), vec3(1.0), smoothstep(-0.06, 0.26, facing)) * smoothstep(-0.14, 0.05, facing) : sunlight(facing);
	vec3 lit = ground * (white * direct * shade * SUNLIGHT + (air_fine * 1.3 + air_dust + 0.012) * day + vec3(0.030, 0.037, 0.058));
	vec3 h = normalize(sun + look);
	if (lived > 0.0) {
		float water = 0.0, lamps = 0.0;
		// This picture has no smaller copies, because its distances must not be mixed. From far away one pixel holds many of its points, and a single one of them would punch islands as dark pinholes into the light on the sea. So it is the mean of sixteen.
		vec2 dx = dFdx(uv) * 0.25, dy = dFdy(uv) * 0.25; for (int i = 0; i < 16; i++) { vec4 f = textureLod(fields, uv + dx * (float(i & 3) - 1.5) + dy * (float(i >> 2) - 1.5), 0.0); water += 1.0 - smoothstep(0.49, 0.515, f.g); lamps += f.a * f.a; } water *= lived / 16.0; lamps *= lived / 16.0;
		lit += white * water * (pow(max(dot(up, h), 0.0), 90.0) * 0.55 + pow(max(dot(up, h), 0.0), 14.0) * 0.05) * SUNLIGHT;
		lit += vec3(1.0, 0.62, 0.28) * lamps * ((1.0 - smoothstep(-0.10, 0.16, facing)) * 5.0 + lamp_day);
	}
	if (ice > 0.0) lit += white * ice * pow(max(dot(n, h), 0.0), 26.0) * direct * smoothstep(0.35, 0.7, luma(ground)) * 1.4;
	float level = max(dot(up, look), 0.0);
	lit *= mix(1.0, pow(max(level, 0.02), 0.32), gas);   // the edge of a gas giant is darker, because there the eye only sees its upper haze
	lit += vec3(0.010, 0.015, 0.028) * pow(1.0 - level, 2.5);   // starlight along the edge keeps the dark side round

	vec3 left, glow = scatter(eye + vec3(0.0, 0.0, 1.0), -look, distance(eye, v_pos), sun, left);
	vec3 col = expose((lit * left + glow) * light);
	col += (agx(ground) * 0.30 + 0.10 * pow(1.0 - level, 2.0)) * hover;
	ALBEDO = to_screen(col * dim);
}
