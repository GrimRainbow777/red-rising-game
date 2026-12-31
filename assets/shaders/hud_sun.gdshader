shader_type canvas_item;
float dot2(vec2 p) { return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5); }
float grain(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(dot2(i), dot2(i + vec2(1, 0)), f.x), mix(dot2(i + vec2(0, 1)), dot2(i + 1.0), f.x), f.y); }
void fragment() {
	vec2 p = (UV - 0.5) * 2.7; float r = length(p), px = fwidth(p.x); vec2 q = p * (1.0 + 0.35 * r * r) * 7.0; float g = grain(q + vec2(TIME * 0.05, 0.0)) * 0.6 + grain(q * 2.3 - vec2(0.0, TIME * 0.07)) * 0.4;
	vec3 c = mix(vec3(1.0, 0.965, 0.84), vec3(0.98, 0.70, 0.30), smoothstep(0.35, 1.0, r)) * (0.90 + 0.18 * g); float disc = 1.0 - smoothstep(1.0 - px, 1.0 + px, r);
	float glow = exp(-max(0.0, r - 1.0) * 9.0) * 0.38 * smoothstep(1.35, 1.1, r); COLOR = vec4(mix(vec3(1.0, 0.72, 0.36), c, disc), max(disc, glow) * COLOR.a);   // the alpha that comes in fades it with its panel
}
