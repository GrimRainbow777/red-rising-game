// The surface of the world being played on: terrain, sea, city lights, and who owns what.
shader_type spatial;
render_mode unshaded, cull_back;
#include "planet.gdshaderinc"

uniform sampler2D albedo_small : source_color, repeat_enable, filter_linear_mipmap;
uniform sampler2D albedo_big : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D normal_big : hint_normal, repeat_enable, filter_linear_mipmap;
uniform sampler2D ids : repeat_enable, filter_nearest;
uniform sampler2D fields : repeat_enable, filter_linear;
uniform sampler2D clouds : repeat_enable, filter_linear_mipmap;

uniform float detail = 0.0;      // 0 while only the small picture is loaded
uniform float reveal = 1.0;      // fades the political map in
uniform float cloud_amount = 0.0;
uniform float cloud_shift = 0.0;
uniform float relief = 1.0;
uniform float gloss = 1.0;
uniform vec3 air : source_color = vec3(0.4, 0.6, 1.0);
uniform float air_amount = 1.0;
uniform vec3 lamp : source_color = vec3(1.0, 0.72, 0.38);
uniform vec4 owners[40] : source_color;   // a = how strongly the province is colored
uniform float lift[40];                   // hover, 0 to 1
uniform int selected = -1;
uniform float selected_on = 0.0;
uniform vec2 selected_seed;               // uv of the selected province
uniform vec3 mark : source_color = vec3(1.0, 0.95, 0.8);

varying vec3 v_pos;
varying vec3 v_east;

void vertex() {
	vec3 pos, up, east; place(UV, 0.0, pos, up, east);
	v_pos = pos; v_east = east; VERTEX = stretch(pos);
}

