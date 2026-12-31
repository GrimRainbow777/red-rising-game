// One side of the holoCan, seen in true perspective. Every pixel sends a ray from the eye to the turned side, so words and pictures stay straight however far the box has turned.
// Facing the player a side lies on the pixels one to one. On top of it lies the glass: scan lines, a fringe of color towards the edges, a faint reflection, and whatever goes wrong with the signal.
shader_type canvas_item;
render_mode unshaded;

uniform sampler2D picture : repeat_disable, filter_linear;
uniform vec2 area = vec2(1200.0, 700.0);   // the control this is drawn on
uniform vec2 mid = vec2(600.0, 350.0);     // the middle of the front side in it
uniform vec2 side = vec2(1120.0, 630.0);   // one side of the box
uniform float turned = 0.0;                // the angle of this side, 0 in front
uniform float back = 0.0;                  // how far the box has stepped back
uniform vec2 eye = vec2(660.0, 3000.0);    // how far to the right of the middle the eye is, and how far away
uniform float weak = 0.0;                  // a poor signal: lines waver and the picture rolls
uniform float tear = 0.0;                  // the picture tears into bands
uniform float grain = 0.0;                 // static, 1 is nothing else
uniform float red = 0.0;                   // the color of the Rising
uniform float still = 0.0;                 // the clock of the side

varying vec2 at;

void vertex() { at = UV * area - mid; }

float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }

void fragment() {
	float a = side.x * 0.5; vec2 n = vec2(sin(turned), cos(turned)), along = vec2(n.y, -n.x);
	vec3 c = vec3(eye.x, 0.0, eye.y), d = vec3(at, 0.0) - c;
	vec2 from = c.xz - vec2(0.0, -a - back);
	float t = (a - dot(n, from)) / dot(n, d.xz); vec2 p = vec2(dot(along, from + t * d.xz) / side.x, t * d.y / side.y), uv = p + 0.5;
	vec2 slope = fwidth(p), edge = (0.5 - abs(p)) * side, wide = max(slope * side, vec2(1e-4)), cover = clamp(edge / wide + 0.5, 0.0, 1.0);
	cover *= step(max(slope.x, slope.y), 1.0);   // where the ray runs along the side one pixel would span more than all of it, and half of that pixel would be drawn as a line
	vec2 step_x = dFdx(uv), step_y = dFdy(uv); vec2 size = vec2(textureSize(picture, 0)); float many = abs(step_x.x) * size.x;

	// What goes wrong with the signal. A band of the picture slips sideways, the whole picture rolls, and lines waver.
	// Where the words stand, in the lower third, the poor signal of a pirate stays quiet, or nobody could read them.
	float beat = floor(still * 11.0), row = uv.y, calm = mix(1.0 - 0.88 * smoothstep(0.58, 0.64, row), 1.0, smoothstep(0.56, 0.85, tear));
	float roll = weak * smoothstep(0.90, 1.0, hash(vec2(floor(still * 0.7), 3.0))) * pow(fract(still * 0.7), 6.0);
	uv.y = mix(uv.y, fract(uv.y + roll), step(0.001, roll));
	float band = floor(row * 9.0 + hash(vec2(beat, 1.7)) * 9.0), slip = (hash(vec2(band, beat)) - 0.5) * step(1.0 - tear * 0.75, hash(vec2(band + 40.0, beat + 9.0))) * calm;
	float thin = (hash(vec2(floor(row * 210.0), floor(still * 30.0))) - 0.5) * (weak * 0.004 * calm + tear * 0.010 * calm);
	float bar = fract(row * 0.9 - still * 0.13), wave = exp(-pow((bar - 0.5) * 22.0, 2.0)) * weak * 0.012 * calm * sin(row * 90.0 + still * 40.0);
	uv.x += slip * tear * 0.34 + thin + wave;

	// The lens spreads the colors a little towards the edges.
	vec2 fringe = p * dot(p, p) * 0.0034 + vec2(slip * tear * 0.03 + weak * 0.0011 * calm, 0.0); vec3 col = vec3(0.0);
	if (many > 1.6) { for (int i = 0; i < 9; i++) col += texture(picture, clamp(uv + step_x * (float(i) - 4.0) / 9.0, 0.001, 0.999)).rgb; col /= 9.0; }
	else { col.g = texture(picture, uv).g; col.r = texture(picture, uv + fringe).r; col.b = texture(picture, uv - fringe).b; }

	// Scan lines, three rows of the picture each, and a breath of flicker.
	float rows = size.y, period = 3.0 * max(1.0, floor(rows / 630.0 + 0.5)), lines = 0.5 + 0.5 * cos(6.28318 * uv.y * rows / period), sharp = 1.0 - smoothstep(0.35, 0.9, fwidth(uv.y) * rows / period * 2.0);
	col *= 1.0 - (0.055 + 0.10 * weak + 0.12 * tear) * lines * sharp;
	col *= 1.0 + 0.008 * sin(still * 71.0) + 0.012 * weak * sin(still * 43.0) + 0.05 * exp(-pow((bar - 0.5) * 7.0, 2.0)) * (0.12 + weak);

	float light = dot(col, vec3(0.3, 0.59, 0.11)); col = mix(col, vec3(light * 1.35 + 0.05, light * 0.13 + pow(light, 5.0) * 0.8, light * 0.12 + pow(light, 5.0) * 0.72), red);
	vec2 cell = floor(uv * vec2(560.0, 315.0)); float snow = hash(cell + floor(still * 27.0) * 17.3), long_snow = hash(vec2(floor(uv.y * 158.0), floor(still * 27.0))); col = mix(col, vec3(0.05 + 0.75 * snow * (0.45 + 0.55 * long_snow)), clamp(grain * (0.55 + 0.9 * long_snow), 0.0, 1.0));

	// The glass: darker towards the rim, and the light of the room in one corner. It slides across when the box turns.
	vec2 rim = abs(p) * 2.0; col *= 1.0 - 0.16 * pow(max(rim.x, rim.y), 7.0) - 0.10 * dot(p, p);
	float shine = uv.x * 0.62 + uv.y - 0.42 + sin(turned) * 1.7; col += vec3(0.86, 0.93, 1.0) * (0.022 * smoothstep(0.012, -0.012, shine) * (1.0 - uv.y * 0.6) + 0.10 * abs(sin(turned)) * exp(-pow(shine * 4.0, 2.0)));
	float least = min(edge.x, edge.y); vec3 frame = vec3(0.60, 0.61, 0.63); col = mix(mix(frame, vec3(0.012), step(1.0, least)), col, smoothstep(2.4, 3.6, least));

	// A side that turns away shows less of its light, and least at its far end.
	float faces = clamp(cos(turned), 0.0, 1.0), far = n.x > 0.0 ? uv.x : 1.0 - uv.x; col *= mix(0.80, 1.0, smoothstep(0.0, 0.9, faces)) * mix(1.0, 0.45, (1.0 - faces) * clamp(far, 0.0, 1.0));
	COLOR = vec4(col, cover.x * cover.y * step(0.0, t) * COLOR.a);   // the alpha that comes in fades it with its window
}
