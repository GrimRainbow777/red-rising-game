// What lies between the planet and the words of the menu. It takes the color out of the world, because in the Society a color means a rank,
// and lays the pyramid of the fourteen Colors over it as a sheet of cut glass. The sun comes up over the edge of the world exactly behind its tip, where the Golds are.
// Only the lowest layer has a color: the Reds, on whom everything stands. It glows like coal, sparks rise from it, and now and then its red climbs the walls between the Colors.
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
uniform float red = 1.0;                         // the lowest layer, which fills up from below,
uniform float dawn = 1.0;                        // the sun behind the tip,
uniform float flash = 0.0;                       // and the moment in which it breaks through
uniform vec4 blood : source_color = vec4(0.91, 0.20, 0.14, 1.0);

const vec3 PAPER = vec3(0.955, 0.955, 0.94);

float stroke(float away, float wide, float unit) { return clamp((wide * 0.5 - abs(away)) / unit + 0.5, 0.0, 1.0); }
float near_even(float x) { return abs(x - 2.0 * round(x * 0.5)); }
float dice(float n) { return fract(sin(n * 127.1) * 43758.5453); }

// The light of the sun at a point, counted from the sun in parts of the height of the window.
vec3 sunrise(vec2 p, float behind) {
	float r = length(p), glow = 0.62 * exp(-r * 21.0) + 0.24 * exp(-r * 6.5) + 0.075 * exp(-r * 2.2);
	// A long thin streak, and two short rays in which the sides of the pyramid run on. They open the triangle of the Houses over that of the Society.
	float streak = exp(-abs(p.y) * 420.0) * (0.75 * exp(-abs(p.x) * 5.5) + 0.25 * exp(-abs(p.x) * 1.9));
	vec2 a = vec2(0.5, 0.8660254), b = vec2(-a.x, a.y); float ray = exp(-abs(p.x * a.y - p.y * a.x) * 520.0) * exp(-r * 13.0) + exp(-abs(p.x * b.y - p.y * b.x) * 520.0) * exp(-r * 13.0);
	float core = smoothstep(0.0125, 0.0070, r);
	return vec3(1.0, 0.985, 0.955) * (glow * mix(1.0, 0.42, behind) + streak * 0.85 + ray * 0.50 + core * 1.3);
}

