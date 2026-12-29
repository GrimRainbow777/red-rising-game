// Flags and banners in the color of the owner, with a gold hem and the emblem from a texture.
// UV = place on the cloth, UV2.x = width over height, UV2.y = 1 hangs, 0 flies from a pole. COLOR.b = how free a point is.
shader_type spatial;
render_mode cull_disabled;
#include "city.gdshaderinc"

uniform vec3 owner_color : source_color = vec3(.62, .10, .08);
uniform vec3 mark_color : source_color = vec3(.92, .72, .32);
uniform sampler2D emblem : filter_linear_mipmap, repeat_disable;
uniform float wind = 1.;
uniform float night : hint_range(0, 1) = 0.;
varying float fold;
varying flat vec2 shape;

void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz;
	float s = hash3(floor(o * 3.) * .19) * 6.28, free = COLOR.b;
	shape = UV2;
	float size = max(1., length(MODEL_MATRIX[0].xyz)), w;
	if (UV2.y > .5) {
		w = sin(TIME * 1.6 + s - UV.y * 5. + UV.x * 1.5) * .6 + sin(TIME * 2.7 + s * 2. - UV.y * 9.) * .3;
		VERTEX.z += w * free * free * .35 * wind;
		NORMAL = normalize(vec3(.05, (cos(TIME * 1.6 + s - UV.y * 5. + UV.x * 1.5) * 3. + cos(TIME * 2.7 + s * 2. - UV.y * 9.) * 2.7) * free * .09 * wind, 1.));
	} else {
		w = sin(TIME * 5. + s - UV.x * 9. + UV.y * 1.2);
		VERTEX.z += w * free * .38 * wind;
		VERTEX.y -= free * free * .25;
		NORMAL = normalize(vec3(cos(TIME * 5. + s - UV.x * 9. + UV.y * 1.2) * free * .75 * wind, 0., 1.));
	}
	fold = w * free;
}

void fragment() {
	vec2 at = UV;                       // y runs down after the import
	float aspect = shape.x;
	vec2 p = shape.y > .5 ? vec2((at.x - .5) * aspect, at.y - min(.34, aspect * .62)) : vec2((at.x - .5) * aspect, at.y - .5);
	float size = shape.y > .5 ? aspect * .78 : .80;
	vec2 q = p / size + .5;
	float m = q.x > 0. && q.x < 1. && q.y > 0. && q.y < 1. ? texture(emblem, q).a : 0.;
	vec2 e = min(at, 1. - at) * vec2(aspect, 1.) / min(aspect, 1.);
	float hem = 1. - smoothstep(.035, .05, min(e.x, e.y));
	if (shape.y > .5) {                 // the lower end is cut to a point
		if (at.y > .90 + .10 * (1. - abs(at.x - .5) * 2.)) discard;
		hem = max(hem, smoothstep(.885, .89, at.y - .10 * (1. - abs(at.x - .5) * 2.)));
	}
	float k = max(m, hem);
	ALBEDO = mix(owner_color * (.9 + .25 * fold), mark_color, k) * (1. - .12 * abs(fold));
	ROUGHNESS = mix(.85, .5, k);
	METALLIC = k * .25;
	BACKLIGHT = owner_color * .35;
	EMISSION = ALBEDO * .10 * night;
}
