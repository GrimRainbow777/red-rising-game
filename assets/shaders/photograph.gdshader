shader_type canvas_item;
uniform sampler2D map : source_color, filter_linear, repeat_disable; uniform float aspect = 3.4;
void fragment() {
	// Only a strip of the picture fits, a little above its middle, where cities have their towers. It breathes so slowly that nobody sees it move.
	float share = 1.7778 / aspect, near = 1.0 - 0.018 * (1.0 - cos(TIME * 0.06)); vec2 p = (UV - vec2(0.5, 0.5)) * near + vec2(0.5, 0.5), uv = vec2(p.x, 0.38 - share * 0.5 + p.y * share);
	// The picture is several times larger than its place, so every pixel is an average.
	vec2 d = vec2(dFdx(uv.x), dFdy(uv.y)) / 4.0; vec3 c = vec3(0.0); for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) c += textureLod(map, uv + (vec2(float(i), float(j)) - 1.5) * d, 0.0).rgb; COLOR = vec4(c / 16.0, COLOR.a);
}
