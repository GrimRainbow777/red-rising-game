// The sky of a city, on one large square behind everything: air, sun, stars, clouds, and up to two planets or moons.
shader_type spatial;
render_mode unshaded, fog_disabled, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://assets/shaders/town.gdshaderinc"

uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
uniform sampler2D stars : source_color, repeat_enable, filter_linear;
uniform sampler2D body_a : source_color, repeat_enable, filter_linear_mipmap;
uniform sampler2D body_b : source_color, repeat_enable, filter_linear_mipmap;
uniform sampler2D ring : source_color, repeat_disable, filter_linear_mipmap;
uniform vec4 at_a = vec4(0.0, 0.0, 0.0, 0.0);                // direction, and half of the width in radians, 0 for none
uniform vec4 at_b = vec4(0.0, 0.0, 0.0, 0.0);
uniform vec4 of_a = vec4(0.0);                               // veil of the air by day, tilt, 1 with rings, 1 for a gas giant
uniform vec4 of_b = vec4(0.0);
uniform float star_amount = 0.0;
uniform float cloud_amount = 0.4;
uniform float overcast = 0.0;
uniform float bolt = 0.0;                                    // compass direction of the last lightning, in radians
uniform float sun_size = 0.006;
varying vec3 v_ray;

void vertex() {
	POSITION = vec4(VERTEX.xy, CLIP_SPACE_FAR, 1.0);
	vec4 v = INV_PROJECTION_MATRIX * vec4(VERTEX.xy, 1.0, 1.0); v_ray = mat3(INV_VIEW_MATRIX) * (v.xyz / v.w);
}

vec4 body(sampler2D art, vec4 at, vec4 of, vec3 d, vec3 behind) {
	if (at.w <= 0.0) return vec4(0.0);
	vec3 z = at.xyz, x = normalize(cross(vec3(0.0, 1.0, 0.0), z)), y = cross(z, x); float c = cos(of.y), s = sin(of.y); vec3 xx = x * c + y * s, yy = y * c - x * s;
	float ahead = dot(d, z); if (ahead <= 0.0) return vec4(0.0);
	vec2 q = vec2(dot(d, xx), dot(d, yy)) / ahead / tan(at.w); float r2 = dot(q, q), px = fwidth(q.x) + fwidth(q.y); vec3 sun = normalize(vec3(dot(sun_at, xx), dot(sun_at, yy), -dot(sun_at, z)) + vec3(0.0, 0.0, 0.85));   // never more than half in the dark, so that every world can be known by its face
	 vec4 o = vec4(0.0);
	if (r2 < 1.05) {
		float h = sqrt(max(0.0, 1.0 - r2)); vec3 n = vec3(q, h); vec3 m = of.z > 0.5 ? vec3(n.x, n.y * 0.92 - n.z * 0.38, n.z * 0.92 + n.y * 0.38) : n;
		vec2 uv = vec2(atan(m.x, m.z) / TAU + 0.5 + clock * 0.00012 * (1.0 + 3.0 * of.w), acos(clamp(m.y, -1.0, 1.0)) / PI); vec3 t = textureGrad(art, uv, vec2(px * 0.16, 0.0), vec2(0.0, px * 0.32)).rgb;
		float day = smoothstep(-0.10, 0.45, dot(n, sun)), limb = mix(1.0, pow(max(h, 0.02), 0.45), 0.75);
		vec3 lit = t * (day * limb * 1.25 + 0.012); lit = pow(lit, vec3(1.06)) + mix(vec3(0.25, 0.4, 0.7), t, 0.6) * pow(1.0 - h, 4.0) * day * 0.5;
		o = vec4(lit, smoothstep(1.0 + px, 1.0 - px, sqrt(r2)));
	}
	if (of.z > 0.5) {
		// Rings: where the ray meets their plane, which is tipped towards the city.
		float open = 0.38; vec2 e = vec2(q.x, q.y / open); float r = length(e), k = (r - 1.24) / (2.27 - 1.24);
		if (k > 0.0 && k < 1.0 && (q.y < 0.0 || r2 > 1.0)) { vec4 g = textureLod(ring, vec2(k, 0.5), 1.0); float shadow = smoothstep(0.9, 1.05, length(vec2(e.x, e.y) - normalize(vec2(sun.x, -sun.z / open) + 0.001) * max(0.0, dot(e, normalize(vec2(sun.x, -sun.z / open) + 0.001)))) + step(0.0, dot(e, vec2(sun.x, -sun.z)))); float a = g.a * 0.92 * smoothstep(0.0, 0.02, k); o = vec4(mix(o.rgb * o.a, g.rgb * 0.95 * (0.25 + 0.75 * shadow), a), max(o.a, a)); if (o.a > 0.0 && r2 > 1.05) o.rgb /= 1.0; }
	}
	return o;
}