void fragment() {
	vec2 px = UV * size; float unit = max(fwidth(px.x), 0.0001); vec3 real = texture(screen, SCREEN_UV).rgb;
	float l = dot(real, vec3(0.32, 0.54, 0.14)), base = apex.y + high, below = step(base, px.y);

	// The world in silver, with a far side that sinks into the dark.
	float out_there = dot((px - ball.xy) / ball.z, normalize(vec2(0.86, 0.42))), dusk = mix(1.0, smoothstep(0.62, -0.80, out_there), night);
	float s = l * mix(1.0, 0.95, silver); vec3 col = mix(real, vec3(0.985, 1.0, 1.03) * s * (0.55 + 0.75 * s), silver) * mix(1.0, 0.10 + 0.95 * dusk, night);
	// Before the title the light is hard, as it is without air.
	col = mix(col, vec3(0.985, 1.0, 1.03) * pow(s, 1.28) * 1.30, silver * glass * (1.0 - night));
	float rim = length(px - ball.xy) - ball.z;
	// Behind a page of text the stars step back, or they look like full stops.
	col *= mix(1.0, 0.34, smoothstep(1.03, 1.12, length(px - ball.xy) / ball.z) * silver * (1.0 - glass));

	if (glass > 0.001) {
		float h = high / 6.0, k = h * 0.57735; vec2 q = vec2((px.x - apex.x) / k, (px.y - apex.y) / h);   // six layers high, and one unit wide per half a triangle
		vec2 p = (px - apex) / size.y; float up = q.y - abs(q.x);

		// Below the line it is night. The words stand there, so the ground only keeps the lights of its cities. The night comes with the line, or it would cut the edge of the world where nothing is drawn yet.
		col = mix(col, col * mix(0.62, 0.30, smoothstep(base, size.y, px.y)), below * glass * smoothstep(0.0, 0.25, line - abs(px.x - apex.x) / (size.x * 0.5) + 0.25 * line));
		// Air that catches the sun: a hair of light along the edge of the world, widest where the sun comes up.
		float round_ = exp(-abs(rim) / (size.y * mix(0.0016, 0.0032, exp(-abs(p.x) * 3.0)))) * exp(-abs(p.x) * 2.3) * (1.0 - below);
		col += vec3(1.0, 0.99, 0.97) * round_ * 0.95 * dawn * glass;
		vec3 sun = sunrise(p, step(rim, 0.0)) * (dawn + flash * 1.6); sun += vec3(1.0, 0.98, 0.95) * flash * 0.16 * exp(-length(p) * 1.4);
		col += sun * glass * (1.0 - below);

		float in_ = clamp(up * h * 0.5 / unit + 0.5, 0.0, 1.0) * (1.0 - below);
		// The cut of the glass: every other cell leans a little further away from the light.
		float lean = q.y < 1.0 ? 0.0 : q.y < 3.0 ? mod(floor((q.x + q.y) * 0.5) + floor((q.y - q.x) * 0.5) + floor(q.y), 2.0) : q.y < 4.0 ? 0.35 : q.y < 5.0 ? (abs(q.x) < 1.3333 ? 0.0 : 0.8) : 0.0;
		float bright = l * (0.55 + 0.45 * dusk), marble = 0.050 + bright * 0.78 + bright * bright * 0.60;
		marble = min(marble * mix(1.10, 0.68, lean), 0.40) + (0.17 * exp(-q.y * 0.75) + 0.035 * exp(-q.y * 0.18)) * dawn * mix(1.0, 0.55, lean);
		vec3 pane = vec3(0.98, 0.99, 1.0) * marble;
		// The Golds stand in the sun.
		float cap = step(q.y, 1.0) * dawn; pane = mix(pane, PAPER * mix(1.05, 0.70, clamp(q.y, 0.0, 1.0)), cap);
		float full = clamp((px.y - (base - h * red)) / unit, 0.0, 1.0) * step(5.0, q.y);
		// The coal: the relief of the ground stands out in it, and it is hottest at the foot and in the middle.
		float relief = l - dot(texture(screen, SCREEN_UV + vec2(0.0, -0.0042)).rgb, vec3(0.32, 0.54, 0.14));
		float warm = 0.16 + bright * 0.62 + relief * 2.6 + 0.13 * (q.y - 5.0) - 0.0035 * q.x * q.x + 0.035 * sin(TIME * 0.9 + q.x * 0.8) + 0.03 * sin(TIME * 0.53 - q.x * 1.7);
		vec3 coal = mix(vec3(0.26, 0.016, 0.012), blood.rgb, smoothstep(0.02, 0.36, warm)); coal = mix(coal, vec3(1.0, 0.50, 0.36), smoothstep(0.40, 0.95, warm));
		pane = mix(pane, coal, full); col = mix(col, pane, in_ * glass * smoothstep(0.0, 1.0, cells));

		// Its glow falls on the layer above it, and on the ground below the line.
		float beside = exp(-pow(abs(q.x) / 5.6, 4.0)); col += blood.rgb * red * glass * beside * (below * 0.20 * exp(-(px.y - base) / (high * 0.075)) + (1.0 - below) * step(q.y, 5.0) * in_ * 0.17 * exp((q.y - 5.0) * 2.2));

		float ink = stroke(px.y - base, 2.0, unit) * step(abs(px.x - apex.x), line * size.x * 0.5);
		float side = stroke(up * h * 0.5, 2.0, unit) * step(6.0 - 6.0 * edge, q.y) * (1.0 - below) * step(0.0, q.y); ink = max(ink, side); float wall = 0.0;
		if (up > 0.0 && q.y < 6.0) {
			wall = q.y > 0.5 && q.y < 5.5 ? stroke((q.y - round(q.y)) * h, 1.3, unit) : 0.0;
			if (q.y > 1.0 && q.y < 3.0) wall = max(wall, max(stroke(near_even(q.x + q.y) * h * 0.5, 1.3, unit), stroke(near_even(q.x - q.y) * h * 0.5, 1.3, unit)));
			if (q.y > 4.0 && q.y < 5.0) wall = max(wall, stroke((abs(q.x) - 1.3333) * k, 1.3, unit));
			ink = max(ink, wall * cells * 0.92);
		}
		// Every quarter of a minute the red of the lowest layer climbs along the walls, further on some of them than on others, and sinks back.
		float beat = fract(TIME / 15.0 + 0.55), climb = smoothstep(0.0, 0.42, beat) * (1.0 - smoothstep(0.55, 1.0, beat)) * red, reach = climb * (1.5 + 1.7 * (0.5 + 0.5 * sin(q.x * 2.1 + floor(TIME / 15.0 + 0.55) * 2.4)));
		float heat = max(smoothstep(reach + 0.15, reach - 0.9, 5.0 - q.y) * climb, 0.0) * step(q.y, 5.02) * step(-0.05, up) * step(0.02, reach);
		col = mix(col, mix(PAPER, vec3(1.0, 0.25, 0.16), clamp(heat, 0.0, 1.0)), ink * glass); col += vec3(0.9, 0.12, 0.05) * heat * (0.03 + 0.10 * bright) * in_ * glass;

		// Sparks. Each keeps to a column of its own, so a point only has to look at the two of its column.
		if (q.y > 1.0 && in_ > 0.0 && red > 0.0) {
			float column = floor(q.x / 0.8);
			for (int i = 0; i < 2; i++) {
				float n = column * 2.0 + float(i) + 40.0, life = 7.0 + 7.0 * dice(n + 3.7), t = TIME / life + dice(n), age = fract(t), f = n * 7.3 + floor(t) * 3.1;
				vec2 at = vec2((column + 0.25 + 0.5 * dice(f)) * 0.8 * k + sin(age * 9.0 + f) * 3.0, high - h * 0.5 - age * h * (1.6 + 3.0 * dice(f + 1.3)));
				float d = length((px - apex - at) * vec2(1.0, 0.72)), size_ = 0.75 + 0.75 * dice(f + 5.1), glim = smoothstep(0.0, 0.10, age) * (1.0 - smoothstep(0.45, 1.0, age)) * (0.7 + 0.3 * sin(TIME * 9.0 + f));
				col += (vec3(1.0, 0.42, 0.22) * smoothstep(size_ + 0.9, size_ * 0.3, d) + vec3(0.9, 0.14, 0.06) * exp(-d * d * 0.05) * 0.16) * glim * in_ * red * glass;
			}
		}
	}
	COLOR = vec4(min(col, vec3(1.0)), 1.0);
}
