shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_back;

uniform vec4 lock_color : source_color = vec4(1.0, 0.20, 0.34, 1.0);
uniform vec4 gold_color : source_color = vec4(1.0, 0.84, 0.36, 1.0);
uniform float time_sec = 0.0;

void fragment() {
	vec2 p = UV - 0.5;
	float box_d = max(abs(p.x), abs(p.y));

	float frame = smoothstep(0.024, 0.004, abs(box_d - 0.455));
	float corner = step(0.30, max(abs(p.x), abs(p.y))) * step(0.28, min(abs(p.x), abs(p.y)));
	float frame_glow = clamp(frame * (0.75 + corner * 0.35), 0.0, 1.0);

	float diag_a = smoothstep(0.06, 0.0, abs(fract((p.x + p.y) * 6.5) - 0.5));
	float diag_b = smoothstep(0.06, 0.0, abs(fract((p.x - p.y) * 6.5) - 0.5));
	float grid = max(diag_a, diag_b) * step(box_d, 0.45) * 0.14;

	float diamond = abs(p.x) + abs(p.y);
	float seal_bg = (1.0 - smoothstep(0.185, 0.20, diamond)) * 0.86;
	float seal_rim = smoothstep(0.016, 0.003, abs(diamond - 0.195));

	vec2 lp = vec2(p.x, p.y - 0.020);
	float lock_body = 1.0 - smoothstep(0.008, 0.016, max(abs(lp.x) - 0.062, abs(lp.y - 0.022) - 0.046));
	vec2 sp = vec2(lp.x, lp.y + 0.025);
	float shackle_r = length(sp);
	float shackle = smoothstep(0.014, 0.003, abs(shackle_r - 0.040)) * step(sp.y, 0.010);
	float keyhole = 1.0 - smoothstep(0.008, 0.015, length(vec2(lp.x, lp.y - 0.018)));

	float pulse = time_sec > 0.001 ? (0.86 + 0.14 * sin(time_sec * 4.2)) : 1.0;

	vec3 col = lock_color.rgb * (frame_glow + grid);
	col = mix(col, vec3(0.08, 0.02, 0.04), seal_bg);
	col += lock_color.rgb * seal_rim * 1.15 * pulse;
	col = mix(col, lock_color.rgb * 1.15, clamp(lock_body + shackle, 0.0, 1.0));
	col = mix(col, gold_color.rgb, keyhole);

	float alpha = clamp(frame_glow * 0.95 + grid + seal_bg + seal_rim + lock_body + shackle, 0.0, 1.0);
	ALBEDO = col;
	ALPHA = alpha;
}
