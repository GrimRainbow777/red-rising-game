// The pavement of a great avenue: one ribbon for every Color, the golden lane in the middle, and light in the seams at night. See CityPlan.Lanes.cs.
shader_type spatial;
render_mode cull_disabled, skip_vertex_transform;
#include "res://assets/shaders/town.gdshaderinc"

uniform sampler2D sigils : filter_linear_mipmap;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap_anisotropic;
uniform vec3 paving : source_color = vec3(0.6);
uniform vec3 street : source_color = vec3(0.3);
// From the middle outward: where each ribbon ends, its color, and its Sigil on the sheet.
const float ENDS[14] = float[14](3.7, 4.0, 6.2, 7.2, 8.7, 9.5, 10.3, 11.1, 11.9, 12.6, 13.4, 14.0, 14.6, 15.2);
const int SIGN[14] = int[14](0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 13);
const vec3 MARK[14] = vec3[14](vec3(0.95, 0.62, 0.16), vec3(0.95, 0.62, 0.16), vec3(0.62, 0.70, 0.80), vec3(0.95, 0.92, 0.84), vec3(0.75, 0.32, 0.12), vec3(0.08, 0.30, 0.90), vec3(0.92, 0.74, 0.10), vec3(0.08, 0.55, 0.16),
	vec3(0.44, 0.14, 0.72), vec3(0.95, 0.38, 0.05), vec3(0.42, 0.46, 0.50), vec3(0.36, 0.20, 0.09), vec3(0.95, 0.38, 0.52), vec3(0.80, 0.05, 0.03));
varying vec3 v_at;

void vertex() {
	v_at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; if (COLOR.b < 0.5)
	// From far away the ground would shine through, so it rises a little with the distance.
	v_at.y += 0.0009 * distance(v_at, CAMERA_POSITION_WORLD); VERTEX = (VIEW_MATRIX * vec4(v_at, 1.0)).xyz; NORMAL = normalize(mat3(VIEW_MATRIX) * vec3(0.0, 1.0, 0.0));
}

float band(float x, float at, float wide, float px) { return clamp((wide + px * 0.5 - abs(x - at)) / max(px, 0.001), 0.0, 1.0) * min(1.0, wide * 2.0 / max(px, 0.001) + 0.15); }

