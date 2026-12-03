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

	// Crisp diagonal-cut comic war-banner (sharp mitered right tip, no wavy sine squiggle)
	float right_cut = safe_size.x - 4.0 - p.y * 0.36;
	float left_cap = step(3.0, p.x);
	float y_dist = abs(p.y - safe_size.y * 0.5) - (safe_size.y * 0.41);
	float x_dist = p.x - right_cut;
	float d = max(y_dist, x_dist);

	float sh_cut = right_cut + 3.0;
	float sh_y = abs((p.y - 3.0) - safe_size.y * 0.5) - (safe_size.y * 0.41);
	float sh_x = (p.x - 4.0) - sh_cut;
	float sh_d = max(sh_y, sh_x);
	float sh_mask = (1.0 - smoothstep(-1.0, 1.0, sh_d)) * step(4.0, p.x);

	float aa = 1.0;
	float body = (1.0 - smoothstep(-aa, aa, d)) * left_cap;
	float ink_rim = smoothstep(-3.4 - aa, -3.4 + aa, d) * body;
	float trim_rim = smoothstep(-5.6 - aa, -5.6 + aa, d) * (1.0 - smoothstep(-3.4 - aa, -3.4 + aa, d)) * body;

	float u = clamp(p.x / safe_size.x, 0.0, 1.0);
	float v = p.y / safe_size.y;
	vec3 col = mix(fill_mid.rgb, fill_dark.rgb, smoothstep(0.40, 0.76, v));
	col = mix(col, flame_hot.rgb, step(v, 0.26) * 0.50);
	if (detail >= 2) {
		float sheen = smoothstep(0.14, 0.02, abs((u * 1.1 - v * 0.25) - fract(t * 0.28) * 1.8 + 0.3));
		col += flame_hot.rgb * sheen * 0.28;
	}
	col = mix(col, trim_color.rgb, trim_rim);

	vec3 main_rgb = mix(col, ink_color.rgb, ink_rim);
	vec3 final_rgb = mix(ink_color.rgb, main_rgb, body);
	float final_a = max(body, sh_mask * 0.85);
	COLOR = vec4(final_rgb, final_a) * COLOR;
}
