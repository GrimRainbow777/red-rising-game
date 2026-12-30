// A cut on the HC, or a signal that somebody pulls away: what is on the screen falls into strips that jump aside, its colors part, and static runs through it.
shader_type canvas_item;
render_mode unshaded;
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_nearest;
uniform float amount : hint_range(0.0, 1.0) = 0.0;
uniform float red = 0.0;

float hash(vec2 p) { p = fract(p * vec2(0.1031, 0.1137)); p += dot(p, p.yx + 33.33); return fract((p.x + p.y) * p.x); }

void fragment() {
	float t = floor(TIME * 24.0), px = max(1.0, round(1.0 / (SCREEN_PIXEL_SIZE.y * 900.0)));
	// Broad strips jump far and seldom, narrow ones a little and always.
	float broad = floor(UV.y * 11.0 + hash(vec2(t, 7.0))), narrow = floor(FRAGCOORD.y / (px * 4.0));
	float jump = (hash(vec2(broad, t)) - 0.5) * step(0.50, hash(vec2(broad + 31.0, t))) * 0.22 + (hash(vec2(narrow, t)) - 0.5) * 0.020;
	vec2 at = SCREEN_UV + vec2(jump * amount, (hash(vec2(t, 3.0)) - 0.5) * 0.05 * amount * amount); float part = 0.007 * amount;
	vec3 c = vec3(texture(screen, at + vec2(part, 0.0)).r, texture(screen, at).g, texture(screen, at - vec2(part, 0.0)).b);
	float grain = hash(floor(FRAGCOORD.xy / (px * vec2(3.0, 2.0))) + t * 17.0), snow = step(1.0 - 0.55 * amount, hash(vec2(narrow * 0.7, t + 5.0)));
	c = mix(c, vec3(grain * 0.85), clamp(amount * amount * 0.55 + snow * amount * 0.45, 0.0, 0.92));
	c = mix(c, vec3(dot(c, vec3(0.3, 0.6, 0.1))) * vec3(1.5, 0.12, 0.14), red * 0.75 * amount);
	COLOR = vec4(c, 1.0);
}
