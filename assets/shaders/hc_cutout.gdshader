// Somebody who stands in front of the picture. They are cut out, so everything here serves one end: that they seem to stand in that light. The sides of the picture melt away, because broad shoulders reach beyond it.
// The light of the footage behind them falls on them and draws a thin rim along the edge, and there is less of it towards the feet. With dark at 1 only the outline is left.
shader_type canvas_item;
render_mode unshaded;
uniform vec4 rim = vec4(1.0);
uniform float dark = 0.0;
uniform float foot = 0.35;      // how much light the lower end loses
uniform float melt = 0.0;       // how much of the lower end melts away, for those who stand on nothing
uniform float lit = 0.0;        // how much light of the picture behind falls on them
uniform sampler2D behind : repeat_disable, filter_linear_mipmap, hint_default_black;
varying flat vec3 near; varying flat vec3 far;
vec3 some(float x, float wide) { vec3 c = vec3(0.0); for (int i = 0; i < 9; i++) c += textureLod(behind, vec2(x + (float(i % 3) - 1.0) * wide, 0.24 + float(i / 3) * 0.22), 4.0).rgb; return c / 9.0; }
void vertex() { near = lit > 0.0 ? some(0.14, 0.10) : vec3(0.0); far = lit > 0.0 ? some(0.58, 0.20) : vec3(0.0); }
vec3 hue(vec3 c) { float l = max(dot(c, vec3(0.30, 0.55, 0.15)), 0.02); return mix(vec3(1.0), clamp(c / l, 0.0, 2.2), 0.62); }
void fragment() {
	vec4 c = texture(TEXTURE, UV); vec2 s = TEXTURE_PIXEL_SIZE * max(1.0, fwidth(UV.x) / TEXTURE_PIXEL_SIZE.x) * 1.7;
	// The edge is where a step to the side leaves the figure. The light comes from above and from the screen behind, so the lower edges stay dark.
	float left = texture(TEXTURE, UV - vec2(s.x, 0.0)).a, right = texture(TEXTURE, UV + vec2(s.x, 0.0)).a, up = texture(TEXTURE, UV - vec2(0.0, s.y)).a, up2 = texture(TEXTURE, UV - s * 1.6).a, up3 = texture(TEXTURE, UV + vec2(s.x, -s.y) * 1.6).a;
	float line = clamp(c.a * 5.0 - left - right - up - up2 - up3, 0.0, 1.0) * c.a, side = smoothstep(0.30, 0.70, UV.x);
	// A camera is set for the picture behind, so a dark one makes them a little darker. The hue stays weak: skin and hair must still say which Color somebody is.
	vec3 fall = mix(near, far, side); float level = dot(fall, vec3(0.30, 0.55, 0.15)); vec3 body = c.rgb * mix(vec3(1.0), mix(vec3(1.0), hue(fall), 0.45) * mix(0.80, 1.08, smoothstep(0.04, 0.45, level)), lit);
	// Some of that light wraps around the edge of whoever stands in it.
	float soft = clamp(1.0 - textureLod(TEXTURE, UV + vec2((side - 0.5) * 0.030, -0.012), 4.0).a, 0.0, 1.0); body += fall * soft * 0.55 * lit;
	body *= mix(1.0, 1.0 - foot, smoothstep(0.45, 1.0, UV.y)); body = mix(body, body * 0.10 + rim.rgb * 0.025, dark);
	body = mix(body, mix(rim.rgb, hue(fall) * min(1.0, 0.35 + level * 1.6), 0.7 * lit), line * rim.a);
	COLOR = vec4(body, c.a * smoothstep(0.0, 0.11, UV.x) * smoothstep(1.0, 0.89, UV.x) * (1.0 - smoothstep(1.0 - melt, 1.0, UV.y)));
}
