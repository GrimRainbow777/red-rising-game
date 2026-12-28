// People. The clothes take the color of the instance. The walk is made here, limb by limb.
// UV.x = what a point is, UV.y = its height on the body. UV2.x = limb, UV2.y = height of its joint.
// INSTANCE_CUSTOM: x = phase 0..1, y = length of the way in m (0 = on the spot), z = speed in m/s (0 = stands and looks around), w = 1 raises an arm.
// A figure goes along its own +Z, turns and comes back.
shader_type spatial;
render_mode cull_disabled;
#include "city.gdshaderinc"

uniform vec3 owner_color : source_color = vec3(.62, .10, .08);
uniform float night : hint_range(0, 1) = 0.;
uniform float near_size = 1.;      // makes figures larger so that they still read from high above
varying vec3 color;
varying float metal;

vec3 turn_x(vec3 v, float a) { float s = sin(a), c = cos(a); return vec3(v.x, v.y * c - v.z * s, v.y * s + v.z * c); }

void vertex() {
	float s = hash3(floor(MODEL_MATRIX[3].xyz * 9.) * .11 + INSTANCE_CUSTOM.x * 13.);
	int limb = int(UV2.x + .5), kind = int(UV.x * 8.);
	float joint = UV2.y;
	float speed = INSTANCE_CUSTOM.z, len = INSTANCE_CUSTOM.y;
	vec3 way = len > 0. ? there_and_back(TIME, INSTANCE_CUSTOM.x, len, speed) : vec3(0., 1., 0.);
	float t = (len > 0. ? way.x * way.y : TIME * speed) * 6.2832 / 1.5 + s * 6.28;
	float go = clamp(speed / 1.3, 0., 1.6);
	if (limb == 6) {                         // a card of the crowd: faces the camera, bobs a little
		vec3 e = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.)).xyz;
		vec2 f = normalize(e.xz + vec2(.0001));
		VERTEX = vec3(f.y * VERTEX.x, VERTEX.y + abs(sin(t + VERTEX.x * 3.)) * .05 * go, -f.x * VERTEX.x);
		NORMAL = normalize(vec3(f.x, .6, f.y));
	} else {
		float side = limb == 1 || limb == 4 ? 0. : PI;
		float a = 0.;
		if (limb == 1 || limb == 2) {
			a = -sin(t + side) * .52 * go;
			float knee = joint * .52;
			if (VERTEX.y < knee) {
				float b = max(0., sin(t + side + 1.9)) * .95 * go;
				vec3 q = turn_x(VERTEX - vec3(0., knee, 0.), b);
				VERTEX = q + vec3(0., knee, 0.);
				NORMAL = turn_x(NORMAL, b);
			}
		} else if (limb == 3 || limb == 4) {
			a = -sin(t + side) * .42 * go + (1. - min(go, 1.)) * sin(TIME * .8 + s * 40.) * .06;
			if (limb == 4 && INSTANCE_CUSTOM.w > .5) a = -2.3 + sin(TIME * 5. + s * 30.) * .35;
		} else if (limb == 5) a = (joint - VERTEX.y) * .12 * go * (1. + .4 * sin(t * 2.));
		if (limb > 0) {
			VERTEX = turn_x(VERTEX - vec3(0., joint, 0.), a) + vec3(0., joint, 0.);
			NORMAL = turn_x(NORMAL, a);
		}
		VERTEX.y += abs(cos(t)) * .035 * go;
		VERTEX.z += (VERTEX.y / 1.8) * .05 * go;
	}
	VERTEX *= (.94 + .12 * s) * near_size;
	if (way.y < 0. && limb != 6) { VERTEX.xz = -VERTEX.xz; NORMAL.xz = -NORMAL.xz; }
	VERTEX.z += way.x;

	vec3 skin = mix(vec3(.62, .42, .30), vec3(.22, .13, .09), hash1(s * 7.) * hash1(s * 7.)), hair = mix(vec3(.05, .035, .03), vec3(.30, .19, .10), hash1(s * 23.));
	color = kind == 0 ? COLOR.rgb : kind == 1 ? COLOR.rgb * .45 + vec3(.02) : kind == 2 ? skin : kind == 3 ? hair : kind == 4 ? vec3(.42, .44, .48) : vec3(.05, .045, .04);
	metal = kind == 4 ? .75 : 0.;
	color *= mix(.62, 1.05, smoothstep(0., .9, UV.y));
}

void fragment() {
	if (!FRONT_FACING) NORMAL = -NORMAL;
	ALBEDO = color;
	METALLIC = metal;
	ROUGHNESS = mix(.85, .35, metal);
	EMISSION = color * .05 * night;
}
