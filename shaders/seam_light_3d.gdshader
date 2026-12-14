shader_type spatial;
render_mode diffuse_toon, specular_disabled, cull_back;

// UV stores the first two barycentric coordinates. UV2.x holds the
// opposite-edge mask (1, 2, 4) and UV2.y the continuous path coordinate.
uniform vec4 base_color : source_color = vec4(0.4, 0.41, 0.44, 1.0);
uniform vec4 core_color : source_color = vec4(0.8, 0.92, 1.0, 1.0);
uniform vec4 glow_color : source_color = vec4(0.21, 0.59, 1.0, 1.0);
uniform float clock = 0.0;
uniform float speed = 0.25;
uniform float intensity : hint_range(0.0, 3.0) = 1.0;
uniform float half_width_px : hint_range(0.2, 4.0) = 0.85;
uniform int detail = 2;

void fragment() {
	ALBEDO = base_color.rgb * COLOR.rgb;
	ROUGHNESS = 0.92;
	vec3 bary = vec3(UV, 1.0 - UV.x - UV.y);
	vec3 dx = dFdx(bary);
	vec3 dy = dFdy(bary);
	vec3 pixels = abs(bary) * inversesqrt(max(dx * dx + dy * dy, vec3(1e-12)));
	vec3 enabled = mod(floor((UV2.x + 0.5) / vec3(1.0, 2.0, 4.0)), 2.0);
	pixels += (1.0 - enabled) * 4096.0;
	float dist = min(pixels.x, min(pixels.y, pixels.z)) / max(half_width_px, 0.1);
	float core = 1.0 - smoothstep(0.0, 1.35, dist);
	float halo = 1.0 - smoothstep(0.0, 5.0, dist);
	float phase = fract(UV2.y - clock * speed + 0.5) - 0.5;
	float head = 1.0 - smoothstep(0.0, 0.064, abs(phase));
	float tail = 1.0 - smoothstep(0.0, 0.21, abs(phase + 0.076));
	float light = detail == 2 ? intensity : 0.0;
	EMISSION = light * (core_color.rgb * core * (head + 0.29 * tail)
		+ glow_color.rgb * halo * (0.38 * head + 0.18 * tail));
}
