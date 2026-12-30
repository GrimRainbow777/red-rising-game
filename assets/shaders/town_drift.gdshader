// What floats or falls in the air around the camera: dust, petals, snow, ash or rain. The copies fill a box that moves along, each at a random place in it.
// Two materials use this: "drift" for what is always there, and "fall" for the weather, see CityWeather.
shader_type spatial;
render_mode depth_draw_never, cull_disabled, shadows_disabled, unshaded, skip_vertex_transform;
#include "res://assets/shaders/town.gdshaderinc"
uniform float kind = 1.0;                                    // the numbers of Drift in CityLook
uniform float amount = 1.0;                                  // share of the copies that are shown
uniform float pace = 1.0;                                    // how heavy things are: on a small moon rain falls slowly
uniform float size = 1.0;                                    // and its drops are large
uniform vec3 dust_tint : source_color = vec3(0.0);           // color of the dust or of the petals, black for the usual one
varying float v_a; varying vec3 v_c;

void vertex() {
	vec4 r = INSTANCE_CUSTOM; float t = clock; bool dust = kind < 1.5, snow = kind > 1.5 && kind < 2.5, ash = kind > 2.5 && kind < 3.5, rain = kind > 3.5 && kind < 4.5, petal = kind > 4.5; float blow = max(gale, 0.4);
	float box = rain ? 28.0 : snow ? 32.0 : 46.0; vec3 fall = rain ? vec3(2.4 * blow, -21.0 * pace, 1.1 * blow) : snow ? vec3(0.9 * blow, -1.5 * mix(0.55, 1.0, pace), 0.4) : ash ? vec3(0.7, -0.6, 0.3) : petal ? vec3(1.1, -0.55, 0.4) : vec3(1.3 * blow * blow, 0.05, 0.5 * blow);
	vec3 at = r.xyz * box + fall * t * (0.8 + 0.4 * r.w) + vec3(sin(t * 0.7 + r.w * 40.0), sin(t * 0.9 + r.x * 40.0) * 0.5, cos(t * 0.6 + r.y * 40.0)) * (rain ? 0.0 : 0.9), eye = CAMERA_POSITION_WORLD; at = eye + mod(at - eye, vec3(box)) - box * 0.5;
	float big = (rain ? 0.50 * mix(0.45, 1.0, pace) : petal ? 0.05 : snow ? 0.045 : ash ? 0.028 : 0.022) * mix(1.0, size, rain ? 0.55 : 0.35); vec3 e = (VIEW_MATRIX * vec4(at, 1.0)).xyz; float away = -e.z, s = sin(t * 2.0 * r.w + r.x * 30.0), c = cos(t * 2.0 * r.w + r.x * 30.0);
	vec2 q = rain ? VERTEX.xy : mat2(vec2(c, s), vec2(-s, c)) * VERTEX.xy * vec2(1.0, petal ? 0.35 + 0.6 * abs(sin(t * 1.7 + r.y * 20.0)) : 1.0);
	float dot_size = 2.0 * away / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y), wide = 1.0;                       // the size of a pixel out there: nothing gets thinner than that, only fainter
	if (rain) { vec2 way = (VIEW_MATRIX * vec4(normalize(fall), 0.0)).xy; float w = 0.0085 * size, least = dot_size * 0.75; wide = clamp(w / least + 0.35, 0.0, 1.0); VERTEX = e + vec3(way * -q.y * big + vec2(way.y, -way.x) * VERTEX.x * max(w, least), 0.0); } else VERTEX = e + vec3(q * big, 0.0);
	if (dust && size > 0.5 && dust_tint.r > 0.0) { vec2 way = (VIEW_MATRIX * vec4(normalize(fall), 0.0)).xy; VERTEX.xy += way * q.x * big * 5.0; }
	v_a = smoothstep(rain ? 2.0 : ash ? 3.0 : 0.6, rain ? 6.0 : ash ? 9.0 : 3.0, away) * smoothstep(box * 0.55, box * 0.3, away) * (rain ? 0.6 * wide : dust ? 0.35 : ash ? 0.7 : 0.9) * step(fract(r.w * 7.3), amount); vec3 day = sky_low * 0.6 + sun_tint * sun_power * 0.5 + lamp_tint * night * 0.12;
	v_c = day * (petal ? mix(mix(vec3(1.0, 0.72, 0.80), vec3(1.0, 0.95, 0.92), r.z), dust_tint * (0.7 + 0.6 * r.z), step(0.001, dust_tint.r)) : ash ? vec3(0.30, 0.27, 0.25) : dust ? mix(land * 1.6 + 0.2, dust_tint * 1.5, step(0.001, dust_tint.r)) : vec3(0.95)) + vec3(0.4, 0.45, 0.6) * flash; if (rain) v_c = v_c * 1.5 + 0.08; if (snow) v_c = v_c * 1.6 + 0.06; if (ash && r.w > 0.9) v_c = vec3(2.4, 0.6, 0.1);
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0; ALBEDO = v_c;
	// A petal is narrow at the stalk, has a notch at the other end, and is a little hollow.
	if (kind > 4.5) { float r = length(vec2(p.x, p.y * (1.45 - 0.55 * p.x))) + 0.30 * smoothstep(0.35, 0.0, abs(p.y)) * smoothstep(0.35, 1.0, p.x); ALBEDO = v_c * (0.72 + 0.38 * smoothstep(0.0, 0.8, abs(p.y)) + 0.16 * p.x); ALPHA = v_a * smoothstep(1.0, 0.86, r); }
	else ALPHA = v_a * smoothstep(1.0, 0.55, kind > 3.5 && kind < 4.5 ? max(abs(p.x), abs(p.y)) : length(p) * (kind > 2.5 && kind < 3.5 ? 1.25 + 0.45 * sin(atan(p.y, p.x) * 3.0 + v_c.r * 90.0) : 1.0));
}
