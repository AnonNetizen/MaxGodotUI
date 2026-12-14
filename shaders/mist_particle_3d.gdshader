shader_type spatial;
render_mode unshaded, cull_back, depth_draw_never;

uniform vec4 tint : source_color = vec4(0.08, 0.1, 0.17, 0.36);
uniform float grain_scale = 3.0;
varying vec3 local_point;

float hash3(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.zyx + 33.33);
	return fract((p.x + p.y) * p.z);
}

float density(vec3 point) {
	vec3 c = floor(point);
	vec3 f = fract(point);
	f = f * f * (3.0 - 2.0 * f);
	vec3 dx = vec3(1, 0, 0);
	vec3 dy = vec3(0, 1, 0);
	vec3 dz = vec3(0, 0, 1);
	return mix(
		mix(mix(hash3(c), hash3(c + dx), f.x),
			mix(hash3(c + dy), hash3(c + dx + dy), f.x), f.y),
		mix(mix(hash3(c + dz), hash3(c + dx + dz), f.x),
			mix(hash3(c + dy + dz), hash3(c + 1.0), f.x), f.y), f.z);
}

void vertex() {
	// Use the instance's rotation and scale. No view-facing vertex transforms.
	local_point = VERTEX * grain_scale + INSTANCE_CUSTOM.xyz * 19.3;
}

void fragment() {
	float depth = clamp(dot(normalize(NORMAL), VIEW), 0.0, 1.0);
	float fog = 0.62 * density(local_point) + 0.27 * density(local_point * 2.21)
		+ 0.11 * density(local_point * 5.52);
	ALBEDO = tint.rgb * COLOR.rgb;
	ALPHA = tint.a * COLOR.a * depth * depth * smoothstep(0.14, 0.78, fog);
}
