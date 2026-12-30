// Somebody who stands in front of the picture: a thin rim of light along the edge, and less light towards the feet. With dark at 1 only the outline is left.
shader_type canvas_item;
render_mode unshaded;
uniform vec4 rim = vec4(1.0);
uniform float dark = 0.0;
uniform float foot = 0.35;      // how much light the lower end loses
uniform float rough = 0.0;      // a poor picture
uniform float clock = 0.0;
varying vec2 step_uv;
void vertex() { step_uv = TEXTURE_PIXEL_SIZE; }
void fragment() {
	vec4 c = texture(TEXTURE, UV); vec2 s = TEXTURE_PIXEL_SIZE * max(1.0, fwidth(UV.x) / TEXTURE_PIXEL_SIZE.x) * 1.7;
	// The edge is where a step to the side leaves the figure. The light comes from above and from the screen behind, so the lower edges stay dark.
	float left = texture(TEXTURE, UV - vec2(s.x, 0.0)).a, right = texture(TEXTURE, UV + vec2(s.x, 0.0)).a, up = texture(TEXTURE, UV - vec2(0.0, s.y)).a, up2 = texture(TEXTURE, UV - s * 1.6).a, up3 = texture(TEXTURE, UV + vec2(s.x, -s.y) * 1.6).a;
	float line = clamp(c.a * 5.0 - left - right - up - up2 - up3, 0.0, 1.0) * c.a;
	vec3 body = c.rgb * mix(1.0, 1.0 - foot, smoothstep(0.45, 1.0, UV.y)); body = mix(body, body * 0.10 + rim.rgb * 0.025, dark);
	body = mix(body, rim.rgb, line * rim.a);
	COLOR = vec4(body, c.a);
}
