// The look of every model of the city kit. All share one sheet of surfaces: UV is the place on a surface, UV2.x its number.
// COLOR: R shade in corners, G dirt, B glow of its own, A part in the color of the owner.
// INSTANCE_CUSTOM: RGB tint of the house, A a random number from 0 to 1, plus 1 to 3 for a house that has burned. Below 0 for a tree or a rock far from every lamp.
#include "res://assets/shaders/town.gdshaderinc"
#include "res://assets/shaders/town_news.gdshaderinc"


uniform sampler2DArray sheet : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2DArray sheet_data : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
uniform vec3 owner : source_color = vec3(0.9, 0.7, 0.2);
uniform float single = 0.0;                                  // 1 for a mesh that is not part of a crowd of copies
uniform float anger = 0.0;                                   // how much the walls are painted with the signs of the Rising
uniform sampler2D marks : repeat_disable, filter_linear_mipmap_anisotropic;   // four of those signs in a row
#ifdef MOVING
uniform float clearing = 0.0;                                // traffic that comes nearer than this to a high camera fades away
uniform float melting = 40.0;                                // over so many meters. In a picture for the HC it is 0: there a car is whole or not there, because dots that stand still look torn
varying float v_gap;
#endif
uniform float awake = 0.42;                                  // share of the windows that are lit at night
varying vec4 v_own;
varying vec3 v_at;
varying vec3 v_up;
varying float v_base;
varying float v_side;                                       // how far along its wall a point is from the middle of the house
varying flat float v_layer;
varying vec2 v_thin;                                        // half the width of a thin lamp as it is, and as it is drawn

const float windows[32] = float[32](0., 0., 0., 2.02, 8.04, 4.04, 4.04, 4.04, 0., 0., 0., 4.04, 4.04, 0., 0., 3.01, 0., 0., 0., 0., 0., 0., 0., 0., 0., 0., 0., 0., 0., 0., 4.04, 0.);

#ifdef MOVING
#include "res://assets/shaders/town_path.gdshaderinc"
#endif

void vertex() {
	v_own = mix(INSTANCE_CUSTOM, vec4(1.0, 1.0, 1.0, 0.5), single);
	v_layer = UV2.x; v_thin = vec2(1.0);
	if (dot(NORMAL, NORMAL) < 0.01) NORMAL = vec3(0.0, 0.0, 1.0);   // the two sides of a cloth can cancel each other out
	// The surfaces have no tangents of their own. Along a wall that is the level direction.
	vec3 t = abs(NORMAL.y) < 0.9 ? normalize(cross(vec3(0.0, 1.0, 0.0), NORMAL)) : vec3(1.0, 0.0, 0.0);
	TANGENT = t; BINORMAL = cross(NORMAL, t);
#ifdef MOVING
	mat3 turn; vec3 at; ride(MODEL_MATRIX, paths, clock, turn, at); v_gap = distance(at, CAMERA_POSITION_WORLD) - clearing;
	v_at = at + turn * VERTEX * MODEL_MATRIX[0].y; v_base = 20.0; v_up = turn * NORMAL;
	VERTEX = (VIEW_MATRIX * vec4(v_at, 1.0)).xyz; mat3 view = mat3(VIEW_MATRIX) * turn; NORMAL = view * NORMAL; TANGENT = view * TANGENT; BINORMAL = view * BINORMAL;
#else
	v_at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	v_base = mix(VERTEX.y * length(MODEL_MATRIX[1].xyz), v_at.y, single);   // measured along the model, because some hang or lean
	v_up = normalize(mat3(MODEL_MATRIX) * NORMAL);
	v_side = dot(v_at.xz - MODEL_MATRIX[3].xz, vec2(v_up.z, -v_up.x)); float harm = floor(v_own.a);
	// What has burned has lost its top.
	if (harm > 0.5 && single < 0.5) { float h = VERTEX.y; float cut = 9.0 + 16.0 * fract(v_own.a * 7.3) + 5.0 * sin(VERTEX.x * 0.9 + v_own.a * 9.0) + 4.0 * sin(VERTEX.z * 1.3); if (h > cut) VERTEX.y = cut + (h - cut) * 0.05; }
	// A lamp is never drawn narrower than a pixel, or it would break into dashes. See tools/city/lamps.gd for what its UV holds. Shadows fall from it as it is.
	if (abs(UV2.y) > 1.5 && UV2.x > 24.5 && UV2.x < 27.5 && PROJECTION_MATRIX[3][3] < 0.5) {
		vec3 o = vec3(UV, 1.0 - abs(UV.x) - abs(UV.y)); if (o.z < 0.0) o.xy = (1.0 - abs(o.yx)) * vec2(o.x < 0.0 ? -1.0 : 1.0, o.y < 0.0 ? -1.0 : 1.0);
		float far = abs(UV2.y) - 2.0; bool spot = UV2.y < 0.0, solid = far > 7.5; if (solid) far -= 8.0;
		mat3 turn = mat3(VIEW_MATRIX) * mat3(MODEL_MATRIX); vec3 at = (VIEW_MATRIX * vec4(v_at, 1.0)).xyz, eye = normalize(at), way = turn * (normalize(o) * far); float whole = length(way), pixel = max(-at.z, 0.0) / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y);   // half of one, in meters
		way -= eye * dot(way, eye);
		if (!spot && !solid) { vec3 along = turn * cross(NORMAL, o); along = cross(eye, along); if (dot(along, along) > 1e-6) { along = normalize(along); way = along * dot(way, along); } whole = length(way); }   // a strip only grows across its line, and seen from the side it is thinner than it is
		else whole *= spot ? 0.7 : 0.85;
		if (whole < pixel) { v_thin = vec2(whole, pixel); if (spot) v_thin *= v_thin; VERTEX += inverse(turn) * (way * (v_thin.x < 0.03 * v_thin.y ? -1.0 : pixel / max(whole, 1e-5) - 1.0)); }   // with next to no light left it is not drawn at all
	}