void fragment() {
	float x = abs(UV.x), along = UV.y * (UV.x < 0.0 ? -1.0 : 1.0), px = max(fwidth(UV.x), 0.0005), py = max(fwidth(UV.y), 0.0005), away = distance(v_at, CAMERA_POSITION_WORLD), rank = COLOR.r;
	vec4 big = texture(noise, v_at.xz * 0.0061), fine = texture(noise, v_at.xz * 0.071);
	if (COLOR.b > 0.5) {
		// A plate over a ribbon.
		int which = 0; while (which < 13 && COLOR.r * 20.0 > ENDS[which]) which++; vec2 g = vec2(UV.x, 0.45 - UV.y) / 0.62, cell = vec2(float(SIGN[which] % 4), float(SIGN[which] / 4)); float s = max(abs(g.x), abs(g.y)) < 0.5 ? smoothstep(0.35, 0.55, textureLod(sigils, (cell + 0.5 + g * 0.98) / 4.0, clamp(log2(max(px, py) / 0.62 * 128.0), 0.0, 4.0)).a) : 0.0;
		vec3 lit = MARK[which]; ALBEDO = lit * 0.25; ROUGHNESS = 0.5; EMISSION = mix(lit * 0.75, vec3(1.0, 0.97, 0.9), s) * mix(0.7, 1.5, max(night, gloom)); FOG = haze(v_at, CAMERA_POSITION_WORLD);
	} else {
	int id = 0; while (id < 13 && x > ENDS[id]) id++; float from = id == 0 ? -3.7 : ENDS[id - 1], to = ENDS[id], wide = to - from, f = (x - from) / wide; vec3 mark = MARK[id];
	float outside = step(15.2, x), dirt = (1.0 - rank) * smoothstep(0.35, 0.85, big.g * 0.6 + fine.r * 0.4), near = smoothstep(220.0, 60.0, away);
	// Slabs of stone, dyed a little in the color of those who may use them. On the ribbons that move by themselves, dark slats run along.
	vec2 slab = abs(fract(vec2((x - from) / max(wide / ceil(wide / 1.1), 0.01), UV.y / 1.6)) - 0.5); float joint = max(smoothstep(0.5 - 0.012 - px, 0.5, slab.x), smoothstep(0.5 - 0.01 - py / 1.6, 0.5, slab.y)) * smoothstep(60.0, 15.0, away);
	vec3 stone = paving * 0.68 * (0.88 + 0.18 * big.a) * (0.90 + 0.16 * fine.a) * (0.95 + 0.10 * hash(floor(vec2(x, UV.y / 1.6)))) * (1.0 - 0.35 * joint);
	float dye = id == 13 ? 0.34 : 0.17; vec3 col = mix(stone, mark * luma(stone) * 1.5, dye * (1.0 - 0.5 * dirt)); float rough = 0.62, metal = 0.0; vec3 light = vec3(0.0);
	float seam = min(x - from, to - x), edge = outside > 0.5 ? 0.0 : band(seam, 0.0, 0.045, px);
	if (id >= 2 && id <= 4 && outside < 0.5) {
		// Two halves that run against each other: the inner one goes on, the outer one comes back.
		float half_ = f < 0.5 ? 1.0 : -1.0, run = along * half_ - clock * 0.9 * (1.0), slat = abs(fract(run / 0.42) - 0.5), q = abs(fract(f * 2.0) - 0.5) * wide * 0.5, arrow = abs(fract((run + q * 0.9) / 5.2) - 0.5) * 5.2;
		vec3 belt = mix(street * 0.55, mark * 0.30, 0.30) * (0.85 + 0.25 * fine.a); belt *= 1.0 - 0.45 * smoothstep(0.40, 0.48, slat) * smoothstep(0.25, 0.05, py); float sign_ = band(arrow, 0.0, 0.09, py) * smoothstep(wide * 0.23, wide * 0.17, q); belt = mix(belt, mark * 0.75, sign_ * 0.9);
		float rail = band((f - 0.5) * wide, 0.0, 0.06, px); col = mix(belt, mark * 0.45, rail); light += mark * sign_ * 0.5 * max(night, gloom); rough = 0.45; metal = 0.25;
	} else if (id <= 1) {
		// The golden lane: pale polished stone between two bars of metal, with a pyramid in it now and then.
		vec2 m = vec2(UV.x, mod(UV.y, 9.0) - 4.5); float key = max(abs(m.x) / 2.6, abs(m.y) / 4.1), lozenge = abs(m.x) / 1.5 + abs(m.y) / 2.6; vec3 pale = mix(vec3(0.62, 0.56, 0.45), paving, 0.25) * (0.84 + 0.22 * big.a) * (0.94 + 0.1 * fine.a) * (1.0 - 0.25 * joint);
		float inlay = max(band(x, 3.35, 0.10, px), max(band(key, 1.0, 0.014, max(px / 2.6, py / 4.1)), band(lozenge, 1.0, 0.03, max(px / 1.5, py / 2.6)))); inlay = max(inlay, step(3.7, x)); pale = mix(pale, pale * vec3(0.80, 0.70, 0.55), step(lozenge, 1.0) * 0.5);
		col = mix(pale, vec3(0.80, 0.53, 0.17) * 0.8, inlay * 0.9); metal = inlay * 0.7; rough = mix(0.28, 0.32, inlay); light += vec3(1.0, 0.68, 0.28) * step(3.7, x) * max(night, gloom) * 1.1; edge = 0.0; dirt *= 0.25;
	}
	// Everybody finds the own Sigil in the stone every few steps.
	if (outside < 0.5) {
		float size = min(wide * 0.86, 1.7), every = id == 0 ? 36.0 : 12.0, at = mod(UV.y + float(id) * 2.3, every) - every * 0.5; vec2 g = vec2(id == 0 ? UV.x : (f - 0.5) * wide * sign(UV.x), at) / size;
		if (id >= 2 && id <= 4) g = vec2(9.0); if (max(abs(g.x), abs(g.y)) < 0.5) { vec2 cell = vec2(float(SIGN[id] % 4), float(SIGN[id] / 4)); float s = smoothstep(0.35, 0.55, textureLod(sigils, (cell + 0.5 + g * 0.98) / 4.0, clamp(log2(max(px, py) / size * 128.0), 0.0, 4.0)).a); col = mix(col, id == 0 ? vec3(0.85, 0.56, 0.18) : mark * 0.8, s * (0.85 - 0.35 * dirt)); light += mark * s * 0.35 * max(night, gloom) * near; }
	} else { col = stone; }
	col = mix(col, mark * 0.72, edge * (0.9 - 0.4 * dirt)); light += mark * edge * max(night, gloom) * (id == 13 && rank < 0.3 ? 0.9 : 0.6);
	col = mix(col, col * 0.62 + land * 0.05, dirt * 0.55); rough = mix(rough, 0.85, dirt * 0.6);
	light += col * lamp_tint * max(night, gloom) * (0.35 + 0.4 * smoothstep(0.25, 0.9, texture(noise, v_at.xz * 0.017).g));
	float white = frost * smoothstep(1.15, 0.55, (fine.r * 0.35 + big.b * 0.65) * 1.5 + (1.0 - frost) * 0.9); col = mix(col, vec3(0.60, 0.65, 0.72) * (0.9 + 0.14 * fine.g), white * 0.7); float damp = wet * (1.0 - white); col *= 1.0 - 0.36 * damp; rough = mix(rough, min(rough, 0.24), damp * 0.8); light *= 1.0 + 0.5 * damp;
	ALBEDO = col; ROUGHNESS = rough; METALLIC = metal; SPECULAR = 0.3; EMISSION = light;
	vec3 view = (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz, nw = vec3(0.0, 1.0, 0.0); RADIANCE = vec4(mirror_sky(reflect(-view, nw), rough) * 0.75, 1.0); IRRADIANCE = vec4(around(nw), 1.0);
	FOG = haze(v_at, CAMERA_POSITION_WORLD);
	}
}
