// Dashed roads and lanes. UV.x is the way along in pixels, UV.y the way across in pixels.
shader_type canvas_item;
render_mode blend_mix;
void fragment() {
	float wide = COLOR.b > 0.0 ? 1.25 : 0.0;
	float dash = abs(fract(UV.x / 11.0) - 0.5) * 11.0;
	float a = (1.0 - smoothstep(0.75, 1.75, abs(UV.y))) * (1.0 - smoothstep(2.6, 3.6, dash));
	float dark = (1.0 - smoothstep(1.4, 3.2, abs(UV.y))) * (1.0 - smoothstep(3.4, 5.0, dash)) * 0.45;
	float all = max(a, dark);
	COLOR = vec4(COLOR.rgb * (a / max(all, 0.001)), all * COLOR.a);
}
