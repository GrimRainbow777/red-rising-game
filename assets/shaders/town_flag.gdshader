// Flags and banners in the color of the owner, with a hem and the emblem. UV = place on the cloth, UV2.x = width over height, UV2.y = 1 hangs, 0 flies from a pole. COLOR.b = how free a point is.
shader_type spatial;
render_mode cull_disabled;
#include "res://assets/shaders/town.gdshaderinc"

uniform sampler2D emblem : repeat_disable, filter_linear_mipmap_anisotropic;
uniform vec3 owner : source_color = vec3(0.9, 0.7, 0.2);
uniform vec3 charge : source_color = vec3(1.0, 0.96, 0.88);   // the emblem and the hem
uniform vec4 cloth_of : source_color = vec4(0.0);             // the cloth of those who have a color of their own, such as the Society
varying float v_fold; varying flat vec2 v_shape;

void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz; float s = hash(o.xz * 0.31) * 6.28, free = COLOR.b * (0.55 + 0.45 * gale), w; v_shape = UV2;
	if (UV2.y > 0.5) { w = sin(clock * 1.6 + s - UV.y * 5.0 + UV.x * 1.5) * 0.6 + sin(clock * 2.7 + s * 2.0 - UV.y * 9.0) * 0.3; VERTEX.z += w * free * free * 0.45; }
	else { w = sin(clock * 5.0 + s - UV.x * 9.0 + UV.y * 1.2); VERTEX.z += w * free * 0.38; VERTEX.y -= free * free * 0.25; }
	v_fold = w * free;
}

void fragment() {
	float wide = v_shape.x, hangs = step(0.5, v_shape.y); vec2 p = vec2((UV.x - 0.5) * wide, UV.y - mix(0.5, wide < 0.3 ? 0.46 : 0.34, hangs)), q = p / mix(0.80, wide * 0.78, hangs) + 0.5;
	float mark = step(abs(q.x - 0.5), 0.5) * step(abs(q.y - 0.5), 0.5) * texture(emblem, clamp(q, 0.0, 1.0)).a; vec2 e = min(UV, 1.0 - UV) * vec2(wide, 1.0) / min(wide, 1.0); float hem = 1.0 - smoothstep(0.035, 0.05, min(e.x, e.y));
	if (hangs > 0.5) { float point = 0.90 + 0.10 * (1.0 - abs(UV.x - 0.5) * 2.0); if (UV.y > point) discard; hem = max(hem, smoothstep(point - 0.016, point - 0.01, UV.y)); }
	vec3 cloth = mix(owner, cloth_of.rgb, cloth_of.a) * (0.62 + 0.18 * v_fold), gold = charge * 0.92, c = mix(cloth, gold, max(mark, hem));
	ALBEDO = c * (1.0 - 0.12 * abs(v_fold)); ROUGHNESS = 0.8; SPECULAR = 0.2; BACKLIGHT = c * 0.4; EMISSION = c * lamp_tint * night * 0.40; RADIANCE = vec4(0.0, 0.0, 0.0, 1.0);
	vec3 n = normalize(cross(dFdy(VERTEX), dFdx(VERTEX))); NORMAL = dot(n, VIEW) < 0.0 ? -n : n; IRRADIANCE = vec4(around((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz), 1.0);
	FOG = haze((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, CAMERA_POSITION_WORLD);
}