void fragment() {
	// The flat map leaves out the stretched land around the poles. The same number is in MapGeo.cs.
	float trim = mix(80.0, 90.5, smoothstep(0.0, 0.5, bend)) / 180.0;
	if (abs(UV.y - 0.5) > trim) discard;
	vec2 uv = vec2(UV.x - 0.5 + centre_lon, UV.y);
	vec3 up = unit(v_pos * bend + vec3(0.0, 0.0, 1.0)), east = unit(v_east), north = cross(up, east);
	vec3 look = normalize(eye - v_pos);

	vec3 ground = mix(texture(albedo_small, uv).rgb, texture(albedo_big, uv).rgb, detail);
	vec4 f = texture(fields, uv);
	float land = mix(1.0, smoothstep(0.485, 0.525, f.g), detail);
	vec2 slope = (texture(normal_big, uv).xy * 2.0 - 1.0) * relief * detail;

	// Small waves, so that the sun glitters instead of leaving one white spot. They fade out before they get smaller than a pixel.
	float px = max(length(fwidth(uv) * vec2(360.0 * mix(1.0, sin(uv.y * PI), bend), 180.0)) * 0.7, 0.02);   // degrees in one pixel
	if (land < 1.0) {
		vec2 at = uv * vec2(360.0, 180.0), wave = vec2(0.0);
		float bow = noise(at * 1.3 + TIME * 0.05) * 11.0, turn = 0.4, size = 7.0;
		for (int i = 0; i < 4; i++) {
			vec2 way = vec2(cos(turn), sin(turn));
			wave += way * cos(dot(way, at) * size + bow + TIME * (0.7 + 0.2 * float(i))) * smoothstep(3.0, 0.8, size * px);
			turn += 1.9; size *= 1.55; bow *= 1.3;
		}
		float patchy = noise(at * 0.35 + vec2(TIME * 0.02, 3.0));
		slope += (wave * 0.015 * (0.2 + 1.3 * patchy) + (vec2(noise(at * 0.5), noise(at.yx * 0.5 + 7.0)) - 0.5) * 0.05) * (1.0 - land) * detail;
	}
	vec3 n = bend_normal(slope, east, north, up);

	// ---- light
	float facing = dot(up, sun);
	float day = smoothstep(-0.16, 0.34, facing);
	float direct = max(dot(n, sun), 0.0);
	vec3 warm = mix(vec3(1.0, 0.55, 0.32), vec3(1.0, 0.98, 0.94), smoothstep(-0.05, 0.4, facing));
	float shade = 1.0;
	if (cloud_amount > 0.0) {
		vec2 off = vec2(dot(sun, east), -dot(sun, north) * 2.0) * 0.0035;
		shade = 1.0 - smoothstep(0.04, 0.92, texture(clouds, uv + off + vec2(cloud_shift, 0.0), 2.6).r * 1.2) * cloud_amount * 0.55;
	}
	vec3 light = warm * (direct * 1.42 * shade + 0.20) * day + mix(vec3(0.075, 0.095, 0.150), vec3(0.11, 0.12, 0.15), 1.0 - bend) + air * 0.03;

	// ---- who owns it
	int id = int(texture(ids, uv).r * 255.0 + 0.5);
	vec4 own = vec4(0.0); float hot = 0.0;
	if (id < 40) { own = owners[id]; hot = lift[id]; }
	float on = reveal * detail;
	float edge = f.r * 3.0;                                              // degrees to the next province
	float shore = mix(9.0, max(f.g - 0.502, 0.0) * 6.05, step(f.g, 0.995));   // degrees to the sea
	float rim = min(edge, shore + 0.25);
	float wash = own.a * on;
	vec3 paint = own.rgb * own.rgb * 0.35 + own.rgb * 0.65; paint *= 0.07 + 1.12 * pow(luma(ground) + 0.001, 0.70);
	float band = exp(-max(rim - 0.12, 0.0) * 0.85);
	vec3 terrain = mix(ground, paint, wash * land * (0.52 + 0.40 * band));
	terrain = mix(terrain, terrain * mix(vec3(1.0), own.rgb * 1.6, 0.35), wash * (1.0 - land) * exp(-edge * 0.9));

	vec3 col = terrain * light;
	// The band glows a little by itself, so that ownership can be read on the night side as well.
	col += own.rgb * wash * land * (band * 0.24 + 0.030) * mix(1.0, 0.62, day);

	// ---- sea and sky
	vec3 h = normalize(sun + look);
	float water = (1.0 - land) * gloss * detail;
	float spark = max(dot(n, h), 0.001);   // never 0, which some drivers turn into black specks
	float glint = (pow(spark, 120.0) * 0.75 + pow(spark, 16.0) * 0.17) * mix(0.05, 1.0, smoothstep(0.1, 0.9, bend));   // no hot spot on the flat map
	float grazing = 1.0 - max(dot(up, look), 0.0);
	grazing = mix(1.0, grazing, smoothstep(0.55, 1.0, bend)) * smoothstep(0.55, 1.0, bend);
	col += warm * glint * water * day * shade;
	col += air * water * 0.10 * pow(grazing, 3.0) * day;

	// ---- cities
	float night = 1.0 - smoothstep(-0.12, 0.30, facing);
	float lamps = f.a * f.a * on;
	col += lamp * lamps * (night * 2.6 + 0.30) * mix(1.0, 0.6, 1.0 - bend);

	// ---- borders, hover and selection
	float line = 1.0 - smoothstep(0.05 + px * 0.35, 0.05 + px * 1.6, edge);
	col *= 1.0 - line * mix(0.42, 0.78, land) * on;
	col += (terrain * 0.26 + own.rgb * 0.05 + 0.012) * hot * on * (0.5 + 0.5 * day);
	if (id == selected && selected_on > 0.0) {
		vec2 d = vec2(fract(uv.x - selected_seed.x + 0.5) - 0.5, uv.y - selected_seed.y) * vec2(2.0, 1.0);
		float run = 0.5 + 0.5 * sin(atan(d.y, d.x) * 3.0 - TIME * 1.8);
		float inside = 1.0 - smoothstep(px * 2.2 + 0.10, px * 3.6 + 0.16, edge);
		float halo = exp(-edge * 1.5);
		col = mix(col, mark * (0.75 + 0.6 * run), inside * selected_on * on);
		col += mark * halo * (0.10 + 0.16 * run) * selected_on * on;
		col += terrain * 0.10 * selected_on * on;
	}

	// ---- air, thickest at the edge of the disc
	float haze = pow(grazing, 3.2) * air_amount;
	float lit = smoothstep(-0.30, 0.45, facing);
	col = mix(col, air * (0.95 * lit + 0.05), clamp(haze * 0.85, 0.0, 0.9) * (0.35 + 0.65 * lit));
	col += air * pow(grazing, 1.6) * 0.10 * lit * air_amount;

	// Darker towards the frame of the flat map.
	vec2 rim_at = min(vec2(UV.x, trim - abs(UV.y - 0.5)), vec2(1.0 - UV.x, 1.0)) * vec2(2.0, 1.0);
	col *= mix(0.55 + 0.45 * smoothstep(0.0, 0.05, min(rim_at.x, rim_at.y)), 1.0, smoothstep(0.0, 0.3, bend));

	ALBEDO = film(col * mix(1.12, 1.0, bend));
}
