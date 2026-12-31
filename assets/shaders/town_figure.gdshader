// People. There is no skeleton: every point knows its limb, and the limbs are bent here. tools/city/body.py says what the points carry.
// INSTANCE_CUSTOM: RGB = paint of the clothes, A = what the copy does (see Pose in CityLife.cs), plus 16 for those who keep their place, plus up to 0.9 for how worn the clothes are.
// Walkers follow a path, see town_path; column 1 of their matrix holds how fast they go in meters per second.
shader_type spatial;
render_mode cull_disabled, skip_vertex_transform;
#include "res://assets/shaders/town.gdshaderinc"
#include "res://assets/shaders/town_path.gdshaderinc"
// What lamps and windows throw at people. The two renderers do not agree on how bright that is.
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
const float NIGHT_LIGHT = 0.36, CAVE_LIGHT = 0.20;
#else
const float NIGHT_LIGHT = 0.24, CAVE_LIGHT = 0.62;
#endif
uniform float larger = 1.0;                                  // from high above people are drawn a little larger, so that the streets still look alive
uniform vec3 owner : source_color = vec3(0.9, 0.7, 0.2);
uniform sampler2D sigils : filter_linear_mipmap;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
varying vec3 v_color; varying vec3 v_spot; varying flat int v_kind; varying flat int v_caste; varying flat float v_seed; varying flat float v_wear; varying flat float v_hot; varying flat vec3 v_hair;

// Gold, Silver, White, Copper, Blue, Yellow, Green, Violet, Orange, Gray, Brown, Obsidian, Pink, Red
const vec3 EYES[14] = vec3[14](vec3(0.80, 0.50, 0.07), vec3(0.50, 0.56, 0.62), vec3(0.70, 0.72, 0.76), vec3(0.52, 0.20, 0.05), vec3(0.04, 0.32, 0.95), vec3(0.72, 0.60, 0.08), vec3(0.06, 0.50, 0.12),
	vec3(0.42, 0.12, 0.70), vec3(0.85, 0.28, 0.03), vec3(0.24, 0.27, 0.30), vec3(0.16, 0.07, 0.03), vec3(0.004), vec3(0.85, 0.25, 0.42), vec3(0.34, 0.05, 0.025));
const vec3 HAIR[14] = vec3[14](vec3(0.62, 0.36, 0.05), vec3(0.45, 0.48, 0.52), vec3(0.75, 0.72, 0.66), vec3(0.20, 0.05, 0.015), vec3(0.28, 0.32, 0.38), vec3(0.45, 0.24, 0.05), vec3(0.03, 0.045, 0.02),
	vec3(0.07, 0.03, 0.10), vec3(0.36, 0.08, 0.012), vec3(0.10, 0.10, 0.095), vec3(0.045, 0.02, 0.01), vec3(0.72, 0.70, 0.66), vec3(0.55, 0.25, 0.18), vec3(0.36, 0.055, 0.016));
const vec3 MARK[14] = vec3[14](vec3(0.95, 0.65, 0.15), vec3(0.80, 0.84, 0.88), vec3(0.95), vec3(0.72, 0.33, 0.15), vec3(0.10, 0.35, 0.95), vec3(0.90, 0.75, 0.12), vec3(0.10, 0.60, 0.18),
	vec3(0.45, 0.15, 0.75), vec3(0.95, 0.35, 0.05), vec3(0.42, 0.45, 0.48), vec3(0.25, 0.12, 0.05), vec3(0.03), vec3(0.95, 0.40, 0.55), vec3(0.75, 0.06, 0.03));
const vec3 PLAINS[7] = vec3[7](vec3(0.42, 0.36, 0.27), vec3(0.09, 0.055, 0.035), vec3(0.10, 0.11, 0.12), vec3(0.025, 0.025, 0.03), vec3(0.09, 0.09, 0.045), vec3(0.04, 0.055, 0.10), vec3(0.24, 0.15, 0.08));

