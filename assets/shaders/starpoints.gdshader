// Sharp single stars. Every star is a small square that is moved to its place on the screen here.
shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never, shadows_disabled;

uniform mat3 turn = mat3(1.0);        // from the sky to the camera
uniform vec2 span = vec2(1.0, 0.6);
uniform vec2 square = vec2(1.0);      // half size of the far plane in world units
uniform float grain = 0.002;          // one pixel, in halves of the screen height
uniform float light = 1.0;
varying vec2 v_at;

void vertex() {
	// VERTEX is the direction of the star. UV is the corner, and COLOR holds the tint and, in alpha, the size.
	vec3 d = turn * VERTEX;
	v_at = UV * 2.0 - 1.0;
	float twinkle = 0.75 + 0.25 * sin(TIME * (0.6 + COLOR.a * 2.0) + VERTEX.x * 90.0);
	if (d.z > -0.05) VERTEX = vec3(0.0, 0.0, 10000.0);
	else {
		vec2 p = d.xy / -d.z / span;
		float s = grain * (1.1 + COLOR.a * COLOR.a * 5.0);
		p += v_at * vec2(s * span.y / span.x, s);
		VERTEX = vec3(p * square, 0.0);
	}
	COLOR.rgb *= twinkle * (0.25 + COLOR.a);
}

void fragment() {
	float r = length(v_at);
	ALBEDO = COLOR.rgb * (exp(-r * r * 7.0) + 0.12 * max(0.0, 1.0 - r)) * light;
}
