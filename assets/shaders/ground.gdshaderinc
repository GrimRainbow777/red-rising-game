// What the ground looks like from close by. Repeating pictures from tools/bake_detail.py are laid over the large maps of a world.
// They are projected along the three axes, so they never pinch at the poles. From far away their mipmaps are plain gray, and they fade out by themselves.

uniform sampler2D coat_bare : repeat_enable, filter_linear_mipmap_anisotropic;     // rock or cratered dust
uniform sampler2D coat_green : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D coat_sea : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D coat_city : repeat_enable, filter_linear_mipmap_anisotropic;
uniform float coarse = 1.0;      // how strongly the bare ground shows

// A place on the ground: its direction from the centre, tied to the land, which way is east and north, and how much each axis counts.
struct Place { vec3 at; vec3 east; vec3 north; vec3 share; };
struct Coat { vec2 slope; float height; float tone; };

Place place_of(vec2 uv) {
	float la = (0.5 - uv.y) * PI, lo = (uv.x - 0.5) * TAU, cl = cos(la), sl = sin(la), co = cos(lo), so = sin(lo);
	Place p; p.at = vec3(cl * so, sl, cl * co); p.east = vec3(co, 0.0, -so); p.north = vec3(-sl * so, cl, -sl * co);
	vec3 w = abs(p.at); w = max(w - 0.35, 0.0); w *= w; p.share = w / (w.x + w.y + w.z); return p;
}

// One layer. The slopes of the three projections are added up in space and then turned towards east and north.
vec4 layer(sampler2D tex, Place p, float size, vec3 shift) {
	vec3 q = p.at * size + shift; vec4 x = texture(tex, vec2(q.z, -q.y)), y = texture(tex, vec2(q.x, -q.z)), z = texture(tex, vec2(q.x, -q.y));
	vec3 lean = vec3(0.0, x.y - 0.5, x.x - 0.5) * p.share.x + vec3(y.x - 0.5, 0.0, y.y - 0.5) * p.share.y + vec3(z.x - 0.5, z.y - 0.5, 0.0) * p.share.z;
	return vec4(vec2(dot(lean, p.east), dot(lean, p.north)) * 2.0, x.ba * p.share.x + y.ba * p.share.y + z.ba * p.share.z);
}

// px is the size of a pixel in degrees. The second, finer layer is only read when it can be seen.
Coat cover(Place p, float px, float green, float ice, float steep) {
	vec4 a = vec4(0.0, 0.0, 0.5, 0.5); float fine = smoothstep(0.09, 0.03, px) * step(1.5, map_quality);
	if (green < 1.0) { a = layer(coat_bare, p, 3.4, vec3(0.0)); if (fine > 0.0) { vec4 b = layer(coat_bare, p, 15.7, vec3(0.37, 0.11, 0.73)); a += (b - vec4(0.0, 0.0, 0.5, 0.5)) * 0.62 * fine; } a.xy *= coarse; }
	if (green > 0.0) { vec4 g = layer(coat_green, p, 4.6, vec3(0.2)); if (fine > 0.0) { vec4 b = layer(coat_green, p, 21.0, vec3(0.61, 0.27, 0.05)); g += (b - vec4(0.0, 0.0, 0.5, 0.5)) * 0.6 * fine; } a = mix(a, g, green); }
	Coat c; c.slope = a.xy * mix(1.0, 0.45, ice) * (0.75 + 0.5 * min(steep * 2.0, 1.0)); c.height = a.z; c.tone = mix(0.5, a.w, mix(1.0, 0.35, ice)); return c;
}

vec4 waves(Place p, float px) {
	vec4 a = layer(coat_sea, p, 7.0, vec3(TIME * 0.0016, 0.0, TIME * 0.0011)) * 0.55 + layer(coat_sea, p, 11.3, vec3(-TIME * 0.0013, TIME * 0.0009, 0.4)) * 0.45;
	return vec4(a.xy * 0.55, a.zw);
}

// x: how bright the streets are here, y: how far the picture may replace the lights of the map.
vec2 streets(Place p, float px) {
	vec3 q = p.at * 9.0, w = p.share; float s = texture(coat_city, q.zy).r * w.x + texture(coat_city, q.xz).r * w.y + texture(coat_city, q.xy).r * w.z;
	return vec2(s * s * 5.0, smoothstep(0.22, 0.06, px));
}
