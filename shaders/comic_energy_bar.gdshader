shader_type canvas_item;
render_mode unshaded;

uniform vec2 rect_size = vec2(440.0, 46.0);
uniform float fill_ratio : hint_range(0.0, 1.0) = 0.5;
uniform float time_sec = 0.0;
uniform int detail = 2;
uniform float overdrive : hint_range(0.0, 1.0) = 0.0;
uniform vec4 bg_color : source_color = vec4(0.051, 0.039, 0.102, 1.0);
uniform vec4 fill_a : source_color = vec4(0.059, 0.639, 0.604, 1.0);
uniform vec4 fill_b : source_color = vec4(0.094, 0.875, 0.608, 1.0);
uniform vec4 hot_color : source_color = vec4(1.0, 0.992, 0.949, 1.0);
uniform vec4 trim_color : source_color = vec4(0.831, 0.643, 0.298, 1.0);
uniform vec4 ink_color : source_color = vec4(0.027, 0.020, 0.047, 1.0);

float sd_chamfer(vec2 p, vec2 b, float cut) {
	vec2 ap = abs(p);
	float box_d = max(ap.x - b.x, ap.y - b.y);
	float diag_d = ((ap.x + ap.y) - (b.x + b.y - cut)) * 0.70710678;
	return max(box_d, diag_d);
}

void fragment() {
	vec2 safe_size = max(rect_size, vec2(12.0));
	vec2 p = UV * safe_size;
	vec2 center = safe_size * 0.5;
	vec2 half_sz = max(center - vec2(4.0, 4.0), vec2(4.0));
	float cut = min(8.0, min(half_sz.x, half_sz.y) * 0.45);

	float d = sd_chamfer(p - center, half_sz, cut);
	float aa = max(fwidth(d), 0.75);
	float main_mask = 1.0 - smoothstep(-aa, aa, d);

	// Grounded ink drop shadow
	float d_sh = sd_chamfer((p - vec2(3.0, 4.0)) - center, half_sz, cut);
	float sh_mask = (1.0 - smoothstep(-aa, aa, d_sh)) * 0.92;

	vec3 body_rgb = bg_color.rgb;
	float body_a = 0.0;

	if (main_mask > 0.001) {
		vec2 inner_min = vec2(7.0, 7.0);
		vec2 inner_size = max(safe_size - vec2(14.0, 14.0), vec2(4.0));
		vec2 uv_in = (p - inner_min) / inner_size;
		float in_bar = step(0.0, uv_in.x) * step(uv_in.x, 1.0) * step(0.0, uv_in.y) * step(uv_in.y, 1.0);

		float t = detail >= 2 ? time_sec : 0.0;
		float ratio = clamp(fill_ratio, 0.0, 1.0);
		float wave_dx = detail >= 1 ? (sin(uv_in.y * 12.0 - t * 6.5) * 0.012 + sin(uv_in.y * 23.0 + t * 4.2) * 0.006) : 0.0;
		float fill_edge = clamp(ratio + wave_dx * step(0.02, ratio) * step(ratio, 0.99), 0.0, 1.0);

		if (in_bar > 0.5) {
			// Background subtle diagonal notches
			float tick = step(0.92, fract(uv_in.x * 10.0));
			body_rgb = mix(bg_color.rgb, bg_color.rgb * 1.45, tick * 0.35);

			if (uv_in.x <= fill_edge && ratio > 0.005) {
				// Hard-edged cel plasma streams (shifts to blazing molten gold when target reached)
				float stream_wave = sin(uv_in.x * 16.0 - t * 5.2 + sin(uv_in.y * 7.0) * 1.4);
				float cel_stream = step(0.12, stream_wave);
				vec3 over_a = vec3(0.94, 0.56, 0.10);
				vec3 over_b = vec3(1.00, 0.86, 0.32);
				vec3 base_fill = overdrive > 0.5
					? mix(mix(fill_b.rgb, over_a, 0.72), over_b, cel_stream)
					: mix(fill_a.rgb, fill_b.rgb, cel_stream);

				// Crisp upper specular slash band + lower shadow bevel
				float top_lit = step(uv_in.y, 0.24);
				float bot_sh = step(0.80, uv_in.y);
				base_fill = mix(base_fill, mix(fill_b.rgb, hot_color.rgb, 0.55), top_lit * 0.74);
				base_fill = mix(base_fill, base_fill * 0.58, bot_sh * 0.78);

				// Leading incandescent edge flare
				float tip_dist = abs(uv_in.x - fill_edge);
				float tip_flare = 1.0 - smoothstep(0.0, 0.048, tip_dist);
				base_fill = mix(base_fill, hot_color.rgb, tip_flare * 0.94);

				body_rgb = base_fill;
			}

			// Leading 4-point comic spark star right on the progress crest (clamped inside right edge on full bar)
			if (detail >= 1 && ratio > 0.02) {
				float star_x = min(ratio, 0.935);
				vec2 sp = vec2((uv_in.x - star_x) * inner_size.x, (uv_in.y - 0.5) * inner_size.y);
				vec2 asp = abs(sp);
				float star_r = 12.0 + overdrive * 4.5 + (detail == 2 ? sin(t * 7.0) * 2.0 : 0.0);
				float s_d = min(max(asp.x - star_r, asp.y - 2.4), max(asp.y - star_r * 0.95, asp.x - 2.4));
				float s_dia = (asp.x + asp.y) - star_r * 0.45;
				float s_mask = 1.0 - smoothstep(-1.0, 1.0, min(s_d, s_dia));
				vec3 sp_col = overdrive > 0.5 ? vec3(1.0, 0.96, 0.68) : hot_color.rgb;
				body_rgb = mix(body_rgb, sp_col, s_mask);
			}
		}

		// Inner brass trim frame & weighted outer ink contour
		float trim_mask = smoothstep(-5.6 - aa, -5.6 + aa, d) * (1.0 - smoothstep(-3.6 - aa, -3.6 + aa, d));
		vec3 active_trim = overdrive > 0.5 ? mix(trim_color.rgb, vec3(1.0, 0.90, 0.45), 0.55) : trim_color.rgb;
		body_rgb = mix(body_rgb, active_trim, trim_mask);

		float ink_mask = smoothstep(-3.6 - aa, -3.6 + aa, d);
		body_rgb = mix(body_rgb, ink_color.rgb, ink_mask);
		body_a = main_mask;
	}

	vec3 final_rgb = body_rgb * body_a + ink_color.rgb * sh_mask * (1.0 - body_a);
	float final_a = body_a + sh_mask * (1.0 - body_a);
	COLOR = vec4(final_rgb / max(final_a, 0.001), final_a) * COLOR;
}
