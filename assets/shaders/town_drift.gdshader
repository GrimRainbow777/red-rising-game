// What floats in the air around the camera: dust, petals, snow, ash or rain. The copies fill a box that moves along, each at a random place in it.
shader_type spatial;
render_mode depth_draw_never, cull_disabled, shadows_disabled, unshaded, skip_vertex_transform;
#include "res://assets/shaders/town.gdshaderinc"
uniform float kind = 1.0;                                    // the numbers of Drift in CityLook
varying float v_a; varying vec3 v_c;

void vertex() {
	vec4 r = INSTANCE_CUSTOM; float t = clock; bool dust = kind < 1.5, snow = kind > 1.5 && kind < 2.5, ash = kind > 2.5 && kind < 3.5, rain = kind > 3.5 && kind < 4.5, petal = kind > 4.5;
	float box = rain ? 34.0 : 46.0; vec3 fall = rain ? vec3(3.0, -21.0, 1.5) : snow ? vec3(0.8, -1.1, 0.4) : ash ? vec3(0.7, -0.6, 0.3) : petal ? vec3(1.1, -0.55, 0.4) : vec3(1.3, 0.05, 0.5);
	vec3 at = r.xyz * box + fall * t * (0.7 + 0.6 * r.w) + vec3(sin(t * 0.7 + r.w * 40.0), sin(t * 0.9 + r.x * 40.0) * 0.5, cos(t * 0.6 + r.y * 40.0)) * (rain ? 0.0 : 0.9), eye = CAMERA_POSITION_WORLD; at = eye + mod(at - eye, vec3(box)) - box * 0.5;
	float size = rain ? 0.35 : petal ? 0.05 : snow ? 0.035 : ash ? 0.045 : 0.022; vec3 e = (VIEW_MATRIX * vec4(at, 1.0)).xyz; float away = -e.z, s = sin(t * 2.0 * r.w + r.x * 30.0), c = cos(t * 2.0 * r.w + r.x * 30.0);
	vec2 q = rain ? vec2(VERTEX.x * 0.012, VERTEX.y) : mat2(vec2(c, s), vec2(-s, c)) * VERTEX.xy * vec2(1.0, petal ? 0.35 + 0.6 * abs(sin(t * 1.7 + r.y * 20.0)) : 1.0); VERTEX = e + vec3(q * size, 0.0); if (rain) VERTEX.xy += (VIEW_MATRIX * vec4(fall, 0.0)).xy * q.y * 0.010;
	v_a = smoothstep(0.6, 3.0, away) * smoothstep(box * 0.55, box * 0.3, away) * (rain ? 0.28 : dust ? 0.35 : 0.9); vec3 day = sky_low * 0.6 + sun_tint * sun_power * 0.5 + lamp_tint * night * 0.12;
	v_c = day * (petal ? mix(vec3(1.0, 0.72, 0.80), vec3(1.0, 0.95, 0.92), r.z) : ash ? vec3(0.16, 0.14, 0.13) : dust ? land * 1.6 + 0.2 : vec3(0.95)); if (ash && r.w > 0.9) v_c = vec3(2.4, 0.6, 0.1);
}

void fragment() { vec2 p = UV * 2.0 - 1.0; ALBEDO = v_c; ALPHA = v_a * smoothstep(1.0, 0.55, kind > 3.5 && kind < 4.5 ? abs(p.y) : length(p)); }
