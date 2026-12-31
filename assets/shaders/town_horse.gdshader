// The white horses of a Triumph. Every point knows its three bones, see tools/city/horse.py, and Horse.cs sends the bones: three rows for each.
// COLOR.a names the skin: 0 coat, 1 bare skin, 2 mane and tail, 3 leather, 4 gold, 5 eye, 6 hoof, 7 plume, 8 cloth of the House. UV.y says how much of the sky the point sees.
shader_type spatial;
render_mode cull_disabled;
#include "res://assets/shaders/town.gdshaderinc"
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
const float NIGHT_LIGHT = 0.36, CAVE_LIGHT = 2.0;
#else
const float NIGHT_LIGHT = 0.24, CAVE_LIGHT = 0.62;
#endif
uniform vec4 bones[66];
uniform vec3 owner : source_color = vec3(0.9, 0.7, 0.2);
uniform vec3 plume : source_color = vec3(0.6, 0.1, 0.13);
uniform float coat = 1.0;                                    // no two of the four are of quite the same white
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
varying vec3 v_at; varying flat int v_kind;

void vertex() {
	int pack = int(UV2.x + 0.5), share = int(UV2.y + 0.5); vec3 w = vec3(float(share % 256), float(share / 256), 0.0) / 255.0; w.z = 1.0 - w.x - w.y; ivec3 b = ivec3(pack % 32, (pack / 32) % 32, pack / 1024) * 3;
	vec4 x = bones[b.x] * w.x + bones[b.y] * w.y + bones[b.z] * w.z, y = bones[b.x + 1] * w.x + bones[b.y + 1] * w.y + bones[b.z + 1] * w.z, z = bones[b.x + 2] * w.x + bones[b.y + 2] * w.y + bones[b.z + 2] * w.z;
	v_at = VERTEX; v_kind = int(COLOR.a * 16.0); vec4 p = vec4(VERTEX, 1.0), n = vec4(NORMAL, 0.0); VERTEX = vec3(dot(x, p), dot(y, p), dot(z, p)); NORMAL = normalize(vec3(dot(x, n), dot(y, n), dot(z, n)));
	if (v_kind == 7) VERTEX.xz += vec2(sin(clock * 2.3 + v_at.y * 5.0), cos(clock * 1.7 + v_at.y * 4.0)) * 0.05 * max(v_at.y - 2.16, 0.0) * gale; if (v_kind == 2) VERTEX.xz += vec2(sin(clock * 1.9 + UV.x * 3.0), cos(clock * 1.4 + UV.x * 2.0)) * 0.006 * (1.0 - UV.y * 0.5);
}

void fragment() {
	int kind = v_kind; vec3 col = COLOR.rgb * COLOR.rgb; float see = UV.y, metal = 0.0, rough = 0.62, silk = 0.18, shine_ = 0.22; vec3 up = (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz, thin = vec3(0.0);
	if (kind < 2) {
		// Short hair: it lies along the body, and is a little darker where one looks into it.
		float far = smoothstep(0.02, 0.004, fwidth(v_at.y)), a = texture(noise, v_at.zy * vec2(2.3, 7.0) + v_at.x * 3.0).r, b = texture(noise, v_at.zy * vec2(9.0, 31.0) + v_at.x * 11.0).r; col *= 0.80 * coat * (0.97 + 0.05 * a) * (1.0 + (b - 0.5) * 0.045 * far); thin = vec3(0.24, 0.19, 0.16) * 0.35;
		if (kind == 1) { rough = 0.50; silk = 0.10; }
	} else if (kind == 2) {
		float a = texture(noise, vec2(UV.x * 0.71, v_at.y * 0.35)).r, b = texture(noise, vec2(UV.x * 2.3 + 0.4, v_at.y * 0.8)).r, lock = a * 0.6 + b * 0.4; vec3 across = normalize(cross(up, NORMAL) + vec3(1e-4)); NORMAL = normalize(NORMAL + across * (lock - 0.5) * 1.1);
		col *= 0.78 * coat * (0.74 + 0.48 * lock) * (1.0 + 0.35 * exp(-pow((dot(NORMAL, up) - 0.35 + (lock - 0.5) * 0.4) / 0.18, 2.0))); silk = 0.35; thin = col * 0.30;
	} else if (kind == 3) { rough = 0.40; silk = 0.08; col *= 0.85 + 0.3 * texture(noise, v_at.zy * 6.0 + v_at.x).r; }
	else if (kind == 4) { metal = 0.92; rough = 0.30 + 0.14 * texture(noise, v_at.zy * 4.0 + v_at.x * 3.0).r; }
	else if (kind == 5) { rough = 0.04; shine_ = 1.0; }
	else if (kind == 6) { rough = 0.32; col *= 0.8 + 0.4 * texture(noise, vec2(atan(v_at.x, v_at.z) * 3.0, v_at.y * 0.6)).r; shine_ = 0.4; }
	else if (kind == 7) { col *= plume; silk = 0.8; thin = col * 0.5; rough = 0.8; }
	else { col *= owner * (0.86 + 0.18 * texture(noise, v_at.zy * 14.0).r); silk = 0.5; rough = 0.45; }
	if (kind == 2 || kind == 7) { if (!FRONT_FACING) NORMAL = -NORMAL; }
	vec3 n = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz, e = (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz; float edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0), open = mix(see, 1.0, 0.10);
	ALBEDO = col; METALLIC = metal; ROUGHNESS = rough; SPECULAR = kind == 5 ? 0.6 : 0.28; AO = 1.0; BACKLIGHT = thin * see;
	// What the ground throws back is what models the belly and the inside of the legs.
	// A hair's breadth nearer to the sun, or round shapes would throw a dotted shadow on themselves.
	LIGHT_VERTEX = VERTEX + NORMAL * 0.03 + (VIEW_MATRIX * vec4(beam_at, 0.0)).xyz * 0.05;
	IRRADIANCE = vec4(around(n) * 1.3 * open, 1.0); vec3 m = mirror_sky(reflect(-e, n), rough); RADIANCE = vec4(min(m, vec3(1.8)) * max(metal, shine_) * open, 1.0);
	EMISSION = col * around(n) * edge * silk * open + mix(lamp_tint, vec3(1.0), 0.22) * ((col + 0.012) * (0.70 + 0.30 * n.y) * max(night * NIGHT_LIGHT, gloom * CAVE_LIGHT)) * open * (1.0 - 0.65 * metal);
	FOG = haze((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, CAMERA_POSITION_WORLD);
}
