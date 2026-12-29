// Everything solid in a city: walls, metal, roofs, lamps, windows. One material, one draw call for each kind of building.
// UV = place on the layer, UV2.x = layer of the texture arrays. COLOR: R shade in corners, G dirt, B glow, A part in the color of the owner.
// INSTANCE_CUSTOM of buildings: rgb = tint (0,0,0 = none), a = lights out (0 = as usual, 1 = dark).
// INSTANCE_CUSTOM of traffic: x = place on the lane 0..1, y = length of the lane in m, z = speed in m/s, a = 0 color of the owner, more = paint number.
#include "city.gdshaderinc"

uniform sampler2DArray color_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray data_tex : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 owner_color : source_color = vec3(.62, .10, .08);
uniform float night : hint_range(0, 1) = 0.;    // 0 day, 1 night: windows and lamps
uniform float lit : hint_range(0, 1) = .42;     // share of the windows with light
uniform float glow = 2.2;                       // strength of lamps and windows
uniform float rooms : hint_range(0, 1) = 1.;    // 1 shows rooms behind lit windows that are near
uniform float street : hint_range(0, 3) = 1.;    // light from the street on the lower floors
uniform float grime : hint_range(0, 2) = 1.;
uniform float wet : hint_range(0, 1) = 0.;

// windows across and floors on one layer. The order is that of tools/city/layers.py
const vec2 CELLS[32] = {
	vec2(0.), vec2(0.), vec2(0.), vec2(2., 2.), vec2(8., 4.), vec2(4., 4.), vec2(4., 4.), vec2(4., 4.),
	vec2(0.), vec2(0.), vec2(0.), vec2(4., 4.), vec2(4., 4.), vec2(0.), vec2(0.), vec2(3., 1.),
	vec2(0.), vec2(0.), vec2(0.), vec2(0.), vec2(0.), vec2(0.), vec2(0.), vec2(0.),
	vec2(0.), vec2(0.), vec2(0.), vec2(0.), vec2(0.), vec2(0.), vec2(0.), vec2(0.) };

// plaster and stone of the common houses come in these tones
const vec3 PLASTER[6] = { vec3(1.), vec3(1.06, .96, .82), vec3(1.04, .86, .72), vec3(.88, .94, 1.), vec3(1.05, 1.02, .94), vec3(.86, .82, .78) };

varying flat float layer;
varying flat float seed;
varying flat vec4 inst;
varying vec3 world;
varying vec3 up_side;
varying flat float base;

#ifdef TRAFFIC
const vec3 PAINT[8] = { vec3(.82, .80, .76), vec3(.10, .11, .13), vec3(.40, .06, .05), vec3(.07, .13, .24), vec3(.42, .40, .36), vec3(.60, .42, .14), vec3(.10, .20, .16), vec3(.28, .30, .33) };
#endif

void vertex() {
	layer = floor(UV2.x + .5);
	inst = INSTANCE_CUSTOM;
	seed = hash3(floor(MODEL_MATRIX[3].xyz * 7.) * .13);
#ifdef TRAFFIC
	if (inst.y > 0.) {
		float t = mod(TIME * inst.z + inst.x * inst.y, inst.y);
		VERTEX *= smoothstep(0., 6., t) * smoothstep(0., 6., inst.y - t);
		VERTEX.z += t;
	}
	VERTEX.y += sin(TIME * 1.7 + seed * 40.) * .06;
#endif
	base = MODEL_MATRIX[3].y;
	world = (MODEL_MATRIX * vec4(VERTEX, 1.)).xyz;
	up_side = (MODEL_MATRIX * vec4(NORMAL, 0.)).xyz;
}

vec3 lamp_tone(float h) { return h < .55 ? vec3(1., .58, .24) : h < .84 ? vec3(1., .72, .40) : h < .93 ? vec3(.62, .82, 1.) : vec3(1., .38, .16); }

// Looks through a window into a box of a room. eye = view direction in cell units (x along, y up, z in).
vec3 room(vec2 at, vec3 eye, float h) {
	vec3 d = eye; d.z = max(d.z, .05);
	vec3 p = vec3(at * 2. - 1., 0.);
	vec3 k = 1. / d;
	float tx = ((d.x > 0. ? 1. : -1.) - p.x) * k.x, ty = ((d.y > 0. ? 1. : -1.) - p.y) * k.y, tz = 1.6 * k.z;
	float t = min(min(abs(tx), abs(ty)), tz);
	vec3 q = p + d * t;
	float deep = 1. - .35 * q.z / 1.6;
	vec3 c = vec3(.62);
	if (t == tz) c = mix(vec3(.55), vec3(.30), step(q.y, -.25 + .5 * hash1(floor(q.x * 2.5) + h * 50.)));
	else if (t == abs(ty)) c = d.y > 0. ? vec3(1.6) : vec3(.35);
	else c = vec3(.5);
	return c * deep;
}

