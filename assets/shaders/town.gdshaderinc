// Shared by everything in the city view: the light of the hour, a sky for reflections, and the paths of everything that moves.
uniform float night = 0.0;                                   // 0 by day, 1 at night
uniform float gloom = 0.0;                                   // 1 where no sky is, such as a cavern
uniform vec3 sky_high : source_color = vec3(0.3, 0.5, 0.8);
uniform vec3 sky_low : source_color = vec3(0.8, 0.8, 0.7);
uniform vec3 land : source_color = vec3(0.3, 0.2, 0.15);
uniform vec3 sun_at = vec3(0.4, 0.6, 0.3);
uniform vec3 beam_at = vec3(0.4, 0.6, 0.3);                    // where the light comes from that throws the shadows: the sun, or at night a moon
uniform float moon = 0.0;                                    // how much light the night sky gives, less below clouds and none in a cavern
uniform vec3 sun_tint : source_color = vec3(1.0, 0.95, 0.85);
uniform float sun_power = 1.0;
uniform vec3 lamp_tint : source_color = vec3(1.0, 0.7, 0.4);
uniform vec3 shine : source_color = vec3(0.0);               // light from a planet close by, for places without air
uniform float clock = 0.0;                                   // seconds, only for motion
// The weather, see CityWeather.
uniform float wet = 0.0;                                     // how wet the ground is
uniform float frost = 0.0;                                   // how much fresh snow lies on everything
uniform float gale = 1.0;                                    // wind: 1 a breeze, 3 a storm
uniform float flash = 0.0;                                   // light of a bolt of lightning

float hash(vec2 p) { p = fract(p * vec2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return fract((p.x + p.y) * p.x); }
/** How much of a lamp's color arrives. The simple renderer calculates with colors as they are stored, where a third of the light has to be more than half of the number. Without this every window is much too dark there. */
float shine_of(float k) {
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	return pow(max(k, 0.0), 1.0 / 2.2);
#else
	return k;
#endif
}
float luma(vec3 c) { return dot(c, vec3(0.3, 0.6, 0.1)); }

/** The sky as polished things mirror it. A blurred copy is enough, and it costs no pictures. */
vec3 mirror_sky(vec3 d, float rough) {
	float up = d.y, soft = mix(0.03, 0.5, rough);
	vec3 c = mix(sky_low, sky_high, smoothstep(0.0, 0.7, up));
	c = mix(mix(land, sky_low, 0.35) * (0.25 + 0.6 * luma(sky_low)), c, smoothstep(-soft, soft, up));
	float s = clamp(dot(d, sun_at), 0.01, 1.0);
	c += shine * (0.6 + 0.4 * up);
	return c + sun_tint * sun_power * (pow(s, mix(900.0, 6.0, sqrt(rough))) * mix(2.2, 0.12, rough) + 0.10 * pow(s, 8.0));
}

/** Light from the whole sky and from the ground, for a face that looks this way. */
uniform float fill = 0.6;
/** The night models as well: cold light from the side of the moon, a little from everywhere, and hardly any on what looks down. */
vec3 moonlight(vec3 n) { float side = dot(n, beam_at) * 0.5 + 0.5; return vec3(0.080, 0.105, 0.150) * moon * (0.22 + 0.78 * side * side) * (0.62 + 0.38 * n.y); }
/** In such a light the eye sees hardly any color. */
vec3 dim(vec3 c) { return mix(c, vec3(luma(c)) * vec3(0.84, 0.97, 1.08), moon * 0.55); }
vec3 around(vec3 n) { vec3 up = mix(sky_low, sky_high, 0.45), down = land * (0.35 + 0.65 * luma(sky_low)) * mix(0.55, 1.0, sun_power); return mix(mix(down, sky_low * 0.85, smoothstep(-1.0, 0.0, n.y)), up, smoothstep(0.0, 1.0, n.y)) * fill + shine * (0.75 + 0.25 * n.y) + vec3(0.55, 0.62, 0.8) * flash * (0.7 + 0.3 * n.y) + moonlight(n); }

uniform vec3 low_glow : source_color = vec3(1.0, 0.6, 0.3);      // the light around a low sun
uniform float dusk = 0.0;
uniform float bronze = 0.0;                                  // how much of the whole sky a low sun colors
uniform float airless = 0.0;
uniform float sight = 9000.0;                                // meters until things fade into the air
uniform float mist = 0.0;                                    // haze that lies in the low ground, up to the height mist_top
uniform float mist_top = 40.0;

/** The color of the air in a direction, without sun, stars and clouds. The sky and the haze share it, so the land fades into the sky without a seam. */
vec3 air(vec3 d) {
	float rim = pow(1.0 - clamp(d.y, 0.0, 1.0), 3.4), toward = max(dot(normalize(d.xz + 1e-5), normalize(sun_at.xz + 1e-5)), 0.0), s = max(dot(d, sun_at), 0.0);
	vec3 c = mix(sky_high, sky_low, rim); c = mix(c, low_glow * (0.8 + 0.5 * sun_power), dusk * rim * (0.18 + 0.72 * pow(toward, 3.0)) * (1.0 - airless)); c += low_glow * dusk * pow(s, 10.0) * 0.5 * (1.0 - airless);
	c = mix(c, low_glow * mix(0.34, 0.95, rim) * (0.75 + 0.35 * toward), bronze * dusk * 0.72);
	return c + sun_tint * sun_power * (pow(s, 6.0) * 0.07 + pow(s, 90.0) * 0.30) * (1.0 - airless * 0.9);
}
/** What the air between the eye and a point adds: its color and how much it hides. */
vec4 veil(vec3 at, vec3 eye) {
	vec3 to = at - eye; float len = length(to); vec3 d = to / max(len, 0.001); float hide = 1.0 - exp(-pow(len / sight, 1.35) * 1.55);
	if (mist > 0.0) { float a = clamp((mist_top - at.y) / mist_top, 0.0, 1.0); hide = 1.0 - (1.0 - hide) * exp(-mist * a * smoothstep(60.0, 2200.0, len)); }
	return vec4(air(vec3(d.x, max(d.y, 0.0), d.z)) * mix(1.0, 0.92, night), hide * (1.0 - airless));
}
/** The same for FOG. The simple renderer expects linear light there, but colors as they are stored in ALBEDO, with which the sky is painted. Without this the land would end in a pale line at the horizon. */
vec4 haze(vec3 at, vec3 eye) {
	vec4 v = veil(at, eye);
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	v.rgb = pow(max(v.rgb, vec3(0.0)), vec3(2.2));
#endif
	return v;
}
