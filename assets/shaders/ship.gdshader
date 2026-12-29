// The skin of all ships. tools/modelkit.py and tools/make_ships.py explain what the vertices carry. One material draws a whole crowd of one kind, in the paints of any House.
// INSTANCE_CUSTOM of a crowd = (number of the paint + half the share of its lights that burn, power of the engines, number of the paint that takes over + a random part, how far from the stern it has come)
shader_type spatial;
render_mode unshaded, cull_back;
#include "res://assets/shaders/paint.gdshaderinc"

uniform vec3 sun = vec3(-0.52, 0.5, 0.69);   // in the space of the camera, like everything here
uniform vec3 sun_tint = vec3(1.0, 0.96, 0.90);
uniform float grain = 150.0;                 // windows per unit of the model
uniform vec3 bounce = vec3(0.0);             // light from the ground of the planet below, and where it comes from
uniform vec3 below = vec3(0.0, -1.0, 0.0);
uniform vec4 haze = vec4(0.0);               // color of the air and how much of it lies in one unit of distance
uniform bool crowd = false;
uniform vec4 single = vec4(0.45, 0.6, 0.0, 0.0);   // the same four numbers for a ship on its own
uniform bool sun_in_world = false;           // for scenes in which the camera turns
uniform vec3 coat_main[16]; uniform vec3 coat_second[16]; uniform vec3 coat_trim[16]; uniform vec3 coat_mark[16]; uniform float coat_sign[16];
uniform sampler2DArray signs : filter_linear_mipmap_anisotropic, repeat_disable;
varying vec3 v_n; varying flat vec3 v_sun; varying flat vec3 v_main; varying flat vec3 v_second; varying vec3 v_trim; varying vec3 v_mark; varying flat vec4 v_state;   // sign, sign that takes over, lights, power
varying vec2 v_seed; varying float v_front;

float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + 1.0), f.x), f.y); }

void vertex() {
	vec4 own = crowd ? INSTANCE_CUSTOM : single; int a = int(own.x + 0.001), b = int(own.z + 0.001);
	v_n = mat3(VIEW_MATRIX) * (mat3(MODEL_MATRIX) * NORMAL); v_sun = sun_in_world ? mat3(VIEW_MATRIX) * sun : sun;
	v_main = coat_main[a]; v_second = coat_second[a]; v_front = own.w > 0.0 ? smoothstep(-0.02, 0.02, VERTEX.z - 0.52 + own.w * 1.04) : 0.0; v_trim = mix(coat_trim[a], coat_trim[b], v_front); v_mark = mix(coat_mark[a], coat_mark[b], v_front);
	v_state = vec4(coat_sign[a], coat_sign[b], min(fract(own.x + 0.001) * 2.05, 1.0), own.y); v_seed = vec2(fract(own.z + 0.001) * 37.0);
}

