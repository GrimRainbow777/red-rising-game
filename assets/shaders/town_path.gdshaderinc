// Everything that moves follows a closed path. All paths lie in one picture, one in each row, 64 points long.
// The place of a copy is worked out here, so its matrix is free to say how it moves:
// column 0: how far to the side of the path it stays, its size, its lift. Column 3: number of the path, where on it the copy starts (0 to 1), rounds per second,
// less than nothing for the other way around.
uniform sampler2D paths : filter_nearest, repeat_disable;

void ride(mat4 m, sampler2D rows, float time, out mat3 turn, out vec3 at) {
	int row = int(m[3].x + 0.5); float t = fract(m[3].y + time * m[3].z + 1.0) * 64.0; int i = int(t); float f = t - float(i);
	vec3 a = texelFetch(rows, ivec2(i, row), 0).xyz, b = texelFetch(rows, ivec2((i + 1) % 64, row), 0).xyz, c = texelFetch(rows, ivec2((i + 2) % 64, row), 0).xyz, z = texelFetch(rows, ivec2((i + 63) % 64, row), 0).xyz;
	// Half way to the next point the turn begins, so that nobody spins on the spot.
	vec3 to = normalize(b - a + vec3(1e-4, 0.0, 0.0)), way = f < 0.5 ? mix(normalize(a - z + vec3(1e-4, 0.0, 0.0)), to, 0.5 + f) : mix(to, normalize(c - b + vec3(1e-4, 0.0, 0.0)), f - 0.5);
	way = normalize(way + vec3(1e-4, 0.0, 0.0)) * (m[3].z < 0.0 ? -1.0 : 1.0); vec3 side = normalize(cross(vec3(0.0, 1.0, 0.0), way)); turn = mat3(side, cross(way, side), way); at = mix(a, b, f) + side * m[0].x + vec3(0.0, m[0].z, 0.0);
}
