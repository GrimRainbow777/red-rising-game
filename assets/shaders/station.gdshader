// Painted metal for stations and ships: panels, small lit windows, light strips, and a fake sky to reflect.
shader_type spatial;
render_mode unshaded, cull_back;

uniform vec3 sun = vec3(-0.52, 0.5, 0.69);   // in the space of the camera
uniform float light = 1.0;
uniform float hover = 0.0;
uniform mat3 turn = mat3(1.0);              // how the station is turned towards the camera
varying vec2 v_glow;
varying vec3 v_n;

float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }

// The node may be slanted to cancel the stretch of perspective, so normals come from the clean turn instead.
void vertex() { v_glow = UV2; v_n = turn * NORMAL; }

void fragment() {
	vec3 n = v_n / max(length(v_n), 0.001), v = vec3(0.0, 0.0, 1.0), r = reflect(-v, n);
	vec2 cell = UV * vec2(9.0, 18.0), at = fract(cell), wide = fwidth(cell);
	float tone = hash(floor(cell) + 3.0);
	float fine = clamp(1.0 - max(wide.x, wide.y) * 1.2, 0.0, 1.0);
	vec2 gap = smoothstep(vec2(0.0), wide * 1.2 + 0.03, min(at, 1.0 - at));
	vec3 base = COLOR.rgb * mix(1.0, (0.72 + 0.5 * tone) * mix(0.55, 1.0, gap.x * gap.y), fine);
	float d = max(dot(n, sun), 0.0), s = max(dot(r, sun), 0.001);
	vec3 sky = mix(vec3(0.020, 0.028, 0.050), vec3(0.16, 0.20, 0.30), smoothstep(-0.5, 1.0, r.y * 0.6 - r.x * 0.5));
	vec3 col = base * (vec3(1.0, 0.96, 0.90) * d * 1.55 + 0.055) + sky * (0.25 + base * 0.9) + (pow(s, 18.0) * 0.8 + pow(s, 70.0) * 1.4) * mix(vec3(1.0), base, 0.4);
	col += pow(1.0 - max(dot(n, v), 0.0), 3.0) * vec3(0.10, 0.13, 0.20);
	// Windows. COLOR.a is how many of them are lit.
	vec2 wc = UV * vec2(34.0, 26.0), wa = fract(wc); float ww = max(fwidth(wc.x), fwidth(wc.y));
	float pane = step(0.18, wa.x) * step(wa.x, 0.82) * step(0.30, wa.y) * step(wa.y, 0.74);
	float lit = step(1.0 - COLOR.a, hash(floor(wc)));
	vec3 lamp = mix(vec3(1.0, 0.74, 0.40), vec3(0.75, 0.88, 1.0), step(0.8, hash(floor(wc) + 7.0)));
	col += lamp * lit * mix(pane * 1.5, 0.30, smoothstep(0.5, 1.4, ww)) * (0.35 + 0.65 * (1.0 - d));
	col = mix(col * light, COLOR.rgb * v_glow.x * (0.88 + 0.12 * sin(TIME * 2.0 + v_glow.y)), step(0.001, v_glow.x));
	col += (base * 0.35 + 0.03) * hover;
	ALBEDO = col * (1.0 + col * 0.12) / (1.0 + col * 0.42);
}