#ifdef ACTOR
// The leads of a film are drawn one by one, and Actor.cs says how each of them holds every limb.
uniform vec3 leg_l = vec3(0.0); uniform vec3 leg_r = vec3(0.0); uniform vec4 arm_l = vec4(0.0); uniform vec4 arm_r = vec4(0.0); uniform vec4 spine = vec4(0.0); uniform float drop = 0.0; uniform float self = 0.5; uniform vec4 paint : source_color = vec4(1.0);
uniform vec4 gun = vec4(0.0); uniform vec3 grip = vec3(0.0);   // how the rifle is turned, and where the hand holds it (see Actor.Aims). Without that it hangs on the back.
uniform vec2 palm = vec2(0.0); uniform vec2 smear = vec2(0.0); varying vec4 v_rest;   // how the hands turn around the wrist, the war paint (see Actor.Smear), and where a point is when the body stands still
#endif
void bend_x(inout vec3 v, inout vec3 n, vec3 p, float a) { float s = sin(a), c = cos(a); v -= p; v = vec3(v.x, v.y * c - v.z * s, v.y * s + v.z * c) + p; n = vec3(n.x, n.y * c - n.z * s, n.y * s + n.z * c); }
void bend_y(inout vec3 v, inout vec3 n, vec3 p, float a) { float s = sin(a), c = cos(a); v -= p; v = vec3(v.x * c + v.z * s, v.y, v.z * c - v.x * s) + p; n = vec3(n.x * c + n.z * s, n.y, n.z * c - n.x * s); }
void bend_z(inout vec3 v, inout vec3 n, vec3 p, float a) { float s = sin(a), c = cos(a); v -= p; v = vec3(v.x * c - v.y * s, v.x * s + v.y * c, v.z) + p; n = vec3(n.x * c - n.y * s, n.x * s + n.y * c, n.z); }

/** One leg at a moment of its step, 0 where the heel comes down: how far forward the hip turns, how far the knee bends, how the foot tilts. */
vec3 stride(float p, float far) {
	float hip = p < 0.6 ? mix(far, -far, p / 0.6) : mix(-far, far, smoothstep(0.0, 0.92, (p - 0.6) / 0.4)), knee = sin(PI * clamp((p - 0.48) / 0.46, 0.0, 1.0)); knee = knee * knee * (0.35 + 1.75 * far) + 0.16 * far / 0.4 * sin(PI * clamp(p / 0.35, 0.0, 1.0));
	float foot = p < 0.12 ? mix(-0.28, 0.0, p / 0.12) : p < 0.42 ? 0.0 : p < 0.64 ? 0.75 * smoothstep(0.42, 0.64, p) : mix(0.75, -0.28, smoothstep(0.64, 0.92, p)); return vec3(hip, knee, foot * far / 0.4);
}

