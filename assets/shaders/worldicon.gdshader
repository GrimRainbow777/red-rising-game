shader_type canvas_item;
// A small lit globe for cards and lists, from the same picture as the large one.

uniform sampler2D skin : source_color, repeat_enable, filter_linear_mipmap;
uniform vec3 air = vec3(1.0);
uniform float ball = 1.0;       // radius of the globe as a part of half the square
uniform float level = 3.0;      // which mipmap fits the size on the screen
uniform float middle = 0.5;    // which side of the world looks at the player
uniform bool ringed = false;
uniform bool rocks = false;       // the Belt: a small world among stones

const vec3 SUN = vec3(-0.45, 0.47, 0.76);

// Place and size of the stones around the small world in the middle.
const vec3 STONES[7] = { vec3(0.62, 0.60, 0.24), vec3(-0.74, 0.44, 0.17), vec3(0.80, -0.18, 0.15), vec3(-0.55, -0.72, 0.21), vec3(0.30, -0.84, 0.12), vec3(-0.10, 0.86, 0.11), vec3(-0.88, -0.14, 0.10) };

void fragment() {
	vec2 p = (UV * 2.0 - 1.0) * vec2(1.0, -1.0) / ball, home = vec2(0.0);
	if (rocks) {
		float size = 0.50;
		for (int i = 0; i < 7; i++) if (distance(p, STONES[i].xy) < STONES[i].z * 1.25) { home = STONES[i].xy; size = STONES[i].z; }
		p = (p - home) / size; float a = atan(p.y, p.x) + home.x * 9.0;
		if (home != vec2(0.0)) p *= 1.0 + 0.13 * sin(a * 3.0) + 0.09 * sin(a * 5.0 + 1.0);
	}
	float r = length(p), soft = fwidth(p.x) * 1.2;
	vec3 n = vec3(p, sqrt(max(0.0, 1.0 - r * r)));
	vec3 g = vec3(n.x, n.y * 0.97 + n.z * 0.24, n.z * 0.97 - n.y * 0.24);      // seen from a little above
	vec3 c = textureLod(skin, vec2(atan(g.x, g.z) / TAU + middle + home.x, acos(clamp(g.y, -1.0, 1.0)) / PI), level).rgb;
	float light = clamp(dot(n, normalize(SUN)), 0.0, 1.0);
	c = c * (0.06 + 1.35 * light) + air * pow(min(r, 1.0), 6.0) * (0.10 + light) * 0.55;
	float a = 1.0 - smoothstep(1.0 - soft, 1.0 + soft, r);
	if (ringed) {
		// The ring is a flat disc seen at an angle. Its near half passes in front of the globe.
		vec2 q = vec2(p.x * 0.97 + p.y * 0.22, (p.y * 0.97 - p.x * 0.22) / 0.30);
		float d = length(q), inside = smoothstep(1.25, 1.30, d) * (1.0 - smoothstep(2.12, 2.18, d));
		float bands = 0.62 + 0.38 * sin(d * 21.0) * sin(d * 9.0 + 1.0);
		float show = inside * bands * (q.y < 0.0 ? 1.0 : 1.0 - a);
		c = mix(c, vec3(0.93, 0.84, 0.66), show); a = max(a, show * 0.9);
	}
	COLOR = vec4(c, a * COLOR.a);
}
