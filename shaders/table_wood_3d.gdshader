shader_type spatial;
render_mode cull_back;

uniform vec4 wood_dark : source_color = vec4(0.075, 0.125, 0.210, 1.0);
uniform vec4 wood_mid : source_color = vec4(0.125, 0.205, 0.330, 1.0);
uniform vec4 wood_hi : source_color = vec4(0.205, 0.320, 0.475, 1.0);

varying vec3 v_world_pos;

float hash21(vec2 p) {
	p = fract(p * vec2(234.34, 435.345));
	p += dot(p, p + 34.23);
	return fract(p.x * p.y);
}

float noise2(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	float a = hash21(i);
	float b = hash21(i + vec2(1.0, 0.0));
	float c = hash21(i + vec2(0.0, 1.0));
	float d = hash21(i + vec2(1.0, 1.0));
	return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

void vertex() {
	v_world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	bool along_x = abs(v_world_pos.x) * 0.56 < abs(v_world_pos.z);
	vec2 g_coord = along_x
		? vec2(v_world_pos.x * 0.7, v_world_pos.z * 7.5 + v_world_pos.y * 4.0)
		: vec2(v_world_pos.z * 0.7, v_world_pos.x * 7.5 + v_world_pos.y * 4.0);

	float warp = noise2(g_coord * vec2(1.2, 2.4)) * 2.1;
	float rings = sin(g_coord.y * 2.8 + warp * 3.4) * 0.5 + 0.5;
	float pores = noise2(g_coord * vec2(3.5, 24.0));
	float fine = pow(rings, 1.6) * 0.78 + pores * 0.22;

	vec3 col = mix(wood_dark.rgb, wood_mid.rgb, smoothstep(0.15, 0.72, fine));
	col = mix(col, wood_hi.rgb, smoothstep(0.72, 0.98, fine) * 0.65);

	ALBEDO = col;
	ROUGHNESS = mix(0.46, 0.32, fine);
	METALLIC = 0.05;
	SPECULAR = 0.36;
}