uniform float clearing = 0.0;                                // the same as for vehicles, whose crews vanish with them
uniform float melting = 40.0;
void vertex() {
#ifdef ACTOR
	vec4 custom = vec4(paint.rgb, 16.0 + (1.0 - paint.a) * 0.9);
#else
	vec4 custom = INSTANCE_CUSTOM;
#endif
	float mode = custom.a, stays = step(16.0, mode); mode -= 16.0 * stays; int pose = int(mode + 0.001); v_wear = fract(mode + 0.001) / 0.9; float wear = v_wear;
	float s = stays < 0.5 ? fract(MODEL_MATRIX[3].y * 37.7 + MODEL_MATRIX[3].x * 0.317) : hash(MODEL_MATRIX[3].xz * 0.77), s2 = fract(s * 17.31), s3 = fract(s * 53.77), s4 = fract(s * 131.3);
#ifdef ACTOR
	s = self; s2 = fract(s * 17.31); s3 = 0.5; s4 = fract(s * 131.3);
#endif
	v_seed = s;
	int limb = int(UV2.x), kind = int(COLOR.a * 16.0), option = int(UV2.y * 0.5); float part = fract(UV2.x), K = UV2.y - 2.0 * float(option); v_kind = kind; v_caste = min(int(part * 16.0), 13); v_hot = 0.0;
	bool shown = option == 0 || (option < 4 ? option == 1 + int(s2 * 2.999) : option == 4 ? s3 < 0.4 : option == 5 ? s4 < 0.4 : s3 > 0.65);
	vec3 v = VERTEX, n = NORMAL; float speed = stays < 0.5 ? MODEL_MATRIX[1].x : 0.0, sits = pose == 10 ? 1.0 : 0.0, flies = pose == 4 ? 1.0 : 0.0, dances = pose == 3 ? 1.0 : 0.0; bool holds = pose == 1 || pose == 8;
	float go = step(0.05, speed) * (1.0 - sits) * (1.0 - flies) * (pose == 11 ? 0.0 : 1.0), far = go * clamp(0.27 + 0.10 * speed, 0.0, 0.62), t = clock * (go > 0.5 ? 0.3226 * speed / (K * sin(far)) : 0.0) + s * 17.0, sway = sin(clock * (0.55 + 0.3 * s2) + s * 40.0);
	if (dances > 0.5) { far = 0.42; t = clock * 1.05 + floor(s * 2.0) * 0.5; }
	// Legs: x hip, y knee, z foot. L is the left one, on the side of +x.
	vec3 L = stride(fract(t), far), R = stride(fract(t + 0.5), far); if (go < 0.5 && dances < 0.5) { L = vec3(0.05, 0.08, 0.0) * max(sway, 0.0); R = vec3(0.05, 0.08, 0.0) * max(-sway, 0.0); }
	if (sits > 0.5) { L = vec3(1.50, 1.45 + 0.25 * s2, 0.0); R = vec3(1.46, 1.40 + 0.35 * s3, 0.0); } if (flies > 0.5) { L = vec3(-0.10 + 0.05 * sin(clock * 1.7 + s * 9.0), 0.22, 0.5); R = vec3(-0.02, 0.45, 0.5); }
	// Arms: x forward, y outward, z how far the elbow bends, w how far the lower arm turns in front of the body.
	vec4 l = vec4(-R.x * -0.75 * go * 1.0, 0.05, 0.22 + 0.35 * max(R.x, 0.0) * go, 0.10), r = vec4(L.x * 0.75 * go, 0.05, 0.22 + 0.35 * max(L.x, 0.0) * go, 0.10); float lean = 0.03 * go * speed, nod = 0.0, look = 0.35 * sin(clock * 0.31 + s * 60.0) * (1.0 - 0.6 * go), twist = -0.10 * (L.x - R.x) * go;
	if (go < 0.5) { l += vec4(0.03 * sway, 0.02, 0.05 * s3, 0.0); r += vec4(-0.03 * sway, 0.02, 0.05 * s2, 0.0); }
	if (holds) { l = vec4(0.42, 0.12, 1.42, 0.78); r = vec4(-0.05, 0.22, 1.28, 0.72); twist *= 0.4; look *= pose == 8 ? 1.4 : 0.3; }
	else if (pose == 2) { l = vec4(0.30, 0.02, 1.25, -0.02); r = l; lean = -0.06; }
	else if (pose == 3) { float b = sin(t * 12.566); l = vec4(0.10, 1.05 + 0.14 * b, 0.55, -0.4); r = vec4(0.10, 1.05 - 0.14 * b, 0.55, -0.4); twist = 0.22 * sin(t * 6.283); lean = 0.05; }
	else if (pose == 4) { l = vec4(-0.18, 0.20 + 0.05 * sway, 0.15, 0.0); r = vec4(s2 < 0.35 ? 2.6 : -0.18, 0.18, 0.12, 0.0); lean = 0.0; look *= 0.3; }
	else if (pose == 5) { r = vec4(2.45 + 0.25 * sin(clock * 5.0 + s * 30.0), 0.12, 0.75 + 0.35 * sin(clock * 5.0 + s * 30.0 + 0.8), 0.2); if (s3 > 0.7 && go < 0.5) l = r * vec4(0.95, 1.0, 1.1, 1.0); nod = -0.12; }
	else if (pose == 6) { r = vec4(0.10, 0.10, 0.30, 0.0) * vec4(1.0, 1.0, 0.0, 1.0); l.z += 0.05; }
	else if (pose == 7) { float says = smoothstep(-0.1, 0.4, sin(clock * 0.45 + s * 44.0)), g = sin(clock * 2.6 + s * 9.0) * 0.5 + sin(clock * 4.1 + s * 5.0) * 0.3; r = mix(r, vec4(0.35 + 0.15 * g, 0.12, 1.25 + 0.30 * g, 0.35 - 0.3 * g), says); if (s2 > 0.55) l = mix(l, vec4(0.30 - 0.15 * g, 0.12, 1.2 - 0.25 * g, 0.4), says); else if (s2 < 0.25) l = vec4(-0.15, 0.55, 1.75, 1.3); nod = 0.08 * g * says; }
	else if (pose == 9) { float g = clock * (1.8 + s2) + s * 30.0; l = vec4(0.75 + 0.20 * sin(g), 0.10, 0.75 - 0.3 * sin(g), 0.25); r = vec4(0.80 - 0.25 * sin(g * 0.8 + 2.0), 0.10, 0.70 + 0.35 * sin(g * 0.8 + 2.0), 0.25); lean = 0.22 + 0.06 * sin(g * 0.5); nod = 0.30; look *= 0.4; }
	else if (pose == 10) { l = vec4(0.35, 0.10, 0.95, 0.30); r = vec4(0.38, 0.10, 0.90 + 0.5 * max(sway, 0.0), 0.35); lean = 0.10 + 0.05 * sway; }
	else if (pose == 11) { l = vec4(0.62 + 0.05 * sway, 0.10, 0.72, 0.22); r = vec4(0.60 - 0.05 * sway, 0.10, 0.76, 0.22); lean = 0.05; }
	else if (pose == 12) { l = vec4(0.25, 0.05, 1.35, 0.35); r = vec4(0.30, 0.10, 1.40 + 0.10 * sin(clock * 5.0 + s * 20.0), 0.75); nod = 0.38; look *= 0.2; }
	else if (pose == 13) { l = vec4(-0.38, 0.12, 0.62, 0.95); r = l; lean = -0.02; }
	else if (pose == 14) { L = vec3(1.42, 1.50, 0.0); R = vec3(-0.04, 1.60, 0.9); l = vec4(0.55, 0.06, 0.95, 0.35); r = vec4(-0.10, 0.12, 0.35, 0.0); lean = 0.16; nod = 0.34; look = 0.0; }
	else if (pose == 15) { r = vec4(0.30, 0.10, 1.95, 1.15); l = vec4(-0.12, 0.05, 0.12, 0.0); look = 0.0; nod = -0.05; float g = fract(clock * 0.45); if (far < 0.01) { L.x += 0.55 * smoothstep(0.0, 0.10, g) * smoothstep(0.30, 0.18, g); L.y += 1.0 * smoothstep(0.0, 0.10, g) * smoothstep(0.30, 0.18, g); } }
	float down = pose == 14 ? 0.435 * K : 0.0;
#ifdef ACTOR
	L = leg_l; R = leg_r; l = arm_l; r = arm_r; lean = spine.x; twist = spine.y; look = spine.z; nod = spine.w; down = drop; holds = false; sits = 0.0; flies = 0.0;
#endif
	float hip = 0.93 * K, knee = 0.49 * K; vec3 body = vec3(0.0, hip, 0.0);
#ifdef ACTOR
	v_rest = vec4(v / K, limb == 3 ? -n.x : -1.0);
#endif
	if (limb == 1 || limb == 2) {
		vec3 g = limb == 1 ? L : R; float low = smoothstep(knee + 0.08 * K, knee - 0.08 * K, v.y), sole = smoothstep(0.15 * K, 0.07 * K, v.y);
		bend_x(v, n, vec3(0.0, 0.075 * K, 0.0), (g.z + (g.x - g.y) * 0.9 * (1.0 - flies)) * sole); bend_x(v, n, vec3(0.0, knee, 0.0), g.y * low); bend_x(v, n, body, -g.x * smoothstep(hip + 0.06 * K, hip - 0.10 * K, v.y + step(v.y, hip - 0.1) * -1.0));
	} else if (limb == 3 || limb == 4) {
		vec4 a = limb == 3 ? l : r; float e = limb == 3 ? 1.0 : -1.0, low = smoothstep(1.215 * K, 1.105 * K, v.y); vec3 elbow = vec3(e * (part * K + 0.035 * K), 1.16 * K, 0.0), top = vec3(e * part * K, 1.44 * K, 0.0);
#ifdef ACTOR
		bend_y(v, n, vec3(elbow.x, 0.0, 0.01 * K), e * (e > 0.0 ? palm.x : palm.y) * smoothstep(1.17 * K, 1.11 * K, v.y));
#endif
		bend_x(v, n, elbow, -a.z * low); bend_y(v, n, elbow, -e * a.w * low); bend_z(v, n, top, e * a.y); bend_x(v, n, top, -a.x);
	} else if (limb == 6) {
		// Skirts and coats lie over both legs: in front over the one that leads, behind over the one that trails.
		float d = max(hip - v.y, 0.0), up = min(d, 0.44 * K), dn = max(d - 0.44 * K, 0.0);
		if (sits > 0.5) { float low = smoothstep(knee + 0.08 * K, knee - 0.08 * K, v.y); bend_x(v, n, vec3(0.0, knee, 0.0), L.y * low); bend_x(v, n, body, -L.x * smoothstep(0.0, 0.14 * K, d)); }
		else { float zl = sin(L.x) * up + sin(L.x - L.y) * dn, zr = sin(R.x) * up + sin(R.x - R.y) * dn, one = mix(zr, zl, smoothstep(-0.10, 0.10, v.x)); v.z += mix(one, v.z > 0.0 ? max(max(zl, zr), 0.0) : min(min(zl, zr), 0.0), v.z > 0.0 ? 0.78 : 0.55) * (v.z > 0.0 ? 1.02 : 0.92); float w = part * part; v.xz += (vec2(sin(clock * 1.3 + s * 30.0 + v.y * 3.0), sin(t * 12.566 + v.x * 6.0)) * 0.012 + normalize(v.xz + 1e-4) * dances * (0.05 + 0.10 * abs(sin(t * 6.283)))) * w * (1.0 + 2.0 * dances); v.y += dances * w * 0.07; }
	} else if (limb == 5) {
		float w = part * part, wind = 0.35 + go * (0.5 + 0.55 * speed) + flies * 1.2, q = clock * (1.6 + 1.6 * go + 5.0 * flies) + s * 50.0;
		// A cape gives way to the heel that swings back below it, and to the scabbard.
		if (sits < 0.5 && flies < 0.5) { float d = smoothstep(-0.05 * K, 0.42 * K, hip - v.y); v.z += d * (min(min(sin(L.x) + sin(L.x - L.y), sin(R.x) + sin(R.x - R.y)), 0.0) * 0.40 * K - 0.095 * K); }
		v.z -= w * (0.10 * go * speed + flies * 0.12) + 0.03 * part * go; v.z += sin(q - part * 4.5 + v.x * 5.0) * 0.055 * w * wind; v.x += sin(q * 0.7 - part * 3.0) * 0.045 * w * wind; v.y += w * go * 0.03 * speed;
	} else if (limb == 7) { vec3 neck = vec3(0.0, 1.56 * K, 0.0); float w = smoothstep(1.34 * K, 1.60 * K, v.y); bend_y(v, n, neck, look * w); bend_x(v, n, neck, (nod - flies * 0.75) * w); }
	else if (limb == 8) { vec3 top = vec3(-part * K, 1.44 * K, 0.0); if (pose != 6 || flies > 0.5) { bend_z(v, n, top, -r.y); bend_x(v, n, top, -r.x); } else v.y += go * 0.02; }
#ifdef ACTOR
	else if (limb == 9 && gun != vec4(0.0)) { v -= vec3(-0.11, 1.158, 0.245) * K; v += 2.0 * cross(gun.xyz, cross(gun.xyz, v) + gun.w * v) + grip * K; n += 2.0 * cross(gun.xyz, cross(gun.xyz, n) + gun.w * n); }
#endif
	else if (limb == 9 && !holds) { v.xz = -v.xz; n.xz = -n.xz; v.z -= 0.02; }
	if (limb == 3 || limb == 4 || limb == 0 || limb == 5 || limb == 7 || limb == 9) { float w = limb == 0 ? smoothstep(hip, 1.3 * K, VERTEX.y) : 1.0; if (limb == 5) w = 1.0 - part; bend_y(v, n, vec3(0.0), twist * w); bend_x(v, n, body, lean * w); }
	// No two are built alike.
	float broad = 0.95 + 0.12 * s4;
#ifdef ACTOR
	broad = 1.0;
#endif
	 if (limb != 7) { v.xz *= broad; } v *= 0.955 + 0.09 * s3;
	if (go > 0.5) v.y -= (1.0 - cos(far * 0.75)) * K * 0.9 * (0.5 + 0.5 * cos(t * 12.566)); v.x += go * 0.014 * sin(t * 6.283); v.y += dances * (abs(sin(t * 6.283)) * 0.10 - 0.03); if (pose == 5 && go < 0.5) v.y += max(0.0, sin(clock * 6.0 + s * 50.0)) * 0.08 * step(0.5, s2);
	if (sits > 0.5) v.y -= hip - 0.55; if (flies > 0.5) { bend_x(v, n, body, 0.95 + 0.25 * s2); v.y += sin(clock * 0.9 + s * 30.0) * 0.4; if (limb < 3 && VERTEX.y < 0.12 * K) v_hot = 1.0; }
	v.y -= down; if (down > 0.0 && (limb == 5 || limb == 6)) { v.z -= max(0.03 - v.y, 0.0) * 0.8; v.y = max(v.y, 0.012 + 0.02 * part); }
	v *= larger; if (!shown) v = vec3(0.0, hip, 0.0);
	mat3 turn; vec3 at; if (stays < 0.5) { ride(MODEL_MATRIX, paths, clock, turn, at); v *= MODEL_MATRIX[0].y * (clearing > 1.0 ? step(clearing + melting * 0.5, distance(at, CAMERA_POSITION_WORLD)) : 1.0); } else { turn = mat3(MODEL_MATRIX); at = MODEL_MATRIX[3].xyz; }
	VERTEX = (VIEW_MATRIX * vec4(at + turn * v, 1.0)).xyz; NORMAL = normalize(mat3(VIEW_MATRIX) * turn * n);

	vec3 base = COLOR.rgb * COLOR.rgb, cloth = pow(custom.rgb, vec3(1.75)); if (kind != 14) cloth = mix(cloth, vec3(luma(cloth)), 0.16); vec3 second = mix(PLAINS[int(s2 * 6.999)], cloth * 0.7 + 0.015, 0.25 + 0.5 * s4);
	if (kind == 0 || kind == 10 || kind == 14) base *= cloth; else if (kind == 1) base *= second; else if (kind == 11) base *= owner; else if (kind == 2 || kind == 7) base *= mix(vec3(1.08, 1.05, 1.03), vec3(0.62, 0.55, 0.50), s3 * s3 * (v_caste == 11 || v_caste == 0 ? 0.25 : 1.0)); else if (kind == 3) base *= mix(v_caste == 0 || v_caste == 11 ? 0.85 : 0.62, 1.30, s4);
	if (kind == 2 || kind == 7) base = mix(base, vec3(luma(base)), 0.26) * 1.10;
	if (kind < 2 || kind == 5 || kind == 10) base = mix(base, vec3(luma(base)) * vec3(1.0, 0.97, 0.93) * 0.8 + 0.018, wear * 0.45);
	v_color = base; v_spot = VERTEX_ID < 0 ? vec3(0.0) : vec3(UV, VERTEX.y); v_hair = HAIR[v_caste] * mix(0.62, 1.30, s4); if (limb == 7 && kind == 7) v_spot.z = K; UV2 = vec2(0.0);
}

