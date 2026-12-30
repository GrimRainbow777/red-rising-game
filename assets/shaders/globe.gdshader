// The surface of the world being played on: terrain, sea, city lights, and who owns what.
shader_type spatial;
render_mode unshaded, cull_back;
#include "res://assets/shaders/planet.gdshaderinc"
#include "res://assets/shaders/tone.gdshaderinc"
#include "res://assets/shaders/air.gdshaderinc"
#include "res://assets/shaders/ground.gdshaderinc"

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
uniform vec3 lamp : source_color = vec3(1.0, 0.72, 0.38);
uniform float lamp_day = 0.10;            // how much of the city lights is left at noon
uniform vec4 domes[10];                   // the shields over the great cities: direction from the centre, and radius
uniform int dome_count = 0;
// Who owns what, now and before the last change. a = how strongly the province is colored: 0 for a minor House, 0.92 for the Rising, 0.96 for the player and 1 for any other House.
uniform vec4 owners[48] : source_color;
uniform vec4 owners_was[48] : source_color;
uniform sampler2D realm : repeat_enable, filter_linear;       // how far it is to the edge of the owner's land, 1 for 6 degrees or more
uniform sampler2D realm_was : repeat_enable, filter_linear;
uniform float turnover = 1.0;             // runs from the old owners to the new ones
uniform vec4 front = vec4(0.0, 0.0, 1.0, -1.0);   // a new color that spreads from a point: its direction, and how far it has come in radians
uniform int front_at = -1;
uniform vec4 blaze = vec4(0.0, 0.0, 1.0, 0.0);    // the light of an Iron Rain: direction and strength
uniform float dusk = 0.0;                 // darkens everything, so that an effect stands out
uniform float lift[48];                   // hover, 0 to 1
uniform float reach[48];                  // from the selected province: 1 for own land next to it, 2 for land it can attack
uniform int selected = -1;
uniform float selected_on = 0.0;
uniform vec4 grid_a = vec4(0.7, 0.7, 0.0, 0.55);  // the dots on land within reach: one direction of their grid with their number in one degree, and the other direction
uniform vec3 grid_b = vec3(-0.7, 0.7, 0.0);
uniform vec3 mark : source_color = vec3(0.98, 0.98, 0.97);

