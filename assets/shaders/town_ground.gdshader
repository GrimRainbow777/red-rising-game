// The ground of a city: land, rock and sand outside, streets, pavements, squares and gardens inside.
shader_type spatial;
#include "res://assets/shaders/town.gdshaderinc"

uniform sampler2D plan : repeat_disable, filter_linear;      // see CityPlan.Paint
uniform sampler2D kerbs : repeat_disable, filter_linear;     // see CityPlan.Kerbs
uniform sampler2D scars : repeat_disable, filter_linear, hint_default_black;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap_anisotropic;
uniform float span = 1000.0;                                 // half of the width of the plan, in meters
uniform vec3 soil : source_color;
uniform vec3 rock : source_color;
uniform vec3 green : source_color;
uniform vec3 paving : source_color;
uniform vec3 street : source_color;
uniform vec3 owner : source_color = vec3(0.9, 0.7, 0.2);
uniform float lush = 0.5;
uniform float water = -100000.0;
uniform float snow = 0.0;                                    // 1 for ice worlds, 2 for the moon with two faces
uniform vec2 faces = vec2(1.0, 0.0);                          // on that moon, the direction of the black side
uniform float snow_line = 1000000.0;                          // meters above which snow lies
uniform float sheer = 0.45;                                   // how much less snow holds on steep rock
uniform float dwellings = 0.0;                               // lit openings in steep rock
uniform float deck = 0.0;                                    // 1 for a floor that somebody built
uniform float strata = 0.0;
uniform vec4 melt = vec4(0.0);                                // a point where the rock is molten, and how far its glow reaches
uniform float veins = 0.0;                                   // helium-3 in the rock, which glitters like silver
uniform float moss = 0.0;                                     // how much of the steep rock is overgrown
uniform float farms = 0.0;                                    // fields on the open land, from this distance to the middle of the city; 0 for none
uniform float exact = 0.0;                                    // 1 where kerbs is filled
uniform float sorted = 0.0;                                   // 1 where each Color has its own ribbon on the pavement, see CityPlan.Kerb
uniform float ceiling = 0.0;                                 // 1 for the rock above a cavern
varying vec3 v_at;
varying vec3 v_n;

void vertex() { v_at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; v_n = NORMAL; }

float line(float x, float at, float wide, float px) { return 1.0 - smoothstep(wide, wide + px, abs(x - at)); }

// The noise on an upright face, seen straight on wherever the face looks. Each side of the world has its own piece of it.
vec4 upright(vec2 k, float side) { return mix(texture(noise, vec2(v_at.x + 311.0, v_at.y) * k), texture(noise, v_at.zy * k), side); }

