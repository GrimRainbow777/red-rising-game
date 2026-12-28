// Shared by the shaders of the city kit (tools/city, src/CityKit.cs).

float hash1(float n) { return fract(sin(n * 12.9898) * 43758.5453); }
float hash3(vec3 p) { p = fract(p * vec3(.1031, .1030, .0973)); p += dot(p, p.yzx + 33.33); return fract((p.x + p.y) * p.z); }

// A place on the way there and back: x = meters from the start, y = 1 forward or -1 on the way home, z = how far the turn is done.
vec3 there_and_back(float time, float phase, float len, float speed) {
	float t = mod(time * speed + phase * 2. * len, 2. * len);
	float back = step(len, t);
	return vec3(mix(t, 2. * len - t, back), 1. - 2. * back, 0.);
}