void fragment() {
	vec3 d = normalize(v_ray); float up = d.y;
	float toward = max(dot(normalize(d.xz + 1e-5), normalize(sun_at.xz + 1e-5)), 0.0), s = max(dot(d, sun_at), 0.0); vec3 sky = air(d);
	vec2 su = vec2(atan(d.x, -d.z) / TAU, 0.5 - asin(clamp(up, -1.0, 1.0)) / PI); vec3 far = textureLod(stars, su, 0.0).rgb * 1.3;
	// Sharp points in front of the soft Milky Way.
	vec2 cell = floor(su * vec2(900.0, 450.0)), f = fract(su * vec2(900.0, 450.0)) - 0.5; float bright = hash(cell + 11.0); vec2 off = vec2(hash(cell + 3.0), hash(cell + 7.0)) * 0.6 - 0.3; far += vec3(0.95, 0.97, 1.0) * step(0.985, bright) * smoothstep(0.16, 0.0, length((f - off) * vec2(max(0.2, cos(up * 1.4)), 1.0))) * pow(fract(bright * 731.0), 3.0) * 3.0;
	float starry = star_amount * mix(1.0, smoothstep(-0.02, 0.35, up), 1.0 - airless); vec3 col = sky + far * starry;

	float open = 1.0 - overcast * 0.9; vec4 b = body(body_b, at_b, of_b, d, sky); b.a *= open; col = mix(col, b.rgb * mix(1.0, 1.0 - of_b.x, 1.0 - night) + sky * (1.0 - airless), b.a);
	vec4 a = body(body_a, at_a, of_a, d, sky); a.a *= open; float veil = mix(of_a.x, of_a.x * 0.35, night); col = mix(col, a.rgb * 1.5 * (1.0 - veil * 0.5) + sky * mix(veil, 1.0, 0.18) * (1.0 - airless), a.a * (1.0 - veil * 0.35));

	float hidden = max(a.a, b.a), disc = smoothstep(cos(sun_size * 1.12), cos(sun_size), dot(d, sun_at)) * (1.0 - hidden); col += sun_tint * (disc * 9.0 + pow(s, 2200.0) * 1.2 * (1.0 - hidden * airless)) * step(0.01, sun_power) * open;
	if (cloud_amount > 0.01 && up > 0.005) {
		vec2 p = d.xz / (up + 0.10) * 0.10 + vec2(clock * 0.0006, clock * 0.0002); float n = texture(noise, p).r * 0.55 + texture(noise, p * 2.7 + 0.3).g * 0.28 + texture(noise, p * 7.1).r * 0.17;
		float thick = smoothstep(0.86 - cloud_amount * 0.62, 1.02 - cloud_amount * 0.30, n) * smoothstep(0.005, 0.12, up), body_n = texture(noise, p + sun_at.xz * 0.012).r; vec3 cloud = mix(sky_low * 1.12, sky_high * 0.5 + sky_low * 0.32, smoothstep(0.35, 0.95, body_n)); cloud = mix(cloud, low_glow * 1.1, dusk * (0.25 + 0.55 * toward)); cloud += sun_tint * sun_power * pow(s, 12.0) * 0.35 * (1.0 - thick * 0.6);
		col = mix(col, cloud, thick * mix(0.9, 0.45, hidden));
	}
	if (flash > 0.01) {
		// The clouds light up around the bolt, and the bolt itself runs crooked from them to the ground.
		float side = atan(d.x, -d.z) - bolt; side = atan(sin(side), cos(side)); col += vec3(0.50, 0.58, 0.85) * flash * (0.16 + 0.6 * exp(-side * side * 5.0) * smoothstep(-0.02, 0.10, up));
		float way = (texture(noise, vec2(up * 1.9 + bolt, bolt)).r - 0.5) * 0.16 + (texture(noise, vec2(up * 9.0, bolt * 3.0)).g - 0.5) * 0.035, arm = way + (0.16 - up) * 0.55 * (0.7 + texture(noise, vec2(up * 6.0, bolt * 5.0)).b * 0.6), thin = 0.0010 + fwidth(side) * 0.7;
		float main_way = smoothstep(thin * 1.8, thin * 0.4, abs(side - way)) * step(up, 0.30), side_way = smoothstep(thin * 1.2, 0.0, abs(side - arm)) * step(up, 0.16) * step(0.05, up) * 0.6; col += vec3(0.75, 0.82, 1.0) * max(max(main_way, side_way), 0.10 * exp(-abs(side - way) * 60.0)) * step(0.0, up) * smoothstep(0.35, 0.75, flash) * 3.0;
	}
	if (up < 0.0) col = mix(col, mix(sky_low * 0.9, col, airless), smoothstep(0.0, -0.03, up));
	ALBEDO = max(col, vec3(0.0)) + (hash(FRAGCOORD.xy) - 0.5) / 255.0;
}
