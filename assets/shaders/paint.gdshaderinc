// The two renderers want colors differently: Compatibility writes them to the screen as they are, Forward+ bends them on the way.
// The shaders of ships and lights work out the color on the screen, and this turns it into what the renderer wants. What is brighter than white stays so, but does not run away.
vec3 paint(vec3 c, bool as_is) { c = max(c, vec3(0.0)); return as_is ? c : mix(pow(c, vec3(2.2)), c * 1.6 - 0.6, step(vec3(1.0), c)); }
