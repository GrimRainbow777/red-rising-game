// One exposure for everything in space: the globe, the Solar System, the menu and the pictures in dialogs.
// Light is worked out without an upper limit and brought to the screen here, with the AgX curve. Highlights fade softly to white and colors keep their hue.
// It happens in the shader and not in the environment, so the colors of the Houses, the markers and the effects stay exactly as they were chosen.

// The simple renderer (gl_compatibility) passes the colors of pictures and settings on as they are stored and expects the same back. Light can only be added up when it is linear.
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
vec3 to_light(vec3 c) { return pow(max(c, vec3(0.0)), vec3(2.2)); }
vec3 to_screen(vec3 c) { return pow(max(c, vec3(0.0)), vec3(1.0 / 2.2)); }
#else
vec3 to_light(vec3 c) { return c; }
vec3 to_screen(vec3 c) { return c; }
#endif

const float OPEN = 1.0;   // how far the lens is open

vec3 agx(vec3 c) {
	c = mat3(vec3(0.842479, 0.0423283, 0.0423757), vec3(0.0784336, 0.878469, 0.0784336), vec3(0.0792237, 0.0791661, 0.879143)) * max(c * OPEN, vec3(0.0));
	c = clamp((log2(max(c, vec3(1e-6))) + 12.47393) / 16.5, vec3(0.0), vec3(1.0));
	vec3 x2 = c * c, x4 = x2 * x2;
	c = 15.5 * x4 * x2 - 40.14 * x4 * c + 31.96 * x4 - 6.868 * x2 * c + 0.4298 * x2 + 0.1191 * c - 0.00232;
	// Deeper shadows and a little more color than the neutral curve.
	c = pow(max(c, vec3(0.0)), vec3(1.22));
	c = mix(vec3(dot(c, vec3(0.2126, 0.7152, 0.0722))), c, 1.24);
	c = mat3(vec3(1.19688, -0.0528968, -0.0529716), vec3(-0.0980209, 1.1519, -0.0980435), vec3(-0.0990297, -0.0989612, 1.15107)) * c;
	return pow(clamp(c, vec3(0.0), vec3(1.0)), vec3(2.2));
}

// What the screen shows for this much light. Very bright places go past 1, and only that part feeds the glow.
// The limit matters: the glow would spread a single broken pixel over half the screen.
vec3 expose(vec3 c) { c = clamp(c, vec3(0.0), vec3(24.0)); return agx(c) + max(c - 5.0, vec3(0.0)) * 0.12; }
