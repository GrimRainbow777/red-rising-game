// The clouds between the map and a city. Cover 0 is clear sight, 1 is all white. They part from the middle.
shader_type canvas_item;
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
uniform float cover = 0.0;
uniform float rush = 0.0;                                    // how far the camera has come through them
uniform float aspect = 1.78;
uniform vec3 light : source_color = vec3(0.9, 0.9, 0.95);
uniform vec3 dark : source_color = vec3(0.5, 0.55, 0.65);

void fragment() {
	vec2 p = (UV - 0.5) * vec2(aspect, 1.0); float r = length(p), a = 0.0; vec3 c = vec3(0.0);
	for (int i = 0; i < 3; i++) {
		float z = fract(rush + float(i) / 3.0), s = mix(1.5, 0.25, z), w = smoothstep(0.0, 0.25, z) * smoothstep(1.0, 0.7, z); vec2 q = p * s + vec2(float(i) * 0.37, float(i) * 0.61);
		float n = texture(noise, q * 0.42).r * 0.62 + texture(noise, q * 1.3 + 0.3).g * 0.26 + texture(noise, q * 3.1).r * 0.12, t = smoothstep(1.02 - cover * 1.25, 1.35 - cover * 1.25, n + r * 0.22 * (1.0 - cover)) * w;
		vec3 k = mix(dark, light, smoothstep(0.25, 0.85, texture(noise, q * 0.42 + vec2(0.02, 0.03)).r)); c = mix(c, k, t); a = a + t * (1.0 - a);
	}
	// At full cover it has the same color as the end of the dive, see dive.gdshader.
	float all = smoothstep(0.62, 0.95, cover); vec3 far = mix(light, dark, 0.12 + 0.5 * smoothstep(0.45, 0.9, texture(noise, p * 0.3 + rush * 0.1).r) * smoothstep(0.0, 0.3, 1.0 - cover)); c = mix(mix(mix(far, c, a), c, a), far, smoothstep(0.85, 1.0, cover)); a = max(a, all);
	COLOR = vec4(c, a);
}
