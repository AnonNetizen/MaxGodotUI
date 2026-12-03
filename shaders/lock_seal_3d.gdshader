shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_back;

uniform vec4 lock_color : source_color = vec4(1.0, 0.20, 0.34, 1.0);
uniform vec4 gold_color : source_color = vec4(1.0, 0.84, 0.36, 1.0);
uniform float time_sec = 0.0;
uniform sampler2D seal_texture : source_color, filter_linear_mipmap;
uniform float use_seal_texture : hint_range(0.0, 1.0) = 0.0;
uniform float quad_aspect_y = 1.4015;

void fragment() {
	vec2 p = UV - 0.5;
	float box_d = max(abs(p.x), abs(p.y));

	float frame = smoothstep(0.024, 0.004, abs(box_d - 0.455));
	float corner = step(0.30, max(abs(p.x), abs(p.y))) * step(0.28, min(abs(p.x), abs(p.y)));
	float frame_glow = clamp(frame * (0.75 + corner * 0.35), 0.0, 1.0);

	float diag_a = smoothstep(0.055, 0.0, abs(fract((p.x + p.y) * 5.0) - 0.5));
	float veil = step(box_d, 0.45) * (0.28 + diag_a * 0.08);
	float pulse = time_sec > 0.001 ? (0.86 + 0.14 * sin(time_sec * 4.2)) : 1.0;

	vec3 col = lock_color.rgb * (frame_glow * 1.15 * pulse + veil * 0.18);
	float alpha = clamp(frame_glow * 0.92 + veil, 0.0, 1.0);

	if (use_seal_texture > 0.5) {
		vec2 uc = p;
		vec2 suv = vec2(uc.x, uc.y * quad_aspect_y) * 1.55 + 0.5;
		float in_bounds = step(0.0, suv.x) * step(suv.x, 1.0) * step(0.0, suv.y) * step(suv.y, 1.0);
		vec4 tex = texture(seal_texture, clamp(suv, vec2(0.0), vec2(1.0)));
		float ta = tex.a * in_bounds;
		col = mix(col, tex.rgb * (0.94 + 0.10 * pulse), ta);
		alpha = max(alpha, ta);
	}

	ALBEDO = col;
	ALPHA = alpha;
}
