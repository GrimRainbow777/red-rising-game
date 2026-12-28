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
uniform vec3 air : source_color = vec3(0.4, 0.6, 1.0);
uniform float air_amount = 1.0;
uniform vec3 lamp : source_color = vec3(1.0, 0.72, 0.38);
// Who owns what, now and before the last change. a = how strongly the province is colored.
uniform vec4 owners[40] : source_color;
uniform vec4 owners_was[40] : source_color;
uniform sampler2D realm : repeat_enable, filter_linear;       // how far it is to the edge of the owner's land, 1 for 6 degrees or more
uniform sampler2D realm_was : repeat_enable, filter_linear;
uniform float turnover = 1.0;             // runs from the old owners to the new ones
uniform vec4 front = vec4(0.0, 0.0, 1.0, -1.0);   // a new color that spreads from a point: its direction, and how far it has come in radians
uniform int front_at = -1;
uniform vec4 blaze = vec4(0.0, 0.0, 1.0, 0.0);    // the light of an Iron Rain: direction and strength
uniform float dusk = 0.0;                 // darkens everything, so that an effect stands out
uniform float lift[40];                   // hover, 0 to 1
uniform float reach[40];                  // from the selected province: 1 for own land next to it, 2 for land it can attack
uniform int selected = -1;
uniform float selected_on = 0.0;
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
	float k = turnover, heat = 0.0, fire = 0.0;
	if (front.w >= 0.0 || blaze.w > 0.0) {
		float la = (0.5 - uv.y) * PI, lo = (uv.x - 0.5) * TAU; vec3 spot = vec3(cos(la) * sin(lo), sin(la), cos(la) * cos(lo));
		if (front.w >= 0.0) {
			float far = acos(clamp(dot(spot, front.xyz), -1.0, 1.0)) + (noise(uv * vec2(180.0, 90.0)) - 0.5) * 0.05;
			k = 1.0 - smoothstep(front.w - 0.012, front.w + 0.004, far);
			if (id == front_at) heat = exp(-abs(far - front.w) * 38.0);
		}
		float away = acos(clamp(dot(spot, blaze.xyz), -1.0, 1.0)); fire = blaze.w * (0.75 * exp(-away * away * 14.0) + 0.16 * exp(-away * 1.8));
	}
	vec4 own = vec4(0.0); float hot = 0.0, near = 0.0;
	if (id < 40) { own = mix(owners_was[id], owners[id], k); hot = lift[id]; near = reach[id]; }
	float on = reveal * detail, wash = own.a * on;
	float edge = f.r * 3.0;                                                              // degrees to the next province
	float inner = mix(texture(realm_was, uv).r, texture(realm, uv).r, k) * 6.0;          // degrees to the edge of the realm
	// The picture of the realm is coarse. Where the edge of the province is also the edge of the realm, the exact distance takes over.
	float outer = (1.0 - smoothstep(0.35, 0.95, inner - edge)) * (1.0 - smoothstep(2.3, 2.9, edge));
	float deep = mix(inner, edge, outer);

	// Land keeps its own look under a light tint. The color gathers in a band along the edge of the realm, on land and on water.
	float band = exp(-max(deep - 0.1, 0.0) * 0.55);
	vec3 paint = own.rgb * (0.10 + 1.05 * pow(luma(ground) + 0.001, 0.62));
	vec3 terrain = mix(ground, paint, wash * (mix(0.21, 0.23, land) + mix(0.44, 0.48, land) * band));
	vec3 col = terrain * light;
	// The band glows a little by itself, so that ownership can be read on the night side as well.
	col += own.rgb * wash * (band * 0.13 + 0.012) * mix(1.0, 0.45, day);

	// ---- sea and sky
	vec3 h = normalize(sun + look);
	float water = (1.0 - land) * detail;
	float spark = max(dot(n, h), 0.001);   // never 0, which some drivers turn into black specks
	float glint = (pow(spark, 120.0) * 0.75 + pow(spark, 16.0) * 0.17) * mix(0.05, 1.0, smoothstep(0.1, 0.9, bend));   // no hot spot on the flat map
	float grazing = 1.0 - max(dot(up, look), 0.0);
	grazing = mix(1.0, grazing, smoothstep(0.55, 1.0, bend)) * smoothstep(0.55, 1.0, bend);
	col += warm * glint * water * day * shade;
	col += air * water * 0.10 * pow(grazing, 3.0) * day;

	// ---- cities
	float night = 1.0 - smoothstep(-0.12, 0.30, facing);
	float lamps = f.a * f.a * on;
	col += lamp * lamps * (night * 3.2 + 0.22) * mix(1.0, 0.6, 1.0 - bend);

	// ---- borders, hover and selection
	float seam = 1.0 - smoothstep(0.04 + px * 0.30, 0.04 + px * 1.5, edge);
	float thin = clamp(px * 1.6, 0.05, 0.6), stripe = smoothstep(thin * 0.9, thin * 1.7, deep) * (1.0 - smoothstep(thin * 3.6, thin * 4.8, deep));
	// The ground gets darker beside the stripe, because some seas have nearly the color of a House.
	col *= 1.0 - 0.40 * wash * outer * smoothstep(thin * 0.9, thin * 1.7, deep) * (1.0 - smoothstep(thin * 4.0, thin * 9.0, deep));
	col = mix(col, own.rgb * (0.66 + 0.36 * day), stripe * wash * outer * 0.94);
	col *= 1.0 - seam * mix(0.32, mix(0.60, 0.86, own.a), outer) * on;
	// Between two provinces of one House runs a thin line in its color, with a shadow that keeps it apart from the mountains.
	float inside = wash * (1.0 - outer), nib = min(px, 0.3);
	col *= 1.0 - 0.42 * inside * (1.0 - smoothstep(nib, nib * 3.4, edge));
	col = mix(col, own.rgb * (0.50 + 0.36 * day), 0.72 * inside * (1.0 - smoothstep(nib * 0.55, nib * 1.25, edge)));
	col += (terrain * 0.30 + mix(vec3(0.030), own.rgb * 0.07, own.a)) * hot * on * (0.5 + 0.5 * day);
	float pen = min(px, 0.6);   // the distance is only known up to 3 degrees, so on a very small map the outlines get thinner
	col += mark * hot * on * 0.55 * smoothstep(pen * 0.5, pen * 1.2, edge) * (1.0 - smoothstep(pen * 2.0, pen * 3.0, edge));
	if (near > 0.0) {
		// Quiet slanted strokes along the border of land that can be reached.
		float slant = abs(fract((uv.x * 360.0 * sin(uv.y * PI) + uv.y * 180.0) * 0.55) - 0.5) * 2.0, soft = fwidth(uv.y) * 180.0 * 1.3;
		float hatch = smoothstep(0.52 - soft, 0.52 + soft, slant) * exp(-max(edge - 0.7, 0.0) * 0.9) * (1.0 - smoothstep(2.0, 2.9, edge)) * smoothstep(thin * 2.0, thin * 3.0, edge);
		col = mix(col, near > 1.5 ? vec3(1.0, 0.50, 0.26) : vec3(0.86, 0.93, 1.0), hatch * 0.80 * selected_on * on);
	}
	if (id == selected && selected_on > 0.0) {
		float beat = 0.5 + 0.5 * sin(TIME * 2.6);
		float rim = smoothstep(pen * 0.4, pen * 1.1, edge) * (1.0 - smoothstep(pen * 3.4, pen * 4.4, edge));
		col += (mark * exp(-edge * 1.5) * (0.12 + 0.20 * beat) + terrain * 0.14) * selected_on * on;
		col = mix(col, mark * 1.35, rim * selected_on * on);
	}
	// A new owner arrives, and fire falls from the sky.
	col += mix(own.rgb, vec3(1.0), 0.45) * heat * 1.5 * on;
	col *= 1.0 - dusk;
	col += (terrain * 2.4 + 0.05) * vec3(1.0, 0.42, 0.13) * fire;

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
