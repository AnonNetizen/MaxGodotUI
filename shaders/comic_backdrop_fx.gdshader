shader_type canvas_item;
render_mode unshaded;

uniform vec2 rect_size = vec2(1920.0, 1080.0);
uniform float time_sec = 0.0;
uniform vec2 pointer = vec2(0.0, 0.0);
uniform int detail = 2;
uniform float use_texture : hint_range(0.0, 1.0) = 0.0;
uniform vec4 tint_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform vec4 base_color : source_color = vec4(0.055, 0.188, 0.451, 1.0);
uniform vec4 mid_color : source_color = vec4(0.086, 0.349, 0.788, 1.0);
uniform vec4 amber_color : source_color = vec4(1.0, 0.431, 0.227, 1.0);
uniform vec4 teal_color : source_color = vec4(0.165, 0.847, 1.0, 1.0);
uniform float vignette_strength : hint_range(0.0, 1.0) = 0.22;

float hash21(vec2 p) {
	p = fract(p * vec2(127.1, 311.7));
	p += dot(p, p + 41.23);
	return fract(p.x * p.y);
}

void fragment() {
	vec2 safe_size = max(rect_size, vec2(8.0));
	float aspect = safe_size.x / safe_size.y;
	float t = detail >= 2 ? time_sec : 0.0;
	vec2 ptr = detail >= 2 ? clamp(pointer, vec2(-1.0), vec2(1.0)) : vec2(0.0);
	vec2 p = vec2((UV.x - 0.5) * aspect, UV.y - 0.5);

	vec3 col;
	if (use_texture > 0.5) {
		vec2 uv = (UV - 0.5) / 1.035 + 0.5 + ptr * vec2(-0.011, -0.007);
		col = texture(TEXTURE, clamp(uv, vec2(0.002), vec2(0.998))).rgb * tint_color.rgb;
	} else {
		// Original Bold American Comic Graphic Studio backdrop:
		// Crisp tilted comic color-field planes separated by dark-inked bevel dividers + lively kinetic diagonal light beams.
		vec2 gp = p + ptr * vec2(-0.022, -0.012);
		float sway = sin(t * 0.42) * 0.028;

		// Primary diagonal comic color split & broad crisp graphic panels
		float diag1 = gp.x * 0.84 + gp.y * 0.54 + sway;
		float diag2 = gp.x * 0.62 - gp.y * 0.78 - sway * 0.7;

		vec3 deep_col = base_color.rgb;
		vec3 vibrant_col = mid_color.rgb;
		vec3 lift_col = mix(mid_color.rgb, teal_color.rgb, 0.24);

		// Multi-plane cel-stepped color fields (no airbrush mud, no Balatro spiral vortex)
		float plane_center = smoothstep(0.66, 0.56, abs(diag1));
		float plane_upper = smoothstep(0.02, -0.08, diag2 + 0.14);
		float corner_shadow = smoothstep(0.70, 0.82, abs(gp.x * 0.75 + gp.y * 0.40));

		col = mix(deep_col, vibrant_col, plane_center);
		col = mix(col, lift_col, plane_upper * 0.46 * plane_center);
		col = mix(col, deep_col * 0.74, corner_shadow * 0.55);

		// Crisp comic panel divider lines framing outer wings (never across center UI)
		float div_l = smoothstep(0.008, 0.002, abs(diag1 + 0.61));
		float div_r = smoothstep(0.008, 0.002, abs(diag1 - 0.61));
		float div_ink = clamp(div_l + div_r, 0.0, 1.0);
		float hi_l = smoothstep(0.005, 0.001, abs(diag1 + 0.600));
		float hi_r = smoothstep(0.005, 0.001, abs(diag1 - 0.600));
		col = mix(col, vec3(0.043, 0.075, 0.133), div_ink * 0.82);
		col = mix(col, teal_color.rgb, clamp(hi_l + hi_r, 0.0, 1.0) * 0.55);

		// Slow gliding comic kinetic light beams
		if (detail >= 1) {
			float sweep_a = fract(t * 0.045 + 0.15) * 2.2 - 1.1;
			float sweep_b = fract(t * 0.032 + 0.62) * 2.2 - 1.1;
			float beam_a = 1.0 - smoothstep(0.09, 0.16, abs(diag1 - sweep_a));
			float beam_b = 1.0 - smoothstep(0.11, 0.19, abs(diag1 - sweep_b));
			col += teal_color.rgb * beam_a * 0.16;
			col += amber_color.rgb * beam_b * 0.11;

			// Ultra-subtle printed comic Ben-Day halftone whisper ONLY in dark outer corner triangles
			float corner_zone = smoothstep(0.68, 0.96, abs(diag1));
			if (corner_zone > 0.05) {
				vec2 hgrid = p * 26.0;
				float hdist = length(fract(hgrid) - 0.5);
				float hdot = 1.0 - smoothstep(0.18, 0.26, hdist);
				col = mix(col, vec3(0.043, 0.075, 0.133), hdot * corner_zone * 0.18);
			}
		}
		col *= tint_color.rgb;
	}

	// Subtle drifting diagonal light specks in outer wings
	if (detail == 2) {
		for (int i = 0; i < 12; i++) {
			float fi = float(i);
			float spd = 0.048 + mod(fi * 0.017, 0.032);
			float y_off = fract(t * spd + fi * 0.21);
			float side = mod(fi, 2.0) < 0.5 ? -1.0 : 1.0;
			float x_pos = side * (0.28 + hash21(vec2(fi, 7.0)) * (aspect * 0.22)) + sin(t * 1.1 + fi * 1.7) * 0.018;
			vec2 ep = vec2(x_pos, 0.48 - y_off * 0.94);
			float r = length(p - ep);
			float pr = 0.004 + 0.004 * hash21(vec2(fi, 13.0));
			float em = (1.0 - smoothstep(pr * 0.3, pr * 2.2, r)) * smoothstep(0.0, 0.16, y_off) * smoothstep(1.0, 0.72, y_off);
			vec3 ecol = side < 0.0 ? amber_color.rgb : teal_color.rgb;
			col += ecol * em * 0.48;
		}
	}

	// Light crisp vignette framing (never dark/muddy)
	float vig = smoothstep(0.64, 1.36, length(vec2(p.x / max(aspect * 0.56, 0.1), p.y * 1.12)));
	col = mix(col, base_color.rgb * 0.55, vig * vignette_strength);

	COLOR = vec4(col, 1.0) * COLOR;
}
