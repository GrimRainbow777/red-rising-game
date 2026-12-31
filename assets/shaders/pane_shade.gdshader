shader_type canvas_item;
uniform vec2 size; uniform vec4 over; uniform float reach; uniform float dark;
void fragment() {
	vec2 h = over.zw * 0.5, q = max(abs(UV * size - over.xy - h) - h, 0.0) / reach; float grain = fract(sin(dot(FRAGCOORD.xy, vec2(12.9898, 78.233))) * 43758.5453) - 0.5;
	COLOR = vec4(0.012, 0.014, 0.018, (dark * exp(-dot(q, q) * 1.6) + grain / 255.0) * COLOR.a);
}
