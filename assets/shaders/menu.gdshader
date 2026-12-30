// What lies between the planet and the words of the menu. It takes the color out of the world, because in the Society a color means a rank,
// and lays the pyramid of the fourteen Colors over it as a sheet of clear glass. Only the lowest layer has a color: the Reds, on whom everything stands.
shader_type canvas_item;

uniform sampler2D screen : hint_screen_texture, filter_linear, repeat_disable;
uniform vec2 size = vec2(1600.0, 900.0);
uniform vec3 ball = vec3(720.0, 470.0, 560.0);   // the planet: middle and radius
uniform vec2 apex = vec2(800.0, 40.0);
uniform float high = 480.0;                      // from the apex to the base line
uniform float silver = 1.0;                      // 0 leaves the planet in its own colors
uniform float night = 1.0;                       // how dark the far side of the planet is
uniform float glass = 1.0;                       // 0 takes the pyramid away
uniform float line = 1.0;                        // the drawing: the base line from the middle to both edges of the window,
uniform float edge = 1.0;                        // the two sides from the base up to the apex,
uniform float cells = 1.0;                       // the walls between the Colors,
uniform float red = 1.0;                         // and the lowest layer, which fills up from below
uniform vec4 blood : source_color = vec4(0.91, 0.20, 0.14, 1.0);

float stroke(float away, float wide, float unit) { return clamp((wide * 0.5 - abs(away)) / unit + 0.5, 0.0, 1.0); }
float near_even(float x) { return abs(x - 2.0 * round(x * 0.5)); }

void fragment() {
	vec2 px = UV * size; float unit = max(fwidth(px.x), 0.0001); vec3 real = texture(screen, SCREEN_UV).rgb;
	float l = dot(real, vec3(0.32, 0.54, 0.14)), base = apex.y + high, floor_ = step(base, px.y) * glass;

	// The world in silver, with a far side that sinks into the dark.
	float out_there = dot((px - ball.xy) / ball.z, normalize(vec2(0.86, 0.42))), dusk = mix(1.0, smoothstep(0.62, -0.80, out_there), night);
	float s = l * mix(1.0, 0.95, silver); vec3 col = mix(real, vec3(0.985, 1.0, 1.03) * s * (0.55 + 0.75 * s), silver) * mix(1.0, 0.10 + 0.95 * dusk, night);
	// Behind a page of text the stars step back, or they look like full stops.
	col *= mix(1.0, 0.34, smoothstep(1.03, 1.12, length(px - ball.xy) / ball.z) * silver * (1.0 - glass));
	col *= mix(1.0, mix(0.44, 0.16, smoothstep(base, size.y, px.y)), floor_);

	if (glass > 0.001) {
		float h = high / 6.0, k = h * 0.57735; vec2 q = vec2((px.x - apex.x) / k, (px.y - apex.y) / h);   // six layers high, and one unit wide per half a triangle
		float in_ = clamp((q.y - abs(q.x)) * h * 0.5 / unit + 0.5, 0.0, 1.0) * (1.0 - step(base, px.y));
		float bright = l * (0.55 + 0.45 * dusk), marble = clamp(0.055 + bright * 0.80 + bright * bright * 0.90, 0.0, 1.0);
		vec3 pane = vec3(0.98, 0.99, 1.0) * marble; float full = clamp((px.y - (base - h * red)) / unit, 0.0, 1.0) * step(5.0, q.y);
		vec3 coal = mix(vec3(0.16, 0.012, 0.010), blood.rgb, smoothstep(0.02, 0.36, bright)); coal = mix(coal, vec3(1.0, 0.62, 0.52), smoothstep(0.42, 0.92, bright));
		pane = mix(pane, coal, full); col = mix(col, pane, in_ * glass * smoothstep(0.0, 1.0, cells));

		float ink = stroke(px.y - base, 2.0, unit) * step(abs(px.x - apex.x), line * size.x * 0.5);
		float side = stroke((q.y - abs(q.x)) * h * 0.5, 2.0, unit) * step(6.0 - 6.0 * edge, q.y) * step(px.y, base) * step(0.0, q.y); ink = max(ink, side);
		if (q.y > abs(q.x) && q.y < 6.0) {
			float wall = q.y > 0.5 && q.y < 5.5 ? stroke((q.y - round(q.y)) * h, 1.3, unit) : 0.0;
			if (q.y > 1.0 && q.y < 3.0) wall = max(wall, max(stroke(near_even(q.x + q.y) * h * 0.5, 1.3, unit), stroke(near_even(q.x - q.y) * h * 0.5, 1.3, unit)));
			if (q.y > 4.0 && q.y < 5.0) wall = max(wall, stroke((abs(q.x) - 1.3333) * k, 1.3, unit));
			ink = max(ink, wall * cells * 0.92);
		}
		col = mix(col, vec3(0.955, 0.955, 0.94), ink * glass);
	}
	COLOR = vec4(col, 1.0);
}
