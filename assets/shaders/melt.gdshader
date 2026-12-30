// A photograph that melts out of the dark: nothing on the left, all of it after a part of its width, and a little darker towards the foot, where words may stand.
// With "rises" it is whole at the top and melts towards its foot.
shader_type canvas_item;
render_mode unshaded;
uniform vec2 size = vec2(100.0, 100.0);
uniform float begin = 0.0;
uniform float whole = 0.6;
uniform float foot = 0.45;
uniform bool rises = false;
varying vec2 at;
void vertex() { at = VERTEX / size; }
void fragment() {
	float k = clamp(((rises ? 1.0 - at.y : at.x) - begin) / (whole - begin), 0.0, 1.0); k = k * k * (3.0 - 2.0 * k);
	COLOR = vec4(COLOR.rgb * (1.0 - foot * smoothstep(0.35, 1.0, at.y)), COLOR.a * k);
}
