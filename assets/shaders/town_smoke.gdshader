// Smoke, steam, dust, fountains of ice and plumes of fire: flat puffs that rise, grow and fade.
// The matrix of a copy gives its source and size. INSTANCE_CUSTOM: R where in its life it starts, G rounds per second, B how high it rises, A spread.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled, unshaded;
#include "res://assets/shaders/town.gdshaderinc"
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
uniform vec2 wind = vec2(0.6, 0.2);
varying float v_life; varying vec4 v_tint; varying vec2 v_id;

void vertex() {
	float life = fract(INSTANCE_CUSTOM.r + clock * INSTANCE_CUSTOM.g); vec3 at = MODEL_MATRIX[3].xyz; float size = length(MODEL_MATRIX[0].xyz), rise = INSTANCE_CUSTOM.b;
	v_life = life; v_tint = COLOR; v_id = fract(INSTANCE_CUSTOM.rr * vec2(37.7, 91.3));
	float up = 1.0 - pow(1.0 - life, 1.6); at.y += rise * up; at.xz += wind * (0.4 + 0.6 * gale) * rise * 0.55 * life * life + (v_id - 0.5) * size * INSTANCE_CUSTOM.a * (0.3 + life * 2.0);
	float s = size * (0.35 + 1.9 * life), turn = (v_id.x - 0.5) * 5.0 + life * (v_id.y - 0.5) * 2.0; vec2 q = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn))) * VERTEX.xy * s;
	vec3 e = (VIEW_MATRIX * vec4(at, 1.0)).xyz; VERTEX = (inverse(MODELVIEW_MATRIX) * vec4(e + vec3(q, 0.0), 1.0)).xyz;
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0; float r = length(p), n = texture(noise, UV * 0.35 + v_id + vec2(0.0, -v_life * 0.12)).r, m = texture(noise, UV * 0.9 + v_id.yx).g;
	float a = smoothstep(1.0, 0.15, r + (n - 0.5) * 0.9) * (0.85 + 0.5 * m) * smoothstep(0.0, 0.08, v_life) * pow(max(0.0, 1.0 - v_life), 0.75);
	float fire = clamp(v_tint.a - 1.0, 0.0, 1.0); vec3 day = v_tint.rgb * (sky_low * 0.55 + sky_high * 0.25 + sun_tint * sun_power * 0.35 * (0.6 + 0.4 * p.y) + lamp_tint * 0.10 * max(night, gloom));
	vec4 h = veil((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, CAMERA_POSITION_WORLD); ALBEDO = mix(mix(day, vec3(3.2, 0.85, 0.12) * (0.4 + n), fire * smoothstep(0.55, 0.0, v_life)), h.rgb, h.a); ALPHA = clamp(a * min(v_tint.a, 1.0), 0.0, 1.0);
}
