shader_type canvas_item;
render_mode unshaded;

uniform vec2 rect_size = vec2(260.0, 320.0);
uniform float time_sec = 0.0;
uniform int detail = 2;
uniform float intensity : hint_range(0.0, 1.5) = 1.0;
uniform vec4 flame_outer : source_color = vec4(1.0, 0.420, 0.102, 1.0);
uniform vec4 flame_inner : source_color = vec4(1.0, 0.886, 0.439, 1.0);
uniform vec4 ink_color : source_color = vec4(0.027, 0.020, 0.047, 1.0);
uniform float pad_px = 20.0;

float sd_box(vec2 p, vec2 b) {
	vec2 q = abs(p) - b;
	return length(max(q, vec2(0.0))) + min(max(q.x, q.y), 0.0);
}

void fragment() {
	vec2 safe_size = max(rect_size, vec2(16.0));
	vec2 p = UV * safe_size;
	vec2 center = safe_size * 0.5;
	vec2 inner_half = max(center - vec2(pad_px), vec2(4.0));
	vec2 rel = p - center;
	float d = sd_box(rel, inner_half);

	if (detail == 0 || intensity <= 0.01) {
		COLOR = vec4(0.0);
	} else {
		float t = detail >= 2 ? time_sec : 0.0;
		// Asymmetric jagged comic flame tongues licking upward & out from left/right shoulders
		float side_x = sign(rel.x);
		float climb = (inner_half.y - rel.y) * 0.065;
		float sweep = abs(rel.x) * 0.048 - t * 6.8 + climb * 1.4;
		float saw = abs(fract(sweep * 0.42) * 2.0 - 1.0);
		float saw_b = abs(fract(sweep * 0.85 + 0.37) * 2.0 - 1.0);
		float tongues = pow(saw, 1.45) * 0.65 + saw_b * 0.35;

		// Concentrate bold tongues at top corners, top edge, and side flanks; keep bottom minimal
		float up_weight = smoothstep(-inner_half.y * 0.9, inner_half.y * 0.6, -rel.y);
		float corner_boost = smoothstep(0.45, 0.98, abs(rel.x) / max(inner_half.x, 1.0));
		float reach = pad_px * (0.12 + tongues * (0.58 * up_weight + 0.38 * corner_boost)) * intensity;

		float outside = step(-2.0, d);
		float f_ink = (1.0 - smoothstep(reach - 1.0, reach + 1.0, d - 2.4)) * outside;
		float f_out = (1.0 - smoothstep(reach - 1.0, reach + 0.8, d)) * outside;
		float f_in = (1.0 - smoothstep(reach * 0.48 - 0.8, reach * 0.48 + 0.8, d)) * outside;

		float edge_fade = 1.0 - smoothstep(pad_px * 0.82, pad_px, d);
		vec3 col = ink_color.rgb;
		col = mix(col, flame_outer.rgb, f_out);
		col = mix(col, flame_inner.rgb, f_in);
		float a = clamp(f_ink * edge_fade * min(intensity, 1.15), 0.0, 1.0);
		COLOR = vec4(col, a) * COLOR;
	}
}
