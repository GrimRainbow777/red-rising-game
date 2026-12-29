// The sky above a besieged city, seen from below its clouds. The camera stands at a height of `high` units of a hundred meters.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "res://assets/shaders/paint.gdshaderinc"
#include "res://assets/shaders/war_noise.gdshaderinc"

uniform mat3 look = mat3(1.0); uniform vec2 span = vec2(1.0, 0.6); uniform vec3 eye = vec3(0.0); uniform vec3 sun = vec3(0.0, 0.3, 1.0);
uniform vec3 zenith = vec3(0.10, 0.16, 0.28); uniform vec3 horizon = vec3(0.42, 0.34, 0.30); uniform float covered = 0.6; uniform float roof = 34.0;   // height of the clouds
uniform float burn = 0.0; uniform vec4 flash = vec4(0.0); uniform float clock = 0.0; uniform int fine = 1; uniform vec3 shield = vec3(0.4, 0.7, 1.0); uniform float shine = 0.0;
varying vec2 v_at;
void vertex() { v_at = VERTEX.xy; }

void fragment() {
	vec3 d = look * normalize(vec3(v_at * span, -1.0)); float up = d.y; int rounds = fine > 0 ? 6 : 3;
	vec3 col = mix(horizon, zenith, pow(smoothstep(-0.05, 0.75, up), 0.6)); float s = max(dot(d, sun), 0.0); col += vec3(1.0, 0.60, 0.28) * (pow(s, 7.0) * 0.30 + pow(s, 90.0) * 0.7);
	if (up > 0.015 && covered > 0.0) {
		// The underside of the clouds, lit by the low sun and by the fires below.
		vec2 p = (eye.xz + d.xz / up * (roof - eye.y)) * 0.034; float edge = smoothstep(0.015, 0.16, up); vec2 q = p + vec2(clock * 0.010, 0.0) + (fbm2(p * 1.3, 3) - 0.5) * 0.9; float body = fbm2(q, rounds), low = fbm2(q + sun.xz * 0.16, 3);
		float thick = smoothstep(0.62 - covered * 0.42, 0.80 - covered * 0.24, body) * edge, bump = clamp(0.5 + (low - body) * 2.8, 0.0, 1.0); vec3 dark = mix(zenith, horizon, 0.35) * 0.42, bright = mix(horizon, vec3(1.0, 0.80, 0.62), 0.35) * 1.05;
		vec3 cloud = mix(dark, bright, bump * bump * (0.45 + 0.55 * pow(s, 2.0))); float near = exp(-length(eye.xz + d.xz / up * (roof - eye.y)) * 0.018);
		cloud += vec3(1.0, 0.36, 0.10) * burn * near * (0.25 + 0.75 * bump) * 0.55 + shield * shine * near * near * 0.35; cloud += vec3(0.80, 0.88, 1.0) * flash.a * exp(-length(p - flash.xy) * 1.6) * (0.4 + body);
		col = mix(col, cloud, thick * 0.94);
	}
	col += vec3(1.0, 0.40, 0.14) * burn * 0.16 * exp(-abs(up) * 7.0);
	if (up < 0.0) col = mix(col, horizon * 0.8, smoothstep(0.0, -0.1, up));
	ALBEDO = paint(1.0 - exp(-col * 1.25), OUTPUT_IS_SRGB);
}