#endif
}

// Looks through a window into a box of a room. The direction is counted in cells: along, up, in.
float room(vec2 at, vec3 d, float h) {
	d.z = max(d.z, 0.05); vec3 p = vec3(at * 2.0 - 1.0, 0.0); float tx = abs(((d.x > 0.0 ? 1.0 : -1.0) - p.x) / d.x), ty = abs(((d.y > 0.0 ? 1.0 : -1.0) - p.y) / d.y), tz = 1.6 / d.z, t = min(min(tx, ty), tz); vec3 q = p + d * t;
	float c = t == tz ? mix(0.55, 0.30, step(q.y, -0.25 + 0.5 * fract(floor(q.x * 2.5) * 0.37 + h * 50.0))) : t == ty ? (d.y > 0.0 ? 1.6 : 0.35) : 0.5; return c * (1.0 - 0.35 * q.z / 1.6);
}

void fragment() {
#ifdef MOVING
	if (clearing > 1.0 && v_gap < melting * fract(dot(floor(FRAGCOORD.xy), vec2(0.754878, 0.569840)))) discard;
#endif
	int layer = int(v_layer + 0.5);
	vec4 c = texture(sheet, vec3(UV, float(layer)));
	vec4 d = texture(sheet_data, vec3(UV, float(layer)));
	float glass = d.a, metal = c.a, seed = fract(v_own.a), harm = floor(v_own.a);
	bool lamp = layer >= 24 && layer <= 27 || layer == 30;
	// Layer 31 is a news screen. The wide ones among the signs of layer 30 show the news as well, two of three.
	vec2 pane_at = vec2(UV.x, UV.y + 1.0), pane_x = dFdx(UV), pane_y = dFdy(UV); bool screen = layer == 31;
	if (layer == 30) { vec2 cell = floor(UV * 4.0); float sign_no = cell.x + cell.y * 4.0; screen = (sign_no == 8.0 || sign_no >= 10.0 && sign_no <= 14.0) && fract(seed * 13.7 + sign_no * 0.31) < 0.67; pane_at = fract(UV * 4.0); pane_x *= 4.0; pane_y *= 4.0; }
	if (screen) { lamp = true; glass = metal = 0.0; }
	vec3 n = vec3((d.rg * 2.0 - 1.0) * vec2(1.0, 1.0), 0.0); n.z = sqrt(max(0.0, 1.0 - dot(n.xy, n.xy)));
	if (screen) { n = vec3(0.0, 0.0, 1.0); c = vec4(0.0); }
	vec3 flat_n = NORMAL; NORMAL = normalize(TANGENT * n.x + BINORMAL * n.y + NORMAL * n.z);

	vec3 tint = v_own.rgb; float soft = 1.0 - max(metal, glass * float(!lamp));
	vec3 bare = mix(c.rgb, vec3(luma(c.rgb)) * 1.12, soft * 0.55);   // the paint of the house counts for more than the color of its stone
	vec3 col = bare * mix(vec3(1.0), tint * (0.62 / max(0.25, mix(luma(tint), 0.62, 0.35))), soft * 0.85);
	col = mix(col, mix(vec3(0.34, 0.28, 0.20), vec3(0.022, 0.021, 0.026), smoothstep(0.28, 0.50, luma(bare))), soft * smoothstep(0.012, 0.006, luma(tint)));   // a tint that is nearly black asks for black marble with pale veins
#ifdef MOVING
	vec3 livery = v_own.a > 1.2 ? owner : v_own.rgb; harm = 0.0; seed = 0.37;   // whole numbers waver between two pixels: that was the noise on the windows of cars
#else
	vec3 livery = owner;
#endif
	col = mix(col, livery * (0.35 + 0.8 * luma(c.rgb)), COLOR.a * (lamp ? 1.0 : 0.85));
	// Dust and rain on the walls, stronger near the ground.
	float stain = texture(noise, vec2(v_at.x + v_at.z, v_at.y * 0.35) * 0.013 + seed).r;
	float low = exp(-max(v_base, 0.0) * 0.16);
	col *= mix(1.0, 0.72 + 0.36 * stain, 0.75);
	col = mix(col, land * 0.55, clamp(COLOR.g * 0.5 * stain + low * 0.28 * (1.0 - glass) * step(abs(v_up.y), 0.7), 0.0, 0.7) * float(!lamp));
	float shade = mix(1.0, COLOR.r, 0.9);

	// Windows.
	float w = windows[layer]; vec3 light = vec3(0.0);
	if (w > 0.0 && glass > 0.02) {
		vec2 grid = vec2(floor(w), round(fract(w) * 100.0)), cell = floor(UV * grid), span = fwidth(UV * grid);
		float blur = smoothstep(0.5, 1.6, max(span.x, span.y));
		float r = hash(cell + floor(seed * 91.0) + vec2(float(layer) * 7.0, 3.0)), s = hash(floor(cell / vec2(4.0, 3.0)) + seed * 37.0);
		float on = step(1.0 - awake * mix(0.75, 1.25, seed), r);
		on = mix(on, awake * (0.35 + 1.3 * s * s), blur);
		if (blur < 0.9 && night > 0.05 && layer != 15) { vec2 g = UV * grid, f = g - cell; vec3 e = -VIEW; on *= mix(room(vec2(f.x, 1.0 - f.y), vec3(dot(e, TANGENT), dot(e, BINORMAL), -dot(e, flat_n)), r) * 1.5, 1.0, blur); }
		vec3 warm = mix(lamp_tint, vec3(1.0, 0.80, 0.55), fract(r * 7.1) * 0.7); warm = mix(warm, vec3(0.65, 0.82, 1.0), step(0.88, fract(r * 17.3)) * 0.8);
		light = warm * shine_of(on * glass * (0.30 + 1.0 * fract(r * 31.7) * fract(r * 31.7)) * night * 1.15);
#ifdef MOVING
		light *= 0.4;
#endif
	}
	float thin = clamp(v_thin.x / max(v_thin.y, 1e-6), 0.0, 1.0);   // a thin lamp that is drawn wider has less light in every pixel, and by day it looks like the stone that it really leaves free
	if (lamp) {
		// Small signs and lamps glow by day a little and by night strongly.
		vec3 g = layer == 30 ? c.rgb * 1.4 : layer == 27 ? c.rgb * vec3(1.0, 0.42, 0.36) : c.rgb;
		light = mix(g, g * owner * 2.0, COLOR.a) * d.a * mix(0.7, 2.6, max(night, gloom));
#ifdef MOVING
		light *= 0.55;
#endif
		col = mix(vec3(0.5), col * 0.4, thin);
		if (screen) { light = news_at(pane_at, pane_x, pane_y) * mix(0.95, 1.45, max(night, gloom)); col = light * 0.1; }
	}
	light += c.rgb * max(COLOR.b, 0.0) * mix(0.5, 2.2, night); light *= thin;
	// The street lamps throw their light on the foot of every house.
	light += c.rgb * tint * lamp_tint * shine_of((low * 0.30 * step(0.0, v_own.a) + 0.012) * night * shade);

	if (harm > 0.5) {
		float soot = smoothstep(0.25, 0.75, texture(noise, v_at.xz * 0.021 + v_at.y * 0.017).g + harm * 0.18);
		col *= mix(1.0, 0.13, soot); glass *= 1.0 - soot; light *= 0.0;
		float ember = smoothstep(0.84, 1.0, texture(noise, vec2(v_at.x + v_at.z, v_at.y) * 0.05 + clock * 0.004).g) * smoothstep(0.45, 0.75, texture(noise, v_at.xz * 0.009).r) * step(1.5, harm);
		light += vec3(1.0, 0.28, 0.05) * ember * 1.8; metal *= 1.0 - soot;
	}
	// The signs of the Rising, in red paint: on the walls of the low town, and everywhere once rebels hold the city. Small ones at the height of a hand, and great ones that somebody painted from the roof.
	// Where they were found first, they have been painted over.
	if (anger > 0.0 && single < 0.5 && abs(v_up.y) < 0.3 && v_base < 21.0 && !lamp && (layer >= 10 && layer <= 15 || layer >= 3 && layer <= 7 && anger > 0.99)) {
		bool great = v_base > 6.2; float size = great ? 14.0 : 5.4, much = anger * (great ? 0.45 : 0.8), luck, kind; vec2 at;
		if (great) { at = vec2(v_side / size + 0.5, (20.6 - v_base) / size); luck = hash(vec2(floor(seed * 97.0), round(v_up.x * 3.0 + v_up.z * 8.0))); kind = floor(fract(luck * 57.0) * 1.8) * 2.0; }
		else { at = vec2(dot(v_at.xz, vec2(v_up.z, -v_up.x)) / 9.0, (5.6 - v_base) / size); luck = hash(vec2(floor(at.x), floor(seed * 50.0))); kind = floor(fract(luck * 57.0) * 4.0); at.x = (fract(at.x) - 0.5) * 1.667 + 0.5; }
		vec2 along = vec2(v_up.z, -v_up.x) / size, dx = vec2(dot(dFdx(v_at.xz), along) * 0.25, dFdx(v_base) / size), dy = vec2(dot(dFdy(v_at.xz), along) * 0.25, dFdy(v_base) / size); float inside = step(abs(at.x - 0.5), 0.5) * step(abs(at.y - 0.5), 0.5);
		float m = inside * step(luck, much) * textureGrad(marks, vec2((at.x + kind) * 0.25, at.y), dx, dy).a;
		float rub = step(much, luck) * step(luck, much + 0.10) * smoothstep(0.02, 0.05, 0.40 - abs(at.x - 0.5) + 0.12 * (texture(noise, v_at.xy * 0.11).r - 0.5)) * smoothstep(0.02, 0.05, 0.36 - abs(at.y - 0.45));
		col = mix(mix(col, vec3(0.36, 0.35, 0.33), rub * 0.8), vec3(0.70, 0.02, 0.03), m); m = max(m, rub); metal *= 1.0 - m; glass *= 1.0 - m; light *= 1.0 - m;
	}

	float roof = smoothstep(0.55, 0.9, v_up.y) * float(!lamp) * (1.0 - gloom), white = frost * roof * smoothstep(1.0, 0.6, texture(noise, v_at.xz * 0.045).g * 0.5 + texture(noise, v_at.xz * 0.13).r * 0.55 + (1.0 - frost) * 0.8), damp = wet * (1.0 - gloom) * mix(0.35, 1.0, roof) * (1.0 - white);
	col = mix(col * (1.0 - 0.28 * damp * (1.0 - glass)), vec3(0.62, 0.66, 0.73), white); metal *= 1.0 - white; glass *= 1.0 - white;

	// Window panes mirror the sky much more strongly than the walls around them.
	float pane = glass * float(!lamp) * (1.0 - metal); col = mix(col, col * 0.6 + vec3(0.26, 0.31, 0.36), pane * 0.8);
	ALBEDO = col * shade;
	METALLIC = max(metal * 0.9, pane * 0.62);
	ROUGHNESS = clamp(mix(mix(d.b, 0.85, white), min(d.b, 0.30), damp * 0.7), 0.06 + 0.46 * smoothstep(0.7, 0.95, v_up.y) * (1.0 - max(max(metal, glass), damp * 0.8)), 1.0);
	SPECULAR = screen ? 0.0 : 0.5;
	AO = shade; AO_LIGHT_AFFECT = 0.25;
	vec3 view = (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz, nw = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	// Panes stand a little crooked and mirror more sky than street.
	vec3 mirrored = reflect(-view, nw); mirrored.y = mix(mirrored.y, abs(mirrored.y) + 0.12, glass * 0.85); mirrored = normalize(mirrored);
	RADIANCE = vec4(screen ? vec3(0.0) : mirror_sky(mirrored, ROUGHNESS) * mix(0.55, 1.0, shade) * mix(1.0, 0.7, glass), 1.0);
	IRRADIANCE = vec4(around(nw), 1.0);
	EMISSION = light;
	FOG = haze(v_at, CAMERA_POSITION_WORLD);
}
