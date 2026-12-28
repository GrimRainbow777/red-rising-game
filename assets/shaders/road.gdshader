// Dashed roads and lanes. UV.x is the way along in pixels, UV.y the way across in pixels. Below 0 along means a plain line, for orbits and frames.
shader_type canvas_item;
render_mode blend_mix;
void fragment() {
	float dash = UV.x < 0.0 ? 0.0 : abs(fract(UV.x / 11.0) - 0.5) * 11.0;
	float across = UV.x < 0.0 ? abs(UV.y) * 1.25 : abs(UV.y);
	float a = (1.0 - smoothstep(0.75, 1.75, across)) * (1.0 - smoothstep(2.6, 3.6, dash)) * COLOR.a;
	// The shadow is stronger than the line itself, or a quiet road would vanish on the pale ground of Luna.
	float dark = (1.0 - smoothstep(1.4, 3.4, across)) * (1.0 - smoothstep(3.4, 5.0, dash)) * (UV.x < 0.0 ? 0.45 * COLOR.a : 0.66 * sqrt(COLOR.a));
	float all = max(a, dark);
	COLOR = vec4(COLOR.rgb * (a / max(all, 0.001)), all);
}