// Bubbles of force over the great cities: clear in the middle, bright where the eye grazes them, with waves that run down their sides.
vec3 shields(Place p, vec3 up, vec3 east, vec3 north, vec3 look, float day) {
	vec3 sum = vec3(0.0);
	for (int i = 0; i < dome_count; i++) {
		float c = dot(p.at, domes[i].xyz), r = sqrt(max(2.0 - 2.0 * c, 0.0)) / domes[i].w; if (c < 0.9 || r > 1.12) continue;
		vec3 away = p.at - domes[i].xyz * c; vec2 way = vec2(dot(away, p.east), dot(away, p.north)); way /= max(length(way), 1e-5);
		float q = min(r, 0.995); vec3 n = up * sqrt(1.0 - q * q) + (east * way.x + north * way.y) * q;
		float graze = pow(1.0 - clamp(dot(n, look), 0.0, 1.0), 2.5), wave = 0.5 + 0.5 * sin(r * 21.0 - TIME * 1.4 + atan(way.y, way.x) * 3.0 + float(i));
		float rim = smoothstep(0.80, 0.97, r) * smoothstep(1.03, 0.98, r), shine = pow(max(dot(n, normalize(sun + look)), 0.0), 70.0), inside = smoothstep(1.02, 0.97, r);
		sum += (vec3(0.30, 0.66, 1.0) * (graze * 0.55 + rim * 0.75 + wave * wave * 0.07 * r + 0.035) * (0.45 + 0.9 * day) + vec3(1.0, 0.97, 0.9) * shine * 2.2 * day) * inside;
		sum += vec3(0.25, 0.55, 1.0) * 0.10 * smoothstep(1.12, 1.0, r) * (1.0 - inside);
	}
	return sum * detail;
}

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

	vec3 ground = to_light(mix(texture(albedo_small, uv).rgb, texture(albedo_big, uv).rgb, detail)), beam = to_light(mark);
	vec4 f = texture(fields, uv);
	vec2 slope = (texture(normal_big, uv).xy * 2.0 - 1.0) * relief * detail;
	float px = max(length(fwidth(uv) * vec2(360.0 * mix(1.0, sin(uv.y * PI), bend), 180.0)) * 0.7, 0.002);   // degrees in one pixel
	float round_on = smoothstep(0.55, 1.0, bend);   // 0 on the flat map

	// ---- close-ups: the large maps give the shape of the land, repeating pictures give what is smaller than their pixels
	Place here = place_of(uv);
	Coat coat; coat.slope = vec2(0.0); coat.height = 0.5; coat.tone = 0.5;
	float shore = f.g;
	if (map_quality > 0.5 && detail > 0.0) {
		float green = smoothstep(0.0, 0.05, ground.g - max(ground.r, ground.b) * 0.96), ice = smoothstep(0.42, 0.68, min(ground.r, ground.b));
		coat = cover(here, px, green, ice, length(slope));
		// The coast of the large map is soft. The small heights break it into bays and points.
		shore += (coat.height - 0.5) * 0.030 * smoothstep(0.16, 0.05, px);
	}
	float crisp = clamp(px * 0.28, 0.004, 0.02), land = mix(1.0, smoothstep(0.503 - crisp, 0.503 + crisp, shore), detail);
	slope += coat.slope * land * detail;
	ground *= mix(1.0, 0.45 + 1.1 * coat.tone, land * detail);

	// The city moon is pale, and on the flat map no shadow helps. Darker ground lets the lamps and the borders stand out there.
	float amber = smoothstep(0.5, 1.5, lamp_day) * (1.0 - round_on); ground *= 1.0 - 0.45 * amber;

	// By day a city is gray blocks between darker streets.
	float built = f.a * f.a * detail * land; vec2 net = vec2(0.0);
	if (map_quality > 0.5 && f.a > 0.02) { net = streets(here, px); float steel = smoothstep(0.5, 1.5, lamp_day); ground = mix(ground, mix(vec3(0.17, 0.165, 0.16), vec3(0.095, 0.105, 0.122), steel) * (0.55 + 0.9 * coat.tone) * (1.25 - 0.75 * clamp(net.x, 0.0, 1.0)), clamp(built * mix(1.6, 3.2, steel), 0.0, mix(0.62, 0.80, steel)) * net.y); }

	// ---- the sea: its color comes from the map, and waves come from a repeating picture that moves in two directions
	float rough = 0.0;
	if (land < 1.0) {
		vec4 swell = waves(here, px); float calm = noise(uv * vec2(90.0, 45.0) + vec2(TIME * 0.004, 3.0));
		slope = mix(slope, swell.xy * (0.35 + 0.9 * calm), (1.0 - land) * detail); rough = mix(0.20, 0.34, calm);
	}
	vec3 n = bend_normal(slope, east, north, up);

	// ---- light
	float facing = dot(up, sun);
	float day = smoothstep(-0.10, 0.22, facing);
	float direct = max(dot(n, sun), 0.0);
	float shade = 1.0;
	if (cloud_amount > 0.0) {
		vec2 off = vec2(dot(sun, east) / max(sin(uv.y * PI), 0.2), -dot(sun, north) * 2.0) * 0.0026 / max(facing, 0.35);
		shade = 1.0 - smoothstep(0.06, 0.95, textureLod(clouds, uv + off + vec2(cloud_shift, 0.0), 2.2).r * 1.25) * cloud_amount * 0.85;
	}
	// High land throws its shadow over the low land behind it when the sun stands low.
	float hidden = 1.0;
	if (map_quality > 1.5 && detail > 0.5 && facing > 0.0 && land > 0.0) {
		vec2 to = vec2(dot(sun, east) / max(sin(uv.y * PI), 0.15), -dot(sun, north) * 2.0) / TAU; float high = f.b, most = 0.0;
		for (int i = 1; i <= 4; i++) { float d = float(i * i) * 0.0045; most = max(most, (texture(fields, uv + to * d).b - high) * 0.050 - d * facing); }
		hidden = 1.0 - smoothstep(0.0, 0.006, most) * 0.7;
	}
	vec3 white = sunlight(facing);
	vec3 sky_light = (mix(air_fine, vec3(luma(air_fine)), 0.45) * 1.3 + air_dust + 0.015) * day;
	vec3 night_light = mix(vec3(0.016, 0.022, 0.038), vec3(0.05, 0.055, 0.07), 1.0 - round_on);
	vec3 light = white * (direct * shade * hidden * SUNLIGHT) + sky_light * (0.75 + 0.25 * shade) + night_light;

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
	if (id < 48) { own = mix(owners_was[id], owners[id], k); own.rgb = to_light(own.rgb); hot = lift[id]; near = reach[id]; }
	float on = reveal * detail, wash = own.a * on;
	float edge = f.r * 3.0;                                                              // degrees to the next province
	float inner = mix(texture(realm_was, uv).r, texture(realm, uv).r, k) * 6.0;          // degrees to the edge of the realm
	// The picture of the realm is coarse. Where the edge of the province is also the edge of the realm, the exact distance takes over.
	float outer = (1.0 - smoothstep(0.35, 0.95, inner - edge)) * (1.0 - smoothstep(2.3, 2.9, edge));
	float deep = mix(inner, edge, outer);

	// Land keeps its own look under a light tint. The color gathers in a band along the edge of the realm, on land and on water.
	// On water it stays close to the edge and is stronger there: over blue, a wide tint would turn one House into the color of another.
	float band = exp(-max(deep - 0.1, 0.0) * mix(1.35, 0.55, land));
	vec3 paint = own.rgb * (0.10 + 1.05 * pow(luma(ground) + mix(0.014, 0.001, land), 0.62));
	vec3 terrain = mix(ground, paint, wash * (mix(0.03, 0.14, land) + mix(0.70, 0.50, land) * band));
	vec3 lit = terrain * light;

	// ---- the sea mirrors the sun and, towards the edge of the disc, the sky
	vec3 h = normalize(sun + look);
	float water = (1.0 - land) * detail, level = max(dot(up, look), 0.0);
	if (water > 0.0) {
		float mirror = 0.02 + 0.98 * pow(1.0 - clamp(dot(n, look), 0.0, 1.0), 5.0), a2 = rough * rough; a2 *= a2;
		float nh = clamp(dot(n, h), 0.0, 1.0), wide = nh * nh * (a2 - 1.0) + 1.0, bright = a2 / (PI * wide * wide);
		float fresnel = 0.02 + 0.98 * pow(1.0 - clamp(dot(look, h), 0.0, 1.0), 5.0);
		// On the flat map the sun would leave one white spot, so there it only gives a little sheen.
		lit += white * water * shade * min(bright * fresnel * 0.25, 1.6) * direct * SUNLIGHT * mix(0.04, 1.0, round_on);
		lit = mix(lit, (air_fine * 1.6 + air_dust * 1.2) * day * SUNLIGHT * 0.30, water * mirror * round_on * 0.7);
	}

	// ---- cities: the large map says how many lights there are, a repeating picture of streets says where
	float night = 1.0 - smoothstep(-0.10, 0.16, facing);
	float lamps = f.a * on, town = lamps * lamps;
	town = mix(town, town * 0.35 + lamps * net.x, net.y);
	// From far away the lamps of a city moon shine even by day. From close by one sees the blocks themselves.
	lit += to_light(lamp) * town * (night * 5.5 + lamp_day * mix(0.42, 1.0, smoothstep(0.03, 0.16, px))) * mix(1.0, mix(0.5, 1.4, amber), 1.0 - round_on);
	if (map_quality > 0.5) lit += shields(here, up, east, north, look, day);

	// ---- air
	vec3 left = vec3(1.0), glow = vec3(0.0);
	if (round_on > 0.0) {
		vec3 from = eye + vec3(0.0, 0.0, 1.0); glow = scatter(from, -look, distance(eye, v_pos), sun, left);
		left = mix(vec3(1.0), left, round_on); glow *= round_on;
	}
	vec3 col = expose((lit * left + glow) * mix(1.25, 1.0, round_on));
	// From here on colors are what the screen shows, so the Houses look the same on every world.
	vec3 plain = agx(terrain * (light + 0.12));
	// The band glows a little by itself, so that ownership can be read on the night side as well. There it hugs the border and shows the ground, so it never looks like paint.
	col += own.rgb * wash * (mix(band * band * 0.10, band * 0.094, day) + 0.008 * land) * mix(0.40, 1.5, sqrt(luma(ground))) * mix(1.0 + 0.7 * day, 1.0, land);

	// ---- borders, hover and selection
	// Drawn like the frontiers of a printed map: a dark gap where two realms meet, on either side a crisp line in the color of the House with a hairline behind it, and the tint of the land fading inwards.
	// Every eye can tell three kinds of land apart, not only one that sees red and green: the player's has a white hairline, that of the Rising is hatched, and that of the others has neither.
	float mine = 1.0 - smoothstep(0.010, 0.018, abs(own.a - 0.96)), risen = 1.0 - smoothstep(0.010, 0.018, abs(own.a - 0.92));
	float pen = clamp(px, 0.028, 0.36), seam = 1.0 - smoothstep(0.03 + pen * 0.25, 0.03 + pen * 1.15, edge), from = 0.03 + pen * 0.75;
	float stripe = smoothstep(from, from + pen * 0.8, deep) * (1.0 - smoothstep(from + pen * 2.5, from + pen * 3.4, deep));
	float hair = smoothstep(from + pen * 5.2, from + pen * 5.9, deep) * (1.0 - smoothstep(from + pen * 6.1, from + pen * 6.9, deep)) * mix(smoothstep(0.34, 0.24, px), smoothstep(0.80, 0.60, px), mine);
	// The ground gets darker beside the line, because some seas have nearly the color of a House.
	col *= 1.0 - 0.34 * wash * outer * smoothstep(from, from + pen, deep) * (1.0 - smoothstep(from + pen * 3.5, from + pen * 9.0, deep));
	if (risen > 0.0) {
		float unit = exp2(round(log2(px * 10.0))), slant = abs(fract(((0.5 - uv.y) * 180.0 + (uv.x - 0.5) * 288.0) / unit) - 0.5) * unit * 0.78;
		hair = (1.0 - smoothstep(px * 0.5, px * 1.4, slant)) * smoothstep(from + pen * 3.0, from + pen * 3.8, deep) * exp(-max(deep - from - pen * 3.0, 0.0) / (px * 13.0)) * 1.35;
	}
	col = mix(col, own.rgb * (0.70 + 0.36 * day), stripe * 0.97 * wash * outer);
	col = mix(col, mix(own.rgb, vec3(0.96), mine) * (0.70 + 0.36 * day), hair * mix(0.55, 0.85, mine) * wash * max(outer, risen * step(from, inner)));
	col *= 1.0 - seam * mix(0.32, mix(0.60, 0.90, own.a), outer) * on;
	// Between two provinces of one House runs a thin line in its color, with a shadow that keeps it apart from the mountains. Land of the minor Houses gets a pale one.
	float inside = on * (1.0 - outer) * (id < 48 ? 1.0 : 0.0), nib = min(px, 0.3); vec3 tone = mix(vec3(0.62, 0.62, 0.60), own.rgb, own.a);
	col *= 1.0 - 0.42 * inside * (1.0 - smoothstep(nib, nib * 3.4, edge));
	col = mix(col, tone * (0.50 + 0.36 * day), 0.72 * inside * (1.0 - smoothstep(nib * 0.55, nib * 1.25, edge)));
	col += (plain * 0.30 + mix(vec3(0.030), own.rgb * 0.07, own.a) * mix(0.35, 1.3, sqrt(luma(ground)))) * hot * on * (0.3 + 0.7 * day);
	col += beam * hot * on * 0.55 * smoothstep(pen * 0.5, pen * 1.2, edge) * (1.0 - smoothstep(pen * 2.0, pen * 3.0, edge));
	if (near > 0.0) {
		// A band of fine dots along the border of land that can be reached. They stand on a grid that is cut through the globe around the selected province, so they are even everywhere near it.
		float la = (0.5 - uv.y) * PI, lo = (uv.x - 0.5) * TAU; vec3 spot = vec3(cos(la) * sin(lo), sin(la), cos(la) * cos(lo));
		vec2 cell = fract(asin(clamp(vec2(dot(spot, grid_a.xyz), dot(spot, grid_b)), -1.0, 1.0)) * 180.0 / PI * grid_a.w) - 0.5; float soft = px * grid_a.w;
		float dots = (1.0 - smoothstep(0.18 - soft * 0.6, 0.18 + soft * 0.6, length(cell))) * exp(-max(edge - pen * 5.0, 0.0) * 0.75) * (1.0 - smoothstep(2.2, 2.95, edge)) * smoothstep(pen * 4.0, pen * 5.0, edge);
		col = mix(col, near > 1.5 ? vec3(1.0, 0.33, 0.25) : vec3(0.97, 0.97, 0.96), dots * 0.92 * selected_on * on);
	}
	if (id == selected && selected_on > 0.0) {
		float rim = smoothstep(from * 0.8, from * 0.8 + pen * 0.7, edge) * (1.0 - smoothstep(from + pen * 1.8, from + pen * 2.6, edge));
		col += (beam * exp(-edge * 2.2) * 0.05 + plain * 0.16) * selected_on * on;
		col = mix(col, beam * 1.35, rim * selected_on * on);
	}
	// A new owner arrives, and fire falls from the sky.
	col += mix(own.rgb, vec3(1.0), 0.45) * heat * 1.5 * on;
	col *= 1.0 - dusk;
	col += (plain * 2.4 + 0.05) * vec3(1.0, 0.42, 0.13) * fire;

	// Darker towards the frame of the flat map.
	vec2 rim_at = min(vec2(UV.x, trim - abs(UV.y - 0.5)), vec2(1.0 - UV.x, 1.0)) * vec2(2.0, 1.0);
	col *= mix(0.55 + 0.45 * smoothstep(0.0, 0.05, min(rim_at.x, rim_at.y)), 1.0, smoothstep(0.0, 0.3, bend));

	ALBEDO = to_screen(col);
}
