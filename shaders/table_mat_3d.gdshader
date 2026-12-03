shader_type spatial;
render_mode cull_back;

uniform vec4 mood_color : source_color = vec4(0.82, 0.68, 0.36, 1.0);
uniform float mood_energy : hint_range(0.0, 2.0) = 0.45;
uniform float time_sec = 0.0;
uniform float effects_active : hint_range(0.0, 1.0) = 1.0;
uniform vec2 mat_size = vec2(15.60, 9.60);
uniform vec2 play_size = vec2(9.72, 8.74);
uniform vec2 grid_spacing = vec2(1.56, 2.08);
uniform vec2 grid_count = vec2(6.0, 4.0);

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

void fragment() {
	vec2 p = (UV - 0.5) * mat_size;
	vec2 half_mat = mat_size * 0.5;
	vec2 half_play = play_size * 0.5;

	float weave_a = sin(p.x * 84.0) * sin(p.y * 84.0);
	vec2 rot_p = vec2(p.x * 0.7071 - p.y * 0.7071, p.x * 0.7071 + p.y * 0.7071);
	float weave_b = sin(rot_p.x * 112.0 + rot_p.y * 32.0);
	float grain = hash21(floor(p * 42.0)) - 0.5;
	float fabric = weave_a * 0.022 + weave_b * 0.012 + grain * 0.020;

	float radial = length(vec2(p.x / (half_mat.x * 1.15), p.y / (half_mat.y * 1.15)));
	float center_spot = 1.0 - smoothstep(0.18, 0.96, radial);
	// Hard-edged cel chiaroscuro ritual pool + deep abyssal shadow perimeter
	float cel_pool = smoothstep(0.38, 0.44, center_spot);
	vec3 col_center = vec3(0.064, 0.168, 0.198);
	vec3 col_mid = vec3(0.036, 0.095, 0.132);
	vec3 col_edge = vec3(0.018, 0.028, 0.058);
	vec3 mat_col = mix(col_edge, col_mid, smoothstep(0.14, 0.22, center_spot));
	mat_col = mix(mat_col, col_center, cel_pool);

	vec2 play_d = abs(p) - half_play;
	float play_sdf = max(play_d.x, play_d.y);
	float in_play = 1.0 - smoothstep(-0.02, 0.02, play_sdf);
	float bevel_shadow = smoothstep(0.18, 0.0, abs(play_sdf)) * in_play * 0.18;
	mat_col = mix(mat_col, mat_col * 0.82 - vec3(bevel_shadow * 0.08), in_play);
	mat_col *= (1.0 + fabric * 0.65);

	vec2 edge_d = half_mat - abs(p);
	float stitch_band = smoothstep(0.026, 0.008, abs(min(edge_d.x, edge_d.y) - 0.20));
	float perim_coord = edge_d.x < edge_d.y ? p.y : p.x;
	float dash = smoothstep(0.32, 0.44, abs(fract(perim_coord * 3.8) - 0.5));
	vec3 stitch_col = vec3(0.28, 0.34, 0.34);
	mat_col = mix(mat_col, stitch_col, stitch_band * dash * 0.72);

	vec3 gold_foil = vec3(0.79, 0.66, 0.36);
	float outer_line = smoothstep(0.024, 0.006, abs(play_sdf));
	float inner_line = smoothstep(0.016, 0.004, abs(play_sdf + 0.095));

	float corner_x = step(half_play.x - 0.78, abs(p.x)) * smoothstep(0.038, 0.010, abs(abs(p.y) - half_play.y));
	float corner_y = step(half_play.y - 0.78, abs(p.y)) * smoothstep(0.038, 0.010, abs(abs(p.x) - half_play.x));
	float corner_mark = max(corner_x, corner_y);

	float col_off = mod(grid_count.x, 2.0) * 0.5;
	float col_limit = max(0.2, (grid_count.x - 1.5) * grid_spacing.x * 0.5 + 0.15);
	float col_tick_zone = step(abs(p.y) - half_play.y, 0.13) * step(half_play.y + 0.02, abs(p.y));
	float col_dist = abs(fract((p.x / grid_spacing.x) + col_off) - 0.5) * grid_spacing.x;
	float col_ticks = col_tick_zone * smoothstep(0.018, 0.004, col_dist) * step(abs(p.x), col_limit);

	float row_off = mod(grid_count.y, 2.0) * 0.5;
	float row_limit = max(0.2, (grid_count.y - 1.5) * grid_spacing.y * 0.5 + 0.15);
	float row_tick_zone = step(abs(p.x) - half_play.x, 0.13) * step(half_play.x + 0.02, abs(p.x));
	float row_dist = abs(fract((p.y / grid_spacing.y) + row_off) - 0.5) * grid_spacing.y;
	float row_ticks = row_tick_zone * smoothstep(0.018, 0.004, row_dist) * step(abs(p.y), row_limit);

	float r_center = length(p);
	float compass_ring = smoothstep(0.024, 0.006, abs(r_center - 0.65)) * 0.14;
	float compass_ring_outer = smoothstep(0.020, 0.006, abs(r_center - 2.35)) * 0.10;
	float diag_circuit = smoothstep(0.020, 0.005, abs(abs(p.x) - abs(p.y))) * step(0.68, r_center) * step(r_center, 3.85) * 0.09;
	float compass_cross = (smoothstep(0.014, 0.003, abs(p.x)) * step(abs(p.y), 0.95)
		+ smoothstep(0.014, 0.003, abs(p.y)) * step(abs(p.x), 0.95)) * 0.10;

	float ink_frame = smoothstep(0.045, 0.014, abs(play_sdf + 0.045));
	mat_col = mix(mat_col, vec3(0.024, 0.018, 0.042), ink_frame * 0.88);

	float foil_mask = clamp(outer_line * 0.72 + inner_line * 0.42 + corner_mark * 0.95 + (col_ticks + row_ticks) * 0.65 + compass_ring + compass_ring_outer + diag_circuit + compass_cross, 0.0, 1.0);
	mat_col = mix(mat_col, gold_foil, foil_mask * 0.84);

	float pulse = 0.82 + 0.18 * sin(time_sec * 2.2) * effects_active;
	float mood_band = smoothstep(0.11, 0.0, abs(play_sdf)) * 0.28 + smoothstep(0.38, 0.0, abs(play_sdf)) * 0.07;
	float circuit_emit = (compass_ring_outer + diag_circuit) * 0.85 * mood_energy * pulse;
	vec3 mood_emit = mood_color.rgb * (mood_band * mood_energy * pulse + circuit_emit);

	ALBEDO = mat_col;
	ROUGHNESS = clamp(0.89 - weave_a * 0.04 - foil_mask * 0.42, 0.42, 0.96);
	SPECULAR = mix(0.14, 0.44, foil_mask);
	METALLIC = foil_mask * 0.38;
	EMISSION = mood_emit + gold_foil * (corner_mark * 0.08 + outer_line * 0.04);
}
