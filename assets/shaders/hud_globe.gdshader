shader_type canvas_item;
uniform sampler2D map : source_color, repeat_enable, filter_linear_mipmap;
uniform vec3 air : source_color; uniform float turn; uniform float ringed; uniform float fine;
void fragment() {
	vec2 p = (UV * 2.0 - 1.0) * (ringed > 0.5 ? 1.55 : 1.04);
	float r = length(p), px = fwidth(p.x);
	vec3 n = vec3(p.x, -p.y, sqrt(max(0.0, 1.0 - r * r))); float tilt = 0.32; vec3 m = vec3(n.x, n.y * cos(tilt) + n.z * sin(tilt), n.z * cos(tilt) - n.y * sin(tilt));
	float lon = atan(m.x, m.z) + turn + TIME * 0.06, lat = asin(clamp(m.y, -1.0, 1.0)); vec3 c = textureLod(map, vec2(lon / TAU + 0.5, 0.5 - lat / PI), fine).rgb;
	float sun = smoothstep(-0.25, 0.95, dot(n, normalize(vec3(-0.55, 0.55, 0.62)))); c = c * (0.10 + 1.45 * sun) + air * pow(1.0 - n.z, 3.0) * (0.15 + sun) * 0.9;
	float shown = COLOR.a, whole = smoothstep(1.0, 1.0 - px * 1.5, r);   // the alpha that comes in fades it with its panel
	if (ringed > 0.5) {
		vec2 q = vec2(p.x * 0.94 + p.y * 0.34, (p.y * 0.94 - p.x * 0.34) / 0.30); float d = length(q), band = smoothstep(1.18, 1.24, d) * smoothstep(1.52, 1.46, d) * (0.55 + 0.45 * smoothstep(0.0, 0.03, abs(d - 1.37)));
		band *= q.y > 0.0 || r > 1.0 ? 1.0 : 0.0; c = mix(c, vec3(0.86, 0.78, 0.62), band); whole = max(whole, band);
	}
	COLOR = vec4(c, whole * shown);
}