void fragment() {
	vec2 p = v_at.xz; float px = max(length(fwidth(p)), 0.001), up = normalize(v_n).y, away = length(v_at - CAMERA_POSITION_WORLD);
	vec4 big = texture(noise, p * 0.00052), mid = texture(noise, p * 0.0061), fine = texture(noise, p * 0.071);
	float steep = smoothstep(0.16, 0.42, 1.0 - up + (mid.g - 0.5) * 0.12);

	// Open land.
	vec3 land_c = mix(soil * 0.82, soil * 1.12, big.r); land_c = mix(land_c, rock, smoothstep(0.55, 0.95, mid.g) * (0.10 + 0.55 * smoothstep(0.30, 0.70, big.b)));
	float grass = lush * smoothstep(0.75 - lush * 0.75, 1.0 - lush * 0.55, big.g * 0.5 + mid.r * 0.5) * (1.0 - steep);
	vec3 meadow = green * mix(0.46, 0.92, fine.r * 0.5 + mid.a * 0.5); meadow = mix(meadow, vec3(luma(green)) * vec3(1.05, 0.92, 0.5), smoothstep(0.5, 0.9, big.a) * 0.35);
	land_c = mix(land_c, meadow, grass);
	float bands = texture(noise, vec2(p.x * 0.0002, v_at.y * 0.0045 + mid.r * 0.05)).g;
	vec3 stone = rock * mix(0.62, 1.30, mix(mid.g, bands, 0.35 + 0.65 * strata)) ;
	if (steep > 0.0) {
		// Deep cracks run down the rock, crossed by ledges, and a rough grain lies on both. No two of them come again at the same distance.
		vec2 f = abs(v_n.xz); float side = smoothstep(0.35, 0.65, f.x / (f.x + f.y + 1e-4)); float crack = upright(vec2(0.0113, 0.0017), side).g, ledge = upright(vec2(0.0021, 0.0157), side).r, grain = upright(vec2(0.037, 0.029), side).r;
		stone *= (0.68 + 0.48 * smoothstep(0.12, 0.78, crack)) * (0.82 + 0.36 * ledge) * (0.86 + 0.28 * grain);
	}
	stone = mix(stone, green * mix(0.30, 0.85, texture(noise, vec2(p.x + p.y, v_at.y) * 0.045).r * 0.6 + texture(noise, vec2(p.x + p.y, v_at.y) * 0.008).g * 0.4), moss * smoothstep(0.42, 0.62, texture(noise, vec2((p.x + p.y) * 0.0016, v_at.y * 0.0011)).r * 0.6 + bands * 0.25 + mid.a * 0.2));
	// Kilometers away the finest of this would only glitter.
	stone = mix(stone, mix(rock, green * 0.55, moss * smoothstep(0.40, 0.66, texture(noise, vec2((p.x + p.y) * 0.0016, v_at.y * 0.0011)).r)) * mix(0.75, 1.15, texture(noise, vec2(p.x * 0.0002, v_at.y * 0.0045)).g), smoothstep(1200.0, 3200.0, away));
	if (farms > 0.0) {
		// A patchwork of fields with hedges between them, each row turned a little against the next.
		vec2 q = mat2(vec2(0.94, 0.34), vec2(-0.34, 0.94)) * p / vec2(210.0, 130.0); q.x += hash(vec2(floor(q.y), 3.0)); vec2 no = floor(q), f = abs(fract(q) - 0.5); float kind = hash(no), wide = fwidth(q.x) + fwidth(q.y);
		vec3 crop = mix(green * mix(0.55, 1.15, fract(kind * 7.3)), vec3(0.42, 0.36, 0.15), smoothstep(0.62, 0.70, kind)); crop *= 0.86 + 0.14 * sin((fract(kind * 13.0) > 0.5 ? q.x : q.y) * 190.0) * (1.0 - smoothstep(0.004, 0.03, wide)); crop = mix(crop, green * 0.32, smoothstep(0.485 - wide * 0.5, 0.495, max(f.x, f.y)) * 0.8);
		land_c = mix(land_c, crop, step(farms, length(p)) * smoothstep(0.50, 0.44, texture(noise, p * 0.00021).r + 0.12 * (big.g - 0.5)) * (1.0 - steep) * smoothstep(3.0, 6.0, v_at.y - water));
	}
	land_c = mix(land_c, stone, steep);
	if (snow > 1.5) land_c = mix(land_c, rock * (0.7 + 0.5 * fine.r), smoothstep(-0.006, 0.006, dot(p, faces) / span + (mid.g - 0.5) * 0.05 + (big.g - 0.5) * 0.10));
	else if (snow > 0.5) land_c = mix(land_c, mix(rock, vec3(0.42, 0.72, 0.92), 0.55), smoothstep(0.72, 0.95, mid.b) * 0.35 + steep * 0.35);
	land_c = mix(land_c, vec3(0.46, 0.50, 0.56), smoothstep(0.0, 260.0, v_at.y - snow_line + (big.g - 0.5) * 420.0 + (mid.g - 0.5) * 160.0) * (1.0 - steep * sheer));
	land_c *= 0.86 + 0.28 * fine.a;
	float rough = mix(0.95, 0.42, step(0.5, snow) * step(snow, 1.5) * (0.4 + 0.6 * mid.a)), wetness = smoothstep(3.0, 0.2, v_at.y - water);
	land_c = mix(land_c, mix(land_c, soil * 1.15, 0.6) * 0.62, wetness * (1.0 - steep)); rough = mix(rough, 0.35, wetness);
	vec3 light = vec3(0.0); vec3 col = land_c; float metal = 0.0;
	if (dwellings > 0.0 && up < 0.72) {
		// Homes and galleries cut into the rock.
		vec2 q = vec2(abs(v_n.x) > abs(v_n.z) ? p.y : p.x, v_at.y) / vec2(4.2, 5.0), cell = floor(q), f = fract(q); float where = smoothstep(0.52, 0.72, texture(noise, cell * vec2(0.011, 0.021)).r) * step(6.0, v_at.y - max(water, 0.0)) * smoothstep(210.0, 120.0, v_at.y - max(water, 0.0)) * (1.0 - ceiling);
		float open = step(0.28, f.x) * step(f.x, 0.72) * step(0.2, f.y) * step(f.y, 0.75) * step(0.35, hash(cell)) * where, soft = smoothstep(0.35, 1.2, px / 3.0);
		open = mix(open, 0.17 * where, soft); col = mix(col, vec3(0.02), open * 0.8); light += lamp_tint * open * step(0.35, fract(hash(cell) * 13.0)) * mix(0.35, 1.5, max(night, gloom));
	}

	if (veins > 0.0) { vec2 q = vec2(p.x * 0.7 + p.y * 0.7, v_at.y) * 0.02; float n = texture(noise, q + mid.rg * 0.05).b, v = smoothstep(0.016, 0.0, abs(n - 0.52)) * smoothstep(0.35, 0.6, texture(noise, q * 0.31).r) * veins; col = mix(col, vec3(0.75, 0.82, 0.9), v * 0.8); rough = mix(rough, 0.3, v); light += vec3(0.35, 0.45, 0.6) * v * (0.25 + 0.75 * smoothstep(0.6, 0.9, fine.g)); }
	if (melt.w > 0.0) { float m = 1.0 - smoothstep(0.0, melt.w, distance(v_at, melt.xyz) + (mid.r - 0.5) * melt.w * 0.35), crack = smoothstep(0.12, 0.0, abs(texture(noise, (p + v_at.yy) * 0.018 + clock * 0.0006).g - 0.5)); light += vec3(1.0, 0.30, 0.05) * m * m * (0.25 + 2.4 * crack + 3.0 * m * m); col *= 1.0 - 0.6 * m; }

	// The city.
	vec2 uv = p / (2.0 * span) + 0.5; float road_at = -16.0, seen = step(abs(uv.x - 0.5), 0.499) * step(abs(uv.y - 0.5), 0.499) * (1.0 - ceiling); vec4 t = texture(plan, uv);
	float d = (t.r * 255.0 - 128.0) / 8.0, w = (t.b * 255.0 - 128.0) / 8.0, blur = max(px, 0.12); if (exact > 0.5) { d = texture(kerbs, uv).r; blur = max(px, 0.03); }
	float inside = smoothstep(-blur, blur, d), town = seen * max(smoothstep(-15.4, -12.0, d), deck), way = seen * smoothstep(-blur, blur, w) * (1.0 - inside), kerb = seen * smoothstep(-2.6 - blur, -2.6 + blur, d) * (1.0 - inside);
	float near = smoothstep(260.0, 60.0, away), close = smoothstep(60.0, 12.0, away);
	// Pavement slabs, only as fine as the eye can follow.
	vec2 slab = fract(p / 1.5) - 0.5, plate = fract(p / 6.0) - 0.5; float joint = max(line(abs(slab.x), 0.5, 0.012, px / 1.5), line(abs(slab.y), 0.5, 0.012, px / 1.5)) * close, seam = max(line(abs(plate.x), 0.5, 0.006, px / 6.0), line(abs(plate.y), 0.5, 0.006, px / 6.0)) * near;
	vec3 road = street * (0.80 + 0.36 * mid.r) * (0.9 + 0.2 * fine.a) * (1.0 - 0.12 * seam);
	vec3 walk = paving * 0.70 * (0.90 + 0.14 * mid.a) * (0.92 + 0.14 * hash(floor(p / 1.5))) * (1.0 - 0.35 * joint);
	vec3 yard = mix(mix(soil, street, 0.55) * (0.75 + 0.45 * mid.g), walk, smoothstep(0.15, 0.6, t.a));
	float mosaic = smoothstep(0.92, 0.99, t.a) * inside; vec2 m = fract(p / 12.0) - 0.5; float star = min(abs(abs(m.x) + abs(m.y) - 0.5), abs(max(abs(m.x), abs(m.y)) - 0.32));
	yard = mix(yard, mix(paving * 0.78, mix(paving * 0.32, owner * 0.7, 0.25), (1.0 - smoothstep(0.018, 0.018 + px / 8.0, star)) * mix(1.0, 0.15, smoothstep(0.6, 4.0, px))) * (0.92 + 0.12 * fine.r), mosaic);
	float garden = smoothstep(0.35, 0.65, t.g + (mid.r - 0.5) * 0.7) * inside * smoothstep(1.2, 2.2, d); vec3 lawn = green * mix(0.52, 0.90, fine.r) * (0.9 + 0.25 * mid.a);
	yard = mix(yard, lawn, garden * (1.0 - mosaic));
	vec3 ribbon = vec3(0.0); vec3 built = mix(road, walk, kerb); built = mix(built, yard, inside);
	if (sorted > 0.5 && kerb > 0.0) {
		// Five ribbons, the highest beside the houses and the red one, the narrowest, along the gutter.
		float o = -d; int r = o < 0.85 ? 0 : o < 1.28 ? 1 : o < 1.72 ? 2 : o < 2.15 ? 3 : 4; vec3 mark = r == 0 ? mix(vec3(0.62, 0.70, 0.80), vec3(0.95, 0.62, 0.16), step(0.7, t.a)) : r == 1 ? vec3(0.05, 0.36, 0.62) : r == 2 ? vec3(0.40, 0.44, 0.48) : r == 3 ? vec3(0.90, 0.36, 0.06) : vec3(0.78, 0.05, 0.03);
		float rim = r == 0 ? 0.85 : r == 1 ? 1.28 : r == 2 ? 1.72 : r == 3 ? 2.15 : 2.56, seam_ = line(o, rim, 0.02, px) * min(1.0, 0.12 / px + 0.1) * smoothstep(420.0, 90.0, away), dirt = (1.0 - t.a) * smoothstep(0.35, 0.8, mid.g * 0.6 + fine.r * 0.4);
		built = mix(built, mix(walk, mark * luma(walk) * 1.6, 0.30 * (1.0 - 0.6 * dirt)), kerb * smoothstep(700.0, 200.0, away)); built = mix(built, mark * 0.6, seam_ * (0.95 - 0.4 * dirt)); ribbon = mark * seam_ * kerb * town;
	}
	float edge = line(d, -2.6, 0.10, px) * near; built = mix(built, paving * 0.5, edge * 0.7);
	built = mix(built, soil * 0.7, 0.18 * smoothstep(0.55, 0.9, mid.g) * (1.0 - deck));
	float cover = max(town, way); col = mix(col, mix(road, built, step(0.001, town)), cover); rough = mix(rough, mix(0.88, 0.55, mosaic) - 0.14 * mid.g, cover); light *= 1.0 - cover; metal = deck * 0.35 * cover * (1.0 - garden);
	if (way > 0.0) col = mix(col, road, way * (1.0 - kerb) * (1.0 - smoothstep(-15.0, -13.0, d) * 0.0));

	// Lamps make pools of light along the pavements, and thin lines of light run along the kerbs.
	float dark = max(night, gloom), lit = cover * (smoothstep(-9.0, -1.0, d) * (1.0 - inside) * (0.14 + 0.95 * smoothstep(0.42, 0.72, texture(noise, p * 0.017).g)) + inside * 0.35 * smoothstep(7.0, 0.0, d) + mosaic * 0.5 + way * 0.15 + 0.16 * (1.0 - inside));
	light += col * lamp_tint * lit * dark * 0.95 + lamp_tint * line(d, -2.9, 0.09, px) * (1.0 - smoothstep(400.0, 1500.0, away)) * dark * smoothstep(0.55, 0.9, t.a + 0.3) * 0.9 * town;

	light += ribbon * dark * 0.7;
	float scar = texture(scars, uv).r * seen; col *= 1.0 - 0.86 * scar; rough = mix(rough, 1.0, scar); light = light * (1.0 - scar) + vec3(1.0, 0.25, 0.04) * smoothstep(0.8, 1.0, scar) * smoothstep(0.6, 0.95, fine.g) * 1.4;

	// Snow first covers the open ground and then the pavements. Rain darkens everything and stands in puddles, which mirror the sky.
	float open_sky = 1.0 - ceiling, white = frost * open_sky * smoothstep(0.55, 0.85, up) * smoothstep(1.15, 0.55, (fine.r * 0.35 + mid.b * 0.65) * (1.0 + cover * (1.0 - inside) * 0.55) + (1.0 - frost) * 0.9); col = mix(col, vec3(0.60, 0.65, 0.72) * (0.9 + 0.14 * fine.g), white * mix(1.0, 0.72, cover)); rough = mix(rough, 0.8, white);
	float damp = wet * open_sky * (1.0 - white), puddle = damp * smoothstep(0.985, 0.998, up) * smoothstep(0.52 - 0.08 * cover, 0.62 - 0.05 * cover, mid.r * 0.7 + fine.b * 0.3) * smoothstep(900.0, 250.0, away); col *= 1.0 - 0.42 * damp; col = mix(col, col * 0.45, puddle); rough = mix(mix(rough, min(rough, 0.46), damp), 0.06, puddle); light *= 1.0 + 0.5 * damp;
	ALBEDO = dim(col); ROUGHNESS = max(rough, mix(0.42, 0.06, puddle)); METALLIC = metal; SPECULAR = 0.25; EMISSION = light;
	float bump = close * 0.35 * (1.0 - cover * 0.6) + 0.55 * (1.0 - cover) * smoothstep(2500.0, 300.0, away);
	vec2 g = (texture(noise, p * 0.033).rg - 0.5) * bump + (fine.ga - 0.5) * bump * 0.6; g *= 1.0 - puddle * 0.9; if (puddle > 0.0 && away < 60.0 && wet > 0.9) { vec2 c = floor(p * 1.3), f = fract(p * 1.3) - 0.5 - (vec2(hash(c), hash(c + 5.0)) - 0.5) * 0.5; float t = fract(clock * 1.1 + hash(c + 9.0)), r = length(f); g += f / max(r, 0.01) * sin((r - t * 0.5) * 50.0) * smoothstep(0.06, 0.0, abs(r - t * 0.5)) * (1.0 - t) * 0.12 * puddle; }
	NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(g.x, 0.0, g.y, 0.0)).xyz);
	vec3 view = (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz, nw = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz; RADIANCE = vec4(mirror_sky(reflect(-view, nw), rough) * mix(0.6, 1.0, puddle), 1.0); IRRADIANCE = vec4(around(nw), 1.0);
	FOG = haze(v_at, CAMERA_POSITION_WORLD);
}