void fragment() {
	vec3 n = normalize(v_n + vec3(0.0, 0.0, 1e-5)), v = vec3(0.0, 0.0, 1.0); float kind = UV2.x, mark = UV2.y, lights = v_state.z; vec3 col;
	if (kind > 1.0) {
		// Lamps. The engines are the cold ones, and they follow the power of their ship.
		bool jet = kind > 4.0 && COLOR.b > COLOR.r; float on = mark > 0.02 ? 0.12 + 1.3 * pow(0.5 + 0.5 * sin(TIME * 2.6 + mark * 6.283 + v_seed.x), 12.0) : 1.0; on *= jet ? v_state.w : mix(0.04, 1.0, lights);
		vec3 c = mark < -0.5 ? v_trim * 1.3 + 0.06 : COLOR.rgb; c = sqrt(mix(c, vec3(1.0), 0.25 * step(3.0, kind))) * (kind - 1.0) * on;
		// Too much light turns white, not into another color.
		float most = max(max(c.r, c.g), max(c.b, 1.0)); col = c / most + (most - 1.0) * 0.35;
	} else {
		float ao = COLOR.a, slot = floor(max(mark, 0.0) + 0.02), glow = max(mark - slot, 0.0), painted = step(0.5, slot); vec3 base = COLOR.rgb;
		base = slot > 2.5 ? base * v_second * 1.35 : slot > 1.5 ? base * v_main * 1.35 : slot > 0.5 ? base * v_trim * 1.15 : base;
		if (kind < -1.5) {
			// The crest, a little worn.
			float a = mix(texture(signs, vec3(UV, v_state.x)).a, texture(signs, vec3(UV, v_state.y)).a, v_front); if (a < 0.02) discard; base = mix(v_second * 1.05, v_mark * 1.25, a) * (0.86 + 0.2 * noise(UV * 34.0)); kind = 0.0;
		} else {
			// Panels, in two sizes, and streaks of dirt. Lines thinner than a pixel fade away instead of flickering.
			vec2 cell = UV * grain * vec2(0.10, 0.20), at = fract(cell), wide = fwidth(cell); float fine = clamp(1.0 - max(wide.x, wide.y) * 1.3, 0.0, 1.0), tone = hash(floor(cell) + 3.0);
			vec2 gap = smoothstep(vec2(0.0), wide * 1.1 + 0.018, min(at, 1.0 - at)); base *= mix(1.0, (0.80 + 0.34 * tone) * mix(slot == 1.0 ? 0.80 : 0.58, 1.0, gap.x * gap.y), fine);
			vec2 big = floor(UV * grain * vec2(0.025, 0.05)); float bigger = clamp(1.0 - max(wide.x, wide.y) * 0.35, 0.0, 1.0); base *= mix(1.0, 0.80 + 0.36 * hash(big + 11.0), bigger);
			base *= mix(1.0, 0.78 + 0.40 * noise(UV * grain * vec2(0.016, 0.13) + v_seed), bigger * 0.8);
			// No two panels lie quite the same way, so they catch the light one after another.
			n = normalize(n + (vec3(hash(floor(cell) + 21.0), hash(floor(cell) + 43.0), 0.5) - 0.5) * 0.10 * fine + (vec3(hash(big + 5.0), hash(big + 9.0), 0.5) - 0.5) * 0.09 * bigger);
		}
		vec3 r = reflect(-v, n); float d = max(dot(n, v_sun), 0.0), s = max(dot(r, v_sun), 0.001), rim = pow(1.0 - clamp(n.z, 0.0, 1.0), 3.0), shade = mix(ao, 1.0, 0.2), dull = dot(base, vec3(0.33));
		vec3 sky = mix(vec3(0.016, 0.022, 0.040), vec3(0.19, 0.23, 0.33), smoothstep(-0.5, 1.0, r.y * 0.6 - r.x * 0.5));
		float fill = max(dot(n, vec3(0.78, -0.10, 0.62)), 0.0);
		col = base * (sun_tint * d * 2.0 * shade + (vec3(0.11, 0.125, 0.165) + 0.10 * n.z + vec3(0.13, 0.17, 0.26) * fill) * ao);
		col += (sky * (0.22 + base * 0.9) + rim * vec3(0.13, 0.17, 0.25) + vec3(0.012, 0.016, 0.026) * fill) * ao;
		// Black hulls live from the light that slides over them.
		col += (pow(s, 9.0) * 0.16 + pow(s, 26.0) * 0.42 + pow(s, 90.0) * 0.9) * mix(vec3(1.0), base * 1.4, 0.5) * sun_tint * ao * step(0.0, dot(n, v_sun)); col += sun_tint * d * shade * 0.045;
		col += (base * 1.1 + 0.02) * bounce * max(dot(n, below) * 0.7 + 0.3, 0.0) * ao;
		// Windows, deck by deck. Those too small to see become an even glow.
		vec2 wc = (UV + v_seed) * grain * vec2(1.0, 0.8), wa = fract(wc); float ww = max(fwidth(wc.x), fwidth(wc.y)), lit = max(kind, 0.0), deck = hash(vec2(floor(wc.y), floor(wc.x * 0.03)) + 2.0), room = step(1.0 - lit * (deck > 0.45 ? 1.35 : 0.22), hash(floor(wc)));
		float pane = step(0.16, wa.x) * step(wa.x, 0.84) * step(0.28, wa.y) * step(wa.y, 0.72); vec3 lamp = mix(vec3(1.0, 0.70, 0.36), vec3(0.72, 0.86, 1.0), step(0.80, hash(floor(wc) + 7.0))); float band = mix(deck > 0.45 ? 1.35 : 0.22, 0.86, smoothstep(0.30, 0.90, ww));
		col += mix(lamp * room * pane * 1.9, vec3(1.0, 0.76, 0.46) * lit * band * 0.24, smoothstep(0.26, 0.62, ww)) * (0.35 + 0.65 * (1.0 - d)) * lights;
		// Lamps nearby, baked into the vertices.
		col += (base * 1.6 + 0.05) * vec3(1.0, 0.72, 0.42) * glow * 1.7 * lights;
		// Painted metal never glows by itself. Only lamps and the brightest glints do.
		col = (1.0 - exp(-col * 1.45)) * 0.97 + max(col - 2.6, 0.0) * 0.3;
	}
	col = mix(col, haze.rgb, 1.0 - exp(-max(-VERTEX.z, 0.0) * haze.a)); ALBEDO = paint(col, OUTPUT_IS_SRGB);
}
