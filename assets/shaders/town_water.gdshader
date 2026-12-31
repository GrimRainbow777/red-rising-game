// The sea, a river, or lava. One flat sheet; the ground below it gives the shore.
shader_type spatial;
#include "res://assets/shaders/town.gdshaderinc"
#include "res://assets/shaders/tone.gdshaderinc"

uniform sampler2D noise : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D depths : repeat_disable, filter_linear;    // height of the ground around the city, 0.5 at the waterline
uniform float span = 1000.0;
uniform vec3 water : source_color;
uniform float hot = 0.0;                                     // 1 for lava
uniform float storm = 0.3;
uniform float ice = 0.0;
uniform float swell = 0.0;                                   // height of the waves in meters, on a grid fine enough for them
uniform vec3 dry[8];                                         // holes in the sea: middle and radius
uniform vec4 fires[12];                                       // lights that the water carries towards the eye: place, length, strength
uniform vec3 fire_tint : source_color = vec3(1.0, 0.36, 0.08);
varying vec3 v_at;
varying vec2 v_slope;
varying float v_crest;

// One long wave with a sharp crest: height, and slope along both axes.
vec3 wave(vec2 p, vec2 way, float len, float high) { float k = TAU / len, x = dot(p, way) * k - clock * sqrt(9.8 * k) * 0.6, s = 0.5 + 0.5 * sin(x), h = pow(s, 2.2); return vec3(h * high, way * high * k * 1.1 * pow(s, 1.2) * cos(x)); }

void vertex() {
	v_at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; v_slope = vec2(0.0); v_crest = 0.0;
	if (swell > 0.0) {
		vec2 p = v_at.xz; float calm = smoothstep(6000.0, 1500.0, length(v_at - CAMERA_POSITION_WORLD)); vec2 bend = 26.0 * vec2(sin(p.y * 0.006), sin(p.x * 0.005));
		vec3 w = wave(p + bend, vec2(0.80, 0.60), 210.0, 0.55) + wave(p - bend, vec2(0.97, -0.24), 134.0, 0.30) + wave(p + bend * 0.5, vec2(0.30, 0.95), 83.0, 0.20);
		w *= swell * calm; VERTEX.y += w.x; v_at.y += w.x; v_slope = w.yz; v_crest = w.x / swell;
	}
}