void fragment() {
	vec3 at = vec3(UV, layer);
	vec4 c = texture(color_tex, at), d = texture(data_tex, at);
	vec4 m = texture(data_tex, vec3((world.xz + world.y * vec2(.31, .17)) * .021, 31.));
	vec4 s = texture(data_tex, vec3(vec2(dot(world.xz, vec2(up_side.z, -up_side.x)), world.y) * .035, 31.));
	int li = int(layer);
	vec2 cells = CELLS[li];
	float flat_top = smoothstep(.7, .95, up_side.y);
	bool lamp = li >= 24 && li != 28 && li != 29;
	bool shop = li == 15;

	vec3 col = c.rgb;
	col *= mix(vec3(1.), mix(vec3(.93, .95, 1.), vec3(1.05, 1., .93), seed), 1. - c.a * .7) * (.94 + .12 * hash1(seed * 91.));
	if (li == 5 || li == 6 || li == 11 || li == 12) col *= mix(PLASTER[int(seed * 5.99)], vec3(1.), d.a);
	col *= .86 + .28 * m.r;
	float dirt = clamp(COLOR.g * grime * (.25 + 1.2 * smoothstep(.42, .72, mix(s.g, m.r, flat_top))), 0., 1.);
	col = mix(col, col * vec3(.42, .36, .30), dirt * .8);
	float rough = clamp(d.b + dirt * .25 + (m.b - .5) * .14 * (1. - c.a), .05, 1.);
	float metal = c.a * (1. - dirt * .6);

	vec3 mine = owner_color;
#ifdef TRAFFIC
	if (inst.a > .5) mine = PAINT[int(inst.a) % 8];
#else
	if (inst.r + inst.g + inst.b > 0.) col *= inst.rgb;
#endif
	col = mix(col, mine * (.25 + .55 * dot(c.rgb, vec3(.333))), COLOR.a);

	vec3 light = vec3(0.);
	if (cells.x > 0. && d.a > .02) {
		vec2 g = UV * cells;
		vec2 cell = floor(g), f = vec2(g.x - cell.x, 1. - g.y + cell.y);     // f.y counts from the floor up
		float h = hash3(vec3(cell, layer + seed * 177.)), h2 = hash3(vec3(cell.yx + 7., seed * 91. + 3.));
		float far = smoothstep(.35, 1.2, max(fwidth(g.x), fwidth(g.y)));
		float share = shop ? .9 : lit * (.6 + .8 * seed);
		float on = mix(step(h, share), share, far);
		float dim = mix(.35 + .65 * h2, .62, far);
		vec3 tone = mix(lamp_tone(fract(h * 17. + seed)), vec3(1., .64, .32), far);
		float blind = step(.88, h2) * (1. - far) * d.a;
		col = mix(col, vec3(.40, .38, .34), blind * .55);
		rough = mix(rough, .35, blind * .6); metal *= 1. - blind * .7;
		vec3 inside = vec3(.62);
		if (rooms > .5 && !shop && VERTEX.z > -170. && night > .02) {
			vec3 e = -VIEW;
			vec3 local = vec3(dot(e, TANGENT), dot(e, BINORMAL), -dot(e, NORMAL));
			inside = mix(room(f, local, h), inside, max(far, smoothstep(110., 170., -VERTEX.z)));
		}
		light = tone * inside * on * dim * d.a * night * (1. - blind * .45) * .72;
		if (shop) light = c.rgb * .75 * d.a * max(night, .15) + tone * (.12 + .5 * smoothstep(.85, .2, f.y)) * .35 * d.a * night;
	} else if (lamp) {
		float power = li == 24 || li == 30 ? .9 : 1.7;
		light = c.rgb * d.a * mix(.22, power, night);
	}
	// lamps and shops light the lower floors from the street
	light += col * vec3(1., .66, .38) * street * night * exp(-max(world.y - base, 0.) / 11.) * (.35 + .9 * m.r) * (.55 + .45 * COLOR.r) * .30;
#ifndef TRAFFIC
	light *= 1. - inst.a;
#endif

	NORMAL_MAP = vec3(d.rg, 1.);
	NORMAL_MAP_DEPTH = .9;
	ALBEDO = col * mix(.55, 1., COLOR.r);
	METALLIC = metal;
	ROUGHNESS = mix(rough, .08, wet * flat_top * .9);
	SPECULAR = .5;
	AO = COLOR.r;
	AO_LIGHT_AFFECT = .35;
	EMISSION = light * glow;
}
