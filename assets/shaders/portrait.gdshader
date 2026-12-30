// Somebody in the arch of the design: a dark ground with a breath of their color, the figure, and a thin frame in the metal of the House. All in one draw, sharp at every size.
shader_type canvas_item;
render_mode unshaded;
uniform sampler2D face : source_color, filter_linear_mipmap, repeat_disable;
uniform float shown = 0.0;                              // 0 while the picture is loading
uniform vec4 part = vec4(0.0, 0.0, 1.0, 1.0);           // the piece of the picture that is seen: place and size
uniform vec4 hue : source_color = vec4(0.5, 0.5, 0.5, 1.0);
uniform vec4 metal : source_color = vec4(0.8, 0.8, 0.8, 1.0);
uniform float wide = 100.0;                             // width of the arch in units of the interface
uniform float thin = 1.4;
uniform float light = 1.0;                              // small faces get a little more
void fragment() {
	vec2 p = UV * vec2(wide, wide * 1.2); float r = wide * 0.5, pixel = max(fwidth(UV.y) * wide * 1.2, 0.0001);
	float d = p.y < r ? length(p - vec2(r)) - r : max(abs(p.x - r) - r, p.y - wide * 1.2);
	// The light of the room stands behind the head and dies towards the feet.
	float glow = exp(-dot((UV - vec2(0.44, 0.40)) * vec2(2.0, 1.9), (UV - vec2(0.44, 0.40)) * vec2(2.0, 1.9)));
	vec3 c = mix(vec3(0.020, 0.022, 0.027), hue.rgb * 0.27 + 0.012, glow * 0.85) * (1.0 - 0.45 * smoothstep(0.55, 1.0, UV.y));
	vec2 at = part.xy + UV * part.zw; vec4 f = texture(face, at); float inside = step(0.0, at.x) * step(at.x, 1.0) * step(0.0, at.y) * step(at.y, 1.0);
	c = mix(c, min(f.rgb * light, vec3(1.0)) * (1.0 - 0.22 * smoothstep(0.72, 1.0, UV.y)), f.a * shown * inside);
	c = mix(c, metal.rgb, clamp((d + thin) / pixel + 0.5, 0.0, 1.0));
	COLOR = vec4(c, clamp(0.5 - d / pixel, 0.0, 1.0)) * COLOR.a;
	COLOR.rgb = c;
}
