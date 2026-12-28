// A planet painted onto a flat panel: the picture at the top of a dialog, the backdrop behind one, or a small globe in a list.
shader_type canvas_item;

uniform sampler2D albedo : source_color, repeat_enable, filter_linear_mipmap;
uniform sampler2D normals : hint_normal, repeat_enable, filter_linear_mipmap;
uniform sampler2D fields : repeat_enable, filter_linear;                       // city lights in alpha
uniform sampler2D stars : source_color, repeat_enable, filter_linear_mipmap;
uniform vec2 size = vec2(800.0, 240.0);
uniform vec2 at = vec2(400.0, 700.0);   // middle of the planet, in the units of size
uniform float radius = 600.0;
uniform vec2 look = vec2(0.0);          // what faces the player: longitude in turns, latitude in radians
uniform vec3 sun = vec3(-0.5, 0.5, 0.7);
uniform vec3 air : source_color = vec3(0.4, 0.6, 1.0);
uniform float haze = 1.0;
uniform float relief = 1.0;
uniform float lamps = 0.0;
uniform vec4 wash : source_color = vec4(0.0);
uniform float dawn = 0.0;               // the sun itself, just behind the edge of the planet
uniform float space = 1.0;              // 0 leaves out the sky, so that a globe can stand on a panel
uniform float corner = 0.0;
uniform float fade = 0.0;               // the lower part of the picture that melts into the panel

#include "res://assets/shaders/tone.gdshaderinc"

// Single stars: one in some of the cells of a net.
vec3 points(vec2 p, float one) {
	vec3 q = fract(vec3(floor(p).xyx) * vec3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yxz + 33.33); vec3 h = fract((q.xxy + q.yxx) * q.zyx);
	float far = length(fract(p) - 0.2 - 0.6 * h.xy) / one;
	return mix(vec3(1.0, 0.8, 0.62), vec3(0.72, 0.84, 1.0), h.y) * step(0.62, h.z) * (0.10 + 0.8 * pow(h.x, 5.0)) * exp(-far * far * 1.3);
}

void fragment() {
	vec2 px = UV * size; float unit = max(fwidth(px.x), 0.0001), alpha = COLOR.a;
	vec2 p = vec2(px.x - at.x, at.y - px.y) / radius; float r = length(p), edge = unit / radius;
	vec2 toward = normalize(sun.xy + vec2(0.0001));
	float side = smoothstep(-0.9, 0.8, dot(p / max(r, 0.001), toward));

	vec3 sky = texture(stars, vec2(0.15, 0.32) + (px - size * 0.5) / vec2(5200.0, 2600.0)).rgb; sky = sky * sky * 0.42 + sky * 0.022 + points(px / 13.0, unit / 13.0) + points(px / 31.0 + 7.0, unit / 31.0) * 1.6;
	float h = max(r - 1.0, 0.0) * mix(1.0, radius / 420.0, 0.6);
	vec3 glow = air * (exp(-h * 60.0) * 0.62 + exp(-h * 22.0) * 0.20 + exp(-h * 7.0) * 0.03) * (0.06 + 0.94 * side) * haze;
	if (dawn > 0.0) {
		vec2 d = (p - toward * 1.002) * radius; float away = length(d);
		glow += mix(air, vec3(1.0, 0.92, 0.80), exp(-away / 60.0)) * (exp(-away / 26.0) * 2.2 + exp(-away / 130.0) * 0.55 + exp(-abs(d.x) / 150.0 - abs(d.y) / 2.5) * 0.7) * dawn;
	}

	vec3 col = sky * space + glow; float cover = clamp((1.0 - r) / edge + 0.5, 0.0, 1.0), solid = mix(max(cover, clamp(max(glow.r, max(glow.g, glow.b)), 0.0, 1.0)), 1.0, space);
	if (cover > 0.0) {
		float z = sqrt(max(1.0 - r * r, 0.0)); vec3 n = vec3(p, z);
		float cl = cos(look.y), sl = sin(look.y); vec3 g = vec3(n.x, n.y * cl + n.z * sl, n.z * cl - n.y * sl);
		vec2 uv = vec2(look.x + atan(g.x, g.z) / TAU + 0.5, 0.5 - asin(clamp(g.y, -1.0, 1.0)) / PI);
		// The picture wraps around, so its own derivatives cannot be used to pick the right level of detail.
		float lod = log2(max(float(textureSize(albedo, 0).x) * edge / TAU / max(z, 0.3), 1.0));
		vec3 ground = textureLod(albedo, uv, lod).rgb;
		vec3 east = normalize(vec3(g.z, 0.0, -g.x) + vec3(0.0001)), north = cross(g, east);
		vec2 slope = (textureLod(normals, uv, lod).xy * 2.0 - 1.0) * relief * mix(0.4, 1.0, z); vec3 b = normalize(east * slope.x + north * slope.y + g * sqrt(max(1.0 - dot(slope, slope), 0.05)));
		vec3 s = vec3(sun.x, sun.y * cl + sun.z * sl, sun.z * cl - sun.y * sl);
		float facing = dot(g, s), day = smoothstep(-0.12, 0.34, facing), graze = 1.0 - z;
		vec3 light = mix(vec3(1.0, 0.55, 0.32), vec3(1.0, 0.98, 0.94), smoothstep(-0.05, 0.4, facing)) * (max(dot(b, s), 0.0) * 3.1 + 0.10) * day + vec3(0.012, 0.016, 0.028);
		vec3 land = ground * light; land = mix(land, wash.rgb * dot(land, vec3(0.3, 0.6, 0.1)) * 1.9, wash.a);
		float lamp = textureLod(fields, uv, 0.0).a; land += mix(vec3(1.0, 0.72, 0.38), wash.rgb, wash.a * 0.7) * lamp * lamp * (1.0 - smoothstep(-0.15, 0.25, facing)) * lamps;
		float lit = smoothstep(-0.30, 0.45, facing);
		land = mix(land, air * lit, clamp(pow(graze, 3.0) * haze * 0.85, 0.0, 0.9)) + air * pow(graze, 1.7) * 0.12 * lit * haze + glow * exp(-(1.0 - r) * radius / 9.0) * dawn;
		col = mix(col, agx(land), cover);
	}
	if (fade > 0.0) {   // words stand on the lower part
		col *= 1.0 - 0.72 * smoothstep(1.0 - fade * 1.2, 1.0 - fade * 0.35, UV.y);
		solid *= 1.0 - smoothstep(1.0 - fade, 1.0, UV.y);
	}
	if (corner > 0.0 && px.y < size.y * 0.5) solid *= clamp(0.5 - (length(max(abs(px - size * 0.5) - size * 0.5 + corner, 0.0)) - corner) / unit, 0.0, 1.0);
	COLOR = vec4(col, solid * alpha);
}
