shader_type canvas_item;
uniform vec2 size; uniform vec4 hole; uniform vec4 clear_part; uniform float dark;
float box(vec2 p, vec4 r) { vec2 h = r.zw * 0.5, q = abs(p - r.xy - h) - h; return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0); }
void fragment() {
	vec2 p = UV * size; float d = hole.z > 0.0 ? box(p, hole) : 1e4, e = clear_part.z > 0.0 ? box(p, clear_part) : 1e4;
	COLOR = vec4(0.004, 0.005, 0.007, COLOR.a * dark * smoothstep(0.0, 5.0, d) * mix(0.35, 1.0, smoothstep(-2.0, 7.0, e)));
}
