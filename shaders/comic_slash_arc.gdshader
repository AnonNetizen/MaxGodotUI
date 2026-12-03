shader_type canvas_item;
render_mode unshaded;

uniform float progress : hint_range(0.0, 1.0) = 0.0;
uniform float angle_rad = -0.55;
uniform vec4 outer_color : source_color = vec4(1.0, 0.353, 0.141, 1.0);
uniform vec4 mid_color : source_color = vec4(1.0, 0.745, 0.180, 1.0);
uniform vec4 accent_color : source_color = vec4(0.078, 0.902, 0.824, 1.0);
uniform vec4 ink_color : source_color = vec4(0.027, 0.020, 0.047, 1.0);
uniform float seed = 1.0;

mat2 rot2(float a) {
	float c = cos(a);
	float s = sin(a);
	return mat2(vec2(c, -s), vec2(s, c));
}

void fragment() {
	vec2 uv = (UV - 0.5) * 2.0;
	vec2 p = rot2(angle_rad) * uv;
	float t = clamp(progress, 0.0, 1.0);
	float fade = smoothstep(0.0, 0.12, t) * (1.0 - smoothstep(0.38, 1.0, t));
	float sweep = clamp(t * 2.2, 0.0, 1.0);

	// Sweeping curved Hades crescent blade
	float r_out = length(p - vec2(-0.18, 0.0));
	float r_in = length(p - vec2(-0.34, 0.02));
	float crescent = (1.0 - smoothstep(0.76, 0.79, r_out)) * smoothstep(0.54, 0.57, r_in);
	float ang = atan(p.y, p.x + 0.18);
	float arc_lim = mix(-1.45, 1.45, sweep);
	float arc_mask = smoothstep(-1.55, -1.25, ang) * smoothstep(arc_lim + 0.15, arc_lim - 0.15, ang);
	float slash = crescent * arc_mask;

	// Outer ink rim around crescent + hot white core
	float crescent_ink = (1.0 - smoothstep(0.79, 0.83, r_out)) * smoothstep(0.50, 0.54, r_in) * arc_mask;
	float crescent_hot = (1.0 - smoothstep(0.72, 0.75, r_out)) * smoothstep(0.58, 0.62, r_in) * arc_mask;

	// Central spiky graphic starburst + ink splash spikes
	float cr = length(p - vec2(0.42, 0.0));
	float cang = atan(p.y, p.x - 0.42);
	float spikes = 0.22 + 0.20 * sin(cang * 8.0 + seed * 3.1) + 0.10 * cos(cang * 15.0);
	float burst_scale = smoothstep(0.05, 0.26, t) * (1.0 - smoothstep(0.35, 0.95, t));
	float burst_ink = 1.0 - smoothstep(spikes * burst_scale * 1.15 - 0.02, spikes * burst_scale * 1.15 + 0.02, cr);
	float burst_mid = 1.0 - smoothstep(spikes * burst_scale * 0.92 - 0.02, spikes * burst_scale * 0.92 + 0.02, cr);
	float burst_hot = 1.0 - smoothstep(spikes * burst_scale * 0.52 - 0.02, spikes * burst_scale * 0.52 + 0.02, cr);

	// Contrasting teal accent splash streaks
	float streak = smoothstep(0.035, 0.008, abs(p.y - (p.x - 0.25) * 0.55)) * step(0.15, p.x) * (1.0 - smoothstep(0.75, 0.92, cr));

	vec3 col = ink_color.rgb;
	col = mix(col, outer_color.rgb, max(slash, burst_mid * 0.85));
	col = mix(col, mid_color.rgb, max(slash * 0.45, burst_mid));
	col = mix(col, accent_color.rgb, streak * 0.85);
	col = mix(col, vec3(1.0, 0.99, 0.95), max(crescent_hot, burst_hot));

	float alpha = clamp(max(crescent_ink, burst_ink) * fade, 0.0, 1.0);
	COLOR = vec4(col, alpha) * COLOR;
}
