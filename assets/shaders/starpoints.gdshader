// The bright stars. Every star is a small square that is moved to its place on the screen here. Its light falls off as in a photograph, and only the brightest get a halo.
shader_type spatial;
render_mode unshaded, cull_disabled, blend_add, depth_draw_never, shadows_disabled;
#include "res://assets/shaders/tone.gdshaderinc"

uniform mat3 turn = mat3(1.0);        // from the sky to the camera
uniform vec2 span = vec2(1.0, 0.6);
uniform vec2 square = vec2(1.0);      // half size of the far plane in world units
uniform float grain = 0.002;          // one pixel, in halves of the screen height
uniform float light = 1.0;
varying vec2 v_at;
varying flat float v_size;

void vertex() {
	// VERTEX is the direction of the star. UV is the corner, and COLOR holds the tint and, in alpha, the brightness from 0 to 1.
	vec3 d = turn * VERTEX; float m = COLOR.a;
	v_size = 2.2 + 11.0 * m * m;      // pixels
	v_at = (UV * 2.0 - 1.0) * v_size;
	if (d.z > -0.05) VERTEX = vec3(0.0, 0.0, 10000.0);
	else {
		vec2 p = d.xy / -d.z / span;
		p += v_at * vec2(grain * span.y / span.x, grain);
		VERTEX = vec3(p * square, 0.0);
	}
	COLOR.rgb *= (0.13 + 1.6 * m * m) * (0.93 + 0.07 * sin(TIME * (0.5 + m) + VERTEX.x * 9.0));
}

void fragment() {
	// Faint stars are finer points, not only darker ones. As gray dots of full size they would look like noise.
	float r = length(v_at), core = exp(-r * r * mix(1.9, 1.1, smoothstep(0.16, 0.45, COLOR.a))), halo = 0.05 / (1.0 + r * r * 0.55) * smoothstep(v_size, v_size * 0.3, r) * COLOR.a;
	ALBEDO = to_screen((mix(COLOR.rgb, vec3(dot(COLOR.rgb, vec3(0.2126, 0.7152, 0.0722))), core * 0.5) * core * 1.5 + COLOR.rgb * halo * 2.4) * light);
}