void fragment() {
	for (int i = 0; i < 8; i++) if (distance(v_at.xz, dry[i].xy) < dry[i].z) discard;
	vec2 p = v_at.xz; float away = length(v_at - CAMERA_POSITION_WORLD), t = clock; vec2 uv = p / (2.0 * span) + 0.5;
	float inside = step(abs(uv.x - 0.5), 0.495) * step(abs(uv.y - 0.5), 0.495), depth = mix(1.0, clamp((0.5 - texture(depths, uv).r) * 4.0, 0.0, 1.0), inside);
	// Each layer is turned against the others, and far away a wider one takes over, so that the sea shows no grid.
	vec2 p1 = mat2(vec2(0.80, 0.60), vec2(-0.60, 0.80)) * p, p2 = mat2(vec2(0.42, -0.91), vec2(0.91, 0.42)) * p; float distant = smoothstep(500.0, 2600.0, away);
	vec4 a = texture(noise, p * 0.0125 + vec2(t * 0.010, t * 0.006)), b = texture(noise, p1 * 0.031 - vec2(t * 0.013, -t * 0.009)), c = texture(noise, p2 * 0.0016 + vec2(t * 0.0012, 0.0)); a = mix(a, texture(noise, p1 * 0.0029 + vec2(t * 0.002)), distant); b = mix(b, texture(noise, p2 * 0.0047 - vec2(t * 0.002)), distant);
	if (hot > 0.5) {
		float crust = texture(noise, p * 0.011 + vec2(t * 0.0016, t * 0.0009) + b.r * 0.05).b, glow = 1.0 - smoothstep(0.02, 0.34, crust + (a.r - 0.5) * 0.22); glow = max(glow, smoothstep(0.55, 0.05, depth) * 0.6);
		ALBEDO = vec3(0.03, 0.02, 0.02) * (0.6 + b.a); ROUGHNESS = 0.9; EMISSION = (water * 2.6 + vec3(1.2, 0.5, 0.05) * glow) * glow * glow * 1.8 + water * 0.05;
	} else {
		float fade = 1.0 / (1.0 + away * 0.0016), rise = mix(0.10, 0.34, storm); vec2 g = ((a.rg - 0.5) * 0.9 + (b.rg - 0.5) * 0.7) * rise * mix(0.15, 1.0, fade);
		vec3 n = normalize(vec3(g.x - v_slope.x, 1.0, g.y - v_slope.y)), view = (INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz; float f = pow(1.0 - clamp(dot(n, view), 0.0, 1.0), 5.0) * 0.94 + 0.03; f *= mix(0.5, 1.0, fade);   // far away one pixel holds many waves. The eye sees mostly the sides that lean towards it, and they mirror less, and higher sky, than a flat sheet
		vec3 deep = water * mix(0.55, 1.0, c.r), shoal = mix(water * 1.5 + vec3(0.04, 0.10, 0.09), land, 0.25), body = mix(shoal, deep, smoothstep(0.0, 0.55, depth));
		float foam = smoothstep(0.20, 0.0, depth + (a.r - 0.5) * 0.16 + 0.05 * sin(t * 0.55 + a.g * 9.0)) * step(0.0001, depth) * smoothstep(0.25, 0.7, b.g); foam = max(foam, storm * smoothstep(0.86, 0.98, a.g * 0.6 + b.g * 0.42) * 0.7); foam = max(foam, smoothstep(0.62, 0.95, v_crest + (b.g - 0.5) * 0.5) * smoothstep(0.35, 0.6, a.g) * 0.8 * step(0.001, swell));
		body = mix(body, vec3(0.86, 0.94, 0.98), ice * smoothstep(0.20, 0.42, texture(noise, p * 0.0034 + vec2(t * 0.0002)).b) * 0.85);
		vec3 r = reflect(-view, n); r.y = abs(r.y) + 0.35 * (1.0 - fade); r = normalize(r); vec3 day = (sky_high * 0.4 + sky_low * 0.6) * (0.35 + 0.65 * luma(sky_low)) + sun_tint * sun_power * max(sun_at.y, 0.0) * 0.5;
		ALBEDO = vec3(0.0); ROUGHNESS = 1.0; SPECULAR = 0.0;
		EMISSION = mix(body * day, mirror_sky(r, 0.04 + 0.10 * (1.0 - fade)), f) + vec3(0.92, 0.95, 0.96) * foam * day * 0.8;
		// The moon lights the water as it lights the land, and it glitters on the waves that lean towards it. Without this the sea of the night is a black hole.
		vec3 cold = (to_light(body) + foam * 0.75) * moonlight(n) * 1.2 + vec3(0.080, 0.105, 0.150) * moon * (0.07 + 0.05 * b.g + 1.1 * pow(max(dot(r, beam_at), 0.0), 40.0) * smoothstep(0.35, 0.75, b.g * 0.6 + a.r * 0.5));
		EMISSION = to_screen(to_light(EMISSION) + cold);
		vec2 see = normalize(p - CAMERA_POSITION_WORLD.xz); float shine_on = 0.0;
		for (int i = 0; i < 12; i++) if (fires[i].w > 0.0) { vec2 to = fires[i].xy - p; float along = dot(to, see), off = dot(to, vec2(-see.y, see.x)) + (a.g - 0.5) * 26.0; shine_on += fires[i].w * smoothstep(-14.0, 8.0, along) * exp(-max(along, 0.0) / fires[i].z) * exp(-off * off / (90.0 + along * along * 0.012)); }
		EMISSION += fire_tint * shine_on * (0.25 + 1.5 * smoothstep(0.35, 0.75, b.g * 0.6 + a.r * 0.5)) * mix(0.25, 1.0, night);
	}
	RADIANCE = vec4(0.0, 0.0, 0.0, 1.0);
	FOG = haze(v_at, CAMERA_POSITION_WORLD);
}
