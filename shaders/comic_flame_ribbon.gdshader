shader_type canvas_item;
render_mode unshaded;

uniform vec2 rect_size = vec2(260.0, 54.0);
uniform float time_sec = 0.0;
uniform int detail = 2;
uniform vec4 fill_dark : source_color = vec4(0.290, 0.047, 0.106, 1.0);
uniform vec4 fill_mid : source_color = vec4(0.659, 0.098, 0.180, 1.0);
uniform vec4 flame_hot : source_color = vec4(1.0, 0.420, 0.208, 1.0);
uniform vec4 trim_color : source_color = vec4(0.831, 0.643, 0.298, 1.0);
uniform vec4 ink_color : source_color = vec4(0.027, 0.020, 0.047, 1.0);

void fragment() {
	vec2 safe_size = max(rect_size, vec2(20.0));
	vec2 p = UV * safe_size;
	float t = detail >= 2 ? time_sec : 0.0;

	// Tapered jagged ribbon with multi-tongue animated cel-flame tail wisps on the right
	float u = clamp(p.x / safe_size.x, 0.0, 1.0);
	float v = p.y / safe_size.y;
	float tail_start = 0.68;
	float tail_t = clamp((u - tail_start) / (1.0 - tail_start), 0.0, 1.0);
	float taper = u < tail_start ? 0.08 : mix(0.08, 0.45, tail_t);
	float tongues = detail >= 1 ? (sin(u * 34.0 - t * 8.2) * 0.075 + sin(u * 58.0 + t * 5.0) * 0.04) * smoothstep(0.50, 0.96, u) : 0.0;
	float y_dist = abs(v - 0.5 + tongues) - (0.42 - taper);

	// Shadow silhouette
	float sh_u = clamp((p.x - 4.0) / safe_size.x, 0.0, 1.0);
	float sh_v = (p.y - 4.0) / safe_size.y;
	float sh_taper = sh_u < tail_start ? 0.08 : mix(0.08, 0.45, clamp((sh_u - tail_start) / (1.0 - tail_start), 0.0, 1.0));
	float sh_d = abs(sh_v - 0.5 + tongues) - (0.42 - sh_taper);
	float sh_mask = (1.0 - smoothstep(-0.02, 0.02, sh_d)) * step(4.0, p.x) * step(p.x, safe_size.x - 2.0);

	float aa = 0.022;
	float body = 1.0 - smoothstep(-aa, aa, y_dist);
	float ink_rim = (1.0 - smoothstep(-aa, aa, y_dist - 0.055)) * smoothstep(-0.06, 0.0, y_dist);
	float left_cap = step(3.0, p.x);

	vec3 col = mix(fill_mid.rgb, fill_dark.rgb, smoothstep(0.35, 0.78, v));
	// Top cel-lit bevel & gold hairline
	col = mix(col, flame_hot.rgb, step(v, 0.24) * 0.65);
	col = mix(col, flame_hot.rgb, smoothstep(0.68, 0.96, u) * 0.85);
	float trim = smoothstep(0.03, 0.01, abs(y_dist + 0.08)) * step(u, 0.78);
	col = mix(col, trim_color.rgb, trim);

	float main_a = max(body, ink_rim) * left_cap;
	vec3 main_rgb = mix(col, ink_color.rgb, ink_rim);

	vec3 final_rgb = mix(ink_color.rgb, main_rgb, main_a);
	float final_a = max(main_a, sh_mask * 0.88);
	COLOR = vec4(final_rgb, final_a) * COLOR;
}