void fragment() {
	NORMAL = normalize(NORMAL);
	vec3 col = v_color, light = vec3(0.0); float metal = 0.0, rough = 0.85, silk = 0.0; int kind = v_kind; vec2 p = v_spot.xy;
	if (kind == 7) {
		// The face. Everything fades out where it would be smaller than a point of the picture.
		float a = max(fwidth(p.x), fwidth(p.y)), near = smoothstep(0.011, 0.004, a); a = max(a * 0.7, 0.0004); vec2 q = vec2(abs(p.x) - 0.031, p.y); vec3 skin = col;
		float red = exp(-dot(vec2(abs(p.x) - 0.040, p.y + 0.030) / 0.020, vec2(abs(p.x) - 0.040, p.y + 0.030) / 0.020)); col *= mix(vec3(1.0), vec3(1.06, 0.90, 0.88), red);
		float lid = 0.0058 * (1.0 - pow(min(abs(q.x) / 0.0150, 1.0), 2.0)), eye = smoothstep(-a, a, lid - abs(q.y)) * step(abs(q.x), 0.0150); col *= 1.0 - 0.28 * smoothstep(0.022, 0.006, length(q * vec2(0.9, 1.5))) * near;
		float c = length(q - vec2(0.0, 0.0006)), big = v_caste == 11 ? 0.0092 : 0.0068; vec3 ball = mix(vec3(0.44, 0.41, 0.38), EYES[v_caste] * mix(0.35, 0.95, smoothstep(0.0066, 0.0040, c)), smoothstep(big + a, big - a, c)); ball = mix(ball, vec3(0.004), smoothstep(0.0030 + a, 0.0030 - a, c)); ball += smoothstep(0.0016 + a, 0.0010 - a * 0.5, length(q - vec2(0.0018, 0.0030))) * 0.7; ball *= smoothstep(-0.001, 0.0040, lid - q.y) * 0.65 + 0.35;
		col = mix(col, ball, eye * near); col = mix(col, skin * 0.10, smoothstep(0.0010 + a, 0.0010 - a, abs(q.y - lid - 0.0006)) * step(abs(q.x), 0.0160) * near * 0.9);
		float arch = 0.0185 + 0.0030 * (1.0 - pow((q.x - 0.003) / 0.018, 2.0)), wide = 0.0030 * smoothstep(0.023, 0.006, q.x) * smoothstep(-0.021, -0.013, q.x); col = mix(col, v_hair * 0.55, smoothstep(wide + a, wide - a, abs(p.y - arch)) * step(0.0006, wide) * near * (v_caste == 4 ? 0.0 : 0.88));
		float mouth = 0.0062 * (1.0 - pow(min(abs(p.x) / 0.0225, 1.0), 2.0)), d = abs(p.y + 0.0605); col = mix(col, skin * vec3(0.86, 0.50, 0.48), smoothstep(mouth + a, mouth - a, d) * step(abs(p.x), 0.0225) * near * 0.85); col = mix(col, skin * 0.22, smoothstep(0.0009 + a, 0.0009 - a, abs(p.y + 0.0600 + 0.05 * abs(p.x) * abs(p.x) / 0.02)) * step(abs(p.x), 0.0205) * near * 0.8);
		rough = mix(0.68, 0.16, eye * near); silk = 0.12;
	} else if (kind == 2) { rough = 0.68; silk = 0.12; }
	else if (kind == 3) {
		// Hair: fine strands that turn the light, and a soft band of shine across them where the head is round.
		float close = smoothstep(0.004, 0.0008, max(fwidth(p.x), 1e-5)); vec2 q = vec2(p.x * 15.0, p.y * 1.2); float a = texture(noise, q).r, b = texture(noise, q * vec2(3.1, 1.7) + 0.37).r, lock = a * 0.6 + b * 0.4 * close + 0.5 * 0.4 * (1.0 - close);
		vec3 across = normalize(cross((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz, NORMAL) + vec3(1e-4)); NORMAL = normalize(NORMAL + across * ((a - 0.5) * 0.7 + (b - 0.5) * 0.9 * close)); float up = dot(NORMAL, (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz) + (lock - 0.5) * 0.5;
		col *= (0.50 + 0.90 * lock) * (1.0 + 0.9 * exp(-pow((up - 0.45) / 0.16, 2.0))); rough = 0.68; silk = 0.30;
	}
	else if (kind == 4) { metal = 0.90; rough = 0.46; }
	else if (kind == 14) { metal = 0.80; rough = 0.42; }
	else if (kind == 6) { light = col * mix(1.1, 2.8, max(night, gloom)); }
	else if (kind == 8) { float m = texture(sigils, p).a; ivec2 at = ivec2(clamp(p * 4.0, vec2(0.0), vec2(3.99))); if (m < 0.42) discard; col = MARK[min(at.y * 4 + at.x, 13)]; metal = 0.6; rough = 0.35; light = col * 0.06; }
	else if (kind == 9 || kind == 13) { rough = 0.42; silk = 0.10; }
	else if (kind == 10) { rough = 0.38; silk = 0.55; }
	else if (kind == 12) { metal = 0.55; rough = 0.08; }
	else { silk = 0.15; float weave = texture(noise, p * 21.0).r; col *= 0.96 + 0.08 * weave; }
	if (v_wear > 0.05 && (kind < 2 || kind == 5 || kind == 9 || kind == 13)) { float d = texture(noise, p * vec2(0.9, 0.55) + v_seed * 7.0).r * 0.5 + texture(noise, p.yx * 2.3 + v_seed * 3.0).r * 0.5; col = mix(col, land * 0.30 + 0.012, v_wear * smoothstep(0.30, 0.85, d + 0.30 * smoothstep(0.75, 0.0, p.y)) * 0.42); rough = max(rough, 0.7); }
	if (v_hot > 0.5) light += vec3(0.45, 0.75, 1.0) * 3.0;
#ifdef ACTOR
	if (smear.x > 0.0 && v_rest.w > 0.0 && v_rest.y < 0.96) {
		// Across the palm runs the wet line of the iron, and when the hand has closed on it, the whole palm is red.
		vec2 q = vec2(v_rest.z - 0.01, v_rest.y - 0.855); float grain = texture(noise, q * 7.0).r - 0.5, line = smoothstep(0.013, 0.008, abs(q.y + 0.18 * q.x) + grain * 0.010) * step(q.x, mix(-0.07, 0.07, min(smear.x, 1.0)));
		float all = smoothstep(0.0, 0.12, (smear.x - 1.0) * 1.35 - length(q / vec2(0.055, 0.105)) + grain * 0.9), red = max(line, all) * smoothstep(0.05, 0.30, v_rest.w); col = mix(col, vec3(0.20, 0.004, 0.005), red); metal *= 1.0 - red; rough = mix(rough, 0.34, red);
	}
	if (smear.y > 0.0 && kind == 7) {
		// Three fingers on the left cheek, from the bone to the jaw. The eyes and the mouth stay free.
		float u = (p.x + 0.22 * p.y - 0.015) / 0.0145, grain = texture(noise, p * vec2(9.0, 4.0)).r - 0.5, finger = floor(u), off = abs(fract(u) - 0.5) + grain * 0.34, high = -0.004 - 0.006 * abs(finger - 1.0);
		float red = smoothstep(0.40, 0.30, off) * step(-0.5, finger) * step(finger, 2.5) * smoothstep(high, high - 0.008, p.y + grain * 0.02) * smoothstep(-0.078, -0.060, p.y + 0.006 * finger - 0.016 * step(finger, 0.5) + grain * 0.03) * smear.y; col = mix(col, vec3(0.20, 0.004, 0.005), red * 0.92); rough = mix(rough, 0.40, red);
	}
#endif
	vec3 n = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, e = (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz; float edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	ALBEDO = col; METALLIC = metal; ROUGHNESS = rough; SPECULAR = kind == 2 || kind == 7 ? 0.18 : 0.35; IRRADIANCE = vec4(around(n) * 1.3, 1.0); vec3 m = mirror_sky(reflect(-e, n), rough); RADIANCE = vec4(min(m, vec3(1.6)) * max(metal, 0.25), 1.0);
	vec3 tint = mix(lamp_tint, vec3(1.0), 0.22), dark = (col + 0.012) * (0.70 + 0.30 * n.y), hall = tint * (dark * CAVE_LIGHT + edge * 0.10) * gloom;
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	hall = pow(hall, vec3(1.0 / 2.2));   // as in shine_of: without it dark cloth is black in a hall and gold is white
#endif
	EMISSION = light + col * around(n) * edge * silk * 1.2 + max(tint * (dark * NIGHT_LIGHT + edge * 0.10) * night, hall);
	FOG = haze((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, CAMERA_POSITION_WORLD);
}
