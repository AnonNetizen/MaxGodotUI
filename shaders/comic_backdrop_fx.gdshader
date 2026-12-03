shader_type canvas_item;
render_mode unshaded;

uniform vec2 rect_size = vec2(1920.0, 1080.0);
uniform float time_sec = 0.0;
uniform vec2 pointer = vec2(0.0, 0.0);
uniform int detail = 2;
uniform vec4 tint_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform vec4 amber_color : source_color = vec4(1.0, 0.608, 0.149, 1.0);
uniform vec4 teal_color : source_color = vec4(0.078, 0.902, 0.824, 1.0);
uniform float vignette_strength : hint_range(0.0, 1.0) = 0.42;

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

	// Overscan 3.5% for subtle smooth mouse parallax without exposing edges
	vec2 uv = (UV - 0.5) / 1.035 + 0.5 + ptr * vec2(-0.011, -0.007);
	vec3 col = texture(TEXTURE, clamp(uv, vec2(0.002), vec2(0.998))).rgb * tint_color.rgb;

	vec2 p = vec2((UV.x - 0.5) * aspect, UV.y - 0.5);

	// Subtle breathing atmospheric diagonal light veil (warm outer left + cool outer right)
	if (detail >= 1) {
		float breath = 0.85 + 0.15 * sin(t * 0.85);
		float diag_l = smoothstep(0.45, 0.0, abs((p.x + 0.56) * 0.86 + p.y * 0.50)) * smoothstep(0.55, -0.45, p.y);
		float diag_r = smoothstep(0.42, 0.0, abs((p.x - 0.58) * 0.84 - p.y * 0.54)) * smoothstep(0.55, -0.45, p.y);
		col += amber_color.rgb * diag_l * 0.075 * breath;
		col += teal_color.rgb * diag_r * 0.055 * breath;
	}

	// Soft circular rising atmospheric embers (focused in left/right wings so center text stays calm)
	if (detail == 2) {
		for (int i = 0; i < 12; i++) {
			float fi = float(i);
			float spd = 0.042 + mod(fi * 0.017, 0.032);
			float y_off = fract(t * spd + fi * 0.21);
			float side = mod(fi, 2.0) < 0.5 ? -1.0 : 1.0;
			float x_pos = side * (0.26 + hash21(vec2(fi, 7.0)) * (aspect * 0.23)) + sin(t * 1.1 + fi * 1.7) * 0.018;
			vec2 ep = vec2(x_pos, 0.48 - y_off * 0.94);
			float r = length(p - ep);
			float pr = 0.0045 + 0.0045 * hash21(vec2(fi, 13.0));
			float em = (1.0 - smoothstep(pr * 0.3, pr * 2.2, r)) * smoothstep(0.0, 0.16, y_off) * smoothstep(1.0, 0.72, y_off);
			vec3 ecol = side < 0.0 ? amber_color.rgb : teal_color.rgb;
			col += ecol * em * 0.55;
		}
	}

	// Framing vignette keeping center deep and readable
	float vig = smoothstep(0.58, 1.28, length(vec2(p.x / max(aspect * 0.54, 0.1), p.y * 1.10)));
	col = mix(col, vec3(0.025, 0.020, 0.048), vig * vignette_strength);

	COLOR = vec4(col, 1.0) * COLOR;
}
