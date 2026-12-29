// A layer of cloud or smog that lies level in the air, for towers that stand out of it. It parts where the camera comes near.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled, unshaded, fog_disabled;
#include "res://assets/shaders/town.gdshaderinc"
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
uniform sampler2D depth : hint_depth_texture, repeat_disable, filter_nearest;
uniform float cover = 0.5;                                   // how much of the layer is cloud, and how thick that is
uniform float thick = 0.8;
uniform float grain = 2400.0;                                // meters until the pattern comes again
uniform float drift = 6.0;                                   // meters in a second
uniform vec4 reach = vec4(0.0, 0.0, 0.0, 9000.0);            // middle, and the distances between which there is cloud
uniform vec3 stain : source_color = vec3(1.0);
uniform vec3 below : source_color = vec3(0.0);               // the light of a city underneath, by night
varying vec3 v_at;

void vertex() { v_at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

void fragment() {
	vec2 p = (v_at.xz + vec2(clock * drift, v_at.y * 3.7)) / grain; float big = texture(noise, p).r, mid = texture(noise, p * 2.7 + 0.31).g, fine = texture(noise, p * 7.9 + 0.17).r, n = big * 0.55 + mid * 0.30 + fine * 0.15;
	float a = smoothstep(1.0 - cover - 0.16, 1.0 - cover + 0.20, n), r = distance(v_at.xz, reach.xy);
	vec3 to = v_at - CAMERA_POSITION_WORLD; float len = length(to), flat_on = abs(to.y) / len;
	a *= thick; a = 1.0 - pow(1.0 - clamp(a, 0.0, 0.98), 1.0 / max(flat_on * 1.6, 0.35));
	a *= smoothstep(reach.z, reach.z * 1.5 + 60.0, r) * smoothstep(reach.w, reach.w * 0.55, r) * smoothstep(40.0, 420.0, len) * smoothstep(0.015, 0.10, flat_on);
	// Where it touches a tower or a hill it thins out, so that no hard line shows.
	vec4 q = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, texture(depth, SCREEN_UV).r, 1.0);
	#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	q = INV_PROJECTION_MATRIX * vec4(vec3(SCREEN_UV, texture(depth, SCREEN_UV).r) * 2.0 - 1.0, 1.0);
	#endif
	a *= smoothstep(0.0, 130.0 * mix(1.0, 0.35, flat_on), VERTEX.z - q.z / q.w);
	float lit = 0.5 + 0.5 * dot(normalize(vec3((big - texture(noise, p + normalize(sun_at.xz + 1e-4) * 0.02).r) * 5.0, 1.0, 0.0)), vec3(1.0, 0.0, 0.0));
	vec3 c = stain * (mix(sky_low, sky_high, 0.25) * 0.72 * fill * 1.4 + sun_tint * sun_power * (0.22 + 0.5 * lit * step(0.0, -to.y) + 0.10) + below * lamp_tint * max(night, gloom) * (0.35 + 0.9 * mid));
	vec4 h = haze(v_at, CAMERA_POSITION_WORLD); ALBEDO = mix(c, h.rgb, h.a); ALPHA = clamp(a, 0.0, 0.96);
}
