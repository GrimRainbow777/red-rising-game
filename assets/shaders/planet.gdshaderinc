// The one projection behind every planet. MapGeo.cs holds the same function in C#, and the two must stay equal.
// bend = 1 is a sphere of radius 1, bend near 0 is a flat map, and anything between is a sphere being unrolled.
// The point of the surface that faces the player sits at the origin, so the centre of the sphere is at (0, 0, -1 / bend).

uniform float bend = 1.0;
uniform float centre_lon = 0.0;   // in turns
uniform float centre_lat = 0.0;   // in radians
uniform float tall = 1.0;         // extra height of the flat map
uniform vec3 eye = vec3(0.0, 0.0, 4.0);       // camera, in the space of this node
uniform vec3 sun = vec3(-0.52, 0.5, 0.69);    // direction to the sun, in the space of this node

void place(vec2 uv, float lift, out vec3 pos, out vec3 up, out vec3 east) {
	float a = bend * (uv.x - 0.5) * TAU, b = bend * (0.5 - uv.y) * PI, t = bend * centre_lat;
	float ca = cos(a), sa = sin(a), cb = cos(b), sb = sin(b), ct = cos(t), st = sin(t);
	vec3 n = vec3(cb * sa, sb, cb * ca);
	up = vec3(n.x, n.y * ct - n.z * st, n.y * st + n.z * ct);
	east = vec3(ca, sa * st, -sa * ct);
	pos = (up - vec3(0.0, 0.0, 1.0)) / bend + up * lift;
}

vec3 stretch(vec3 pos) { return vec3(pos.x, pos.y * mix(tall, 1.0, bend), pos.z); }

float luma(vec3 c) { return dot(c, vec3(0.2126, 0.7152, 0.0722)); }

// Keeps bright places from clipping to flat white: nearly straight up to the middle, then a soft shoulder.
vec3 film(vec3 c) { c = max(c, vec3(0.0)); return c / pow(1.0 + c * c * c, vec3(0.3333)); }

float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

// For vectors that are almost of length 1 already. More exact than normalize() there, and some drivers answer normalize() of such a vector with black specks.
vec3 unit(vec3 v) { return v * (1.5 - 0.5 * dot(v, v)); }

// Turns a normal map value into a direction. The three axes are at right angles, so the result has length 1.
vec3 bend_normal(vec2 slope, vec3 east, vec3 north, vec3 up) {
	slope *= min(1.0, 0.96 / max(length(slope), 0.001));
	return east * slope.x + north * slope.y + up * sqrt(1.0 - dot(slope, slope));
}
