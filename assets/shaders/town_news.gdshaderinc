// The picture on the news screens of a city. CityScreens.cs paints it, and every screen shows the same one. p runs from (0, 0) top left to (1, 1).
uniform sampler2D news : source_color, repeat_disable, filter_linear;

/** The picture has no smaller copies, so eight samples are spread over the pixel. From close by it comes apart into rows of lamps. */
vec3 news_at(vec2 p, vec2 dx, vec2 dy) {
	const vec2 at[8] = vec2[8](vec2(0.06, -0.19), vec2(-0.06, 0.19), vec2(0.31, 0.06), vec2(-0.19, -0.31), vec2(-0.31, 0.31), vec2(-0.44, -0.06), vec2(0.19, 0.44), vec2(0.44, -0.44));
	vec3 c = vec3(0.0); for (int i = 0; i < 8; i++) c += texture(news, clamp(p + dx * at[i].x + dy * at[i].y, 0.002, 0.998)).rgb;
	vec2 lamps = p * vec2(256.0, 128.0), f = abs(fract(lamps) - 0.5); float near = 1.0 - smoothstep(0.15, 0.45, max(length(dx) * 256.0, length(dy) * 128.0));
	return c / 8.0 * mix(1.0, 1.35 * (1.0 - smoothstep(0.30, 0.5, max(f.x, f.y)) * 0.75), near);
}
