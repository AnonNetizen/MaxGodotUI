shader_type canvas_item;

uniform float intensity : hint_range(0.0, 2.0) = 1.0;
uniform float text_box_y : hint_range(0.0, 1.0) = 0.51;
uniform float animate : hint_range(0.0, 1.0) = 1.0;

float cell_hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123);
}

void fragment() {
	float t = animate > 0.5 ? TIME : 0.0;
	float diag = UV.x * 1.18 - UV.y * 0.74 + t * 0.22;
	vec3 rainbow = 0.52 + 0.48 * cos(6.2831853 * (diag * 1.35 + vec3(0.0, 0.33, 0.67)));

	float sweep_a = pow(0.5 + 0.5 * sin(diag * 6.2831853 * 1.15), 4.0);
	float sweep_b = pow(0.5 + 0.5 * cos((UV.x * 0.65 + UV.y * 0.92 - t * 0.17) * 6.2831853 * 1.6), 5.0);

	// Crisp 4-point holographic micro-glitter facets
	vec2 grid_uv = UV * vec2(11.0, 16.0);
	vec2 cid = floor(grid_uv);
	vec2 f = fract(grid_uv) - 0.5;
	float rnd = cell_hash(cid);
	float gate = step(0.84, rnd);
	float twinkle = 0.65 + 0.35 * sin(t * 4.2 + rnd * 25.0);
	float cross_star = clamp(1.0 - (abs(f.x) * 4.5 + abs(f.y) * 18.0), 0.0, 1.0)
	                 + clamp(1.0 - (abs(f.y) * 4.5 + abs(f.x) * 18.0), 0.0, 1.0);
	float sparkle = gate * twinkle * clamp(cross_star, 0.0, 1.0);

	// Iridescent metallic border rim
	float edge_dist = max(abs(UV.x - 0.5) * 2.0, abs(UV.y - 0.5) * 2.0);
	float rim = smoothstep(0.915, 0.995, edge_dist);

	// Attenuate over lower content area so text stays crisp
	float body_mask = mix(1.0, 0.28, smoothstep(text_box_y - 0.03, text_box_y + 0.06, UV.y));
	float mask = max(body_mask, rim * 0.95);

	vec3 col = mix(rainbow, vec3(1.0, 0.98, 0.92), clamp(sweep_a * 0.52 + sparkle * 0.85, 0.0, 0.90));
	float alpha = (0.14 + sweep_a * 0.26 + sweep_b * 0.14 + sparkle * 0.55 + rim * 0.38) * mask * intensity;
	COLOR = vec4(col, clamp(alpha, 0.0, 0.72));
}
