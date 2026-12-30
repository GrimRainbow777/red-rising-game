// Roads and lanes, drawn like the ways on a star chart: thin white dashes with a small tick across them now and then.
// UV.x is the way along in pixels, UV.y the way across in pixels. Below 0 along means a plain line, for orbits, frames and scales.
shader_type canvas_item;
render_mode blend_mix;
void fragment() {
	float px = fwidth(UV.y), y = abs(UV.y), d;
	if (UV.x < 0.0) d = y - 0.55;
	else {
		float dash = length(max(vec2(abs(fract(UV.x / 12.0) - 0.5) * 12.0 - 3.2, y - 0.65), vec2(0.0)));
		float tick = length(max(vec2(abs(fract(UV.x / 72.0 + 0.5) - 0.5) * 72.0 - 0.55, y - 3.2), vec2(0.0)));
		d = min(dash, tick);
	}
	float a = (1.0 - smoothstep(0.0, max(px, 0.4), d)) * COLOR.a;
	// The shadow is stronger than the line itself, or a quiet road would vanish on the pale ground of Luna.
	float dark = (1.0 - smoothstep(0.4, 2.6, d)) * (UV.x < 0.0 ? 0.45 * COLOR.a : 0.60 * sqrt(COLOR.a));
	float all = max(a, dark);
	COLOR = vec4(COLOR.rgb * (a / max(all, 0.001)), all);
}
