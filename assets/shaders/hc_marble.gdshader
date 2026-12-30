// The slab of pale marble in front of whoever speaks for the Society.
shader_type canvas_item;
render_mode unshaded;
uniform vec2 size = vec2(1040.0, 120.0);
uniform float seed = 0.0;
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y); }
float cloud(vec2 p) { float s = 0.0, k = 0.5; for (int i = 0; i < 4; i++) { s += k * noise(p); p = p * 2.07 + 13.1; k *= 0.5; } return s; }
void fragment() {
	vec2 p = UV * size / 190.0 + seed; float a = cloud(p * 1.4), vein = 1.0 - abs(2.0 * cloud(p * vec2(0.7, 1.1) + vec2(a * 1.6, a * 0.9)) - 0.95), thin = pow(clamp(vein, 0.0, 1.0), 26.0), wide = pow(clamp(vein, 0.0, 1.0), 7.0);
	vec3 c = mix(vec3(0.850, 0.848, 0.838), vec3(0.795, 0.798, 0.800), a) - thin * vec3(0.17, 0.165, 0.150) - wide * 0.035;
	c += 0.05 * smoothstep(3.0, 0.0, UV.y * size.y) - 0.10 * smoothstep(4.0, 0.0, (1.0 - UV.y) * size.y);
	COLOR = vec4(c, COLOR.a);
}
