// The air of a planet: sunlight scattered on its way through a thin shell. Everything here is in the space of the planet, with its centre at 0 and its ground at 1.

uniform vec3 air_fine = vec3(0.06, 0.14, 0.34);     // how much light the gas itself scatters, straight down through all of it, for each color
uniform vec3 air_dust = vec3(0.05);                 // the same for dust and droplets, which mostly scatter forwards
uniform float air_high = 0.016;                     // the height in which the air gets thinner by a factor of e
uniform float air_light = 1.0;
global uniform float map_quality;                   // 0 low, 1 medium, 2 high

const float SUNLIGHT = 3.1;

// How much air lies between a height and the sun, compared with straight up (the Chapman function). x is the distance from the centre in units of air_high.
float slanted(float x, float c) {
	float q = sqrt(1.5708 * x);
	if (c >= 0.0) return q / ((q - 1.0) * c + 1.0);
	float low = sqrt(max(1.0 - c * c, 0.0)) * x;
	return max(2.0 * sqrt(1.5708 * low) * exp(min(x - low, 30.0)) - q / (1.0 - (q - 1.0) * c), 0.0);
}

// The sunlight that arrives on the ground: white by day, red at the edge of the night, nothing behind it.
vec3 sunlight(float facing) { return exp(-(air_fine * 1.15 + air_dust * 0.6) * slanted(1.0 / air_high, facing)) * smoothstep(-0.10, 0.02, facing); }

// Light that the air adds along a line of sight that ends after "far". "left" is the part of what lies behind that still gets through.
vec3 scatter(vec3 from, vec3 way, float far, vec3 to_sun, out vec3 left) {
	left = vec3(1.0);
	float top = 1.0 + air_high * 7.0, b = dot(from, way), root = b * b - dot(from, from) + top * top;
	if (root <= 0.0) return vec3(0.0);
	root = sqrt(root); float a = max(-b - root, 0.0), e = min(-b + root, far);
	if (e <= a) return vec3(0.0);
	int steps = map_quality > 1.5 ? 12 : map_quality > 0.5 ? 8 : 5;
	float dt = (e - a) / float(steps), depth = 0.0; vec3 thick = (air_fine + air_dust) / air_high, sum = vec3(0.0);
	for (int i = 0; i < steps; i++) {
		vec3 p = from + way * (a + dt * (float(i) + 0.5)); float r = length(p), dense = exp(min((1.0 - r) / air_high, 0.0));
		sum += exp(-thick * (depth + dense * (dt * 0.5 + air_high * slanted(r / air_high, dot(p, to_sun) / r)))) * dense * dt;
		depth += dense * dt;
	}
	left = exp(-thick * depth);
	float c = dot(way, to_sun), g = 0.72;
	float fine = 0.75 * (1.0 + c * c), dust = 0.35 + 0.65 * (1.0 - g * g) / pow(1.0 + g * g - 2.0 * g * c, 1.5);
	return sum * (air_fine * fine + air_dust * dust) / air_high * SUNLIGHT * 0.26 * air_light;
}
