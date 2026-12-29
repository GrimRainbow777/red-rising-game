// People. The walk is made here, limb by limb. UV.x = what a point is, UV.y = its height on the body, UV2.x = limb, UV2.y = height of its joint.
// COLOR of the copy = clothes; its alpha 0.2 stands and talks, 0.4 cheers with a raised arm, 1 walks. Walkers follow a path, see town_path; the others keep their place.
shader_type spatial;
render_mode cull_disabled, skip_vertex_transform;
#include "res://assets/shaders/town.gdshaderinc"
#include "res://assets/shaders/town_path.gdshaderinc"
uniform float larger = 1.0;                                  // from high above people are drawn a little larger, so that the streets still look alive
varying vec3 v_color; varying float v_metal; varying float v_torch;

vec3 turn_x(vec3 v, float a) { float s = sin(a), c = cos(a); return vec3(v.x, v.y * c - v.z * s, v.y * s + v.z * c); }

void vertex() {
	float mode = INSTANCE_CUSTOM.a, walk = step(0.9, mode), cheer = step(0.3, mode) * (1.0 - walk), s = walk > 0.5 ? fract(MODEL_MATRIX[3].y * 37.7) : hash(MODEL_MATRIX[3].xz * 0.77); int limb = int(UV2.x + 0.5), kind = int(UV.x * 8.0);
	float joint = UV2.y, pace = 1.35, go = walk, t = clock * pace * 6.2832 / 1.5 + s * 60.0, side = limb == 1 || limb == 4 ? 0.0 : PI, a = 0.0;
	if (limb == 1 || limb == 2) {
		a = -sin(t + side) * 0.52 * go; float knee = joint * 0.52;
		if (VERTEX.y < knee) { float b = max(0.0, sin(t + side + 1.9)) * 0.95 * go; VERTEX = turn_x(VERTEX - vec3(0.0, knee, 0.0), b) + vec3(0.0, knee, 0.0); NORMAL = turn_x(NORMAL, b); }
	} else if (limb == 3 || limb == 4) {
		a = -sin(t + side) * 0.42 * go + (1.0 - go) * sin(clock * 0.8 + s * 40.0) * 0.10; if (limb == 4 && cheer > 0.5) a = -2.3 + sin(clock * 5.0 + s * 30.0) * 0.35;
	} else if (limb == 5) a = (joint - VERTEX.y) * 0.12 * go * (1.0 + 0.4 * sin(t * 2.0));
	if (limb > 0 && limb < 6) { VERTEX = turn_x(VERTEX - vec3(0.0, joint, 0.0), a) + vec3(0.0, joint, 0.0); NORMAL = turn_x(NORMAL, a); }
	VERTEX.y += abs(cos(t)) * 0.035 * go + cheer * max(0.0, sin(clock * 6.0 + s * 50.0)) * 0.12; VERTEX *= (0.94 + 0.12 * s) * larger;
	mat3 turn; vec3 at; if (walk > 0.5) { ride(MODEL_MATRIX, paths, clock, turn, at); } else { turn = mat3(MODEL_MATRIX); at = MODEL_MATRIX[3].xyz; }
	VERTEX = (VIEW_MATRIX * vec4(at + turn * VERTEX, 1.0)).xyz; NORMAL = normalize(mat3(VIEW_MATRIX) * turn * NORMAL);
	vec3 cloth = INSTANCE_CUSTOM.rgb, skin = mix(vec3(0.62, 0.42, 0.30), vec3(0.22, 0.13, 0.09), fract(s * 71.7) * fract(s * 71.7)), hair = mix(vec3(0.05, 0.035, 0.03), vec3(0.30, 0.19, 0.10), fract(s * 23.0));
	v_color = kind == 0 ? cloth : kind == 1 ? cloth * 0.45 + 0.02 : kind == 2 ? skin : kind == 3 ? hair : kind == 4 ? vec3(0.42, 0.44, 0.48) : vec3(0.05, 0.045, 0.04); v_metal = kind == 4 ? 0.75 : 0.0; v_color *= mix(0.62, 1.05, smoothstep(0.0, 0.9, UV.y));
}

void fragment() {
	if (!FRONT_FACING) NORMAL = -NORMAL;
	vec3 n = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz; ALBEDO = v_color; METALLIC = v_metal; ROUGHNESS = mix(0.85, 0.35, v_metal); IRRADIANCE = vec4(around(n), 1.0); RADIANCE = vec4(mirror_sky(n, 0.4) * v_metal, 1.0); EMISSION = v_color * lamp_tint * max(night, gloom) * 0.28;
	FOG = haze((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, CAMERA_POSITION_WORLD);
}
