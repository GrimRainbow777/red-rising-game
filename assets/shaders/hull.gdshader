// Painted metal, rock and lamps of ships and stations. tools/modelkit.py explains what the vertices carry. One material serves a whole crowd of models.
shader_type spatial;
render_mode unshaded, cull_back;
#include "res://assets/shaders/paint.gdshaderinc"

uniform vec3 sun = vec3(-0.52, 0.5, 0.69);   // in the space of the camera, like everything here
uniform float grain = 150.0;                // windows per unit of the model
uniform float light = 1.0;
uniform float hover = 0.0;
uniform mat3 upright = mat3(1.0);            // takes back the slant of a node that cancels the stretch of perspective, so that the light stays true
uniform vec3 bounce = vec3(0.0);            // light from the ground of the planet below, and where it comes from
uniform vec3 below = vec3(0.0, -1.0, 0.0);
uniform vec3 house = vec3(0.45, 0.48, 0.54);   // linear, like the paint in the vertices
uniform float tinge = 0.0;                  // how much of the color of the House lies over the whole hull
uniform bool crowd = false;                 // the color of the House and the power of the engines come from each instance
uniform bool sun_in_world = false;          // for scenes in which the camera turns
varying vec3 v_n;
varying flat vec4 v_house;
varying flat vec3 v_sun;

float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }

void vertex() {
	v_n = upright * (mat3(VIEW_MATRIX) * (mat3(MODEL_MATRIX) * NORMAL)); v_sun = sun_in_world ? mat3(VIEW_MATRIX) * sun : sun;
	v_house = crowd ? INSTANCE_CUSTOM : vec4(house, 1.0);
}

void fragment() {
	vec3 n = normalize(v_n + vec3(0.0, 0.0, 1e-5)), v = vec3(0.0, 0.0, 1.0);
	float kind = UV2.x, blink = UV2.y;
	if (kind > 1.0) {
		// Lamps. The engines are the cold ones, and they follow the power of their ship.
		float on = blink > 0.0 ? 0.12 + 1.3 * pow(0.5 + 0.5 * sin(TIME * 2.6 + blink * 6.283), 12.0) : 1.0;
		vec3 c = blink < 0.0 ? v_house.rgb * 1.2 + 0.08 : COLOR.rgb; c = sqrt(mix(c, vec3(1.0), 0.25 * step(3.0, kind))) * (kind - 1.0) * on * light * (kind > 4.0 && crowd ? v_house.a : 1.0);
		// Too much light turns white, not into another color.
		float most = max(max(c.r, c.g), max(c.b, 1.0)); ALBEDO = paint(c / most + (most - 1.0) * 0.35, OUTPUT_IS_SRGB);
	} else {
		float ao = COLOR.a, stone = step(kind, -0.5), mask = step(0.98, blink), glow = max(blink - mask, 0.0);
		vec3 base = mix(COLOR.rgb, COLOR.rgb * v_house.rgb * 1.35, mask); base = mix(base, base * (v_house.rgb * 1.25 + 0.10), tinge * (1.0 - mask));
		// Panels, in two sizes. Lines thinner than a pixel fade away instead of flickering.
		vec2 cell = UV * grain * vec2(0.10, 0.20), at = fract(cell), wide = fwidth(cell); float fine = clamp(1.0 - max(wide.x, wide.y) * 1.3, 0.0, 1.0) * (1.0 - stone), tone = hash(floor(cell) + 3.0);
		vec2 gap = smoothstep(vec2(0.0), wide * 1.1 + 0.018, min(at, 1.0 - at)); base *= mix(1.0, (0.84 + 0.28 * tone) * mix(0.66, 1.0, gap.x * gap.y), fine);
		vec2 big = floor(UV * grain * vec2(0.025, 0.05)); float bigger = clamp(1.0 - max(wide.x, wide.y) * 0.35, 0.0, 1.0); base *= mix(1.0, 0.86 + 0.28 * hash(big + 11.0), bigger * (1.0 - stone));
		vec3 r = reflect(-v, n); float d = max(dot(n, v_sun), 0.0), s = max(dot(r, v_sun), 0.001), rim = pow(1.0 - clamp(n.z, 0.0, 1.0), 3.0), shade = mix(ao, 1.0, 0.25);
		vec3 sky = mix(vec3(0.018, 0.025, 0.045), vec3(0.17, 0.21, 0.31), smoothstep(-0.5, 1.0, r.y * 0.6 - r.x * 0.5)) * (1.0 - stone);
		vec3 col = base * (vec3(1.0, 0.96, 0.90) * d * 1.9 * shade + (vec3(0.075, 0.086, 0.115) + 0.08 * n.z) * ao);
		col += (sky * (0.22 + base * 0.9) + rim * vec3(0.10, 0.13, 0.20) * mix(1.0, 0.5, stone)) * ao;
		col += (pow(s, 16.0) * 0.55 + pow(s, 70.0) * 1.5) * mix(vec3(1.0), base, 0.45) * ao * (1.0 - stone) * step(0.0, dot(n, v_sun));
		col += base * bounce * max(dot(n, below) * 0.7 + 0.3, 0.0) * ao;
		// Windows. Those too small to see become an even glow.
		vec2 wc = UV * grain * vec2(1.0, 0.8), wa = fract(wc); float ww = max(fwidth(wc.x), fwidth(wc.y)), room = step(1.0 - max(kind, 0.0), hash(floor(wc)));
		float pane = step(0.16, wa.x) * step(wa.x, 0.84) * step(0.28, wa.y) * step(wa.y, 0.72); vec3 lamp = mix(vec3(1.0, 0.70, 0.36), vec3(0.72, 0.86, 1.0), step(0.82, hash(floor(wc) + 7.0)));
		col += mix(lamp * room * pane * 1.9, vec3(1.0, 0.76, 0.46) * max(kind, 0.0) * 0.52, smoothstep(0.20, 0.62, ww)) * (0.30 + 0.70 * (1.0 - d));
		// Lamps nearby, baked into the vertices.
		col += (base * 1.6 + 0.05) * vec3(1.0, 0.72, 0.42) * glow * 1.7;
		col += (base * 0.35 + 0.03) * hover;
		col *= light; ALBEDO = paint(col * (1.0 + col * 0.12) / (1.0 + col * 0.42), OUTPUT_IS_SRGB);
	}
}
