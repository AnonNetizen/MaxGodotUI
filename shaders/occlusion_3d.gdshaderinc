// Two RGBA texels per ellipse. Compare depths independently before combining
// overlapping regions so a near target cannot expose a surface behind it.
uniform sampler2D occlusion_regions : filter_nearest, repeat_disable;
uniform int occlusion_count = 0;
uniform vec4 occlusion_bounds = vec4(0.0);
uniform float occlusion_base = -100000.0;
uniform sampler2D occlusion_plane_map : filter_linear, repeat_disable, hint_default_black;
uniform vec4 occlusion_plane_bounds = vec4(0.0); // origin XZ, inverse width and depth
uniform vec3 occlusion_plane_settings = vec3(0.0); // Y, strength, texel feather

// Extend the viewing ray beyond this fragment. The world-space view direction
// accounts for both a perspective eye and parallel orthographic rays.
float occlusion_plane_fade(vec3 point, vec3 to_eye) {
	float height = point.y - occlusion_plane_settings.x;
	if (height <= 0.0001 || to_eye.y <= 0.0001) return 0.0;
	vec2 hit = point.xz - to_eye.xz * (height / to_eye.y);
	vec2 uv = (hit - occlusion_plane_bounds.xy) * occlusion_plane_bounds.zw;
	if (any(lessThan(uv, vec2(0.0))) || any(greaterThanEqual(uv, vec2(1.0)))) return 0.0;
	// Restrict bilinear interpolation to a soft band joining adjacent samples.
	vec2 size = vec2(textureSize(occlusion_plane_map, 0));
	vec2 p = uv * size - 0.5;
	float blend = occlusion_plane_settings.z * 0.5;
	vec2 weight = smoothstep(vec2(0.5 - blend), vec2(0.5 + blend), fract(p));
	return textureLod(occlusion_plane_map, (floor(p) + weight + 0.5) / size, 0.0).r * occlusion_plane_settings.y;
}

float occlusion_fade(vec2 pixel, float depth, vec3 point, vec3 to_eye) {
	// Avoid texture lookups on unaffected fragments. A coplanar base can vary
	// by a few floating point units after perspective interpolation.
	if (point.y <= occlusion_base + 0.0001) return 0.0;
	float cover = occlusion_plane_settings.y > 0.0 ? occlusion_plane_fade(point, to_eye) : 0.0;
	if (cover >= 1.0 || occlusion_count == 0 || any(lessThan(pixel, occlusion_bounds.xy))
			|| any(greaterThan(pixel, occlusion_bounds.zw))) return cover;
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
bool occlusion_skip(vec2 pixel, float depth, vec3 point, vec3 to_eye) {
	float cover = occlusion_fade(pixel, depth, point, to_eye);
	float grain = fract(52.9829189 * fract(dot(floor(pixel), vec2(0.06711056, 0.00583715))));
	return grain < cover;
}
