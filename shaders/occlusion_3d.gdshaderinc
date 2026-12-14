// Two RGBA texels per ellipse. Compare depths independently before combining
// overlapping regions so a near target cannot expose a surface behind it.
uniform sampler2D occlusion_regions : filter_nearest, repeat_disable;
uniform int occlusion_count = 0;
uniform vec4 occlusion_bounds = vec4(0.0);
uniform float occlusion_base = -100000.0;

float occlusion_fade(vec2 pixel, float depth, float world_y) {
	// Avoid texture lookups on unaffected fragments. A coplanar base can vary
	// by a few floating point units after perspective interpolation.
	if (world_y <= occlusion_base + 0.0001 || any(lessThan(pixel, occlusion_bounds.xy))
			|| any(greaterThan(pixel, occlusion_bounds.zw))) return 0.0;
	float cover = 0.0;
	for (int i = 0; i < occlusion_count; i++) {
		vec4 bounds = texelFetch(occlusion_regions, ivec2(0, i), 0);
		vec2 offset = (pixel - bounds.xy) * bounds.zw;
		float r2 = dot(offset, offset);
		if (r2 >= 1.0) continue;
		vec3 target = texelFetch(occlusion_regions, ivec2(1, i), 0).rgb;
		if (depth >= target.x) continue;
		cover = max(cover, target.y * (1.0 - smoothstep(1.0 - target.z, 1.0, sqrt(r2))));
		if (cover >= 1.0) break;
	}
	return cover;
}

// The same stationary threshold along a viewing ray keeps layered surfaces
// from multiplying the apparent opacity. No noise is added outside the fade.
bool occlusion_skip(vec2 pixel, float depth, float world_y) {
	float cover = occlusion_fade(pixel, depth, world_y);
	float grain = fract(52.9829189 * fract(dot(floor(pixel), vec2(0.06711056, 0.00583715))));
	return grain < cover;
}
