shader_type spatial;
render_mode blend_mix, cull_back;

uniform vec4 border_color : source_color = vec4(0.38, 0.44, 0.43, 1.0);
uniform float glow_energy : hint_range(0.0, 2.5) = 0.16;
uniform float is_active : hint_range(0.0, 1.0) = 0.0;
uniform float slot_flash : hint_range(0.0, 1.5) = 0.0;
uniform float pocket_glass : hint_range(0.0, 1.0) = 0.0;
uniform float target_pulse : hint_range(0.0, 1.0) = 0.0;
uniform float time_sec = 0.0;

float rounded_box_sdf(vec2 p, vec2 b, float r) {
	vec2 q = abs(p) - b + vec2(r);
	return length(max(q, vec2(0.0))) + min(max(q.x, q.y), 0.0) - r;
}

void fragment() {
	vec2 p = UV - 0.5;
	// Quad covers CardWidth * 1.11, so inner footprint sits around +-0.458
	float d = rounded_box_sdf(p, vec2(0.458, 0.458), 0.032);

	// Recessed pressed-felt card well + inner bevel shadow + translucent collector sleeve glass sheen
	float inside = 1.0 - smoothstep(-0.008, 0.006, d);
	float inner_ao = smoothstep(-0.055, 0.0, d) * inside;
	vec3 well_col = mix(vec3(0.024, 0.046, 0.056), vec3(0.012, 0.024, 0.030), inner_ao);

	// Diagonal glass pocket reflection & top pocket lip when pocket_glass > 0
	float diag_sheen = smoothstep(0.18, 0.0, abs((p.x * 0.85 + p.y * 0.55) + 0.06)) * inside;
	float top_slot_slit = smoothstep(0.018, 0.004, abs(p.y + 0.415)) * step(abs(p.x), 0.40) * pocket_glass;
	float glass_tint = (diag_sheen * 0.22 + top_slot_slit * 0.45) * pocket_glass;
	well_col = mix(well_col, vec3(0.58, 0.86, 0.98), glass_tint * 0.65);

	// Crisp ink outer backing + thin hairline perimeter
	float ink_rim = smoothstep(0.032, 0.010, abs(d - 0.008));
	float line_band = smoothstep(0.016, 0.003, abs(d));

	// Prominent L-shaped corner brackets
	float near_edge_x = step(0.28, abs(p.x));
	float near_edge_y = step(0.28, abs(p.y));
	float corner_region = max(near_edge_x * step(0.41, abs(p.y)), near_edge_y * step(0.41, abs(p.x)));
	float bracket = smoothstep(0.022, 0.005, abs(d - 0.005)) * corner_region;

	// Outer glow halo & breathing target pulse + rotating geometric rune lock-on reticle
	float pulse_wave = time_sec > 0.001 ? (0.68 + 0.32 * sin(time_sec * 4.8)) : 1.0;
	float pulse_boost = target_pulse * pulse_wave;
	float outer_halo = smoothstep(0.048, 0.0, abs(d)) * (is_active * 0.34 + slot_flash * 0.65 + pulse_boost * 0.48);

	float reticle_mask = 0.0;
	if (target_pulse > 0.1) {
		float rot_a = time_sec * 1.4;
		float cr = cos(rot_a);
		float sr = sin(rot_a);
		vec2 rp = mat2(vec2(cr, -sr), vec2(sr, cr)) * p;
		float r_len = length(p);
		float ring_r = smoothstep(0.016, 0.004, abs(r_len - 0.24));
		float dia_d = abs(rp.x) + abs(rp.y);
		float dia_r = smoothstep(0.015, 0.004, abs(dia_d - 0.21));
		float cross_r = (smoothstep(0.012, 0.003, abs(rp.x)) + smoothstep(0.012, 0.003, abs(rp.y))) * step(0.09, r_len) * step(r_len, 0.31);
		reticle_mask = clamp(ring_r + dia_r + cross_r, 0.0, 1.0) * target_pulse * (0.72 + 0.28 * pulse_wave);
	}

	float sheen_wave = 0.86 + 0.14 * sin((p.x + p.y) * 9.0 - time_sec * 3.2);
	float sheen = time_sec > 0.001 ? sheen_wave : 1.0;

	float rim_mask = clamp(line_band * (0.45 + max(is_active, pulse_boost * 0.75) * 0.45) + bracket * (0.68 + max(is_active, pulse_boost) * 0.32) + top_slot_slit * 0.55 + reticle_mask * 0.90, 0.0, 1.0);
	float base_well_alpha = mix(0.58, 0.44, pocket_glass);
	float alpha = clamp(inside * (base_well_alpha + glass_tint * 0.24) + ink_rim * 0.78 + rim_mask * 0.94 + outer_halo * 0.48, 0.0, 1.0);

	vec3 rim_col = mix(vec3(0.26, 0.36, 0.38), border_color.rgb, clamp(0.42 + max(is_active, pulse_boost) * 0.58, 0.0, 1.0));
	float emit_pow = (bracket * (0.14 + glow_energy * 0.72 + pulse_boost * 0.55) + line_band * (glow_energy * 0.32 + pulse_boost * 0.38) + outer_halo * glow_energy * 0.55 + slot_flash * 0.65 + top_slot_slit * 0.25 + reticle_mask * 1.15) * sheen;

	vec3 final_albedo = mix(well_col, vec3(0.025, 0.020, 0.045), ink_rim * 0.82);
	ALBEDO = mix(final_albedo, rim_col, rim_mask);
	ALPHA = alpha;
	ROUGHNESS = mix(mix(0.88, 0.30, pocket_glass * 0.65), 0.28, rim_mask);
	METALLIC = rim_mask * 0.25;
	EMISSION = border_color.rgb * emit_pow + vec3(0.45, 0.82, 1.0) * (glass_tint * 0.12);
}
