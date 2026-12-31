// The dark around the holoCan. It hangs in a cavern of a room, and its picture is the only light there: pale, weak, and of the same color as the picture.
shader_type canvas_item;
render_mode unshaded;
uniform sampler2D picture : repeat_disable, filter_linear;
uniform vec2 area = vec2(1600.0, 900.0);
uniform vec4 box = vec4(40.0, 80.0, 1120.0, 630.0);   // left, top, width, height
uniform float strong = 1.0;
varying flat vec3 mean; varying vec2 at;
void vertex() {
	at = UV * area; mean = vec3(0.0);
	for (int i = 0; i < 24; i++) mean += textureLod(picture, vec2((float(i % 6) + 0.5) / 6.0, (float(i / 6) + 0.5) / 4.0), 0.0).rgb; mean /= 24.0;
}
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
void fragment() {
	vec2 half_box = box.zw * 0.5, d = max(abs(at - box.xy - half_box) - half_box, vec2(0.0)); float far = length(d);
	vec3 light = mix(mean, vec3(dot(mean, vec3(0.33))), 0.35) * (0.17 * exp(-far / 46.0) + 0.10 * exp(-far / 210.0)) * strong;
	COLOR = vec4(vec3(0.0075, 0.0085, 0.0110) + light + (hash(at) - 0.5) / 220.0, COLOR.a);
}
