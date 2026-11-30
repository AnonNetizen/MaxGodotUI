shader_type spatial;
render_mode cull_back;

uniform vec4 mood_color : source_color = vec4(0.82, 0.68, 0.36, 1.0);
uniform float mood_energy : hint_range(0.0, 2.0) = 0.35;
uniform vec2 floor_size = vec2(46.0, 32.0);
uniform vec2 table_half = vec2(8.25, 5.25);

float hash21(vec2 p) {
	p = fract(p * vec2(127.1, 311.7));
	p += dot(p, p + 19.19);
	return fract(p.x * p.y);
}

void fragment() {
	vec2 p = (UV - 0.5) * floor_size;

	float plank = sin(p.y * 2.2) * 0.5 + 0.5;
	float seam_y = smoothstep(0.035, 0.0, abs(fract(p.y * 0.35 + 0.5) - 0.5));
	float seam_x = smoothstep(0.025, 0.0, abs(fract(p.x * 0.20 + floor(p.y * 0.35) * 0.37) - 0.5));
	float grain = (hash21(floor(p * 18.0)) - 0.5) * 0.015;

	float radial = clamp(length(p / vec2(22.0, 15.0)), 0.0, 1.0);
	vec3 studio_base = mix(vec3(0.072, 0.064, 0.082), vec3(0.032, 0.030, 0.042), radial);
	studio_base += vec3(plank * 0.008 + grain);
	studio_base *= (1.0 - max(seam_y, seam_x) * 0.26);

	vec2 d = abs(p) - table_half;
	float outside_dist = length(max(d, vec2(0.0))) + min(max(d.x, d.y), 0.0);
	float under_shadow = 1.0 - smoothstep(-0.35, 1.15, outside_dist);
	studio_base *= (1.0 - under_shadow * 0.62);

	float halo = smoothstep(2.4, 0.05, max(0.0, outside_dist)) * step(-0.2, outside_dist);
	vec3 underglow = mood_color.rgb * (halo * 0.075 * mood_energy);

	ALBEDO = studio_base;
	ROUGHNESS = 0.88;
	METALLIC = 0.06;
	SPECULAR = 0.16;
	EMISSION = underglow;
}
