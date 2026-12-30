// The glass of the HC over the whole screen: fine scan lines, darker edges, and a band of light that wanders down. Whatever lies below is the picture.
shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;
uniform float strength = 1.0;   // 0 takes the glass away
uniform float red = 0.0;        // 1 while somebody else has the signal
uniform float words = 0.0;      // how much of the picture at the top a film keeps for its own words: they are as clear as everything the HC writes over the glass

void fragment() {
	// One line is as wide as a pixel of the interface, whatever the size of the window.
	float px = max(1.0, round(1.0 / (SCREEN_PIXEL_SIZE.y * 900.0))), row = mod(floor(FRAGCOORD.y / px), 3.0);
	vec2 q = UV * 2.0 - 1.0; float edge = smoothstep(0.62, 1.55, length(q * vec2(0.92, 1.0)));
	float keep = words > 0.0 ? smoothstep(words, words + 0.08, UV.y) : 1.0; edge *= keep;
	float far = fract(UV.y - TIME * 0.06) - 0.5, band = exp(-far * far * 260.0);
	float shade = 1.0 - (1.0 - 0.15 * keep * step(row, 0.5)) * (1.0 - 0.42 * edge) * (1.0 - 0.10 * red);
	vec3 light = mix(vec3(0.80, 0.90, 1.0) * 0.020, vec3(1.0, 0.10, 0.12) * 0.055, red) * band + vec3(0.075, 0.0, 0.004) * red;
	COLOR = vec4(light, shade) * strength;
}
